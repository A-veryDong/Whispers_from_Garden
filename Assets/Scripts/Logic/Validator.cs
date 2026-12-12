using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace Wuyuan.Logic
{
    public enum ValidationMode
    {
        /// <summary>逐关检查、难度曲线、全章唯一解（慢）</summary>
        Full,
        /// <summary>只做逐关检查</summary>
        Quick,
        /// <summary>逐关检查加全章唯一解，不算难度曲线</summary>
        Chapter,
    }

    public sealed class LevelReport
    {
        public int Index;
        public string Name;
        /// <summary>标准解通过全部检查</summary>
        public bool StandardOk = true;
        /// <summary>本关单看（前面为标准解）有几种摆法，最多数到 6</summary>
        public int LocalSolutions;
        public bool LocalCapped;
        /// <summary>每人露出 1、2、3… 段时本关还剩几种摆法</summary>
        public string Curve = "";
        /// <summary>空转的证词（Full 模式才有）：露出时一定已经成立，没有提供新信息。只记录，不算问题。</summary>
        public List<string> Idle = new List<string>();
        public List<string> Combos = new List<string>();
        public List<string> Problems = new List<string>();
    }

    public sealed class ValidationReport
    {
        public RuleSet Rules;
        public List<string> Lines = new List<string>();
        public List<LevelReport> Levels = new List<LevelReport>();
        public int Problems;
        public int ChapterSolutions;
        public bool ChapterCapped;
        public List<string> Traps = new List<string>();
        public double Seconds;

        public bool Passed { get { return Problems == 0; } }
        public string Text { get { return string.Join("\n", Lines); } }
    }

    /// <summary>
    /// 关卡校验：标准解成立；每段证词在本关空着时都不成立；全章只有一种摆法（含资源陷阱）；
    /// 沿标准解看每一轮证词露出后还剩几种摆法；素材账。移植自 demo v4 的 tests/solve.js。
    /// </summary>
    public sealed class Validator
    {
        readonly LevelPack pack;
        readonly Engine E;
        readonly Solver solver;

        public Validator(LevelPack pack, RuleSet rules)
        {
            this.pack = pack;
            E = new Engine(pack.Map, rules);
            solver = new Solver(E);
        }

        public Engine Engine { get { return E; } }

        Dictionary<string, int> AvailAt(int li, Dictionary<Pos, string> usedAtoms)
        {
            Dictionary<string, int> av = pack.SupplyBefore(li);
            foreach (string kind in usedAtoms.Values)
            {
                if (kind == Kinds.Human) continue; // "人"免费，不占库存
                av[kind] = (av.ContainsKey(kind) ? av[kind] : 0) - 1;
            }
            return av;
        }

        static bool[] All(Level lv)
        {
            var a = new bool[lv.Segs.Count];
            for (int i = 0; i < a.Length; i++) a[i] = true;
            return a;
        }

        static string Fmt(Dictionary<string, int> d)
        {
            return "{" + string.Join("，", d.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Key + ":" + kv.Value)) + "}";
        }

        string Draw(Dictionary<Pos, string> atoms, int part)
        {
            PartDef p = pack.Map.Parts[part];
            var sb = new StringBuilder();
            for (int r = 0; r < p.H; r++)
            {
                sb.Append("    ");
                for (int c = 0; c < p.W; c++)
                {
                    Pos q = pack.Map.Global(part, r, c);
                    string a;
                    sb.Append(atoms.TryGetValue(q, out a) ? a : p.Rows[r][c].ToString());
                }
                if (r < p.H - 1) sb.Append("\n");
            }
            return sb.ToString();
        }

        public ValidationReport Run(ValidationMode mode)
        {
            var rep = new ValidationReport { Rules = E.Rules };
            var sw = Stopwatch.StartNew();
            Action<string> log = s => rep.Lines.Add(s);
            LevelReport cur = null;
            Action<bool, string> check = (cond, msg) =>
            {
                if (cond) return;
                rep.Problems++;
                string line = "  ✗ " + msg;
                log(line);
                if (cur != null) { cur.StandardOk = false; cur.Problems.Add(msg); }
            };

            log("规则：" + E.Rules);
            log("地图：" + (pack.Map.Conflicts.Count > 0 ? string.Join("；", pack.Map.Conflicts) : "共用边界逐格一致"));
            if (pack.Map.Conflicts.Count > 0) rep.Problems++;

            var std = new Dictionary<Pos, string>();
            var used = new Dictionary<string, int>();

            /* 1、2：沿标准解逐关检查 */
            for (int li = 0; li < pack.Levels.Count; li++)
            {
                Level L = pack.Levels[li];
                cur = new LevelReport { Index = li, Name = L.Name };
                rep.Levels.Add(cur);
                log("");
                log("第 " + (li + 1) + " 关 · " + L.Name + "（" + L.Segs.Count + " 段证词）");
                bool[] vis = E.VisFor(L);
                var full = new Dictionary<Pos, string>(std);
                foreach (var kv in L.AnswerAtoms) full[kv.Key] = kv.Value;
                LevelCheck chk = E.CheckLevel(L, full, vis, null);
                for (int i = 0; i < chk.Segs.Count; i++)
                    check(chk.Segs[i].Result == EvalResult.Ok,
                        "标准解下第 " + (i + 1) + " 段（" + L.Segs[i].Who + "）不成立：" + string.Join("；", chk.Segs[i].Entries.Where(x => !x.Ok).Select(x => x.Text + " " + x.Why)));
                check(chk.Unsaid.Count == 0 || !E.Rules.RequireAllMentioned, "标准解有没人提到的东西：" + string.Join(" ", chk.Unsaid));
                check((chk.R1 && chk.R2) || !E.Rules.GardenRules, "标准解违反园记");
                if (E.Rules.RequireOneHuman) check(chk.Humans == 1, "标准解里\"人\"的个数是 " + chk.Humans + "，应为 1");
                check(chk.Done, "标准解没有让本关点亮");
                List<Group> combos = chk.Groups.Where(g => g.Combo != null).ToList();
                cur.Combos = combos.Select(g => ComboLibrary.ById[g.Combo].Name).ToList();
                log("  标准解组合：" + string.Join("、", cur.Combos));
                var shared = new Dictionary<Pos, int>();
                foreach (Group g in combos) foreach (Pos k in g.Cells) shared[k] = (shared.ContainsKey(k) ? shared[k] : 0) + 1;
                int nShared = shared.Count(kv => kv.Value > 1);
                if (nShared > 0) log("  共用素材：" + nShared + " 格");
                foreach (string id in L.Fresh)
                    check(chk.Groups.Any(g => g.Combo == id), "标准解里没有本关新组合 " + ComboLibrary.ById[id].Name);

                List<Group> emptyGroups = E.Groups(L.Part, std, L.Known);
                for (int i = 0; i < L.Segs.Count; i++)
                    check(E.EvalSegment(L.Segs[i], std, vis, emptyGroups).Result != EvalResult.Ok, "第 " + (i + 1) + " 段在本关空着时就成立了");

                int lines = L.Segs.Count(s => s.Type == SegType.Line);
                log("  线视 " + lines + " 段，区域 " + L.Segs.Count(s => s.Type == SegType.Area) + " 段，相对 " + L.Segs.Count(s => s.Type == SegType.Adj) + " 段");
                check(lines <= E.Rules.MaxLineSegs, "线视超过 " + E.Rules.MaxLineSegs + " 段");

                /* 每个景点的空地格数上限（v5.2：景点越小，证词越能说准） */
                if (E.Rules.MaxRegionCells > 0)
                {
                    foreach (Segment s in L.Segs)
                    {
                        if (s.Type != SegType.Area) continue;
                        int land = s.Cells.Count(q => E.SlotOf(q, L.Part) == Slot.Land);
                        check(land <= E.Rules.MaxRegionCells, "景点 " + s.RName + " 有 " + land + " 格空地，超过 " + E.Rules.MaxRegionCells + " 格");
                    }
                }

                Dictionary<string, int> av = AvailAt(li, std);
                var need = new Dictionary<string, int>();
                foreach (AnswerCell a in L.Answer) need[a.Kind] = (need.ContainsKey(a.Kind) ? need[a.Kind] : 0) + 1;
                foreach (var kv in need)
                {
                    if (kv.Key == Kinds.Human) continue; // 免费
                    int have;
                    av.TryGetValue(kv.Key, out have);
                    check(have >= kv.Value, kv.Key + " 不够：需要 " + kv.Value + "，只有 " + have);
                }
                log("  素材：可用 " + Fmt(av) + "，本关用 " + Fmt(need));

                /* 本关单看（前面为标准解）有几种摆法 */
                SolveResult loc = solver.SolveLevel(L, std, av, All(L), 6);
                check(!loc.Cut, "本关搜索超出节点上限");
                cur.LocalCapped = loc.Sols.Count >= 6;
                cur.LocalSolutions = loc.Sols.Count;
                log("  本关单看：" + (cur.LocalCapped ? "≥6" : loc.Sols.Count.ToString()) + " 种摆法（搜索 " + loc.Nodes + " 个节点）");
                check(loc.Sols.Count >= 1, "本关单看无解");
                /* 只有一种摆法时，它必须就是标准答案（防止数据录错、解唯一却不是设计的那个） */
                if (loc.Sols.Count == 1)
                {
                    Dictionary<Pos, string> only = loc.Sols[0];
                    bool same = only.Count == L.AnswerAtoms.Count && L.AnswerAtoms.All(kv => only.ContainsKey(kv.Key) && only[kv.Key] == kv.Value);
                    check(same, "本关唯一的摆法和标准答案不一致");
                }
                if (loc.Sols.Count > 1)
                    for (int i = 0; i < Math.Min(3, loc.Sols.Count); i++)
                    {
                        var merged = new Dictionary<Pos, string>(std);
                        foreach (var kv in loc.Sols[i]) merged[kv.Key] = kv.Value;
                        log("   摆法 " + (i + 1) + "：\n" + Draw(merged, L.Part));
                    }

                /* 难度：每人露出前 r 段时还剩几种摆法 */
                if (mode == ValidationMode.Full)
                {
                    var curve = new List<string>();
                    for (int r = 1; ; r++)
                    {
                        var shown = new bool[L.Segs.Count];
                        for (int i = 0; i < shown.Length; i++) shown[i] = L.SegsOf(L.Segs[i].Who).IndexOf(i) < r;
                        SolveResult res = solver.SolveLevel(L, std, av, shown, 100, 60000);
                        curve.Add(res.Sols.Count >= 100 || res.Cut ? "≥" + res.Sols.Count : res.Sols.Count.ToString());
                        if (shown.All(x => x)) break;
                    }
                    cur.Curve = string.Join(" → ", curve);
                    log("  难度：每人露出 1、2、3… 段时剩 " + cur.Curve + " 种");

                    /* 空转检查：每人第 r 段露出时，前 r 轮的证词都已露出；
                       如果此时本关所有摆法都已让这段成立，它一露出就直接通过，没有提供新信息。
                       只记录、不算问题（和 HTML 一致）。*/
                    var idle = new List<string>();
                    List<Group> unusedGroups = null;
                    for (int i = 0; i < L.Segs.Count; i++)
                    {
                        int r = L.SegsOf(L.Segs[i].Who).IndexOf(i);
                        if (r == 0) continue;
                        var shownR = new bool[L.Segs.Count];
                        for (int j = 0; j < shownR.Length; j++) shownR[j] = L.SegsOf(L.Segs[j].Who).IndexOf(j) < r;
                        SolveResult res = solver.SolveLevel(L, std, av, shownR, 60, 60000);
                        if (res.Cut || res.Sols.Count >= 60 || res.Sols.Count == 0) continue;
                        bool always = true;
                        foreach (var sol in res.Sols)
                        {
                            var at = new Dictionary<Pos, string>(std);
                            foreach (var kv in sol) at[kv.Key] = kv.Value;
                            unusedGroups = E.Groups(L.Part, at, L.Known);
                            if (E.EvalSegment(L.Segs[i], at, vis, unusedGroups).Result != EvalResult.Ok) { always = false; break; }
                        }
                        if (always)
                        {
                            Segment s = L.Segs[i];
                            string label = s.Short ?? s.RName ?? s.AName;
                            idle.Add("第 " + (i + 1) + " 段（" + s.Who + " 第 " + (r + 1) + " 段 · " + label + "）露出时一定已经成立");
                        }
                    }
                    cur.Idle = idle;
                    if (idle.Count == 0) log("  空转：无");
                    else foreach (string t in idle) log("  空转：" + t);
                }

                foreach (var kv in need) used[kv.Key] = (used.ContainsKey(kv.Key) ? used[kv.Key] : 0) + kv.Value;
                std = full;
            }
            cur = null;

            /* 3：全章只有一种摆法（逐关枚举本关的摆法，往后接着做） */
            int chapterSols = 0;
            if (mode == ValidationMode.Full || mode == ValidationMode.Chapter)
            {
                Action<int, Dictionary<Pos, string>> chapter = null;
                chapter = (li, baseAtoms) =>
                {
                    if (chapterSols >= 3) return;
                    if (li == pack.Levels.Count) { chapterSols++; return; }
                    Level L = pack.Levels[li];
                    Dictionary<string, int> av = AvailAt(li, baseAtoms);
                    SolveResult loc = solver.SolveLevel(L, baseAtoms, av, All(L), 8);
                    foreach (var s in loc.Sols)
                    {
                        var nb = new Dictionary<Pos, string>(baseAtoms);
                        foreach (var kv in s) nb[kv.Key] = kv.Value;
                        int before = chapterSols;
                        chapter(li + 1, nb);
                        if (chapterSols == before && li < pack.Levels.Count - 1)
                        {
                            int diff = s.Count(kv => !L.AnswerAtoms.ContainsKey(kv.Key) || L.AnswerAtoms[kv.Key] != kv.Value)
                                + L.AnswerAtoms.Count(kv => !s.ContainsKey(kv.Key));
                            rep.Traps.Add("第 " + (li + 1) + " 关有一种摆法本关成立、后面做不下去（和标准解差 " + diff + " 格）");
                        }
                    }
                };
                chapter(0, new Dictionary<Pos, string>());
                rep.ChapterSolutions = chapterSols;
                rep.ChapterCapped = chapterSols >= 3;
                log("");
                log("全章：" + (rep.ChapterCapped ? "≥3" : chapterSols.ToString()) + " 种摆法");
                if (chapterSols != 1) { rep.Problems++; log("  ✗ 全章不是唯一解"); }
            }
            else
            {
                log("");
                log("全章搜索：quick 模式跳过");
            }
            foreach (string t in rep.Traps) log("  陷阱：" + t);

            var total = new Dictionary<string, int>();
            foreach (SupplyBatch b in pack.Supply)
                foreach (var kv in b.Add) total[kv.Key] = (total.ContainsKey(kv.Key) ? total[kv.Key] : 0) + kv.Value;
            var totalStd = new Dictionary<string, int>();
            foreach (string kind in std.Values) totalStd[kind] = (totalStd.ContainsKey(kind) ? totalStd[kind] : 0) + 1;
            int sumT = total.Values.Sum();
            int sumS = total.Keys.Sum(k => totalStd.ContainsKey(k) ? totalStd[k] : 0);
            log("素材：全章放出 " + Fmt(total) + "，标准解用 " + Fmt(totalStd) + "（多 " + (sumS > 0 ? (int)Math.Round((sumT / (double)sumS - 1) * 100) : 0) + "%）");

            sw.Stop();
            rep.Seconds = sw.Elapsed.TotalSeconds;
            log("用时 " + rep.Seconds.ToString("0.0") + " 秒");
            log(rep.Problems > 0 ? "有 " + rep.Problems + " 处问题" : "全部通过");
            return rep;
        }
    }
}
