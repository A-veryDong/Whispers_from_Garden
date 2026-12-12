using System;
using System.Collections.Generic;

namespace Wuyuan.Logic
{
    /// <summary>全园地图上的一格（行, 列），从 0 起。</summary>
    public readonly struct Pos : IEquatable<Pos>, IComparable<Pos>
    {
        public readonly int R;
        public readonly int C;

        public Pos(int r, int c) { R = r; C = c; }

        public bool Equals(Pos o) { return R == o.R && C == o.C; }
        public override bool Equals(object obj) { return obj is Pos p && Equals(p); }
        public override int GetHashCode() { return unchecked(R * 397) ^ C; }
        public int CompareTo(Pos o) { int d = R.CompareTo(o.R); return d != 0 ? d : C.CompareTo(o.C); }
        public static bool operator ==(Pos a, Pos b) { return a.Equals(b); }
        public static bool operator !=(Pos a, Pos b) { return !a.Equals(b); }
        public Pos Offset(int dr, int dc) { return new Pos(R + dr, C + dc); }
        public override string ToString() { return R + "," + C; }
    }

    public enum EvalResult { Fail = 0, Ok = 1, Pending = 2 }

    public enum SegType { Line, Area, Adj }

    /// <summary>线视证词里的一个词：空 N 步 / 隔着漏窗 / 一件东西（可带连续格数）/ 其后再无可见之物。</summary>
    public sealed class Token
    {
        /// <summary>空几步，-1 表示不是"空"。</summary>
        public int G = -1;
        public bool W;
        /// <summary>素材种类或轮廓词（高影、人影、矮影）。</summary>
        public string K;
        public int N;
        public bool E;
        /// <summary>
        /// 距离带（v5.2）：这件东西是视线上看到的第一件，且在第 At[0]～At[1] 格（从视线起点往外数，0 起算）；
        /// 它前面的格子必须是空的。null 表示不限。紧挨 [0,0]，近处 [0,1]，不远 [2,3]，远处 [4,99]。
        /// </summary>
        public int[] At;

        public static Token Gap(int n) { return new Token { G = n }; }
        public static Token Item(string k, int n = 0) { return new Token { K = k, N = n }; }
        /// <summary>带距离带的一件东西。</summary>
        public static Token ItemAt(string k, int from, int to) { return new Token { K = k, At = new[] { from, to } }; }
        public static Token Touch(string k) { return ItemAt(k, 0, 0); }
        public static Token Near(string k) { return ItemAt(k, 0, 1); }
        public static Token Mid(string k) { return ItemAt(k, 2, 3); }
        public static Token Far(string k) { return ItemAt(k, 4, 99); }
        public static Token Window() { return new Token { W = true }; }
        public static Token End() { return new Token { E = true }; }
    }

    /// <summary>视线里一格的内容。null 表示空。</summary>
    public sealed class Content
    {
        public bool Win;
        public bool Struct;
        public bool Edge;
        public string Kind;
        public int H;
        public bool Sparse;
        public bool Atom;
        public bool Preset;
    }

    /// <summary>经过遮挡判定之后的一格：vis 看得见，sil 只看得出高矮。</summary>
    public sealed class VP
    {
        public bool Win;
        public bool Vis;
        public bool Sil;
        public Content X;
    }

    public sealed class KindInfo
    {
        public readonly string Id;
        /// <summary>0 平 · 1 低 · 2 中 · 3 高</summary>
        public readonly int H;
        public readonly bool Sparse;
        public readonly string Name;

        public KindInfo(string id, int h, bool sparse, string name)
        {
            Id = id; H = h; Sparse = sparse; Name = name ?? id;
        }
    }

    public static class Kinds
    {
        static readonly Dictionary<string, KindInfo> Table = new Dictionary<string, KindInfo>
        {
            { "石", new KindInfo("石", 2, false, "Stone") },
            { "竹", new KindInfo("竹", 2, true, "Bamboo") },
            { "树", new KindInfo("树", 3, false, "Tree") },
            { "花", new KindInfo("花", 1, false, "Flower") },
            { "草", new KindInfo("草", 0, false, "Grass") },
            { "蕉", new KindInfo("蕉", 2, false, "Plantain") },
            { "笋", new KindInfo("笋", 3, true, "Stone Spire") },
            { "矶", new KindInfo("矶", 0, false, "Reef Rock") },
            { "峰", new KindInfo("峰", 3, false, "Rock Peak") },
            { "水", new KindInfo("水", 0, false, "Water") },
            // ---- v5.2 ----
            { "假", new KindInfo("假", 3, false, "Rockery Stone") },
            { "坛", new KindInfo("坛", 1, false, "Stone Planter") },
            { "凳", new KindInfo("凳", 1, false, "Stone Table") },
            { "架", new KindInfo("架", 2, true, "Vine Trellis") },
            { "人", new KindInfo("人", 2, false, "Person") },
        };

        /// <summary>玩家可摆放的 8 种库存素材。"人"不在库存里，见 <see cref="Human"/>。</summary>
        public static readonly string[] Atoms = { "石", "竹", "树", "花", "草", "蕉", "笋", "矶" };

        /// <summary>v5.2 的"人"：免费，不占库存，每关最后只留一个。中高度，同石。</summary>
        public const string Human = "人";

        public static readonly string[] HeightNames = { "flat", "low", "mid", "tall" };

        public static KindInfo Get(string k) { return Table[k]; }

        public static string DisplayName(string k)
        {
            KindInfo info;
            return Table.TryGetValue(k, out info) ? info.Name : k;
        }

        /// <summary>轮廓词对应的高度：矮影 1、人影 2、高影 3，其他返回 0。</summary>
        public static int SilhouetteHeight(string d)
        {
            switch (d)
            {
                case "矮影": return 1;
                case "人影": return 2;
                case "高影": return 3;
                default: return 0;
            }
        }
    }

    /// <summary>可以开关的规则，用来对比不同规则下关卡是否仍然成立。</summary>
    public sealed class RuleSet
    {
        /// <summary>识别组合时是否接受镜像摆法（同时决定整块摆放能否翻转）。</summary>
        public bool AllowMirror;
        /// <summary>整块摆放组合时能否翻转（镜像）。识别和摆放是两件事：识别可以接受镜像，摆放仍然只能旋转。</summary>
        public bool AllowFlipPlacement;
        /// <summary>园记两条：树不贴屋、树不同行列。</summary>
        public bool GardenRules = true;
        /// <summary>点亮时是否要求每件摆下的东西都有人提到。</summary>
        public bool RequireAllMentioned = true;

        // ---- v5.2 开关。全部默认关闭，v4 的数据在 v4 规则下行为不变 ----

        /// <summary>
        /// 轮廓统一为"人影"：隔着疏物看，中、高的东西（h≥2）都是人影，矮的和平的（h≤1）看不见。
        /// 关闭时沿用 v4：高影、人影、矮影按高度精确匹配，隔着疏物只看不见平的。
        /// </summary>
        public bool UnifiedSilhouette;
        /// <summary>峭壁山只认整段粉墙（花窗墙、空窗不算）。</summary>
        public bool StrictQiaobi;
        /// <summary>识别组合时，个数相同则挑"多认进新素材"的一组，别让多出来的素材被漏成单件。</summary>
        public bool PreferFewerSingles;
        /// <summary>点亮要求本关恰好放了一个"人"。</summary>
        public bool RequireOneHuman;
        /// <summary>校验：每关线视证词的段数上限。v4 是 2，v5.2 是 3（因为证词有固定物当刻度）。</summary>
        public int MaxLineSegs = 2;
        /// <summary>校验：每个景点（非地标）里空地的格数上限。0 表示不检查（v4）。</summary>
        public int MaxRegionCells;

        /// <summary>v5.2 的规则：只旋转，不镜像；以上四个开关全开。</summary>
        public static RuleSet V52()
        {
            return new RuleSet
            {
                AllowMirror = false,
                AllowFlipPlacement = false,
                GardenRules = true,
                RequireAllMentioned = true,
                UnifiedSilhouette = true,
                StrictQiaobi = true,
                PreferFewerSingles = true,
                RequireOneHuman = true,
                MaxLineSegs = 3,
                MaxRegionCells = 8,
            };
        }

        /// <summary>游戏当前使用的规则：识别接受镜像，整块摆放只能旋转，不能翻转。</summary>
        public static RuleSet Game()
        {
            return new RuleSet { AllowMirror = true, AllowFlipPlacement = false, GardenRules = true, RequireAllMentioned = true };
        }

        /// <summary>只旋转、完全不镜像（下一版关卡的目标规则）。</summary>
        public static RuleSet Default()
        {
            return new RuleSet { AllowMirror = false, GardenRules = true, RequireAllMentioned = true };
        }

        /// <summary>demo v4 的规则：接受镜像。用来核对移植是否和原版一致。</summary>
        public static RuleSet DemoV4()
        {
            return new RuleSet { AllowMirror = true, GardenRules = true, RequireAllMentioned = true };
        }

        public RuleSet Clone()
        {
            return new RuleSet
            {
                AllowMirror = AllowMirror,
                AllowFlipPlacement = AllowFlipPlacement,
                GardenRules = GardenRules,
                RequireAllMentioned = RequireAllMentioned,
                UnifiedSilhouette = UnifiedSilhouette,
                StrictQiaobi = StrictQiaobi,
                PreferFewerSingles = PreferFewerSingles,
                RequireOneHuman = RequireOneHuman,
                MaxLineSegs = MaxLineSegs,
                MaxRegionCells = MaxRegionCells,
            };
        }

        public override string ToString()
        {
            string s = "镜像=" + (AllowMirror ? "是" : "否") + " 园记=" + (GardenRules ? "是" : "否") + " 全部有人提到=" + (RequireAllMentioned ? "是" : "否");
            if (UnifiedSilhouette || StrictQiaobi || PreferFewerSingles || RequireOneHuman)
                s += " | v5.2：人影统一=" + (UnifiedSilhouette ? "是" : "否") + " 峭壁山认整段粉墙=" + (StrictQiaobi ? "是" : "否")
                    + " 少留单件=" + (PreferFewerSingles ? "是" : "否") + " 恰好一个人=" + (RequireOneHuman ? "是" : "否");
            return s;
        }
    }
}
