using System;
using System.Collections.Generic;

namespace Wuyuan.Logic
{
    /// <summary>
    /// v5.2 level data. Only level 1 (1-1 Gallery Courtyard) so far; levels 2~5 follow when the narrative delivers them.
    /// Source: the HTML v5.2 data-map.js / data-levels.js and the Level 1 build spec, section 2.
    /// All player-facing text is the English final from the narrative handoff (English annotated edition).
    /// Internal ids (person Id "赵华", "张子笑", place ids, token strings) stay as in the Chinese data; judging only looks at Tok / Want / K, never at the text.
    /// Differences from the HTML (confirmed): added two landmarks (East Lattice Window, South End of the East Corridor);
    /// Zhang Zixiao's T7 station moved from (5,3) to (4,3), beside the Stone Table.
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

        /// <summary>A spot or landmark, listed cell by cell.</summary>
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

            // ---------------- People (Id stays the Chinese key; Name is what the player sees) ----------------
            pack.People.Add(new Person { Id = "赵华", Name = "Zhao Hua", Color = "#a5683f" });
            pack.People.Add(new Person { Id = "张子笑", Name = "Zhang Zixiao", Color = "#4b7585" });

            // ---------------- Opening dialogue (O3~O8; append more lines at the end, any count) ----------------
            // "Officer Zhou" and "Me" (Lin Yan) have no map token, so they are not in the people table.
            pack.Opening.Add(new StoryLine { Speaker = "Officer Zhou", Text = "Rehearsal wrapped a little after nine last night, and Mr. Yan wasn't found under that tree until well past midnight. Preliminary findings point to suicide, with no note left behind. The station asked me to talk with those of you who knew him best, to see if anything seemed off beforehand and understand why he'd suddenly do this." });
            pack.Opening.Add(new StoryLine { Speaker = "Officer Zhou", Text = "The trouble is, after asking around just now, nobody's account of the garden quite lines up. Your live-garden staging wasn't finished yet, and the prop crew moved things around again after wrap. With the grounds looking completely different today, words alone won't tell us whether someone saw a person or a prop." });
            pack.Opening.Add(new StoryLine { Speaker = "Me", Text = "I'm Lin Yan. I've been handling the spatial survey for the garden. I have the architectural base plan and this week's staging manifest right here, and I wasn't inside the inner grounds during rehearsal. I can put each courtyard's layout back onto the map for Officer Zhou while you talk it through." });
            pack.Opening.Add(new StoryLine { Speaker = "Zhao Hua", Text = "This production meant more to Yan than his own life. I still can't buy that he'd kill himself right after we finally ran a clean rehearsal. Tell me where you want to start, Lin. I'll cooperate." });
            pack.Opening.Add(new StoryLine { Speaker = "Zhang Zixiao", Text = "These paths twist back on themselves at every turn, and the test lamps were terribly dim last night. Until we sort out where the stones and shrubs actually stood, there's no telling whose eyes were playing tricks." });
            pack.Opening.Add(new StoryLine { Speaker = "Officer Zhou", Text = "Let's start at six-thirty, right after the grounds were cleared for prep. The prop crew had just gone to the back canteen for dinner and the supporting cast was in makeup. Gate logs show only Director Zhao and Ms. Zhang crossed the entrance Gallery Courtyard around six-forty. You two go first with Lin." });

            // ---------------- Supply (same as the HTML v5.2 WY.SUPPLY) ----------------
            pack.Supply.Add(Batch(-1, "Start", "石", 4, "竹", 4, "树", 3, "花", 5, "草", 4));
            pack.Supply.Add(Batch(1, "Batch 2", "石", 7, "竹", 2, "树", 2, "蕉", 2));
            pack.Supply.Add(Batch(2, "Batch 3", "花", 6, "笋", 3, "树", 1));
            pack.Supply.Add(Batch(3, "Batch 4", "矶", 3, "花", 4, "竹", 1, "树", 1));

            // ---------------- Map: level 1 Gallery Courtyard 12x8 ----------------
            pack.Parts.Add(new PartDef
            {
                Key = "P1", Name = "Gallery Courtyard", OriginR = 13, OriginC = 0,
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
                    // Spots (used for area testimonies; each spot has at most 8 open cells)
                    Spot("louxia", "West Wing Corner", false, P(5, 1), P(5, 2), P(6, 1), P(6, 2)),
                    Spot("xishan", "West Rockery Base", false, P(1, 2), P(2, 2)),
                    Spot("liangshan", "Between the Rockeries", false, P(1, 5), P(1, 6), P(1, 7), P(2, 5), P(2, 6), P(2, 7)),
                    Spot("dongshan", "East Rockery Base", false, P(1, 10), P(2, 10)),
                    Spot("shizhuo", "Stone Table & Trellis Area", false, P(4, 5), P(5, 4), P(5, 5), P(6, 5)),
                    Spot("zhutan", "Between the Bamboo", false, P(4, 7), P(5, 7), P(6, 7)),
                    Spot("huatandong", "East of the Planter", false, P(4, 9), P(4, 10), P(5, 9), P(5, 10), P(6, 8), P(6, 9), P(6, 10)),
                    // Landmarks (names of fixed objects; clicking a name highlights its cells)
                    Spot("lm_men", "Moon Gate", true, P(7, 3)),
                    Spot("lm_zhu", "Bamboo Grove", true, P(4, 6), P(5, 6)),
                    Spot("lm_xs", "West Rockery", true, P(1, 3), P(1, 4), P(2, 3), P(2, 4)),
                    Spot("lm_ds", "East Rockery", true, P(1, 8), P(1, 9), P(2, 8), P(2, 9)),
                    Spot("lm_gu", "Old Tree", true, P(1, 6)),
                    Spot("lm_deng", "Stone Table", true, P(4, 4)),
                    Spot("lm_tan", "Stone Planter", true, P(4, 8), P(5, 8)),
                    Spot("lm_jia", "Vine Trellis", true, P(6, 6)),
                    Spot("lm_xtan", "Small Planter", true, P(4, 2)),
                    Spot("lm_lukou", "Path Crossing", true, P(3, 5)),
                    Spot("lm_jie", "Steps", true, P(3, 3)),
                    Spot("lm_jing", "Old Well", true, P(4, 1)),
                    // v5.2 additions: stations for narrative T2, T3
                    Spot("lm_loujiu", "East Lattice Window", true, P(4, 11)),
                    Spot("lm_nantou", "South End of the East Corridor", true, P(6, 11)),
                },
            });

            // ---------------- Level 1 ----------------
            pack.Levels.Add(new Level
            {
                Key = "L1", Part = 0,
                Atoms = new List<string> { "石", "竹", "树", "花", "人" },
                Fresh = new List<string> { "huatai", "qiangjiao" },
                // ---- Narrative final: P1, P2, R1~R5 ----
                Caption = "Gallery Courtyard · Light Check",
                Intro = "Six-forty last night, fifty minutes before dress rehearsal. The south gate had just been locked, and the staging and prop crews were off having dinner in the back courtyard. All daytime path lights were shut off, leaving only a few dim corridor lanterns for the lighting test. An old wing presses in from the west, a row of lattice windows lines the north wall, and two small rockeries with an old tree carve the narrow yard into pockets of shadow. By rights, not a soul should have been out here.",
                RewardTitle = "First Scene Cleared · Next: Five-Peak Forecourt",
                RewardEmpty = "All plantings placed in the Gallery Courtyard are accounted for. No surplus materials remain.",
                RewardConfirm = "Continue Inquiry",
                RewardNote = "I drew a circle behind the vine trellis on the base plan. At six-forty, with the prop crew already off to dinner, who was hiding back here hoping not to be seen?",
                RewardCombos = new List<string> { "tingqian", "shudai" },
                TipKind = "竹",
                People = new List<string> { "赵华", "张子笑" },
                Segs = new List<Segment>
                {
                    // Zhao Hua: sees only shadows, all three are line-of-sight testimonies
                    L("赵华", P(6, 3), 'W', new[] { Touch("竹"), I("人影"), E() }, "South Gate",
                        "I came through the Moon Gate at six-forty, heading for the main hall to check the on-site lighting setup. Just inside the threshold I glanced west. Right beside the path stood a clump of bamboo, with a figure standing behind the bamboo, and the white west wall beyond that. At the time, I figured some kid on the prop crew had skipped dinner to slack off back there."),
                    L("赵华", P(4, 11), 'W', new[] { G(2), I("坛"), G(1), I("竹"), I("人影"), E() }, "East Window",
                        "Lighting was rushing the level check, so I didn't go after him, just headed straight toward the East Corridor. Passing the East Lattice Window, I happened to look out. I remember it clearly... across an open stretch of ground sat a Stone Planter, with nothing placed between that planter and the Bamboo Grove behind it, yet behind the bamboo stood what looked like another figure. Past that, it was pitch black, nothing visible at all."),
                    L("赵华", P(6, 11), 'W', new[] { G(2), I("花"), G(1), I("架"), I("人影"), E() }, "East Corridor S.",
                        "Seeing that twice in a row felt off, so I stepped back to the South End of the East Corridor for another look west. Set a short distance out from the corridor were some flowers, with a bit of open space left before the Vine Trellis, and tucked behind that Vine Trellis was yet another figure. Dead still, as if they'd heard my footsteps and ducked back there waiting for me to pass. Beyond the trellis, everything disappeared into the dark."),
                    // Zhang Zixiao: walks up close and sees clearly. Her route comes in from the East Corridor and heads west
                    A("张子笑", P(3, 10), "dongshan", new[] { "花台" },
                        "I had just turned out of the East Corridor, hoping to slip over beneath the west wing before rehearsal started to fetch the cigarette case and sketchbook I'd left there that afternoon. I paused at the East Rockery Base where the corridor lantern fell across the ground. All that stood on the East Rockery Base was a single Flower Stand. The rest of the ground was bare, no other props stacked around yet."),
                    J("张子笑", P(3, 5), P(3, 5), 'N', "树", "N of Path Crossing",
                        "Walking west to the Path Crossing between the two rockeries, I ran straight into Director Zhao hurrying toward the East Corridor. He looked rather grim, gave me a brief nod, and brushed past. I paused at the Path Crossing to glance back after him. Right beside the north edge of the Path Crossing stood a tree, its low branches swallowing most of the lantern light."),
                    A("张子笑", P(5, 3), "louxia", new[] { "墙角竹石" },
                        "Noticing how often Director Zhao kept darting glances to the west piqued my curiosity, so I took a few extra steps right up to the West Wing Corner beneath the building for a closer look. There wasn't any slacking prop hand at all. Tucked into that little West Wing Corner was nothing more than a Corner Bamboo & Stone, quiet and chill, not half a soul in sight."),
                    // v5.2 confirmed: station moved from (5,3) to (4,3), beside the Stone Table
                    J("张子笑", P(4, 3), P(4, 4), 'E', "石", "E of Stone Table",
                        "Then I walked over to the Stone Table to pick up my cigarette case. Cupping my lighter to catch a flame, I had a clear look down: right beside the east edge of the Stone Table stood nothing more than an unmoved garden stone. Heh. Though... when the lamps burn low and there's guilt in your bones, you start seeing ghosts in cold stones."),
                },
                Answer = new List<AnswerCell>
                {
                    Ans(6, 1, "竹"), Ans(5, 1, "石"), Ans(6, 2, "竹"),
                    Ans(4, 5, "石"), Ans(2, 5, "树"),
                    Ans(1, 10, "花"), Ans(2, 10, "花"), Ans(6, 8, "花"),
                    Ans(6, 5, "人"),
                },
                // Clearance dialogue D1~D7. "Me" is the player, Lin Yan. Keyword tags [[type:id|display]] keep the Chinese id before the bar
                Story = new List<string>
                {
                    "Me: The plan lines up. Those two shapes to the north weren't prop crew. One was the newly set Corner Bamboo & Stone, and the other was the garden stone east of the Stone Table. Dim lamps and bamboo leaves played a trick on the eye.",
                    "Zhang Zixiao: Just as I thought. [[person:赵华|Director Zhao]] has been losing so much sleep over rehearsals that even a rock looks like a slacking stagehand.",
                    "Zhao Hua: [[person:张子笑|Zhang Zixiao]], even if my eyes slipped on the northern two, what about the one south behind the Vine Trellis? Lin just laid out everything on the manifest, and the ground behind that trellis is completely empty.",
                    "Zhang Zixiao: I picked up my cigarette case and went straight back to the East Corridor. Who goes poking under dead vines in the dark? Looking at this plan now, though, realizing someone was standing a few paces away from me... it does send a chill up the spine.",
                    "Me: The south gate was already locked at six-forty. With Director Zhao coming through the gate and Ms. Zhang stepping down from the corridor, whoever stood behind the trellis was caught right between you. Staying quiet meant they didn't want either of you spotting them.",
                    "Zhao Hua: The East Corridor is the only way deeper into the garden from here, leading straight into the [[place:L2|Five-Peak Forecourt]]. Yan Shiwu was in the hall going over accounts then, and Liu Jing was out front sorting the plants. If that person moved inward, they had to pass that way.",
                    "Me: Let's move on to the Five-Peak Forecourt, then. Ask Yan Shiwu and Liu Jing to come go over what they saw around six-forty.",
                },
            });

            // Inner thoughts S1~S7: the line that surfaces in the bubble once a testimony holds, in order of the seven testimonies above
            string[] thinks =
            {
                "I sent the art and prop crews back to the canteen for dinner at six-thirty so we could clear the front yard and pull the lights down. No crew member had any business lingering out here.",
                "With the staging changing every day this week, it's second nature for me to check whether anything's blocking a light throw. Catching two shadows in a row put me on edge.",
                "If the main hall hadn't been hounding me to come check the on-site lighting setup, I would've stepped off that corridor and looked behind the trellis myself.",
                "Freshly set blooms damp with evening dew, giving off a chill fragrance. Who would have guessed that a few hours after wrap, the man singing the lead would be hanging from a tree.",
                "Director Zhao and I are barely on nodding terms. He had his stage to wrangle, and I had my things to fetch. Neither of us spared a word.",
                "Wind scraping bamboo leaves across a white wall. From a distance it mimics an opera sleeve; up close, it's never anything more than a few stalks of bamboo.",
                "The first two were newly placed bamboo and stone. Yet the moment I bent my head to light my cigarette, I couldn't shake the feeling that someone under that southern trellis was watching me from the dark.",
            };
            Level l1 = pack.Levels[0];
            for (int i = 0; i < l1.Segs.Count && i < thinks.Length; i++) l1.Segs[i].Think = thinks[i];

            // Compendium notes (N1~N4)
            pack.PersonNotes = NotesData.PersonsV52;
            pack.PlaceNotes = NotesData.PlacesV52;
            // Only the first level is built so far: after clearing it, return to level select with later chapters locked (no epilogue)
            pack.Partial = true;

            pack.Resolve();
            return pack;
        }
    }
}
