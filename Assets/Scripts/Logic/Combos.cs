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
        /// <summary>Legacy Chinese name. Level data may still refer to a combo by it (e.g. a testimony wanting "花台").</summary>
        public string Zh;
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
            new ComboDef { Id = "huatai", Zh = "花台", Name = "Flower Stand", Cells = new List<ComboCell> { Cc(0, 0, "花"), Cc(0, 1, "花") },
                Rule = "Straight line of 2 cells: Flower, Flower.",
                Lore = "Two clusters of seasonal blooms set tightly side by side, placed in full view near an entrance to dress up a facade. Old households know the rule well: the damper and darker the moss creeping along the base of the walls, the brighter the flowers out front must burn." },
            new ComboDef { Id = "qiangjiao", Zh = "墙角竹石", Name = "Corner Bamboo & Stone", Cells = new List<ComboCell> { Cc(0, 0, "竹"), Cc(0, 1, "石"), Cc(1, 0, "竹") },
                Walls = new[] { new Off(-1, 0), new Off(0, -1) },
                Rule = "Three cells in an L shape, tucked into a wall corner: the corner cell is Bamboo, touching two walls; the other two cells are one Bamboo and one Stone.",
                Lore = "One lean, pitted rock paired with two clumps of green bamboo, wedged neatly into the dead corner between two white walls. By daylight it is a study in negative space; by night, under the wavering test lamps, bamboo leaves turn to loose hair and stone to spine, looking from afar like someone facing the wall, refusing to turn around." },
            new ComboDef { Id = "tingqian", Zh = "厅前山台", Name = "Hallfront Rockery", Cells = new List<ComboCell> { Cc(0, 0, "花"), Cc(0, 1, "花"), Cc(1, 1, "石"), Cc(1, 2, "石") },
                Face = new Off(-1, 0),
                Rule = "Z shape, 4 cells: two Flowers in front, two Stones behind; the flowers face the hall with nothing between them and the hall." },
            new ComboDef { Id = "shudai", Zh = "阶前书带", Name = "Step-Edge Grass", Cells = new List<ComboCell> { Cc(0, 0, "草"), Cc(0, 1, "草"), Cc(0, 2, "草") },
                Walk = new[] { new Off(-1, 0), new Off(-1, 1), new Off(-1, 2) },
                Rule = "Straight line of 3 cells: Grass x3; the whole long side runs along a path, corridor or terrace." },
            new ComboDef { Id = "qiaobi", Zh = "峭壁山", Name = "Cliff Rockery", Cells = new List<ComboCell> { Cc(0, 0, "石"), Cc(0, 1, "石"), Cc(0, 2, "树") },
                Walls = new[] { new Off(-1, 0), new Off(-1, 1), new Off(-1, 2) },
                Strict = true,
                Rule = "Straight line of 3 cells: Stone, Stone, Tree; the whole long side runs along a white wall (lattice walls and open frames do not count)." },
            new ComboDef { Id = "chuangqian", Zh = "窗前芭蕉", Name = "Window Plantain", Cells = new List<ComboCell> { Cc(0, 0, "蕉"), Cc(0, 1, "石") },
                Near = new Off(0, 0),
                Rule = "Straight line of 2 cells: Plantain, Stone; the plantain cell sits right beside a gate or lattice window." },
            new ComboDef { Id = "sunhua", Zh = "石笋花台", Name = "Spire Flower Stand", Cells = new List<ComboCell> { Cc(0, 0, "花"), Cc(0, 1, "花"), Cc(1, 1, "笋") },
                Rule = "L shape, 3 cells: two Flowers, with a Stone Spire attached to the side of one of them." },
            new ComboDef { Id = "shiji", Zh = "石矶", Name = "Reef Rocks", Cells = new List<ComboCell> { Cc(0, 0, "矶"), Cc(0, 1, "矶") },
                Rule = "Straight line of 2 cells: two Reef Rocks, set over the water at the shore." },
        };

        public static readonly Dictionary<string, ComboDef> ById = All.ToDictionary(c => c.Id);
        public static readonly Dictionary<string, string> IdByName = BuildIdByName();

        static Dictionary<string, string> BuildIdByName()
        {
            var d = new Dictionary<string, string>();
            foreach (ComboDef c in All) { d[c.Name] = c.Id; if (!string.IsNullOrEmpty(c.Zh)) d[c.Zh] = c.Id; }
            return d;
        }
    }
}
