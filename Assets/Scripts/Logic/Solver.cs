using System;
using System.Collections.Generic;
using System.Linq;

namespace Wuyuan.Logic
{
    public sealed class SolveResult
    {
        public List<Dictionary<Pos, string>> Sols = new List<Dictionary<Pos, string>>();
        public int Nodes;
        /// <summary>搜索超出节点上限，结果不完整</summary>
        public bool Cut;
    }

    /// <summary>
    /// 一关的求解器：穷举本关全部成立的摆法。移植自 demo v4 的 tests/solve.js。
    /// </summary>
    public sealed class Solver
    {
        readonly Engine E;

        public Solver(Engine engine) { E = engine; }

        sealed class Opt
        {
            public Dictionary<Pos, string> M;
            public string Combo;
            public bool Single;
        }

        sealed class Fill
        {
            public List<Dictionary<Pos, string>> List = new List<Dictionary<Pos, string>>();
            public HashSet<Pos> Region;
            public int[] Scope;
        }

        /// <summary>一个区域证词能有的全部填法（只看形状和种类；组合条件在最后统一判定）。</summary>
        Fill Fillings(Level L, Segment st)
        {
            HashSet<Pos> region = st.CellSet;
            bool raw = st.Mode == "atoms";
            Func<Pos, string, bool> okKind = (k, kind) =>
            {
                Slot s = E.SlotOf(k, L.Part);
                if (s == Slot.None || !L.Atoms.Contains(kind)) return false;
                if (kind == "矶") return s == Slot.Shore;
                if (s != Slot.Land) return false;
                if (kind == "树" && E.Rules.GardenRules && E.NearBuilding(k.R, k.C)) return false;
                return true;
            };

            var opts = new List<List<Opt>>();
            foreach (string d in st.Want)
            {
                var outl = new List<Opt>();
                string id;
                if (ComboLibrary.IdByName.TryGetValue(d, out id) && !raw)
                {
                    var seen = new HashSet<string>();
                    foreach (Pos k0 in st.Cells)
                    {
                        foreach (Orient o in E.OrientsOf(id))
                        {
                            ComboCell first = o.Cells[0];
                            int dr = k0.R - first.R, dc = k0.C - first.C;
                            var m = new Dictionary<Pos, string>();
                            bool ok = true;
                            foreach (ComboCell p in o.Cells)
                            {
                                var kk = new Pos(p.R + dr, p.C + dc);
                                if (!region.Contains(kk) || !okKind(kk, p.Kind)) ok = false;
                                m[kk] = p.Kind;
                            }
                            if (!ok) continue;
                            string sig = string.Join(";", m.OrderBy(kv => kv.Key).Select(kv => kv.Key.ToString() + kv.Value));
                            if (!seen.Add(sig)) continue;
                            outl.Add(new Opt { M = m, Combo = id });
                        }
                    }
                }
                else
                {
                    int hc = Kinds.SilhouetteHeight(d);
                    List<string> kinds = hc > 0 ? L.Atoms.Where(a => E.SilhouetteMatch(hc, Kinds.Get(a).H)).ToList() : new List<string> { d };
                    foreach (Pos k in st.Cells)
                        foreach (string kind in kinds)
                            if (okKind(k, kind))
                                outl.Add(new Opt { M = new Dictionary<Pos, string> { { k, kind } }, Single = true });
                }
                opts.Add(outl);
            }

            var fill = new Fill { Region = region, Scope = raw ? st.Scope : null };
            var seenAll = new HashSet<string>();
            var acc = new Dictionary<Pos, string>();
            var singles = new HashSet<Pos>();
            var combos = new Dictionary<Pos, List<string>>();
            Action<int, int> go = null;
            go = (i, minOi) =>
            {
                if (i == opts.Count)
                {
                    string sig = string.Join(";", acc.OrderBy(kv => kv.Key).Select(kv => kv.Key.ToString() + kv.Value));
                    if (seenAll.Add(sig)) fill.List.Add(new Dictionary<Pos, string>(acc));
                    return;
                }
                List<Opt> list = opts[i];
                for (int oi = minOi; oi < list.Count; oi++)
                {
                    Opt o = list[oi];
                    var add = new List<Pos>();
                    bool ok = true;
                    List<Pos> ks = o.M.Keys.ToList();
                    foreach (Pos k in ks)
                    {
                        string cur;
                        if (acc.TryGetValue(k, out cur))
                        {
                            if (cur != o.M[k] || o.Single || singles.Contains(k) || raw) ok = false;
                        }
                        else add.Add(k);
                    }
                    if (!ok) continue;
                    if (o.Combo != null && ks.Any(k => combos.ContainsKey(k) && combos[k].Contains(o.Combo))) continue;
                    foreach (Pos k in add) acc[k] = o.M[k];
                    if (o.Single) foreach (Pos k in ks) singles.Add(k);
                    if (o.Combo != null)
                        foreach (Pos k in ks)
                        {
                            List<string> l;
                            if (!combos.TryGetValue(k, out l)) { l = new List<string>(); combos[k] = l; }
                            l.Add(o.Combo);
                        }
                    bool same = i + 1 < opts.Count && st.Want[i + 1] == st.Want[i];
                    go(i + 1, same ? oi + 1 : 0);
                    foreach (Pos k in add) acc.Remove(k);
                    if (o.Single) foreach (Pos k in ks) singles.Remove(k);
                    if (o.Combo != null) foreach (Pos k in ks) combos[k].RemoveAt(combos[k].Count - 1);
                }
            };
            go(0, 0);
            return fill;
        }

        sealed class Run
        {
            public Engine E;
            public Level L;
            public bool[] Vis;
            public bool[] Shown;
            public List<Segment> Sts;
            public List<Fill> Fills;
            public List<Pos> CellVars = new List<Pos>();
            public Dictionary<Pos, string> Atoms;
            public Dictionary<Pos, string> Fixed = new Dictionary<Pos, string>();
            public Dictionary<string, int> Cnt = new Dictionary<string, int>();
            public Dictionary<string, int> Avail;
            public int Cap;
            public int MaxNodes;
            public int Nodes;
            public List<Dictionary<Pos, string>> Sols = new List<Dictionary<Pos, string>>();

            void Take(Pos k, string a)
            {
                Atoms[k] = a;
                Cnt[a] = (Cnt.ContainsKey(a) ? Cnt[a] : 0) + 1;
            }

            void Drop(Pos k)
            {
                Cnt[Atoms[k]]--;
                Atoms.Remove(k);
            }

            bool LineOK(Segment st)
            {
                List<Pos> cs = E.LineCells(st.From, st.Look, Vis).Cells;
                var seq = new List<Content>();
                bool inc = false;
                foreach (Pos q in cs)
                {
                    if (E.SlotOf(q, L.Part) != Slot.None && !Fixed.ContainsKey(q)) { inc = true; break; }
                    seq.Add(E.ContentAt(q.R, q.C, Atoms));
                }
                return E.Evaluate(st.Tok, seq, st.Elev, inc) != EvalResult.Fail;
            }

            bool AdjOK(Segment st)
            {
                Pos k = st.Target;
                if (!Fixed.ContainsKey(k)) return true;
                string a;
                bool has = Atoms.TryGetValue(k, out a);
                return st.K == "空" ? !has : has && E.DescOK(st.K, new Group { Kind = a }, true);
            }

            bool Partial()
            {
                foreach (Segment st in Sts)
                {
                    if (st.Type == SegType.Line && !LineOK(st)) return false;
                    if (st.Type == SegType.Adj && !AdjOK(st)) return false;
                }
                return true;
            }

            bool PoolOK()
            {
                foreach (var kv in Cnt)
                {
                    /* "人"免费、不在库存里；点亮要求最后只留一个，搜索时多于一个的分支直接剪掉 */
                    if (kv.Key == Kinds.Human)
                    {
                        if (E.Rules.RequireOneHuman && kv.Value > 1) return false;
                        continue;
                    }
                    int have;
                    Avail.TryGetValue(kv.Key, out have);
                    if (kv.Value > have) return false;
                }
                return true;
            }

            bool TreesOK()
            {
                return !E.Rules.GardenRules || (E.RuleR2(L.Part, Atoms) && E.RuleR1(L.Part, Atoms));
            }

            void Leaf()
            {
                LevelCheck chk = E.CheckLevel(L, Atoms, Vis, Shown);
                /* 只露出一部分证词时（量难度用），"人"可以还没放、也可以还没被提到 */
                bool lenient = !Shown.All(x => x);
                IEnumerable<Pos> unsaid = lenient && E.Rules.RequireOneHuman
                    ? chk.Unsaid.Where(k => Atoms[k] != Kinds.Human)
                    : (IEnumerable<Pos>)chk.Unsaid;
                bool humanOk = !E.Rules.RequireOneHuman || (lenient ? chk.Humans <= 1 : chk.Humans == 1);
                bool ok = (!unsaid.Any() || !E.Rules.RequireAllMentioned)
                    && ((chk.R1 && chk.R2) || !E.Rules.GardenRules)
                    && humanOk;
                if (ok)
                    for (int i = 0; i < chk.Segs.Count; i++)
                        if (Shown[i] && chk.Segs[i].Result != EvalResult.Ok) { ok = false; break; }
                if (!ok) return;
                var m = new Dictionary<Pos, string>();
                foreach (Pos k in E.PartAtoms(L.Part, Atoms)) m[k] = Atoms[k];
                Sols.Add(m);
            }

            public void GoCells(int i)
            {
                if (Sols.Count >= Cap || Nodes > MaxNodes) return;
                Nodes++;
                if (i == CellVars.Count) { Leaf(); return; }
                Pos k = CellVars[i];
                if (Fixed.ContainsKey(k)) { GoCells(i + 1); return; }
                Slot slot = E.SlotOf(k, L.Part);
                List<string> dom;
                if (slot == Slot.Shore) dom = new List<string> { "", "矶" };
                else
                {
                    dom = new List<string> { "" };
                    foreach (string a in L.Atoms)
                        if (a != "矶" && !(a == "树" && E.Rules.GardenRules && E.NearBuilding(k.R, k.C))) dom.Add(a);
                }
                if (!L.Atoms.Contains("矶") && slot == Slot.Shore) dom = new List<string> { "" };
                for (int d = 0; d < dom.Count && Sols.Count < Cap; d++)
                {
                    string a = dom[d];
                    Fixed[k] = a;
                    if (a != "") Take(k, a);
                    if (PoolOK() && (a != "树" || TreesOK()) && Partial()) GoCells(i + 1);
                    if (a != "") Drop(k);
                    Fixed.Remove(k);
                }
            }

            public void GoAreas(int j)
            {
                if (Sols.Count >= Cap) return;
                if (j == Fills.Count)
                {
                    if (Partial()) GoCells(0);
                    return;
                }
                Fill F = Fills[j];
                for (int f = 0; f < F.List.Count && Sols.Count < Cap; f++)
                {
                    Dictionary<Pos, string> fill = F.List[f];
                    bool ok = true;
                    var setNow = new List<Pos>();
                    /* 区域里每一格：填法里有的要放那种，没有的要空着（只数某几种高度时，别的格子留给后面） */
                    foreach (Pos k in F.Region)
                    {
                        if (!ok) break;
                        if (E.SlotOf(k, L.Part) == Slot.None) continue;
                        string want;
                        if (!fill.TryGetValue(k, out want)) want = "";
                        string fx;
                        bool hasFixed = Fixed.TryGetValue(k, out fx);
                        if (F.Scope != null && want == "")
                        {
                            if (hasFixed && fx != "" && Array.IndexOf(F.Scope, Kinds.Get(fx).H) >= 0) ok = false;
                            continue;
                        }
                        if (hasFixed)
                        {
                            if (fx != want) ok = false;
                            continue;
                        }
                        Fixed[k] = want;
                        setNow.Add(k);
                        if (want != "") Take(k, want);
                    }
                    if (ok && PoolOK() && TreesOK() && Partial()) GoAreas(j + 1);
                    foreach (Pos k in setNow)
                    {
                        if (Fixed[k] != "") Drop(k);
                        Fixed.Remove(k);
                    }
                }
            }
        }

        /// <summary>
        /// 本关的全部摆法（只看 shown 标出的证词）。
        /// baseAtoms：前面各关已定的摆法；avail：可用素材；cap：最多找几种。
        /// </summary>
        public SolveResult SolveLevel(Level L, Dictionary<Pos, string> baseAtoms, Dictionary<string, int> avail, bool[] shown, int cap, int maxNodes = 400000)
        {
            var run = new Run
            {
                E = E, L = L, Vis = E.VisFor(L), Shown = shown, Avail = avail, Cap = cap, MaxNodes = maxNodes,
                Atoms = new Dictionary<Pos, string>(baseAtoms),
            };
            run.Sts = new List<Segment>();
            for (int i = 0; i < L.Segs.Count; i++) if (shown[i]) run.Sts.Add(L.Segs[i]);
            List<Segment> areas = run.Sts.Where(s => s.Type == SegType.Area).OrderBy(s => s.Mode == "atoms").ToList();
            run.Fills = areas.Select(a => Fillings(L, a)).ToList();

            /* 其余要逐格试的格子：视线上的、相对证词指到的 */
            var seenV = new HashSet<Pos>();
            foreach (Segment st in run.Sts)
            {
                IEnumerable<Pos> cs = st.Type == SegType.Line ? E.LineCells(st.From, st.Look, run.Vis).Cells
                    : st.Type == SegType.Adj ? new List<Pos> { st.Target }
                    : new List<Pos>();
                foreach (Pos q in cs)
                    if (!seenV.Contains(q) && E.SlotOf(q, L.Part) != Slot.None) { seenV.Add(q); run.CellVars.Add(q); }
            }

            run.GoAreas(0);
            return new SolveResult { Sols = run.Sols, Nodes = run.Nodes, Cut = run.Nodes > maxNodes };
        }
    }
}
