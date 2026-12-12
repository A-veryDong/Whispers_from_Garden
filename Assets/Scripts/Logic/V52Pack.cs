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
                Intro = "你是来核对一桩旧事的外来人。月洞门里是一座窄窄的小院：西边是楼，北边是一排花窗，当中立着两座小山和一棵古木。（开场叙事待补）",
                People = new List<string> { "赵华", "张子笑" },
                Segs = new List<Segment>
                {
                    // 赵华：只看到影，三段都是线视
                    L("赵华", P(6, 3), 'W', new[] { Touch("竹"), I("人影"), E() }, "南门往西",
                        "（南门，往西）紧挨着路是一丛竹；隔着竹子还有一个人影；再往后是墙。"),
                    L("赵华", P(4, 11), 'W', new[] { G(2), I("坛"), G(1), I("竹"), I("人影"), E() }, "东廊漏窗往西",
                        "（东廊漏窗，往西）空两步是花坛；再空一步是竹丛；隔着竹丛，又有一个人影；再往后看不见别的。"),
                    L("赵华", P(6, 11), 'W', new[] { G(2), I("花"), G(1), I("架"), I("人影"), E() }, "东廊南头往西",
                        "（东廊南头，往西）空两步是一处花；再空一步是藤架；隔着藤架，还有一个人影；再往后看不见别的。"),
                    // 张子笑：走近看清。路线从东廊进来，一路往西
                    A("张子笑", P(3, 10), "dongshan", new[] { "花台" },
                        "（东廊进来，东山脚边）东山脚只有一处花台，没有别的。"),
                    J("张子笑", P(3, 5), P(3, 5), 'N', "树", "路口北边",
                        "（路口）路口北边紧挨着一棵树。"),
                    A("张子笑", P(5, 3), "louxia", new[] { "墙角竹石" },
                        "（楼下角边，走近看清）楼下角只有一处墙角竹石，没有别的。"),
                    // v5.2 确认：站点从 (5,3) 改到石桌凳旁的 (4,3)
                    J("张子笑", P(4, 3), P(4, 4), 'E', "石", "石桌凳东边",
                        "（石桌凳边，走近看清）石桌凳东边紧挨着的是一块石。"),
                },
                Answer = new List<AnswerCell>
                {
                    Ans(6, 1, "竹"), Ans(5, 1, "石"), Ans(6, 2, "竹"),
                    Ans(4, 5, "石"), Ans(2, 5, "树"),
                    Ans(1, 10, "花"), Ans(2, 10, "花"), Ans(6, 8, "花"),
                    Ans(6, 5, "人"),
                },
                Story = new List<string>
                {
                    "赵华：那天夜里我从月洞门进来，园子里很静。（叙事待补）",
                    "张子笑：赵导看见的人影，有两个是竹子和石头。藤架后面那个，我没敢走近。（叙事待补）",
                    "赵华：东廊那头是[[place:L2|厅山前院]]，燕时午那时候应该在那边。（叙事待补）",
                },
            });

            pack.Resolve();
            return pack;
        }
    }
}
