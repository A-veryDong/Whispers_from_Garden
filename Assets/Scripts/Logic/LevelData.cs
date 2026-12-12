using System;
using System.Collections.Generic;
using System.Linq;

namespace Wuyuan.Logic
{
    public static class Dirs
    {
        public static Off Of(char d)
        {
            switch (d)
            {
                case 'N': return new Off(-1, 0);
                case 'S': return new Off(1, 0);
                case 'W': return new Off(0, -1);
                case 'E': return new Off(0, 1);
                default: throw new ArgumentException("未知方向 " + d);
            }
        }

        public static readonly Off[] N4 = { new Off(-1, 0), new Off(1, 0), new Off(0, -1), new Off(0, 1) };
    }

    public sealed class Person
    {
        public string Id;
        public string Name;
        public string Color;
    }

    /// <summary>一批补给。After：第几关叙事结束后放出（-1 表示开局）。</summary>
    public sealed class SupplyBatch
    {
        public int After;
        public string Label;
        public Dictionary<string, int> Add = new Dictionary<string, int>();
    }

    /// <summary>
    /// 一段证词。Type 决定用哪几个字段：
    /// Line：Look、Tok、Short；Area：Region、Want、Mode、Scope；Adj：Anchor、Dir、K、AName。
    /// </summary>
    public sealed class Segment
    {
        public SegType Type;
        public string Who;
        /// <summary>站点（本 part 的局部坐标：行, 列）</summary>
        public int[] At;
        public string See;
        public string Think = "(Inner thought to come.)";
        /// <summary>俯视（只有高物挡视线）</summary>
        public bool Elev;

        public char Look;
        public List<Token> Tok;
        public string Short;

        public string Region;
        public List<string> Want;
        /// <summary>items：数组合和素材；atoms：只数单格素材</summary>
        public string Mode = "items";
        /// <summary>atoms 模式下只数这几种高度</summary>
        public int[] Scope;

        /// <summary>相对证词：锚点（局部坐标）朝 Dir 紧挨着的一格是 K（"空" 表示空着）</summary>
        public int[] Anchor;
        public char Dir;
        public string K;
        public string AName;

        // ---- Resolve 之后才有 ----
        public Pos From;
        public List<Pos> Cells;
        public HashSet<Pos> CellSet;
        public string RName;
        public Pos Target;
        public Pos AnchorG;
    }

    public struct AnswerCell
    {
        public int R;
        public int C;
        public string Kind;
        public AnswerCell(int r, int c, string kind) { R = r; C = c; Kind = kind; }
    }

    public sealed class Level
    {
        public string Key;
        /// <summary>对应的 part 序号</summary>
        public int Part;
        /// <summary>本关可以用的素材种类</summary>
        public List<string> Atoms;
        /// <summary>本关新组合</summary>
        public List<string> Fresh;
        public string Intro;
        public List<string> People;
        public List<Segment> Segs;
        /// <summary>标准解（局部坐标）</summary>
        public List<AnswerCell> Answer;
        public List<string> Story;

        // ---- 叙事文字（可选；为 null 时界面用默认写法） ----
        /// <summary>序幕页下方的地点标题，如"楼廊小院 · 试灯"。null 时用"地点名 开宗"。</summary>
        public string Caption;
        /// <summary>通关奖励弹窗标题，如"第一进核清 · 查厅山前院"。null 时用默认写法。</summary>
        public string RewardTitle;
        /// <summary>"新物件"栏为空时的文字。</summary>
        public string RewardEmpty;
        /// <summary>奖励弹窗确认按钮上的字。</summary>
        public string RewardConfirm;
        /// <summary>奖励弹窗里的附言（可选一行）。</summary>
        public string RewardNote;
        /// <summary>"新组件"栏固定显示这些组合（id）。null 时显示下一关的新组合。</summary>
        public List<string> RewardCombos;
        /// <summary>新手引导里"先拿起哪一种素材"（素材键，如 "竹"）。null 时指向物件库第一格。</summary>
        public string TipKind;

        // ---- Resolve 之后才有 ----
        public int Index;
        public string Name;
        /// <summary>本关可识别的组合 = 之前解锁的 + 本关新组合</summary>
        public List<string> Known;
        public Dictionary<Pos, string> AnswerAtoms;

        public List<int> SegsOf(string who)
        {
            var list = new List<int>();
            for (int i = 0; i < Segs.Count; i++) if (Segs[i].Who == who) list.Add(i);
            return list;
        }
    }

    /// <summary>一整章的数据：底图、人物、补给、关卡。</summary>
    public sealed class LevelPack
    {
        public List<PartDef> Parts = new List<PartDef>();
        public List<Person> People = new List<Person>();
        public List<SupplyBatch> Supply = new List<SupplyBatch>();
        public List<Level> Levels = new List<Level>();

        public MapData Map { get; private set; }

        /// <summary>
        /// 全游戏开场对话（过场动画页），一句一条，句数不限。说话人可以是人物表里的人，
        /// 也可以是没有地图小人的"我""周警官"等，这时 <see cref="FindPerson"/> 返回 null。
        /// </summary>
        public List<StoryLine> Opening = new List<StoryLine>();

        /// <summary>造景之书里的人物、地点条目。为 null 时用 <see cref="NotesData"/> 里 v4 的默认条目。</summary>
        public List<NoteEntry> PersonNotes;
        public List<NoteEntry> PlaceNotes;
        /// <summary>尾声页正文。null 时用默认文字。</summary>
        public string EndBody;

        /// <summary>
        /// 数据包的内容还不完整（后面还有没做的关）。为 true 时，通关最后一关不算整个游戏结束：
        /// 奖励确认后回到关卡页，后面的章节显示为锁定；之后还能回去看这一关。
        /// </summary>
        public bool Partial;

        public Person PersonById(string id) { return People.First(p => p.Id == id); }

        /// <summary>按 Id 找人物，找不到返回 null（开场对话的说话人可能不在人物表里）。</summary>
        public Person FindPerson(string id) { return People.FirstOrDefault(p => p.Id == id || p.Name == id); }

        /// <summary>建出全园地图，并把每段证词、每关答案换成全园坐标。</summary>
        public MapData Resolve()
        {
            Map = MapData.Build(Parts);
            var known = new List<string>();
            for (int i = 0; i < Levels.Count; i++)
            {
                Level lv = Levels[i];
                PartDef part = Map.Parts[lv.Part];
                lv.Index = i;
                lv.Name = part.Name;
                foreach (Segment s in lv.Segs)
                {
                    s.From = Map.Global(lv.Part, s.At[0], s.At[1]);
                    if (s.Type == SegType.Area)
                    {
                        Region rg = Map.RegionsByPart[lv.Part][s.Region];
                        s.Cells = rg.Cells;
                        s.CellSet = new HashSet<Pos>(rg.Cells);
                        s.RName = rg.Name;
                    }
                    else if (s.Type == SegType.Adj)
                    {
                        Pos a = Map.Global(lv.Part, s.Anchor[0], s.Anchor[1]);
                        Off d = Dirs.Of(s.Dir);
                        s.AnchorG = a;
                        s.Target = new Pos(a.R + d.R, a.C + d.C);
                    }
                }
                lv.Known = known.Concat(lv.Fresh).ToList();
                known = lv.Known.ToList();
                lv.AnswerAtoms = new Dictionary<Pos, string>();
                foreach (AnswerCell a in lv.Answer) lv.AnswerAtoms[Map.Global(lv.Part, a.R, a.C)] = a.Kind;
            }
            return Map;
        }

        /// <summary>某一关（序号）之前放出的素材批次：After &lt; levelIndex 的。验证工具用。</summary>
        public Dictionary<string, int> SupplyBefore(int levelIndex)
        {
            var av = new Dictionary<string, int>();
            foreach (SupplyBatch b in Supply)
                if (b.After < levelIndex)
                    foreach (var kv in b.Add) av[kv.Key] = (av.ContainsKey(kv.Key) ? av[kv.Key] : 0) + kv.Value;
            return av;
        }
    }
}
