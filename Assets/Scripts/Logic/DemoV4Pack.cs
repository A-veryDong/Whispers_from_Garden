using System;
using System.Collections.Generic;

namespace Wuyuan.Logic
{
    /// <summary>
    /// demo v4 的五关数据（地图、人物、证词、答案、补给）。
    /// 用作核对移植是否正确的基准；关卡重新设计之后，改用新的 JSON 数据包。
    /// </summary>
    public static class DemoV4Pack
    {
        static Token G(int n) { return Token.Gap(n); }
        static Token I(string k, int n = 0) { return Token.Item(k, n); }
        static Token E() { return Token.End(); }

        /// <summary>线视</summary>
        static Segment L(string who, int[] at, char look, Token[] tok, string shortText, string see, bool elev = false)
        {
            return new Segment { Type = SegType.Line, Who = who, At = at, Look = look, Tok = new List<Token>(tok), Short = shortText, See = see, Elev = elev };
        }

        /// <summary>区域</summary>
        static Segment A(string who, int[] at, string region, string[] want, string see, string mode = "items", int[] scope = null)
        {
            return new Segment { Type = SegType.Area, Who = who, At = at, Region = region, Want = new List<string>(want), Mode = mode, Scope = scope, See = see };
        }

        /// <summary>相对底图：anchor 那一格朝 dir 紧挨着的一格是 k（"空" 表示空着）</summary>
        static Segment J(string who, int[] at, int[] anchor, char dir, string k, string aname, string see)
        {
            return new Segment { Type = SegType.Adj, Who = who, At = at, Anchor = anchor, Dir = dir, K = k, AName = aname, See = see };
        }

        static AnswerCell Ans(int r, int c, string kind) { return new AnswerCell(r, c, kind); }

        static RegionDef Rect(string id, string name, int r0, int c0, int r1, int c1)
        {
            return new RegionDef { Id = id, Name = name, Rect = new[] { r0, c0, r1, c1 } };
        }

        static RegionDef Ring(string id, string name, int r, int c)
        {
            return new RegionDef { Id = id, Name = name, Ring = new[] { r, c } };
        }

        static SupplyBatch Batch(int after, string label, params object[] kinds)
        {
            var b = new SupplyBatch { After = after, Label = label };
            for (int i = 0; i < kinds.Length; i += 2) b.Add[(string)kinds[i]] = (int)kinds[i + 1];
            return b;
        }

        public static LevelPack Create()
        {
            var pack = new LevelPack();

            // ---------------- 人物 ----------------
            pack.People.Add(new Person { Id = "P1", Name = "P1", Color = "#a5683f" });
            pack.People.Add(new Person { Id = "P2", Name = "P2", Color = "#4b7585" });
            pack.People.Add(new Person { Id = "P3", Name = "P3", Color = "#7a5a8a" });
            pack.People.Add(new Person { Id = "P4", Name = "P4", Color = "#5f7d48" });
            pack.People.Add(new Person { Id = "P5", Name = "P5", Color = "#b0634a" });

            // ---------------- 开场对话（占位） ----------------
            pack.Opening.Add(new StoryLine { Speaker = "P1", Text = "（过场动画占位）那一夜，园子里起了很大的雾。" });
            pack.Opening.Add(new StoryLine { Speaker = "P2", Text = "（过场动画占位）我们五个人，都在园里。" });
            pack.Opening.Add(new StoryLine { Speaker = "P1", Text = "（过场动画占位）现在，把看见的东西，一件一件摆回去。" });

            // ---------------- 补给 ----------------
            pack.Supply.Add(Batch(-1, "开局", "石", 3, "竹", 5, "树", 3, "花", 4, "草", 5));
            pack.Supply.Add(Batch(1, "第二批", "石", 7, "竹", 3, "树", 2, "蕉", 2));
            pack.Supply.Add(Batch(2, "第三批", "花", 4, "笋", 3, "树", 1));
            pack.Supply.Add(Batch(3, "第四批", "矶", 3, "花", 4, "竹", 2, "树", 1));

            // ---------------- 地图 ----------------
            pack.Parts.Add(new PartDef
            {
                Key = "P1", Name = "楼廊小院", OriginR = 11, OriginC = 0,
                Rows = new[]
                {
                    "墙墙墙墙墙墙墙墙墙廊",
                    "楼・・・古・・・・廊",
                    "楼・・・・・・・・漏",
                    "楼廊廊路路路路路路廊",
                    "楼・・路・・・・・漏",
                    "墙・・路・・篁・・廊",
                    "墙・・路・・・・・廊",
                    "墙墙墙门墙墙墙墙墙廊",
                },
                Regions = new List<RegionDef>
                {
                    Rect("louqian", "楼前", 1, 1, 2, 8),
                    Rect("louxia", "楼下小院", 4, 1, 6, 2),
                    Rect("zhucong", "竹丛小院", 4, 4, 6, 8),
                },
            });
            pack.Parts.Add(new PartDef
            {
                Key = "P2", Name = "厅山前院", OriginR = 11, OriginC = 9,
                Rows = new[]
                {
                    "廊厅厅厅厅厅厅厅墙墙廊",
                    "廊台台台台台台台路路廊",
                    "漏路・・・・・・・・漏",
                    "廊路・・古・・・・・廊",
                    "漏路・・・・・・・・门",
                    "廊路・・・・・磊・・廊",
                    "廊路・・・・・・・・廊",
                    "廊路路路路路路路路路廊",
                },
                Regions = new List<RegionDef>
                {
                    Rect("tingqian", "厅前", 2, 2, 3, 9),
                    Rect("nanbian", "庭院南边", 5, 2, 6, 9),
                },
            });
            pack.Parts.Add(new PartDef
            {
                Key = "P3", Name = "石林小院", OriginR = 11, OriginC = 19,
                Rows = new[]
                {
                    "廊墙墙墙墙墙墙墙山山",
                    "廊・・窗・・轩轩・山",
                    "漏・・墙・峰・・山山",
                    "廊・・窗・・・・・山",
                    "门路路门路路路路路洞",
                    "廊・・墙・・篁・・山",
                    "廊・・窗・・・・山山",
                    "廊墙墙墙墙墙墙墙墙山",
                },
                Regions = new List<RegionDef>
                {
                    Rect("xibei", "西北小院", 1, 1, 3, 2),
                    Rect("xinan", "西南小院", 5, 1, 6, 2),
                    Rect("yifeng", "揖峰轩前", 1, 4, 3, 8),
                    Rect("qiaobi", "峭壁下", 6, 4, 6, 7),
                },
            });
            pack.Parts.Add(new PartDef
            {
                Key = "P4", Name = "鸳鸯厅两院", OriginR = 8, OriginC = 28,
                Rows = new[]
                {
                    "山水水水水桥水水水水水墙",
                    "山・・・・路・・古・・墙",
                    "山山・・・路・・・・・墙",
                    "山・・・・路・・・・・墙",
                    "山台台台台台台台台台台墙",
                    "山厅厅厅厅厅厅厅厅厅厅墙",
                    "山台台台台台台台台台台墙",
                    "洞路・・・・・・・・・墙",
                    "山路・・・磊・・・・・墙",
                    "山山・・・・・・・・・墙",
                    "山墙墙墙墙墙墙墙墙墙墙墙",
                },
                Regions = new List<RegionDef>
                {
                    Rect("beiyuan", "北院", 1, 1, 3, 10),
                    Rect("nanyuan", "南院", 7, 2, 9, 10),
                    Rect("nanqiang", "南墙根", 9, 2, 9, 10),
                },
            });
            pack.Parts.Add(new PartDef
            {
                Key = "P5", Name = "冠云峰池", OriginR = 0, OriginC = 28,
                Rows = new[]
                {
                    "墙楼楼楼楼楼楼楼楼楼楼墙",
                    "山・・・・路・・・・廊墙",
                    "山・・・・路・・・・廊墙",
                    "山・峰・・路・・・・亭墙",
                    "山・・・・路・峰・・廊墙",
                    "山・・・・路・・・・廊墙",
                    "山・・・・路・・・・廊墙",
                    "山・・水湾路湾水・・廊墙",
                    "山水水水水桥水水水水水墙",
                },
                Regions = new List<RegionDef>
                {
                    Rect("beian", "浣云沼北岸", 7, 1, 7, 9),
                    Ring("ruiyun", "瑞云峰四周", 3, 2),
                    Ring("guanyun", "冠云峰四周", 4, 7),
                },
            });

            // ---------------- 关卡 ----------------
            pack.Levels.Add(new Level
            {
                Key = "L1", Part = 0,
                Atoms = new List<string> { "石", "竹", "树", "花" },
                Fresh = new List<string> { "huatai", "qiangjiao" },
                Intro = "入口进来的小院，西边是楼，东边一条楼廊。（开场叙事待补）",
                People = new List<string> { "P1", "P2" },
                Segs = new List<Segment>
                {
                    L("P1", new[] { 3, 1 }, 'S', new[] { G(1), I("竹"), I("人影"), E() }, "楼下廊里往南", "楼下廊里往南看：空一步，一丛竹；隔着竹子，后面一个人影。再往后就是墙。"),
                    A("P1", new[] { 3, 2 }, "louxia", new[] { "墙角竹石" }, "低头看楼下小院：三个围成一簇的墙角竹石，没有别的。"),
                    L("P1", new[] { 2, 9 }, 'W', new[] { G(1), I("花", 2), E() }, "漏窗边往西", "站在楼廊的漏窗边往西看：空一步，一溜两格花；再往后什么也没有，一直望到楼下。"),
                    J("P2", new[] { 6, 3 }, new[] { 5, 6 }, 'S', "人影", "竹丛南边", "从入口进来往东看：那丛竹南边紧挨着一个人影。"),
                    J("P2", new[] { 5, 3 }, new[] { 5, 6 }, 'E', "树", "竹丛东边", "再往前走一步：竹丛东边紧挨着一棵树。"),
                    A("P2", new[] { 4, 3 }, "zhucong", new[] { "树", "人影" }, "竹丛小院里：一棵树、一个人影，没有别的（那丛竹本来就在，不算）。"),
                },
                Answer = new List<AnswerCell> { Ans(5, 1, "竹"), Ans(6, 1, "竹"), Ans(6, 2, "石"), Ans(2, 6, "花"), Ans(2, 7, "花"), Ans(5, 7, "树"), Ans(6, 6, "竹") },
                Story = new List<string>
                {
                    "P1：那天夜里，我是从楼下的廊里进来的。（叙事待补）",
                    "P2：我在入口站了一会儿，后来沿着楼廊往北去了。（叙事待补）",
                    "P1：楼廊那头是[[place:L2|厅山前院]]。听说[[person:P3|P3]]那时候也在那边。（叙事待补）",
                },
            });

            pack.Levels.Add(new Level
            {
                Key = "L2", Part = 1,
                Atoms = new List<string> { "石", "竹", "树", "花", "草" },
                Fresh = new List<string> { "tingqian", "shudai" },
                Intro = "走过楼廊，眼前是一座大厅和厅前开阔的庭院。（开场叙事待补）",
                People = new List<string> { "P2", "P3" },
                Segs = new List<Segment>
                {
                    L("P2", new[] { 0, 5 }, 'S', new[] { G(1), I("花"), E() }, "厅里往南", "坐在厅里往南看：出了平台，一处花；再往后什么也没有。"),
                    A("P2", new[] { 0, 6 }, "tingqian", new[] { "厅前山台", "阶前书带" }, "厅前两行地上：一处厅前山台、一溜阶前书带，没有别的。"),
                    J("P2", new[] { 1, 4 }, new[] { 3, 4 }, 'N', "草", "古树北边", "走到平台上：古树北边紧挨着书带草。"),
                    A("P3", new[] { 7, 3 }, "nanbian", new[] { "树", "竹" }, "沿南边的路走：庭院南边两行里，一棵树、一丛竹，没有别的。"),
                    J("P3", new[] { 7, 7 }, new[] { 5, 7 }, 'E', "竹", "湖石东边", "湖石东边紧挨着一丛竹。"),
                    L("P3", new[] { 7, 2 }, 'N', new[] { I("树"), E() }, "南边路上往北", "回到西头往北看：近处就是一棵树，挡住了身后一切。"),
                },
                Answer = new List<AnswerCell> { Ans(2, 5, "花"), Ans(2, 6, "花"), Ans(3, 6, "石"), Ans(3, 7, "石"), Ans(2, 2, "草"), Ans(2, 3, "草"), Ans(2, 4, "草"), Ans(6, 2, "树"), Ans(5, 8, "竹") },
                Story = new List<string>
                {
                    "P3：我从楼廊过来，一路沿着庭院走。（叙事待补）",
                    "P2：厅里那时候还有别人。我记得[[person:P4|P4]]提过[[task:t1|一件要找的东西]]。（叙事待补）",
                    "P3：后来我穿过洞门，去了[[place:L3|石林小院]]。廊边的柴房里还堆着[[item:s1|一批石料和花木]]。（叙事待补）",
                },
            });

            pack.Levels.Add(new Level
            {
                Key = "L3", Part = 2,
                Atoms = new List<string> { "石", "竹", "树", "花", "草", "蕉" },
                Fresh = new List<string> { "qiaobi", "chuangqian" },
                Intro = "一条廊穿过几个小院，院与院之间是开漏窗的隔墙；东边是大假山。（开场叙事待补）",
                People = new List<string> { "P1", "P3", "P4" },
                Segs = new List<Segment>
                {
                    A("P1", new[] { 2, 0 }, "xibei", new[] { "墙角竹石", "窗前芭蕉" }, "透过廊上的漏窗望进西北小院：一处墙角竹石、一处窗前芭蕉，没有别的。"),
                    J("P1", new[] { 4, 1 }, new[] { 4, 1 }, 'S', "蕉", "洞门里路南边", "进了洞门：路南边紧挨着一株芭蕉。"),
                    L("P1", new[] { 4, 2 }, 'N', new[] { I("蕉"), E() }, "路上往北", "往东一步，往北看：近处一株芭蕉，挡住了身后。"),
                    A("P3", new[] { 5, 0 }, "xinan", new[] { "蕉", "人影" }, "廊下往东看西南小院：一株芭蕉、一个人影，没有别的。"),
                    L("P3", new[] { 6, 0 }, 'E', new[] { G(1), I("人影") }, "廊南头往东", "廊的南头往东看：空一步，一个人影。"),
                    A("P4", new[] { 4, 5 }, "qiaobi", new[] { "峭壁山" }, "过了第二道洞门往南看：贴着南墙那一长条，只有一座峭壁山。"),
                    J("P4", new[] { 4, 6 }, new[] { 5, 6 }, 'S', "树", "竹丛南边", "竹丛南边紧挨着一棵树。"),
                    J("P4", new[] { 4, 8 }, new[] { 4, 8 }, 'N', "树", "石洞前路北边", "走到石洞口：路北边紧挨着一棵树。"),
                },
                Answer = new List<AnswerCell> { Ans(1, 2, "竹"), Ans(1, 1, "竹"), Ans(2, 2, "石"), Ans(3, 2, "蕉"), Ans(5, 1, "蕉"), Ans(6, 2, "竹"), Ans(6, 4, "石"), Ans(6, 5, "石"), Ans(6, 6, "树"), Ans(3, 8, "树") },
                Story = new List<string>
                {
                    "P4：我在小院里来回走了两趟。（叙事待补）",
                    "P1：石洞那边就是[[place:L4|鸳鸯厅两院]]。[[person:P5|P5]]那时候应该在厅里。（叙事待补）",
                    "P3：揖峰轩后面还放着[[item:s2|一些花木和几根石笋]]。（叙事待补）",
                },
            });

            pack.Levels.Add(new Level
            {
                Key = "L4", Part = 3,
                Atoms = new List<string> { "石", "竹", "树", "花", "草", "蕉", "笋" },
                Fresh = new List<string> { "sunhua" },
                Intro = "穿过假山里的石洞，是一座分前后两半的大厅，南北各有一个院子，北院临着浣云沼。（开场叙事待补）",
                People = new List<string> { "P2", "P4", "P5" },
                Segs = new List<Segment>
                {
                    A("P4", new[] { 7, 1 }, "nanyuan", new[] { "峭壁山", "厅前山台" }, "从石洞进来，南院里：一座峭壁山、一处厅前山台，没有别的。"),
                    J("P4", new[] { 7, 4 }, new[] { 8, 5 }, 'E', "花", "湖石东边", "湖石东边紧挨着一处花。"),
                    L("P4", new[] { 5, 9 }, 'S', new[] { G(3), I("树"), E() }, "厅里往南", "进了厅往南看：空三步，一棵树。"),
                    A("P2", new[] { 5, 3 }, "beiyuan", new[] { "石笋花台", "厅前山台" }, "坐在厅里往北望，北院里：一处厅前山台、一处石笋花台，没有别的。"),
                    L("P2", new[] { 5, 2 }, 'N', new[] { G(1), I("花"), I("笋"), E() }, "厅里往北", "挪到西头往北看：空一步，一处花；花后一根石笋；隔着石笋，后面什么也看不见。"),
                    A("P5", new[] { 6, 10 }, "nanqiang", new[] { "人影", "人影", "高影" }, "隔着南院望南墙根那一排：两个人影、一个高影。", "atoms", new[] { 2, 3 }),
                    A("P5", new[] { 3, 5 }, "beiyuan", new[] { "高影" }, "穿过厅到北院：院里高的东西只有一个（古树本来就在，不算）。", "atoms", new[] { 3 }),
                },
                Answer = new List<AnswerCell> { Ans(2, 2, "笋"), Ans(2, 3, "石"), Ans(2, 4, "石"), Ans(3, 2, "花"), Ans(3, 3, "花"), Ans(8, 6, "花"), Ans(8, 7, "花"), Ans(9, 7, "石"), Ans(9, 8, "石"), Ans(9, 9, "树") },
                Story = new List<string>
                {
                    "P5：我在厅里坐了很久。（叙事待补）",
                    "P2：[[task:t1|那件东西]]后来找到了。（叙事待补）",
                    "P4：过了桥就是[[place:L5|冠云峰池]]。岸边还堆着[[item:s3|几块石矶]]。（叙事待补）",
                },
            });

            pack.Levels.Add(new Level
            {
                Key = "L5", Part = 4,
                Atoms = new List<string> { "石", "竹", "树", "花", "草", "蕉", "笋", "矶" },
                Fresh = new List<string> { "shiji" },
                Intro = "过桥向北，楼前立着两块石峰，西边是大假山的北段。可以登上冠云楼往下看。（开场叙事待补）",
                People = new List<string> { "P1", "P2", "P5" },
                Segs = new List<Segment>
                {
                    A("P1", new[] { 8, 5 }, "beian", new[] { "石矶" }, "站在桥上看北岸一带：只有一处石矶，没有别的。"),
                    J("P1", new[] { 7, 5 }, new[] { 7, 5 }, 'W', "矶", "桥头西边", "桥头西边紧挨着一块石矶。"),
                    A("P1", new[] { 4, 5 }, "ruiyun", new[] { "花台" }, "往北走，看瑞云峰四周：只有一处花台。"),
                    J("P2", new[] { 3, 5 }, new[] { 3, 2 }, 'E', "花", "瑞云峰东边", "瑞云峰东边紧挨着一处花。"),
                    L("P2", new[] { 0, 3 }, 'S', new[] { G(2), I("花", 2), G(2), I("矶"), I("水"), G(1), I("石"), I("花"), E() }, "登楼往南俯视",
                        "登上冠云楼往南俯视：空两步，一溜两格花；再空两步，一块石矶，矶外是水；过了水，空一步，一块石，石后一处花。", true),
                    J("P2", new[] { 5, 5 }, new[] { 4, 7 }, 'S', "竹", "冠云峰南边", "下楼走到冠云峰前：峰南边紧挨着一丛竹。"),
                    J("P5", new[] { 4, 5 }, new[] { 4, 7 }, 'E', "笋", "冠云峰东边", "冠云峰东边紧挨着一根石笋。"),
                    A("P5", new[] { 6, 5 }, "guanyun", new[] { "竹", "笋" }, "冠云峰四周：一丛竹、一根石笋，没有别的。"),
                    L("P5", new[] { 0, 8 }, 'S', new[] { G(1), I("树"), E() }, "登楼东头俯视", "登上冠云楼东头往南俯视：空一步，一棵树。", true),
                },
                Answer = new List<AnswerCell> { Ans(7, 3, "矶"), Ans(7, 4, "矶"), Ans(3, 3, "花"), Ans(4, 3, "花"), Ans(5, 7, "竹"), Ans(4, 8, "笋"), Ans(2, 8, "树") },
                Story = new List<string>
                {
                    "P1：最后我们都到了冠云峰下。（叙事待补）",
                    "P2：从楼上望下去，整座园子都看得见。（叙事待补）",
                    "P5：那一夜的事，就是这样。（叙事待补）",
                },
            });

            pack.Resolve();
            return pack;
        }
    }
}
