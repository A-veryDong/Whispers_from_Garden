using System;
using System.Collections.Generic;

namespace Wuyuan.Logic
{
    /// <summary>
    /// v5.2 的关卡数据。目前只有第 1 关（1-1 楼廊小院）；2~5 关的地图和证词等叙事交付后再加。
    /// 数据来源：HTML v5.2 的 data-map.js、data-levels.js，和《第 1 关构建规格》第二节。
    /// 证词文字（See、Think）、序幕、通关对话目前是 HTML 的占位文字，阶段 3 换成叙事定稿。
    /// 判定只看 Tok / Want / K，不看中文文案。
    /// 与 HTML 的差别（已确认）：补了"东廊漏窗""东廊南头"两个地标；张子笑 T7 的站点从 (5,3) 改到石桌凳旁的 (4,3)。
    /// </summary>
    public static class V52Pack
    {
        static Token G(int n) { return Token.Gap(n); }
        static Token I(string k, int n = 0) { return Token.Item(k, n); }
        static Token E() { return Token.End(); }
        static Token Touch(string k) { return Token.Touch(k); }

        static Segment L(string who, int[] at, char look, Token[] tok, string shortText, string see)
        {
            return new Segment { Type = SegType.Line, Who = who, At = at, Look = look, Tok = new List<Token>(tok), Short = shortText, See = see };
        }

        static Segment A(string who, int[] at, string region, string[] want, string see)
        {
            return new Segment { Type = SegType.Area, Who = who, At = at, Region = region, Want = new List<string>(want), Mode = "items", See = see };
        }

        static Segment J(string who, int[] at, int[] anchor, char dir, string k, string aname, string see)
        {
            return new Segment { Type = SegType.Adj, Who = who, At = at, Anchor = anchor, Dir = dir, K = k, AName = aname, See = see };
        }

        static AnswerCell Ans(int r, int c, string kind) { return new AnswerCell(r, c, kind); }

        /// <summary>景点或地标：逐格列出。</summary>
        static RegionDef Spot(string id, string name, bool landmark, params int[][] cells)
        {
            return new RegionDef { Id = id, Name = name, Cells = cells, Landmark = landmark };
        }

        static int[] P(int r, int c) { return new[] { r, c }; }

        static SupplyBatch Batch(int after, string label, params object[] kinds)
        {
            var b = new SupplyBatch { After = after, Label = label };
            for (int i = 0; i < kinds.Length; i += 2) b.Add[(string)kinds[i]] = (int)kinds[i + 1];
            return b;
        }

        public static LevelPack Create()
        {
            var pack = new LevelPack();

            // ---------------- 人物（Id 就是名字） ----------------
            pack.People.Add(new Person { Id = "赵华", Name = "赵华", Color = "#a5683f" });
            pack.People.Add(new Person { Id = "张子笑", Name = "张子笑", Color = "#4b7585" });

            // ---------------- 开场对话（叙事定稿 O3~O8；以后扩充直接往后加，句数不限） ----------------
            // 说话人"周警官""我"（林砚）没有地图小人，不在人物表里。
            pack.Opening.Add(new StoryLine { Speaker = "周警官", Text = "昨晚排练九点多就散了，直到后半夜才有人在树下发现燕先生。现场初步看是自缢，也没留遗书，所里想找你们几位平时跟他熟的聊聊，看他出事前有没有什么反常，好弄清楚人为什么突然想不开。" });
            pack.Opening.Add(new StoryLine { Speaker = "周警官", Text = "不过刚才问了一圈，大家对昨晚院里的情况说法都不太一样。你们这游园戏的置景还没完工，收工后道具组又搬动过几轮，现在现场早变了样，光靠嘴说连当时看见的是人还是景都对不上。" });
            pack.Opening.Add(new StoryLine { Speaker = "我", Text = "我叫林砚，负责跟进园里的空间测绘。老建筑的平面底图和这几天的置景物料单都在我这儿，昨晚排练时我不在内园，正好帮周警官把各院当时的摆设还原到图上，方便大家慢慢想。" });
            pack.Opening.Add(new StoryLine { Speaker = "赵华", Text = "燕对这出戏看得比命都重，我实在想不通他会挑排练刚顺下来的时候寻短见。林师，你想从哪儿查，我配合你。" });
            pack.Opening.Add(new StoryLine { Speaker = "张子笑", Text = "园子里弯弯绕绕的，昨晚试灯又暗，要是不把当时摆的花木石头对清楚，谁看岔了眼都说不定呢。" });
            pack.Opening.Add(new StoryLine { Speaker = "周警官", Text = "那就从昨晚六点半清场准备那会儿说起吧。当时道具组刚去后院吃饭，配角都在化妆间，门禁显示六点四十经过入口楼廊小院的只有赵导和张小姐，你们两位先跟林师对一下那会儿瞧见了什么。" });

            // ---------------- 补给（和 HTML v5.2 的 WY.SUPPLY 一致） ----------------
            pack.Supply.Add(Batch(-1, "开局", "石", 4, "竹", 4, "树", 3, "花", 5, "草", 4));
            pack.Supply.Add(Batch(1, "第二批", "石", 7, "竹", 2, "树", 2, "蕉", 2));
            pack.Supply.Add(Batch(2, "第三批", "花", 6, "笋", 3, "树", 1));
            pack.Supply.Add(Batch(3, "第四批", "矶", 3, "花", 4, "竹", 1, "树", 1));

            // ---------------- 地图：第 1 关 楼廊小院 12×8 ----------------
            pack.Parts.Add(new PartDef
            {
                Key = "P1", Name = "楼廊小院", OriginR = 13, OriginC = 0,
                Rows = new[]
                {
                    "窗窗窗窗窗窗窗窗窗窗窗廊",
                    "楼栏・山山・古・山山・廊",
                    "楼栏・山山・・・山山・漏",
                    "楼廊廊阶路路路路路路路廊",
                    "楼井坛路凳・篁・坛・・漏",
                    "墙・・路・・篁・坛・・廊",
                    "墙・・路路・架・・・・廊",
                    "墙墙墙门墙墙墙墙墙墙墙廊",
                },
                Regions = new List<RegionDef>
                {
                    // 景点（证词的区域判定用；每个景点的空地不超过 8 格）
                    Spot("louxia", "楼下角", false, P(5, 1), P(5, 2), P(6, 1), P(6, 2)),
                    Spot("xishan", "西山脚", false, P(1, 2), P(2, 2)),
                    Spot("liangshan", "两山之间", false, P(1, 5), P(1, 6), P(1, 7), P(2, 5), P(2, 6), P(2, 7)),
                    Spot("dongshan", "东山脚", false, P(1, 10), P(2, 10)),
                    Spot("shizhuo", "石桌凳旁和藤架前", false, P(4, 5), P(5, 4), P(5, 5), P(6, 5)),
                    Spot("zhutan", "竹坛之间", false, P(4, 7), P(5, 7), P(6, 7)),
                    Spot("huatandong", "花坛东", false, P(4, 9), P(4, 10), P(5, 9), P(5, 10), P(6, 8), P(6, 9), P(6, 10)),
                    // 地标（固定物的名字，点名字高亮对应格子）
                    Spot("lm_men", "月洞门", true, P(7, 3)),
                    Spot("lm_zhu", "竹丛", true, P(4, 6), P(5, 6)),
                    Spot("lm_xs", "西山", true, P(1, 3), P(1, 4), P(2, 3), P(2, 4)),
                    Spot("lm_ds", "东山", true, P(1, 8), P(1, 9), P(2, 8), P(2, 9)),
                    Spot("lm_gu", "古木", true, P(1, 6)),
                    Spot("lm_deng", "石桌凳", true, P(4, 4)),
                    Spot("lm_tan", "花坛", true, P(4, 8), P(5, 8)),
                    Spot("lm_jia", "藤架", true, P(6, 6)),
                    Spot("lm_xtan", "小花坛", true, P(4, 2)),
                    Spot("lm_lukou", "路口", true, P(3, 5)),
                    Spot("lm_jie", "台阶", true, P(3, 3)),
                    Spot("lm_jing", "古井", true, P(4, 1)),
                    // v5.2 补：叙事 T2、T3 的站点
                    Spot("lm_loujiu", "东廊漏窗", true, P(4, 11)),
                    Spot("lm_nantou", "东廊南头", true, P(6, 11)),
                },
            });

            // ---------------- 第 1 关 ----------------
            pack.Levels.Add(new Level
            {
                Key = "L1", Part = 0,
                Atoms = new List<string> { "石", "竹", "树", "花", "人" },
                Fresh = new List<string> { "huatai", "qiangjiao" },
                // ---- 叙事定稿（《第1关-叙事交接_回传标注版》）：P1、P2、R1~R5 ----
                Caption = "楼廊小院 · 试灯",
                Intro = "昨晚六点四十，离带妆排练还有五十分钟。南门刚锁上，置景和道具组的人都去后院吃饭了，白天的路灯全关掉，只留廊下几盏暗灯试光。西边压着旧楼，北墙是一排花窗，两座小假山和一棵老树把窄院隔成几截。按理说，这会儿前院应该一个人影都没有。",
                RewardTitle = "第一进核清 · 查厅山前院",
                RewardEmpty = "楼廊小院当时摆上的花木已对清，没有多出来的物料。",
                RewardConfirm = "继续往下查",
                RewardNote = "我在平面图的藤架后方画了个圈。六点四十，道具组已经撤去吃饭，躲在这儿不想被人撞见的，会是谁。",
                RewardCombos = new List<string> { "tingqian", "shudai" },
                People = new List<string> { "赵华", "张子笑" },
                Segs = new List<Segment>
                {
                    // 赵华：只看到影，三段都是线视
                    L("赵华", P(6, 3), 'W', new[] { Touch("竹"), I("人影"), E() }, "南门往西",
                        "六点四十我从月洞门进来，打算去主厅看一下现场的灯光布置。刚进门往西晃了一眼，路边紧挨着是一丛竹，竹子后头居然站着个人影，再往后就是院西头的白墙了。我当时还以为是道具组哪个小工没去吃饭，躲在那儿偷懒。"),
                    L("赵华", P(4, 11), 'W', new[] { G(2), I("坛"), G(1), I("竹"), I("人影"), E() }, "东廊漏窗往西",
                        "灯光急着测光我就没去找他，直接往东廊的方向走了。路过东廊漏窗的时候我正巧往外看了一眼，我记得很清楚……外头隔开一截空地有个花坛，花坛跟后头的竹丛之间也没放东西，结果竹丛背后像是又杵着个人影，再往里黑漆漆的就什么都看不见了。"),
                    L("赵华", P(6, 11), 'W', new[] { G(2), I("花"), G(1), I("架"), I("人影"), E() }, "东廊南头往西",
                        "连着看见两回，我也觉得有点不对劲，退到东廊南头又往西看了一遍。离廊子隔开点距离摆了一处花，跟后头的藤架中间还留着点空当，那个藤架背后居然还藏着个人影，一动不动的，像是听见我脚步声故意躲在那儿等我走，藤架再往后就彻底黑透了。"),
                    // 张子笑：走近看清。路线从东廊进来，一路往西
                    A("张子笑", P(3, 10), "dongshan", new[] { "花台" },
                        "那会儿我刚从东廊拐出来，想趁排练开始前去西楼底下拿我下午落下的烟盒和速写本。走到东山脚我停了一下，廊灯正好照在那边，东山脚那块地上就只摆了一处花台，周围干干净净的，还没堆别的道具。"),
                    J("张子笑", P(3, 5), P(3, 5), 'N', "树", "路口北边",
                        "往西走到两座假山中间的路口，正好迎面碰见赵导往东廊赶。他脸色挺沉的，冲我点了个头就过去了。我在路口停下回头看了他一眼，身旁路口北边紧挨着就是一棵树，枝叶压得低，把廊灯遮了大半。"),
                    A("张子笑", P(5, 3), "louxia", new[] { "墙角竹石" },
                        "我看赵导一边走一边频频往西边瞄，心里有点好奇，干脆多走几步凑到西楼底下的楼下角跟前看了一眼。哪有什么偷懒的道具组，那一小块楼下角里就只摆好了一处墙角竹石，清清冷冷的，连半个人都没有。"),
                    // v5.2 确认：站点从 (5,3) 改到石桌凳旁的 (4,3)
                    J("张子笑", P(4, 3), P(4, 4), 'E', "石", "石桌凳东边",
                        "接着我走到石桌凳旁边拿起烟盒，低头打火点烟的时候顺便看得很清楚，石桌凳东边紧挨着立的，不过是一块还没挪走的湖石。呵呵，不过……夜里灯暗，人心难测，要是心中藏着愧，看块石头也像鬼。"),
                },
                Answer = new List<AnswerCell>
                {
                    Ans(6, 1, "竹"), Ans(5, 1, "石"), Ans(6, 2, "竹"),
                    Ans(4, 5, "石"), Ans(2, 5, "树"),
                    Ans(1, 10, "花"), Ans(2, 10, "花"), Ans(6, 8, "花"),
                    Ans(6, 5, "人"),
                },
                // 通关对话 D1~D7（叙事定稿）。"我"是玩家林砚。关键词标记 [[类型:编号|显示名]] 保持原样
                Story = new List<string>
                {
                    "我：图对上了。北边那两处不是道具组的人，一处是刚摆好的墙角竹石，一处是石桌凳东边的湖石。灯太暗，隔着竹叶看岔了。",
                    "张子笑：我就说吧，[[person:赵华|赵华]]导演这几天盯排练太熬神，看块石头都像有人在偷懒。",
                    "赵华：[[person:张子笑|张子笑]]，北边两处就算我看岔了，南边藤架后头那一处呢。林师刚按物料单摆完，藤架后头那块地可是全空的。",
                    "张子笑：我拿了烟盒就回东廊了，黑灯瞎火的谁往藤架底下钻。不过现在看这张图，那会儿离我几步远的地方真站着个人，想想是有点瘆得慌。",
                    "我：六点四十南门已经锁了。赵导刚进门，张小姐从东廊过来，藤架后面那个人刚好卡在你们中间。他不出声，就是不想让你们看见。",
                    "赵华：这院子往里只有东廊一条路，过去就是[[place:L2|厅山前院]]。那会儿燕时午在厅里对账，刘静也在前院盯着归置花木，他要往里走，肯定得经过那边。",
                    "我：往下查厅山前院吧。请燕时午和刘静过来对一下六点四十那会儿的情况。",
                },
            });

            // 所想 S1~S7：证词成立后气泡里浮现的一行，依次对应上面 7 段证词
            string[] thinks =
            {
                "六点半我就让美术和道具组先去后院吃饭了，把前院腾出来拉暗光，按理说这会儿根本不该有工人留在院里。",
                "这几天院里的景一直在改，我进门习惯先看一眼遮挡会不会挡光，连着看见两处影子，心里难免犯嘀咕。",
                "要不是主厅那边一直催我过去看现场的灯光布置，我当时肯定下廊子去藤架后头看看是谁。",
                "刚摆出来的鲜花沾了夜露，闻着有股冷香。谁能想到排练散了几个钟头，唱戏的人会真挂在了树上。",
                "我和赵导平时也就是客气点个头的交情，他忙着盯他的场子，我找我的东西，谁也没多话。",
                "风吹得竹叶擦着白墙响，隔远了看像戏服袖子，走近了看，终归只是几竿竹子。",
                "前两处都是刚摆上的竹石，可那会儿我低头点烟的时候，总觉得南边藤架底下，真有人在暗处看着我。",
            };
            Level l1 = pack.Levels[0];
            for (int i = 0; i < l1.Segs.Count && i < thinks.Length; i++) l1.Segs[i].Think = thinks[i];

            // 造景之书里的人物、地点札记（N1~N4）
            pack.PersonNotes = NotesData.PersonsV52;
            pack.PlaceNotes = NotesData.PlacesV52;
            // 目前只做了第一关：通关后回到关卡页，后面的章节锁定（不进尾声）
            pack.Partial = true;

            pack.Resolve();
            return pack;
        }
    }
}
