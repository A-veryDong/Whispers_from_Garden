using System;
using System.Collections.Generic;
using System.Linq;

namespace Wuyuan.Logic
{
    public readonly struct Off
    {
        public readonly int R;
        public readonly int C;
        public Off(int r, int c) { R = r; C = c; }
        public override string ToString() { return R + "," + C; }
    }

    public sealed class ComboCell
    {
        public readonly int R;
        public readonly int C;
        public readonly string Kind;
        public ComboCell(int r, int c, string kind) { R = r; C = c; Kind = kind; }
    }

    /// <summary>组合的一种朝向（旋转，规则允许时还有镜像）。</summary>
    public sealed class Orient
    {
        public List<ComboCell> Cells;
        public List<Off> Walls;
        public List<Off> Walk;
        public Off? Near;
        public Off? Face;
        /// <summary>v5.2：Walls 必须是整段粉墙（花窗墙、空窗不算）。只在 <see cref="RuleSet.StrictQiaobi"/> 打开时生效。</summary>
        public bool Strict;
    }

    /// <summary>组合的定义。Cells 是标准朝向。</summary>
    public sealed class ComboDef
    {
        public string Id;
        public string Name;
        public List<ComboCell> Cells;
        /// <summary>这些相对位置必须是墙</summary>
        public Off[] Walls = new Off[0];
        /// <summary>必须是路、廊、平台</summary>
        public Off[] Walk = new Off[0];
        /// <summary>这一格紧挨洞门或漏窗</summary>
        public Off? Near;
        /// <summary>花沿这个方向望去，直到厅，中间不隔东西</summary>
        public Off? Face;
        /// <summary>v5.2：长边必须贴整段粉墙（峭壁山）。</summary>
        public bool Strict;
        public string Rule;
        /// <summary>造景之书里规则文字下方的叙事说明（叙事 C 系列）。null 表示还没写。</summary>
        public string Lore;

        public int Size { get { return Cells.Count; } }

        static Off Tf(int r, int c, int rot, bool flip)
        {
            if (flip) c = -c;
            for (int i = 0; i < rot; i++) { int t = r; r = c; c = -t; }
            return new Off(r, c);
        }

        /// <summary>生成全部朝向。mirror 为 false 时只有 4 个旋转。</summary>
        public List<Orient> BuildOrients(bool mirror)
        {
            var result = new List<Orient>();
            var seen = new HashSet<string>();
            int flips = mirror ? 2 : 1;
            for (int f = 0; f < flips; f++)
            {
                bool flip = f == 1;
                for (int rot = 0; rot < 4; rot++)
                {
                    var tcs = Cells.Select(p => { Off q = Tf(p.R, p.C, rot, flip); return new { q.R, q.C, p.Kind }; }).ToList();
                    int mr = tcs.Min(p => p.R), mc = tcs.Min(p => p.C);
                    var cs = tcs.Select(p => new ComboCell(p.R - mr, p.C - mc, p.Kind)).ToList();
                    Func<IEnumerable<Off>, List<Off>> mv = list => list.Select(p => { Off q = Tf(p.R, p.C, rot, flip); return new Off(q.R - mr, q.C - mc); }).ToList();
                    var o = new Orient
                    {
                        Cells = cs,
                        Walls = mv(Walls),
                        Walk = mv(Walk),
                        Near = Near.HasValue ? mv(new[] { Near.Value })[0] : (Off?)null,
                        Face = Face.HasValue ? Tf(Face.Value.R, Face.Value.C, rot, flip) : (Off?)null,
                        Strict = Strict,
                    };
                    string sig = string.Join(";", cs.OrderBy(p => p.R).ThenBy(p => p.C).Select(p => p.R + "," + p.C + p.Kind))
                        + "|" + string.Join(";", o.Walls.OrderBy(p => p.R).ThenBy(p => p.C).Select(p => p.ToString()))
                        + "|" + string.Join(";", o.Walk.OrderBy(p => p.R).ThenBy(p => p.C).Select(p => p.ToString()))
                        + "|" + (o.Near.HasValue ? o.Near.Value.ToString() : "-")
                        + "|" + (o.Face.HasValue ? o.Face.Value.ToString() : "-");
                    if (seen.Add(sig)) result.Add(o);
                }
            }
            return result;
        }
    }

    /// <summary>8 种组合的定义。</summary>
    public static class ComboLibrary
    {
        static ComboCell Cc(int r, int c, string k) { return new ComboCell(r, c, k); }

        public static readonly List<ComboDef> All = new List<ComboDef>
        {
            new ComboDef { Id = "huatai", Name = "花台", Cells = new List<ComboCell> { Cc(0, 0, "花"), Cc(0, 1, "花") },
                Rule = "长条 2 格：花、花。",
                Lore = "两丛时令鲜花挨挤着摆在一处，专挑迎门显眼的地方装点门面。老宅大院都讲究这套体面，墙根底下的青苔越是阴湿发暗，面上摆出来的花就越要开得热闹鲜亮。" },
            new ComboDef { Id = "qiangjiao", Name = "墙角竹石", Cells = new List<ComboCell> { Cc(0, 0, "竹"), Cc(0, 1, "石"), Cc(1, 0, "竹") },
                Walls = new[] { new Off(-1, 0), new Off(0, -1) },
                Rule = "三格围成一簇（L 形），挤在墙角：拐角那格是竹，两面贴墙；另外两格一竹一石。",
                Lore = "一块嶙峋瘦石配两丛青竹，塞进两堵白墙夹出的死角里。白天看是江南造园留白的雅意，一到夜里试灯幽幽一晃，竹叶如发，瘦石如骨，远远望过去，活像个面壁而立、迟迟不肯转过身来的人。" },
            new ComboDef { Id = "tingqian", Name = "厅前山台", Cells = new List<ComboCell> { Cc(0, 0, "花"), Cc(0, 1, "花"), Cc(1, 1, "石"), Cc(1, 2, "石") },
                Face = new Off(-1, 0),
                Rule = "Z 形 4 格：两格花在前、两格石在后；花朝着厅，花和厅之间不隔东西。" },
            new ComboDef { Id = "shudai", Name = "阶前书带", Cells = new List<ComboCell> { Cc(0, 0, "草"), Cc(0, 1, "草"), Cc(0, 2, "草") },
                Walk = new[] { new Off(-1, 0), new Off(-1, 1), new Off(-1, 2) },
                Rule = "长条 3 格：书带草 3 格；长边整条贴着路、廊或平台。" },
            new ComboDef { Id = "qiaobi", Name = "峭壁山", Cells = new List<ComboCell> { Cc(0, 0, "石"), Cc(0, 1, "石"), Cc(0, 2, "树") },
                Walls = new[] { new Off(-1, 0), new Off(-1, 1), new Off(-1, 2) },
                Strict = true,
                Rule = "长条 3 格：石、石、树；长边整条贴墙（v5.2：整段粉墙，花窗墙、空窗不算）。" },
            new ComboDef { Id = "chuangqian", Name = "窗前芭蕉", Cells = new List<ComboCell> { Cc(0, 0, "蕉"), Cc(0, 1, "石") },
                Near = new Off(0, 0),
                Rule = "长条 2 格：芭蕉、石；芭蕉那格紧挨洞门或漏窗。" },
            new ComboDef { Id = "sunhua", Name = "石笋花台", Cells = new List<ComboCell> { Cc(0, 0, "花"), Cc(0, 1, "花"), Cc(1, 1, "笋") },
                Rule = "L 形 3 格：两格花，其中一格的一侧接一根石笋。" },
            new ComboDef { Id = "shiji", Name = "石矶", Cells = new List<ComboCell> { Cc(0, 0, "矶"), Cc(0, 1, "矶") },
                Rule = "长条 2 格：两块石矶，压在岸边的水上。" },
        };

        public static readonly Dictionary<string, ComboDef> ById = All.ToDictionary(c => c.Id);
        public static readonly Dictionary<string, string> IdByName = All.ToDictionary(c => c.Name, c => c.Id);
    }
}
