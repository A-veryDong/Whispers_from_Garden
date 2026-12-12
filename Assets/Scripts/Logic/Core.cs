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

        public static Token Gap(int n) { return new Token { G = n }; }
        public static Token Item(string k, int n = 0) { return new Token { K = k, N = n }; }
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
            { "石", new KindInfo("石", 2, false, null) },
            { "竹", new KindInfo("竹", 2, true, null) },
            { "树", new KindInfo("树", 3, false, null) },
            { "花", new KindInfo("花", 1, false, null) },
            { "草", new KindInfo("草", 0, false, "书带草") },
            { "蕉", new KindInfo("蕉", 2, false, "芭蕉") },
            { "笋", new KindInfo("笋", 3, true, "石笋") },
            { "矶", new KindInfo("矶", 0, false, "石矶") },
            { "峰", new KindInfo("峰", 3, false, "石峰") },
            { "水", new KindInfo("水", 0, false, null) },
        };

        /// <summary>玩家可摆放的 8 种素材。</summary>
        public static readonly string[] Atoms = { "石", "竹", "树", "花", "草", "蕉", "笋", "矶" };

        public static readonly string[] HeightNames = { "平", "低", "中", "高" };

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
            return new RuleSet { AllowMirror = AllowMirror, AllowFlipPlacement = AllowFlipPlacement, GardenRules = GardenRules, RequireAllMentioned = RequireAllMentioned };
        }

        public override string ToString()
        {
            return "镜像=" + (AllowMirror ? "是" : "否") + " 园记=" + (GardenRules ? "是" : "否") + " 全部有人提到=" + (RequireAllMentioned ? "是" : "否");
        }
    }
}
