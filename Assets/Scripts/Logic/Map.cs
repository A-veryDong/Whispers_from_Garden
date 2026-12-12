using System;
using System.Collections.Generic;

namespace Wuyuan.Logic
{
    /// <summary>格子符号的性质。</summary>
    public sealed class SymbolInfo
    {
        public string Name;
        /// <summary>可摆素材</summary>
        public bool Place;
        /// <summary>可走（人物站点和路线）</summary>
        public bool Walk;
        /// <summary>漏窗：视线穿过后只看得出高矮</summary>
        public bool Win;
        /// <summary>算"墙"（墙角、贴墙的判定）</summary>
        public bool Wall;
        /// <summary>建筑或界墙，视线到此为止</summary>
        public bool Struct;
        public bool Water;
        /// <summary>屋（园记"树不贴屋"）</summary>
        public bool Building;
        public bool Stand;
        public bool WalkThrough;
        /// <summary>预置景物的种类（同素材），没有则为 null</summary>
        public string Preset;
    }

    public static class SymbolTable
    {
        static readonly Dictionary<char, SymbolInfo> Table = new Dictionary<char, SymbolInfo>
        {
            { '・', new SymbolInfo { Name = "空地", Place = true } },
            { '路', new SymbolInfo { Name = "园路", Walk = true } },
            { '廊', new SymbolInfo { Name = "廊", Walk = true } },
            { '漏', new SymbolInfo { Name = "廊上漏窗", Walk = true, Win = true } },
            { '台', new SymbolInfo { Name = "平台", Walk = true } },
            { '门', new SymbolInfo { Name = "月洞门", Walk = true } },
            { '洞', new SymbolInfo { Name = "石洞", Walk = true } },
            { '桥', new SymbolInfo { Name = "石桥", Walk = true } },
            // ---- v5.1 起有、v4 没有的 ----
            { '阶', new SymbolInfo { Name = "台阶", Walk = true } },
            { '栏', new SymbolInfo { Name = "栏杆" } },
            { '靠', new SymbolInfo { Name = "美人靠" } },
            { '岸', new SymbolInfo { Name = "驳岸" } },
            { '假', new SymbolInfo { Name = "假山石", Preset = "假" } },
            // ---- v5.2 新增 ----
            { '坛', new SymbolInfo { Name = "花坛", Preset = "坛" } },
            { '凳', new SymbolInfo { Name = "石桌凳", Preset = "凳" } },
            { '架', new SymbolInfo { Name = "藤架", Preset = "架" } },
            // 空窗：视线完全穿过（对视线来说和空格一样），所以看到的东西不变影；算墙（墙角、芭蕉的判定）。
            { '空', new SymbolInfo { Name = "空窗", Wall = true } },
            { '蹬', new SymbolInfo { Name = "蹬道", Walk = true } },
            { '井', new SymbolInfo { Name = "古井" } },
            { '窗', new SymbolInfo { Name = "花窗墙", Win = true, Wall = true } },
            { '墙', new SymbolInfo { Name = "粉墙", Struct = true, Wall = true } },
            { '楼', new SymbolInfo { Name = "楼", Struct = true, Building = true, Stand = true } },
            { '厅', new SymbolInfo { Name = "厅", Struct = true, Building = true, Stand = true, WalkThrough = true } },
            { '轩', new SymbolInfo { Name = "轩", Struct = true, Building = true } },
            { '亭', new SymbolInfo { Name = "亭", Struct = true, Building = true, Stand = true } },
            { '山', new SymbolInfo { Name = "大假山", Struct = true } },
            { '古', new SymbolInfo { Name = "古树", Preset = "树" } },
            { '磊', new SymbolInfo { Name = "湖石", Preset = "石" } },
            { '篁', new SymbolInfo { Name = "竹丛", Preset = "竹" } },
            { '峰', new SymbolInfo { Name = "石峰", Preset = "峰" } },
            { '水', new SymbolInfo { Name = "水面", Water = true } },
            { '湾', new SymbolInfo { Name = "水湾", Water = true } },
        };

        public static bool Has(char c) { return Table.ContainsKey(c); }
        public static SymbolInfo Get(char c) { return Table[c]; }
    }

    /// <summary>命名区域（局部坐标）。Rect：行0, 列0, 行1, 列1；Ring：某格四周 8 格。二选一。</summary>
    public sealed class RegionDef
    {
        public string Id;
        public string Name;
        public int[] Rect;
        public int[] Ring;
        /// <summary>逐格列出（局部坐标，每项是 {行, 列}）。v5.2 的景点和地标用这个。三种写法可以并用，格子取并集。</summary>
        public int[][] Cells;
        /// <summary>地标（固定物的名字，如"石桌凳"）。否则是景点。点名字时高亮对应格子。</summary>
        public bool Landmark;
    }

    /// <summary>一个 part（一关的底图）：局部网格加在全园地图上的左上角。</summary>
    public sealed class PartDef
    {
        public string Key;
        public string Name;
        public int OriginR;
        public int OriginC;
        public string[] Rows;
        public List<RegionDef> Regions = new List<RegionDef>();

        public int Index;
        public int H;
        public int W;
    }

    public sealed class MapCell
    {
        public readonly char Sym;
        public readonly List<int> Parts = new List<int>();

        public MapCell(char sym, int part) { Sym = sym; Parts.Add(part); }
    }

    /// <summary>转成全园坐标之后的命名区域。</summary>
    public sealed class Region
    {
        public string Id;
        public string Name;
        public List<Pos> Cells = new List<Pos>();
        /// <summary>地标（固定物的名字）；false 表示景点。</summary>
        public bool Landmark;
    }

    public sealed class MapData
    {
        public int Rows;
        public int Cols;
        public MapCell[,] Cells;
        public List<PartDef> Parts;
        /// <summary>相邻 part 共用边界不一致、未知符号等问题。空表示地图没问题。</summary>
        public List<string> Conflicts = new List<string>();
        public Dictionary<string, Region>[] RegionsByPart;

        public MapCell CellAt(int r, int c)
        {
            return r >= 0 && r < Rows && c >= 0 && c < Cols ? Cells[r, c] : null;
        }

        public MapCell CellAt(Pos p) { return CellAt(p.R, p.C); }

        /// <summary>局部坐标换成全园坐标。</summary>
        public Pos Global(int part, int lr, int lc)
        {
            PartDef p = Parts[part];
            return new Pos(p.OriginR + lr, p.OriginC + lc);
        }

        public static MapData Build(IList<PartDef> parts)
        {
            var m = new MapData();
            m.Parts = new List<PartDef>(parts);
            int rows = 0, cols = 0;
            for (int i = 0; i < m.Parts.Count; i++)
            {
                PartDef p = m.Parts[i];
                p.Index = i;
                p.H = p.Rows.Length;
                p.W = p.Rows[0].Length;
                rows = Math.Max(rows, p.OriginR + p.H);
                cols = Math.Max(cols, p.OriginC + p.W);
            }
            m.Rows = rows;
            m.Cols = cols;
            m.Cells = new MapCell[rows, cols];

            for (int i = 0; i < m.Parts.Count; i++)
            {
                PartDef p = m.Parts[i];
                for (int lr = 0; lr < p.Rows.Length; lr++)
                {
                    string line = p.Rows[lr];
                    for (int lc = 0; lc < line.Length; lc++)
                    {
                        char ch = line[lc];
                        int gr = p.OriginR + lr, gc = p.OriginC + lc;
                        if (!SymbolTable.Has(ch)) m.Conflicts.Add("未知符号 " + ch + " @" + p.Key);
                        MapCell cur = m.Cells[gr, gc];
                        if (cur != null)
                        {
                            if (cur.Sym != ch) m.Conflicts.Add(p.Key + " (" + lr + "," + lc + ") " + ch + " ≠ " + cur.Sym);
                            cur.Parts.Add(i);
                        }
                        else
                        {
                            m.Cells[gr, gc] = new MapCell(ch, i);
                        }
                    }
                }
            }

            m.RegionsByPart = new Dictionary<string, Region>[m.Parts.Count];
            for (int i = 0; i < m.Parts.Count; i++)
            {
                PartDef p = m.Parts[i];
                var dict = new Dictionary<string, Region>();
                foreach (RegionDef d in p.Regions)
                {
                    var rg = new Region { Id = d.Id, Name = d.Name, Landmark = d.Landmark };
                    var local = new List<int[]>();
                    if (d.Cells != null)
                        foreach (int[] q in d.Cells) local.Add(new[] { q[0], q[1] });
                    if (d.Rect != null)
                        for (int r = d.Rect[0]; r <= d.Rect[2]; r++)
                            for (int c = d.Rect[1]; c <= d.Rect[3]; c++)
                                local.Add(new[] { r, c });
                    if (d.Ring != null)
                        for (int r = d.Ring[0] - 1; r <= d.Ring[0] + 1; r++)
                            for (int c = d.Ring[1] - 1; c <= d.Ring[1] + 1; c++)
                                if (r != d.Ring[0] || c != d.Ring[1]) local.Add(new[] { r, c });
                    foreach (int[] q in local)
                    {
                        int gr = p.OriginR + q[0], gc = p.OriginC + q[1];
                        if (m.CellAt(gr, gc) != null) rg.Cells.Add(new Pos(gr, gc));
                    }
                    dict[d.Id] = rg;
                }
                m.RegionsByPart[i] = dict;
            }
            return m;
        }
    }
}
