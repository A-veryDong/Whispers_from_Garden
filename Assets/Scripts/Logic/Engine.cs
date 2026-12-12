using System;
using System.Collections.Generic;
using System.Linq;

namespace Wuyuan.Logic
{
    public enum Slot { None, Land, Shore }

    /// <summary>清单里的一条：对上了没有、为什么没对上。</summary>
    public sealed class Entry
    {
        public string Text;
        public bool Ok;
        public string Why;
    }

    /// <summary>一段证词的判定结果。</summary>
    public sealed class SegResult
    {
        public EvalResult Result;
        public List<Entry> Entries = new List<Entry>();
        /// <summary>这段证词"提到"的已摆素材所在的格子</summary>
        public List<Pos> Mentioned = new List<Pos>();
        /// <summary>这段证词涉及的格子（视线、区域或目标格）</summary>
        public List<Pos> Cells = new List<Pos>();

        // 线视才有
        public string Stop;
        public List<Content> Seq;
        public List<VP> Vp;
    }

    /// <summary>已摆素材的一个"处"：一处组合，或者一件单独的素材。</summary>
    public sealed class Group
    {
        public List<Pos> Cells = new List<Pos>();
        public HashSet<Pos> Set = new HashSet<Pos>();
        /// <summary>组合 id；单件为 null</summary>
        public string Combo;
        /// <summary>单件的素材种类</summary>
        public string Kind;
    }

    public sealed class LevelCheck
    {
        public List<SegResult> Segs = new List<SegResult>();
        public List<Group> Groups = new List<Group>();
        /// <summary>摆了却没有任何已露出证词提到的格子</summary>
        public List<Pos> Unsaid = new List<Pos>();
        public bool R1;
        public bool R2;
        public bool Done;
        /// <summary>这一关里摆下的"人"的个数。点亮要求恰好一个（<see cref="RuleSet.RequireOneHuman"/>）。</summary>
        public int Humans;
    }

    public sealed class LineResult
    {
        public List<Pos> Cells = new List<Pos>();
        public string Stop;
    }

    /// <summary>
    /// 规则引擎：视线、遮挡、"疏"、组合（可共用素材）、区域与相对证词、园记。
    /// 移植自 demo v4 的 js/engine.js，不依赖 Unity。
    /// </summary>
    public sealed class Engine
    {
        public readonly MapData Map;
        public readonly RuleSet Rules;
        readonly Dictionary<string, List<Orient>> orients = new Dictionary<string, List<Orient>>();

        public static readonly Dictionary<string, string> RuleText = new Dictionary<string, string>
        {
            { "R1", "No tree beside a building: a Tree cannot sit right beside a hall, tower, studio or pavilion. Stone Spires do not count as trees." },
            { "R2", "No two trees in line: within one scene, no two Trees (including the Old Tree) share a row or a column. Stone Spires do not count as trees." },
        };

        public Engine(MapData map, RuleSet rules)
        {
            Map = map;
            Rules = rules;
            foreach (ComboDef cb in ComboLibrary.All) orients[cb.Id] = cb.BuildOrients(rules.AllowMirror);
        }

        public List<Orient> OrientsOf(string comboId) { return orients[comboId]; }

        public bool[] VisFor(Level lv)
        {
            var vis = new bool[Map.Parts.Count];
            for (int i = 0; i < vis.Length; i++) vis[i] = i <= lv.Part;
            return vis;
        }

        // ------------------------------------------------------------------
        // 视线
        // ------------------------------------------------------------------

        /// <summary>一格在视线里是什么：null 空 · Win 漏窗 · Struct 视线到此为止 · 其他是物件。</summary>
        public Content ContentAt(int r, int c, Dictionary<Pos, string> atoms)
        {
            MapCell cell = Map.CellAt(r, c);
            if (cell == null) return new Content { Struct = true, Edge = true };
            SymbolInfo s = SymbolTable.Get(cell.Sym);
            string a;
            if (atoms.TryGetValue(new Pos(r, c), out a))
            {
                KindInfo ki = Kinds.Get(a);
                return new Content { Kind = a, H = ki.H, Sparse = ki.Sparse, Atom = true };
            }
            if (s.Preset != null)
            {
                KindInfo ki = Kinds.Get(s.Preset);
                return new Content { Kind = s.Preset, H = ki.H, Sparse = ki.Sparse, Preset = true };
            }
            if (s.Water) return new Content { Kind = "水", H = 0 };
            if (s.Win) return new Content { Win = true };
            if (s.Struct) return new Content { Struct = true };
            return null;
        }

        static bool VisibleCell(MapCell cell, bool[] vis)
        {
            if (cell == null) return false;
            foreach (int p in cell.Parts) if (vis[p]) return true;
            return false;
        }

        /// <summary>一条视线经过的格子，由近及远。遇到地图外、雾、建筑或墙时停下。</summary>
        public LineResult LineCells(Pos from, char look, bool[] vis)
        {
            Off d = Dirs.Of(look);
            int r = from.R + d.R, c = from.C + d.C;
            var res = new LineResult { Stop = "edge" };
            while (true)
            {
                MapCell cell = Map.CellAt(r, c);
                if (cell == null) { res.Stop = "edge"; break; }
                if (!VisibleCell(cell, vis)) { res.Stop = "fog"; break; }
                if (SymbolTable.Get(cell.Sym).Struct) { res.Stop = cell.Sym.ToString(); break; }
                res.Cells.Add(new Pos(r, c));
                r += d.R; c += d.C;
            }
            return res;
        }

        /// <summary>
        /// 遮挡：高物挡住其后一切（石笋除外）；中物挡住其后的中、低、平（后方高物"半露"）；
        /// "疏"（竹、石笋、漏窗）不挡，但其后的物件只看得出高矮；隔着"疏"看不见平的东西。
        /// 俯视（elev）时只有不疏的高物挡视线。
        /// </summary>
        public List<VP> VisPass(IList<Content> seq, bool elev)
        {
            var output = new List<VP>();
            bool blockAll = false, blockMid = false, sil = false;
            foreach (Content x in seq)
            {
                if (x == null) { output.Add(null); continue; }
                if (x.Win)
                {
                    output.Add(new VP { Win = true });
                    if (!blockAll && !elev) sil = true;
                    continue;
                }
                bool s = sil && !elev;
                /* v4：隔着疏物只看不见平的东西；v5.2：矮的（花）和平的都看不见 */
                int hidden = Rules.UnifiedSilhouette ? 1 : 0;
                bool vis = !blockAll && (elev || !blockMid || x.H == 3) && !(s && x.H <= hidden);
                output.Add(new VP { Vis = vis, Sil = s, X = x });
                if (!vis) continue;
                if (x.H == 3)
                {
                    if (x.Sparse) { if (!elev) sil = true; }
                    else blockAll = true;
                }
                else if (x.H == 2 && !elev)
                {
                    if (x.Sparse) sil = true;
                    else blockMid = true;
                }
            }
            return output;
        }

        /// <summary>轮廓词是否匹配这个高度。v4 按高度精确匹配；v5.2 的"人影"= 中或高（h≥2）。</summary>
        public bool SilhouetteMatch(int hc, int h) { return Rules.UnifiedSilhouette ? h >= hc : h == hc; }

        bool MatchDesc(string k, string kind, int h, bool sil)
        {
            int hc = Kinds.SilhouetteHeight(k);
            if (hc > 0) return SilhouetteMatch(hc, h);
            if (k == "dark") return h >= 2;
            return !sil && kind == k;
        }

        static bool IsObj(VP v) { return v != null && !v.Win && v.Vis; }

        /// <summary>
        /// 线视证词。tokens：空 N 步 · 隔着漏窗 · 一件东西（可带连续格数）· 其后再无可见之物。
        /// incomplete 为 true 时，视线还没填完，没法判定的返回 Pending。
        /// </summary>
        public EvalResult Evaluate(IList<Token> tokens, IList<Content> seq, bool elev, bool incomplete)
        {
            List<VP> vp = VisPass(seq, elev);
            int n = seq.Count, cur = 0;
            bool obs = false;
            EvalResult pend = incomplete ? EvalResult.Pending : EvalResult.Fail;
            foreach (Token tk in tokens)
            {
                if (tk.G >= 0)
                {
                    if (obs) return EvalResult.Fail;
                    for (int k = 0; k < tk.G; k++)
                    {
                        if (cur + k >= n) return pend;
                        if (seq[cur + k] != null) return EvalResult.Fail;
                    }
                    cur += tk.G;
                }
                else if (tk.W)
                {
                    if (obs) return EvalResult.Fail;
                    if (cur >= n) return pend;
                    if (!(seq[cur] != null && seq[cur].Win)) return EvalResult.Fail;
                    cur++;
                    if (!elev) obs = true;
                }
                else if (tk.K != null)
                {
                    int j;
                    if (tk.At != null && !obs)
                    {
                        /* 距离带：这是视线上第一件东西，前面的格子都是空的 */
                        j = cur;
                        while (j < n && seq[j] == null) j++;
                        if (j >= n) return pend;
                        if (!IsObj(vp[j])) return EvalResult.Fail;
                    }
                    else if (!obs)
                    {
                        if (cur >= n) return pend;
                        if (!IsObj(vp[cur])) return EvalResult.Fail;
                        j = cur;
                    }
                    else
                    {
                        j = cur;
                        while (j < n && !IsObj(vp[j])) j++;
                        if (j >= n) return pend;
                    }
                    VP v = vp[j];
                    if (tk.At != null && (j < tk.At[0] || j > tk.At[1])) return EvalResult.Fail;
                    if (!MatchDesc(tk.K, v.X.Kind, v.X.H, v.Sil)) return EvalResult.Fail;
                    int span = tk.N > 0 ? tk.N : 1;
                    if (tk.N > 0)
                    {
                        int m = 0;
                        while (j + m < n && IsObj(vp[j + m]) && vp[j + m].X.Kind == v.X.Kind && vp[j + m].Sil == v.Sil) m++;
                        if (m > span) return EvalResult.Fail;
                        if (m < span) return j + m >= n ? pend : EvalResult.Fail;
                        if (j + m >= n && incomplete) return EvalResult.Pending;
                    }
                    cur = j + span;
                    if (!elev && v.X.H >= 2) obs = true;
                }
                else if (tk.E)
                {
                    for (int j = cur; j < n; j++) if (IsObj(vp[j])) return EvalResult.Fail;
                    return incomplete ? EvalResult.Pending : EvalResult.Ok;
                }
            }
            return EvalResult.Ok;
        }

        // ------------------------------------------------------------------
        // 摆放
        // ------------------------------------------------------------------

        bool IsShore(int r, int c)
        {
            foreach (Off d in Dirs.N4)
            {
                MapCell x = Map.CellAt(r + d.R, c + d.C);
                if (x == null) continue;
                SymbolInfo s = SymbolTable.Get(x.Sym);
                if (!s.Water && !s.Struct && !s.Win) return true;
            }
            return false;
        }

        /// <summary>素材只能放在某个 part 自己的空地上；矶只能压在这个 part 岸边的水上。</summary>
        public Slot SlotOf(int r, int c, int part)
        {
            MapCell cell = Map.CellAt(r, c);
            if (cell == null || cell.Parts.Count != 1 || cell.Parts[0] != part) return Slot.None;
            SymbolInfo s = SymbolTable.Get(cell.Sym);
            if (s.Place) return Slot.Land;
            if (s.Water && IsShore(r, c)) return Slot.Shore;
            return Slot.None;
        }

        public Slot SlotOf(Pos p, int part) { return SlotOf(p.R, p.C, part); }

        public bool CanPlace(string kind, int r, int c, int part, Dictionary<Pos, string> atoms)
        {
            if (atoms.ContainsKey(new Pos(r, c))) return false;
            Slot s = SlotOf(r, c, part);
            if (s == Slot.None) return false;
            return kind == "矶" ? s == Slot.Shore : s == Slot.Land;
        }

        public bool NearBuilding(int r, int c)
        {
            foreach (Off d in Dirs.N4)
            {
                MapCell x = Map.CellAt(r + d.R, c + d.C);
                if (x != null && SymbolTable.Get(x.Sym).Building) return true;
            }
            return false;
        }

        /// <summary>这个 part 里已摆素材的格子，按行列排序。</summary>
        public List<Pos> PartAtoms(int part, Dictionary<Pos, string> atoms)
        {
            var list = new List<Pos>();
            foreach (Pos k in atoms.Keys)
            {
                MapCell x = Map.CellAt(k.R, k.C);
                if (x != null && x.Parts.Count == 1 && x.Parts[0] == part) list.Add(k);
            }
            list.Sort();
            return list;
        }

        // ------------------------------------------------------------------
        // 组合
        // ------------------------------------------------------------------

        bool WallAt(int r, int c) { MapCell x = Map.CellAt(r, c); return x != null && SymbolTable.Get(x.Sym).Wall; }
        /// <summary>整段粉墙（峭壁山用）：只认"墙"，花窗墙和空窗不算。</summary>
        bool StrictWallAt(int r, int c) { MapCell x = Map.CellAt(r, c); return x != null && x.Sym == '墙'; }
        bool WalkAt(int r, int c) { MapCell x = Map.CellAt(r, c); return x != null && SymbolTable.Get(x.Sym).Walk; }

        bool NearWin(int r, int c)
        {
            foreach (Off d in Dirs.N4)
            {
                MapCell x = Map.CellAt(r + d.R, c + d.C);
                if (x != null && (x.Sym == '门' || x.Sym == '窗' || x.Sym == '漏' || x.Sym == '空')) return true;
            }
            return false;
        }

        bool FaceOK(int r, int c, Off d, Dictionary<Pos, string> atoms)
        {
            r += d.R; c += d.C;
            while (true)
            {
                MapCell x = Map.CellAt(r, c);
                if (x == null) return false;
                if (x.Sym == '厅') return true;
                SymbolInfo s = SymbolTable.Get(x.Sym);
                if (atoms.ContainsKey(new Pos(r, c)) || s.Preset != null || s.Struct || s.Win || s.Water) return false;
                r += d.R; c += d.C;
            }
        }

        /// <summary>某一个摆法（朝向 o，偏移 dr, dc）是否成立：每格素材种类对、条件都满足。周围多出来的素材不影响。</summary>
        bool Fits(Orient o, int dr, int dc, Dictionary<Pos, string> atoms, HashSet<Pos> inPart)
        {
            foreach (ComboCell p in o.Cells)
            {
                var q = new Pos(p.R + dr, p.C + dc);
                string a;
                if (!atoms.TryGetValue(q, out a) || a != p.Kind || !inPart.Contains(q)) return false;
            }
            bool strict = o.Strict && Rules.StrictQiaobi;
            foreach (Off w in o.Walls) if (!(strict ? StrictWallAt(w.R + dr, w.C + dc) : WallAt(w.R + dr, w.C + dc))) return false;
            foreach (Off w in o.Walk) if (!WalkAt(w.R + dr, w.C + dc)) return false;
            if (o.Near.HasValue && !NearWin(o.Near.Value.R + dr, o.Near.Value.C + dc)) return false;
            if (o.Face.HasValue)
            {
                bool any = false;
                foreach (ComboCell p in o.Cells)
                    if (p.Kind == "花" && FaceOK(p.R + dr, p.C + dc, o.Face.Value, atoms)) { any = true; break; }
                if (!any) return false;
            }
            return true;
        }

        /// <summary>
        /// 识别组合：不同种的组合可以共用素材；同一种不能共用；整个包含在大组合里的小组合不算。
        /// 返回识别出的组合，加上剩下的单件。
        /// </summary>
        public List<Group> Groups(int part, Dictionary<Pos, string> atoms, IList<string> comboIds)
        {
            List<Pos> ks = PartAtoms(part, atoms);
            var inPart = new HashSet<Pos>(ks);
            List<string> ids = comboIds.OrderByDescending(id => ComboLibrary.ById[id].Size).ToList();
            var chosen = new List<Group>();
            foreach (string id in ids)
            {
                ComboDef cb = ComboLibrary.ById[id];
                var found = new HashSet<string>();
                var list = new List<Group>();
                foreach (Pos k0 in ks)
                {
                    foreach (Orient o in orients[id])
                    {
                        foreach (ComboCell p in o.Cells)
                        {
                            if (atoms[k0] != p.Kind) continue;
                            int dr = k0.R - p.R, dc = k0.C - p.C;
                            if (!Fits(o, dr, dc, atoms, inPart)) continue;
                            List<Pos> cells = o.Cells.Select(pp => new Pos(pp.R + dr, pp.C + dc)).OrderBy(x => x.R).ThenBy(x => x.C).ToList();
                            string sig = string.Join(";", cells.Select(x => x.ToString()));
                            if (!found.Add(sig)) continue;
                            list.Add(new Group { Cells = cells, Set = new HashSet<Pos>(cells), Combo = id });
                        }
                    }
                }
                /* 被已选的大组合整个包住的，不算 */
                list = list.Where(g => !chosen.Any(b => ComboLibrary.ById[b.Combo].Size > cb.Size && g.Cells.All(k => b.Set.Contains(k)))).ToList();
                /* 同一种组合两两不共用：取最多的一组 */
                var best = new List<Group>();
                var used = new HashSet<Pos>();
                var cur = new List<Group>();
                Action<int> pick = null;
                if (!Rules.PreferFewerSingles)
                {
                    pick = i =>
                    {
                        if (cur.Count + (list.Count - i) <= best.Count) return;
                        if (i == list.Count) { if (cur.Count > best.Count) best = cur.ToList(); return; }
                        Group g = list[i];
                        if (g.Cells.All(k => !used.Contains(k)))
                        {
                            foreach (Pos k in g.Cells) used.Add(k);
                            cur.Add(g);
                            pick(i + 1);
                            cur.RemoveAt(cur.Count - 1);
                            foreach (Pos k in g.Cells) used.Remove(k);
                        }
                        pick(i + 1);
                    };
                }
                else
                {
                    /* v5.2：个数一样多时，挑"多认进新素材"的那一组，别让多出来的素材被漏成单件；
                       已被别的组合包住的格子不算新。*/
                    var covered = new HashSet<Pos>();
                    foreach (Group b in chosen) foreach (Pos k in b.Cells) covered.Add(k);
                    int bestScore = -1;
                    pick = i =>
                    {
                        if (cur.Count + (list.Count - i) < best.Count) return;
                        if (i == list.Count)
                        {
                            int sc = cur.Count * 1000 + used.Count(k => !covered.Contains(k));
                            if (sc > bestScore) { bestScore = sc; best = cur.ToList(); }
                            return;
                        }
                        Group g = list[i];
                        if (g.Cells.All(k => !used.Contains(k)))
                        {
                            foreach (Pos k in g.Cells) used.Add(k);
                            cur.Add(g);
                            pick(i + 1);
                            cur.RemoveAt(cur.Count - 1);
                            foreach (Pos k in g.Cells) used.Remove(k);
                        }
                        pick(i + 1);
                    };
                }
                pick(0);
                chosen.AddRange(best);
            }
            var inCombo = new HashSet<Pos>();
            foreach (Group g in chosen) foreach (Pos k in g.Cells) inCombo.Add(k);
            var result = new List<Group>(chosen);
            foreach (Pos k in ks)
                if (!inCombo.Contains(k))
                    result.Add(new Group { Cells = new List<Pos> { k }, Set = new HashSet<Pos> { k }, Combo = null, Kind = atoms[k] });
            return result;
        }

        // ------------------------------------------------------------------
        // 证词
        // ------------------------------------------------------------------

        /// <summary>描述词：组合名 · 素材种类 · 轮廓（高影 / 人影 / 矮影）。raw 为 true 时只看单格素材。</summary>
        public bool DescOK(string d, Group item, bool raw)
        {
            string comboId;
            if (ComboLibrary.IdByName.TryGetValue(d, out comboId)) return !raw && item.Combo == comboId;
            if (!raw && item.Combo != null) return false;
            int h = Kinds.Get(item.Kind).H;
            int hc = Kinds.SilhouetteHeight(d);
            if (hc > 0) return SilhouetteMatch(hc, h);
            return item.Kind == d;
        }

        /// <summary>证词里的东西和区域里的东西一一对上。</summary>
        bool Bijective(IList<string> want, IList<Group> items, bool raw)
        {
            if (want.Count != items.Count) return false;
            var used = new bool[items.Count];
            Func<int, bool> go = null;
            go = i =>
            {
                if (i == want.Count) return true;
                for (int j = 0; j < items.Count; j++)
                {
                    if (used[j] || !DescOK(want[i], items[j], raw)) continue;
                    used[j] = true;
                    if (go(i + 1)) return true;
                    used[j] = false;
                }
                return false;
            };
            return go(0);
        }

        static string DescName(string d)
        {
            string cid;
            return ComboLibrary.IdByName.TryGetValue(d, out cid) ? ComboLibrary.ById[cid].Name : Kinds.DisplayName(d);
        }

        SegResult AreaEval(Segment st, Dictionary<Pos, string> atoms, List<Group> gs)
        {
            var items = new List<Group>();
            var partial = new List<Group>();
            var res = new SegResult();
            bool raw = st.Mode == "atoms";
            if (raw)
            {
                foreach (Pos k in st.Cells)
                {
                    string a;
                    if (!atoms.TryGetValue(k, out a)) continue;
                    if (st.Scope != null && Array.IndexOf(st.Scope, Kinds.Get(a).H) < 0) continue;
                    items.Add(new Group { Cells = new List<Pos> { k }, Set = new HashSet<Pos> { k }, Kind = a });
                    res.Mentioned.Add(k);
                }
            }
            else
            {
                foreach (Group g in gs)
                {
                    int n = g.Cells.Count(k => st.CellSet.Contains(k));
                    if (n == 0) continue;
                    if (n == g.Cells.Count) items.Add(g); else partial.Add(g);
                }
                foreach (Pos k in st.Cells) if (atoms.ContainsKey(k)) res.Mentioned.Add(k);
            }
            bool ok = partial.Count == 0 && Bijective(st.Want, items, raw);

            /* 清单：每种东西要几处、现在几处；再加一条"没有别的" */
            var order = new List<string>();
            var need = new Dictionary<string, int>();
            foreach (string d in st.Want)
            {
                if (!need.ContainsKey(d)) { need[d] = 0; order.Add(d); }
                need[d]++;
            }
            var usedItem = new bool[items.Count];
            foreach (string d in order)
            {
                int have = 0;
                for (int j = 0; j < items.Count; j++)
                {
                    if (!usedItem[j] && have < need[d] && DescOK(d, items[j], raw)) { usedItem[j] = true; have++; }
                }
                res.Entries.Add(new Entry
                {
                    Text = st.RName + " · " + DescName(d) + " ×" + need[d],
                    Ok = have == need[d],
                    Why = have < need[d] ? (have > 0 ? "only " + have : "none yet") : "",
                });
            }
            var extra = new List<string>();
            for (int j = 0; j < items.Count; j++)
                if (!usedItem[j]) extra.Add(items[j].Combo != null ? ComboLibrary.ById[items[j].Combo].Name : Kinds.DisplayName(items[j].Kind));
            foreach (Group g in partial)
                extra.Add((g.Combo != null ? ComboLibrary.ById[g.Combo].Name : Kinds.DisplayName(g.Kind)) + " (half outside)");
            string onlyText = raw && st.Scope != null
                ? "nothing else, " + string.Join("/", st.Scope.Select(h => Kinds.HeightNames[h])) + " things"
                : "nothing else";
            res.Entries.Add(new Entry
            {
                Text = st.RName + " · " + onlyText,
                Ok = extra.Count == 0,
                Why = extra.Count > 0 ? "extra: " + string.Join(", ", extra) : "",
            });
            res.Result = ok ? EvalResult.Ok : EvalResult.Fail;
            res.Cells = st.Cells.ToList();
            return res;
        }

        SegResult AdjEval(Segment st, Dictionary<Pos, string> atoms)
        {
            Pos t = st.Target;
            string a;
            bool has = atoms.TryGetValue(t, out a);
            bool ok = st.K == "空" ? !has : has && DescOK(st.K, new Group { Kind = a }, true);
            var res = new SegResult { Result = ok ? EvalResult.Ok : EvalResult.Fail };
            if (has) res.Mentioned.Add(t);
            res.Cells.Add(t);
            res.Entries.Add(new Entry
            {
                Text = st.AName + " · " + (st.K == "空" ? "empty" : DescName(st.K)),
                Ok = ok,
                Why = ok ? "" : "currently " + (has ? Kinds.DisplayName(a) : "empty"),
            });
            return res;
        }

        SegResult LineEval(Segment st, Dictionary<Pos, string> atoms, bool[] vis)
        {
            LineResult ln = LineCells(st.From, st.Look, vis);
            List<Content> seq = ln.Cells.Select(q => ContentAt(q.R, q.C, atoms)).ToList();
            List<VP> vp = VisPass(seq, st.Elev);
            EvalResult r = Evaluate(st.Tok, seq, st.Elev, false);
            var res = new SegResult { Result = r, Cells = ln.Cells, Stop = ln.Stop, Seq = seq, Vp = vp };
            for (int i = 0; i < vp.Count; i++)
            {
                VP v = vp[i];
                if (v != null && !v.Win && v.Vis && v.X.Atom) res.Mentioned.Add(ln.Cells[i]);
            }
            res.Entries.Add(new Entry
            {
                Text = st.Who + " line of sight (" + st.Short + ")",
                Ok = r == EvalResult.Ok,
                Why = r == EvalResult.Ok ? "" : "does not match what the line of sight shows",
            });
            return res;
        }

        public SegResult EvalSegment(Segment st, Dictionary<Pos, string> atoms, bool[] vis, List<Group> gs)
        {
            switch (st.Type)
            {
                case SegType.Area: return AreaEval(st, atoms, gs);
                case SegType.Adj: return AdjEval(st, atoms);
                default: return LineEval(st, atoms, vis);
            }
        }

        // ------------------------------------------------------------------
        // 园记
        // ------------------------------------------------------------------

        struct TreeAt { public int R, C; public bool Ancient; }

        List<TreeAt> PartTrees(int part, Dictionary<Pos, string> atoms)
        {
            var list = new List<TreeAt>();
            for (int r = 0; r < Map.Rows; r++)
                for (int c = 0; c < Map.Cols; c++)
                {
                    MapCell x = Map.Cells[r, c];
                    if (x == null || x.Parts.Count != 1 || x.Parts[0] != part) continue;
                    string a;
                    bool placed = atoms.TryGetValue(new Pos(r, c), out a) && a == "树";
                    if (placed || x.Sym == '古') list.Add(new TreeAt { R = r, C = c, Ancient = x.Sym == '古' });
                }
            return list;
        }

        /// <summary>园记一：树不贴屋（古树不算）。</summary>
        public bool RuleR1(int part, Dictionary<Pos, string> atoms)
        {
            foreach (TreeAt t in PartTrees(part, atoms))
            {
                if (t.Ancient) continue;
                if (NearBuilding(t.R, t.C)) return false;
            }
            return true;
        }

        /// <summary>园记二：任意两棵树（连同古树）不同行、不同列。</summary>
        public bool RuleR2(int part, Dictionary<Pos, string> atoms)
        {
            var rows = new HashSet<int>();
            var cols = new HashSet<int>();
            foreach (TreeAt t in PartTrees(part, atoms))
            {
                if (rows.Contains(t.R) || cols.Contains(t.C)) return false;
                rows.Add(t.R); cols.Add(t.C);
            }
            return true;
        }

        // ------------------------------------------------------------------
        // 一关的整体判定
        // ------------------------------------------------------------------

        /// <summary>
        /// shown：每段是否已露出（只有已露出的段算"提到"），null 表示全部露出。
        /// 点亮要求全部段成立、所有素材都有人提到、园记成立（后两条按 RuleSet 开关）。
        /// </summary>
        public LevelCheck CheckLevel(Level level, Dictionary<Pos, string> atoms, bool[] vis, bool[] shown)
        {
            var chk = new LevelCheck();
            chk.Groups = Groups(level.Part, atoms, level.Known);
            var said = new HashSet<Pos>();
            for (int i = 0; i < level.Segs.Count; i++)
            {
                SegResult s = EvalSegment(level.Segs[i], atoms, vis, chk.Groups);
                chk.Segs.Add(s);
                if (shown == null || shown[i]) foreach (Pos k in s.Mentioned) said.Add(k);
            }
            chk.Unsaid = PartAtoms(level.Part, atoms).Where(k => !said.Contains(k)).ToList();
            chk.R1 = RuleR1(level.Part, atoms);
            chk.R2 = RuleR2(level.Part, atoms);
            bool allSeg = chk.Segs.All(s => s.Result == EvalResult.Ok);
            bool mentionedOk = chk.Unsaid.Count == 0 || !Rules.RequireAllMentioned;
            bool gardenOk = (chk.R1 && chk.R2) || !Rules.GardenRules;
            chk.Humans = atoms.Count(kv => kv.Value == Kinds.Human && Map.CellAt(kv.Key) != null && Map.CellAt(kv.Key).Parts.Count == 1 && Map.CellAt(kv.Key).Parts[0] == level.Part);
            bool humanOk = !Rules.RequireOneHuman || chk.Humans == 1;
            chk.Done = allSeg && mentionedOk && gardenOk && humanOk;
            return chk;
        }

        public LevelCheck CheckLevel(Level level, Dictionary<Pos, string> atoms)
        {
            return CheckLevel(level, atoms, VisFor(level), null);
        }
    }
}
