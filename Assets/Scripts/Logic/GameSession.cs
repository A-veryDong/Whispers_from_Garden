using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Wuyuan.Logic
{
    public enum GameEventType
    {
        /// <summary>某段证词由不成立变成成立</summary>
        SegVerified,
        /// <summary>某段证词由成立变成不成立（回调）</summary>
        SegBroken,
        /// <summary>某人走到下一处，露出下一段证词</summary>
        PersonAdvanced,
        /// <summary>发现一处新组合</summary>
        ComboDiscovered,
        /// <summary>本关点亮</summary>
        LevelLit,
        /// <summary>某一关变暗（前面的关被改动后不再成立）</summary>
        LevelDimmed,
        /// <summary>变暗的关重新点亮</summary>
        LevelRelit,
    }

    public sealed class GameEvent
    {
        public GameEventType Type;
        public int Level;
        public string Who;
        public int Seg = -1;
        public string Combo;
    }

    public struct AtomAt
    {
        public Pos P;
        public string Kind;
        public AtomAt(Pos p, string kind) { P = p; Kind = kind; }
    }

    public sealed class StoryLine
    {
        public string Speaker;
        public string Text;
    }

    public sealed class StoryResult
    {
        public SupplyBatch Supply;
        public List<string> Collected = new List<string>();
        public bool Advanced;
        public bool Ended;
    }

    [Serializable] public sealed class AtomSave { public int R; public int C; public string K; }
    [Serializable] public sealed class RevealSave { public int Level; public string Who; public int N; }
    [Serializable] public sealed class NoteSave { public string Type; public string Id; }

    /// <summary>存档。字段都是公开的简单类型，可以直接用 JsonUtility 读写。</summary>
    [Serializable]
    public sealed class SaveData
    {
        /// <summary>1：demo v4 数据；2：v5.2 数据（坐标和人物都不同，旧存档不能读进来）。</summary>
        public int Version = 2;
        public int Cur;
        public bool Ended;
        public List<int> Lit = new List<int>();
        public List<AtomSave> Atoms = new List<AtomSave>();
        public List<RevealSave> Revealed = new List<RevealSave>();
        public List<string> Discovered = new List<string>();
        public List<string> Unlocked = new List<string>();
        public List<int> StoryDone = new List<int>();
        public List<int> IntroSeen = new List<int>();
        public List<NoteSave> Notes = new List<NoteSave>();
    }

    /// <summary>
    /// 游戏进度：摆放、露出下一段证词、发现组合、补给、点亮、存档。
    /// 移植自 demo v4 的 js/game.js 里和界面无关的部分。
    /// </summary>
    public sealed class GameSession
    {
        public readonly LevelPack Pack;
        public readonly Engine Engine;

        public int Cur;
        public bool Ended;
        public readonly Dictionary<Pos, string> Atoms = new Dictionary<Pos, string>();
        public readonly HashSet<int> Lit = new HashSet<int>();
        public readonly HashSet<int> StoryDone = new HashSet<int>();
        public readonly HashSet<int> IntroSeen = new HashSet<int>();
        /// <summary>每关每人已露出几段</summary>
        public readonly Dictionary<int, Dictionary<string, int>> Revealed = new Dictionary<int, Dictionary<string, int>>();
        public readonly List<string> Discovered = new List<string>();
        public readonly List<string> Unlocked = new List<string>();
        /// <summary>收进造景之书的条目：person / place / item</summary>
        public readonly Dictionary<string, HashSet<string>> Notes = new Dictionary<string, HashSet<string>>();

        readonly Dictionary<int, bool[]> prevOk = new Dictionary<int, bool[]>();

        public GameSession(LevelPack pack, Engine engine)
        {
            Pack = pack;
            Engine = engine;
            Reset();
        }

        public Level CurrentLevel { get { return Pack.Levels[Cur]; } }

        /// <summary>清空进度，回到开局。</summary>
        public void Reset()
        {
            Cur = 0;
            Ended = false;
            Atoms.Clear();
            Lit.Clear();
            StoryDone.Clear();
            IntroSeen.Clear();
            Revealed.Clear();
            Discovered.Clear();
            Unlocked.Clear();
            Notes.Clear();
            Notes["person"] = new HashSet<string>();
            Notes["place"] = new HashSet<string> { "L1" };
            Notes["item"] = new HashSet<string>();
            prevOk.Clear();
            Rev(0);
        }

        // ------------------------------------------------------------------
        // 状态推导
        // ------------------------------------------------------------------

        public bool IsLit(Level lv) { return Lit.Contains(lv.Index); }

        public Dictionary<string, int> Rev(int li)
        {
            Dictionary<string, int> r;
            if (!Revealed.TryGetValue(li, out r))
            {
                r = new Dictionary<string, int>();
                foreach (string p in Pack.Levels[li].People) r[p] = 1;
                Revealed[li] = r;
            }
            return r;
        }

        /// <summary>每人已露出几段：已点亮或已经过去的关全部露出。</summary>
        public int ShownOf(Level lv, string who)
        {
            int n = lv.SegsOf(who).Count;
            if (IsLit(lv) || lv.Index < Cur) return n;
            int r;
            return Math.Min(Rev(lv.Index).TryGetValue(who, out r) ? r : 1, n);
        }

        public bool[] ShownMask(Level lv)
        {
            var mask = new bool[lv.Segs.Count];
            for (int i = 0; i < mask.Length; i++)
                mask[i] = lv.SegsOf(lv.Segs[i].Who).IndexOf(i) < ShownOf(lv, lv.Segs[i].Who);
            return mask;
        }

        public LevelCheck CheckFor(int li)
        {
            Level lv = Pack.Levels[li];
            return Engine.CheckLevel(lv, Atoms, Engine.VisFor(lv), ShownMask(lv));
        }

        public LevelCheck Check() { return CheckFor(Cur); }

        /// <summary>去过（雾已散开）的关都可以摆，已点亮的关回去改会重新判定。</summary>
        public bool Editable(Level lv) { return !Ended && lv.Index <= Cur; }

        /// <summary>已经放出的素材总量：开局批次，加上叙事已经结束的批次。</summary>
        public Dictionary<string, int> Released()
        {
            var o = new Dictionary<string, int>();
            foreach (SupplyBatch b in Pack.Supply)
            {
                if (b.After >= 0 && !StoryDone.Contains(b.After)) continue;
                foreach (var kv in b.Add) o[kv.Key] = (o.ContainsKey(kv.Key) ? o[kv.Key] : 0) + kv.Value;
            }
            return o;
        }

        /// <summary>库存余量。"人"免费、不占库存，所以不在这里；界面把它当"无限"处理。</summary>
        public Dictionary<string, int> Remaining()
        {
            Dictionary<string, int> o = Released();
            foreach (string kind in Atoms.Values)
            {
                if (kind == Kinds.Human) continue;
                o[kind] = (o.ContainsKey(kind) ? o[kind] : 0) - 1;
            }
            return o;
        }

        // ------------------------------------------------------------------
        // 摆放
        // ------------------------------------------------------------------

        /// <summary>组合的标准朝向旋转 rot 次（规则允许时可翻转）之后的格子，已平移到左上角为原点并排序。</summary>
        public List<ComboCell> ComboFootprint(string comboId, int rot, bool flip)
        {
            flip = flip && Engine.Rules.AllowFlipPlacement;
            ComboDef def = ComboLibrary.ById[comboId];
            var cs = new List<int[]>();
            foreach (ComboCell p in def.Cells)
            {
                int r = p.R, c = flip ? -p.C : p.C;
                for (int i = 0; i < ((rot % 4) + 4) % 4; i++) { int t = r; r = c; c = -t; }
                cs.Add(new[] { r, c });
            }
            int mr = cs.Min(x => x[0]), mc = cs.Min(x => x[1]);
            var list = new List<ComboCell>();
            for (int i = 0; i < cs.Count; i++) list.Add(new ComboCell(cs[i][0] - mr, cs[i][1] - mc, def.Cells[i].Kind));
            return list.OrderBy(p => p.R).ThenBy(p => p.C).ToList();
        }

        /// <summary>手里拿着一个组合，第一格（左上）放在 anchor 时占的格子。</summary>
        public List<AtomAt> HeldCells(string comboId, int rot, bool flip, Pos anchor)
        {
            List<ComboCell> cs = ComboFootprint(comboId, rot, flip);
            ComboCell a = cs[0];
            return cs.Select(p => new AtomAt(new Pos(p.R - a.R + anchor.R, p.C - a.C + anchor.C), p.Kind)).ToList();
        }

        bool Shareable(AtomAt c, int part)
        {
            string a;
            return Atoms.TryGetValue(c.P, out a) && a == c.Kind && Engine.SlotOf(c.P, part) != Slot.None;
        }

        /// <summary>这批格子能不能放下。已经是同一种素材的格子可以共用，不额外占库存。</summary>
        public bool CanDrop(IList<AtomAt> cells, int viewLevel)
        {
            Level lv = Pack.Levels[viewLevel];
            if (!Editable(lv)) return false;
            List<AtomAt> fresh = cells.Where(c => !Shareable(c, lv.Part)).ToList();
            if (fresh.Count == 0) return false;
            var need = new Dictionary<string, int>();
            foreach (AtomAt c in fresh)
            {
                if (c.Kind == Kinds.Human) continue; // "人"免费，可以多放几个当草稿
                need[c.Kind] = (need.ContainsKey(c.Kind) ? need[c.Kind] : 0) + 1;
            }
            Dictionary<string, int> rem = Remaining();
            foreach (var kv in need)
            {
                int have;
                rem.TryGetValue(kv.Key, out have);
                if (have < kv.Value) return false;
            }
            return fresh.All(c => Engine.CanPlace(c.Kind, c.P.R, c.P.C, lv.Part, Atoms));
        }

        public bool Drop(IList<AtomAt> cells, int viewLevel)
        {
            if (!CanDrop(cells, viewLevel)) return false;
            foreach (AtomAt c in cells) Atoms[c.P] = c.Kind;
            return true;
        }

        public void Remove(IEnumerable<Pos> cells)
        {
            foreach (Pos p in cells) Atoms.Remove(p);
        }

        /// <summary>重置某一关：拿走这一关里摆的所有素材。</summary>
        public void ResetLevel(int li)
        {
            Remove(Engine.PartAtoms(Pack.Levels[li].Part, Atoms).ToList());
        }

        // ------------------------------------------------------------------
        // 进度：露出下一段、发现组合、点亮
        // ------------------------------------------------------------------

        void TrackSegs(Level lv, LevelCheck chk, bool[] shown, List<GameEvent> ev)
        {
            bool[] prev;
            if (!prevOk.TryGetValue(lv.Index, out prev)) { prev = new bool[lv.Segs.Count]; prevOk[lv.Index] = prev; }
            for (int i = 0; i < lv.Segs.Count; i++)
            {
                if (!shown[i]) continue;
                bool ok = chk.Segs[i].Result == EvalResult.Ok;
                if (ok && !prev[i]) ev.Add(new GameEvent { Type = GameEventType.SegVerified, Level = lv.Index, Who = lv.Segs[i].Who, Seg = i });
                else if (!ok && prev[i]) ev.Add(new GameEvent { Type = GameEventType.SegBroken, Level = lv.Index, Who = lv.Segs[i].Who, Seg = i });
                prev[i] = ok;
            }
        }

        /// <summary>摆放或拿走素材之后调用。返回这一步引发的事件，界面据此提示和播放动画。</summary>
        public List<GameEvent> Progress()
        {
            var ev = new List<GameEvent>();
            if (Ended) return ev;

            /* 之前的关：回改之后可能变暗，也可能重新点亮 */
            foreach (Level lv in Pack.Levels)
            {
                if (lv.Index >= Cur) continue;
                bool ok = CheckFor(lv.Index).Done, was = IsLit(lv);
                if (was && !ok) { Lit.Remove(lv.Index); ev.Add(new GameEvent { Type = GameEventType.LevelDimmed, Level = lv.Index }); }
                if (!was && ok) { Lit.Add(lv.Index); ev.Add(new GameEvent { Type = GameEventType.LevelRelit, Level = lv.Index }); }
            }

            Level cur = CurrentLevel;
            if (IsLit(cur))
            {
                LevelCheck c0 = CheckFor(Cur);
                if (!c0.Done) { Lit.Remove(cur.Index); ev.Add(new GameEvent { Type = GameEventType.LevelDimmed, Level = cur.Index }); }
                return ev;
            }

            Dictionary<string, int> R = Rev(Cur);
            bool moved = true;
            while (moved)
            {
                moved = false;
                LevelCheck chk = Check();
                foreach (string who in cur.People)
                {
                    List<int> idx = cur.SegsOf(who);
                    int n = R[who];
                    if (n < idx.Count && chk.Segs[idx[n - 1]].Result == EvalResult.Ok)
                    {
                        R[who] = n + 1;
                        moved = true;
                        ev.Add(new GameEvent { Type = GameEventType.PersonAdvanced, Level = Cur, Who = who, Seg = idx[n] });
                    }
                }
            }

            LevelCheck last = Check();
            foreach (Group g in last.Groups)
            {
                if (g.Combo != null && cur.Fresh.Contains(g.Combo) && !Discovered.Contains(g.Combo))
                {
                    Discovered.Add(g.Combo);
                    if (!Unlocked.Contains(g.Combo)) Unlocked.Add(g.Combo);
                    ev.Add(new GameEvent { Type = GameEventType.ComboDiscovered, Level = Cur, Combo = g.Combo });
                }
            }
            TrackSegs(cur, last, ShownMask(cur), ev);

            bool allRev = cur.People.All(w => R[w] >= cur.SegsOf(w).Count);
            if (allRev && last.Done)
            {
                Lit.Add(cur.Index);
                foreach (string id in cur.Fresh) if (!Unlocked.Contains(id)) Unlocked.Add(id);
                ev.Add(new GameEvent { Type = GameEventType.LevelLit, Level = Cur });
            }
            return ev;
        }

        /// <summary>读档之后同步"上一次成立"的记录，避免第一次摆放就把已成立的证词当成新成立。</summary>
        public void SyncSegMemory()
        {
            prevOk.Clear();
            if (Ended) return;
            Level cur = CurrentLevel;
            LevelCheck chk = Check();
            bool[] prev = new bool[cur.Segs.Count];
            bool[] shown = ShownMask(cur);
            for (int i = 0; i < prev.Length; i++) prev[i] = shown[i] && chk.Segs[i].Result == EvalResult.Ok;
            prevOk[cur.Index] = prev;
        }

        // ------------------------------------------------------------------
        // 叙事
        // ------------------------------------------------------------------

        static readonly Regex Keyword = new Regex(@"\[\[(\w+):([^|\]]+)\|([^\]]*)\]\]");

        /// <summary>某关点亮后的叙事对话，一句一条。</summary>
        public List<StoryLine> StoryLines(int li)
        {
            var list = new List<StoryLine>();
            foreach (string raw in Pack.Levels[li].Story)
            {
                string line = Keyword.Replace(raw, "$3");
                int k = line.IndexOfAny(new[] { ':', '：' });
                if (k > 0) list.Add(new StoryLine { Speaker = line.Substring(0, k), Text = line.Substring(k + 1) });
                else list.Add(new StoryLine { Speaker = "", Text = line });
            }
            return list;
        }

        public bool Collect(string type, string id)
        {
            HashSet<string> set;
            if (!Notes.TryGetValue(type, out set)) { set = new HashSet<string>(); Notes[type] = set; }
            return set.Add(id);
        }

        /// <summary>叙事结束：收录地点和物件，放出补给，进入下一关或结束。</summary>
        public StoryResult FinishStory(int li)
        {
            var res = new StoryResult();
            Level lv = Pack.Levels[li];
            foreach (string line in lv.Story)
            {
                foreach (Match m in Keyword.Matches(line))
                {
                    string type = m.Groups[1].Value, id = m.Groups[2].Value;
                    if ((type == "place" || type == "item") && Collect(type, id)) res.Collected.Add(m.Groups[3].Value);
                    else if (type == "person") Collect("person", id);
                }
            }
            StoryDone.Add(li);
            res.Supply = Pack.Supply.FirstOrDefault(b => b.After == li);
            if (li < Pack.Levels.Count - 1 && Cur == li)
            {
                Cur = li + 1;
                Rev(Cur);
                res.Advanced = true;
                SyncSegMemory();
            }
            else if (Lit.Count >= Pack.Levels.Count && !Pack.Partial)
            {
                Ended = true;
                res.Ended = true;
            }
            return res;
        }

        // ------------------------------------------------------------------
        // 存档
        // ------------------------------------------------------------------

        public SaveData ToSave()
        {
            var s = new SaveData { Cur = Cur, Ended = Ended };
            s.Lit.AddRange(Lit);
            foreach (var kv in Atoms) s.Atoms.Add(new AtomSave { R = kv.Key.R, C = kv.Key.C, K = kv.Value });
            foreach (var lv in Revealed) foreach (var p in lv.Value) s.Revealed.Add(new RevealSave { Level = lv.Key, Who = p.Key, N = p.Value });
            s.Discovered.AddRange(Discovered);
            s.Unlocked.AddRange(Unlocked);
            s.StoryDone.AddRange(StoryDone);
            s.IntroSeen.AddRange(IntroSeen);
            foreach (var t in Notes) foreach (string id in t.Value) s.Notes.Add(new NoteSave { Type = t.Key, Id = id });
            return s;
        }

        public void LoadFrom(SaveData s)
        {
            Reset();
            Cur = Math.Max(0, Math.Min(s.Cur, Pack.Levels.Count - 1));
            Ended = s.Ended;
            foreach (int l in s.Lit) Lit.Add(l);
            foreach (AtomSave a in s.Atoms) Atoms[new Pos(a.R, a.C)] = a.K;
            foreach (RevealSave r in s.Revealed)
                if (r.Level >= 0 && r.Level < Pack.Levels.Count) Rev(r.Level)[r.Who] = r.N;
            Discovered.AddRange(s.Discovered);
            Unlocked.AddRange(s.Unlocked);
            foreach (int l in s.StoryDone) StoryDone.Add(l);
            foreach (int l in s.IntroSeen) IntroSeen.Add(l);
            foreach (NoteSave n in s.Notes) Collect(n.Type, n.Id);
            Rev(Cur);
            SyncSegMemory();
        }
    }
}
