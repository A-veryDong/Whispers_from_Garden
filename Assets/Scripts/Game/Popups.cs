using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Wuyuan.Logic;

namespace Wuyuan.Game
{
    static class PopupUtil
    {
        /// <summary>打开一个弹窗层：整屏遮罩，点遮罩空白处关闭（closable）。</summary>
        public static RectTransform Open(GameApp app, string name, Color dim, bool closable)
        {
            RectTransform rt = app.PushPopup(name, closable);
            GameObject go = rt.gameObject;
            UIKit.Overlay(rt, "Dim", dim, closable ? (UnityAction)(() => app.ClosePopup(go)) : null);
            return rt;
        }

        /// <summary>会拦截点击的面板（点面板不会触发遮罩的关闭）。</summary>
        public static Image Panel(Transform parent, string name, float x, float y, float w, float h, Color c)
        {
            return UIKit.Box(parent, name, x, y, w, h, c, true);
        }

        public static float TextHeight(Text t)
        {
            return t.preferredHeight;
        }

        public static Image Toggle(Transform parent, string name, float x, float y, float w, float h, bool value, Action<bool> onChange)
        {
            Image track = UIKit.Box(parent, name, x, y, w, h, value ? UIKit.Accent : UIKit.Light, true);
            Image knob = UIKit.Disc(track.transform, "Knob", value ? w - h + 4 : 4, 4, h - 8, UIKit.Dark);
            bool on = value;
            Button b = track.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                on = !on;
                track.color = on ? UIKit.Accent : UIKit.Light;
                UIKit.SetRect(knob.rectTransform, on ? w - h + 4 : 4, 4, h - 8, h - 8);
                onChange(on);
            });
            return track;
        }
    }

    /// <summary>设置：震动、音效、默认跳过剧情只保存状态；语言目前只有汉语。位置按“设置.png”。</summary>
    public static class SettingsPopup
    {
        public static void Show(GameApp app)
        {
            RectTransform rt = PopupUtil.Open(app, "Popup_Settings", UIKit.C(0x000000, 0.35f), true);
            PopupUtil.Panel(rt, "Panel_Settings", 412, 161, 1095, 694, UIKit.Panel);
            UIKit.Box(rt, "Row", 475, 271, 973, 223, UIKit.C(0xB8B7B5), true);

            PopupUtil.Toggle(rt, "Toggle_Vibration", 520, 308, 203, 82, app.Cfg.Vibration, v => { app.Cfg.Vibration = v; app.Cfg.Save(); });
            PopupUtil.Toggle(rt, "Toggle_Sound", 855, 308, 203, 82, app.Cfg.Sound, v => { app.Cfg.Sound = v; app.Cfg.Save(); });
            PopupUtil.Toggle(rt, "Toggle_SkipStory", 1212, 308, 203, 82, app.Cfg.SkipStory, v => { app.Cfg.SkipStory = v; app.Cfg.Save(); });
            UIKit.Label(rt, "Text_Vibration", "震动", 520, 440, 203, 40, 30, Color.black, TextAnchor.MiddleCenter);
            UIKit.Label(rt, "Text_Sound", "音效", 855, 440, 203, 40, 30, Color.black, TextAnchor.MiddleCenter);
            UIKit.Label(rt, "Text_SkipStory", "默认跳过剧情", 1190, 440, 250, 40, 30, Color.black, TextAnchor.MiddleCenter);

            UIKit.Label(rt, "Text_Language", "语言选择", 494, 560, 300, 50, 32, Color.white);
            Button dd = UIKit.Btn(rt, "Dropdown_Language", "汉语  ▼", 1143, 548, 305, 59, UIKit.C(0xB8B7B5), null, 30);
            GameObject list = null;
            dd.onClick.AddListener(() =>
            {
                if (list != null) { UnityEngine.Object.Destroy(list); list = null; return; }
                Button opt = UIKit.Btn(rt, "Option_English", "英语", 1143, 607, 305, 59, UIKit.Light, () =>
                {
                    app.Toast("英语版本待接入，目前只有汉语。");
                    if (list != null) { UnityEngine.Object.Destroy(list); list = null; }
                }, 30);
                list = opt.gameObject;
            });

            UIKit.Box(rt, "Divider", 414, 671, 1093, 4, Color.white);
            UIKit.Btn(rt, "Btn_Credits", "制作人员", 685, 737, 241, 60, UIKit.C(0xB8B7B5), () => app.Toast("制作人员名单待补充。"), 28);
            UIKit.Btn(rt, "Btn_Help", "帮助与支持", 1064, 737, 241, 60, UIKit.C(0xB8B7B5), () => app.Toast("帮助与支持待补充。"), 28);
        }
    }

    /// <summary>玩法说明。文字直接用“玩法.png”里的现有内容。位置按“玩法.png”。</summary>
    public static class PlaybookPopup
    {
        public const string Body =
            "根据每个人沿路看见的景象，把素材摆回园中的空地。\n" +
            "•  每关有 2～3 个人。每人一开始只露出第 1 段证词；这一段成立后，他走到下一处，露出下一段。\n" +
            "•  点地图上的人物标记，旁边弹出他这一段的证词，网格上标出这条视线。证词里带下划线的词点一下，只看这一条说明。\n" +
            "•  高的挡住身后一切；中的挡住身后的中、低、平，后面高的仍看得见（半露）。竹丛和漏窗是“疏”：看得过去，但后面的东西只看得出高影、人影、矮影。\n" +
            "•  每格摆下的东西都要有人看见。没人看见的地方要空着。\n" +
            "•  证词有几种：沿一条视线看（空 N 步）；说一片区域里有什么（“没有别的”表示只有这些）；说某处紧挨着什么。区域名可以点，地图上会染出整片范围。\n" +
            "•  素材拼成组合的形状、满足条件，就认出这处组合。不同种的组合可以共用素材；同一种不能。右栏“所见清单”随证词出现，告诉你哪里还没对上。摆下的东西都要有人提到。\n" +
            "•  前面点亮的关可以回去改，改了重新判定。素材不一定够每一关随便用，前面多用了，后面可能不够。\n" +
            "•  园记两条，每一关都有效：树不贴屋；树不同行列（连同古树）。\n" +
            "•  素材全章共用，分批补给。去过的地方都看得见，没去过的地方盖着雾。\n" +
            "•  操作：点素材拿起，点网格放下，再点同一项放回；组合按 R 旋转、F 镜像（或右键旋转）。滚轮缩放地图，按住空白处拖动，左上角也有 ＋ / － / 适配本关。";

        public static void Show(GameApp app)
        {
            RectTransform rt = PopupUtil.Open(app, "Popup_Playbook", UIKit.C(0x000000, 0.35f), true);
            PopupUtil.Panel(rt, "Panel_Playbook", 75, 65, 1769, 951, UIKit.Panel);
            UIKit.Label(rt, "Text_Title", "玩法", 115, 118, 300, 60, 40, Color.white);

            RectTransform content;
            UIKit.VScroll(rt, "Scroll", 115, 205, 1190, 770, out content);
            Text body = UIKit.Label(content, "Text_Body", Body, 0, 0, 1170, 100, 27, Color.white);
            float h = PopupUtil.TextHeight(body) + 20;
            UIKit.SetRect(body.rectTransform, 0, 0, 1170, h);
            UIKit.SetContentHeight(content, Mathf.Max(770f, h));

            // 10 张示意图，一条规则一张：2 列 × 5 行
            float[] xs = { 1440, 1590 };
            float[] ys = { 166, 331, 488, 653, 834 };
            int n = 1;
            foreach (float y in ys)
                foreach (float x in xs)
                    UIKit.Box(rt, "Img_Illustration_" + (n++), x, y, 90, 90, UIKit.Light);
        }
    }

    /// <summary>剧情回顾：已通关关卡的叙事文字。</summary>
    public static class RecapPopup
    {
        public static void Show(GameApp app)
        {
            RectTransform rt = PopupUtil.Open(app, "Popup_Recap", UIKit.C(0x000000, 0.35f), true);
            PopupUtil.Panel(rt, "Panel_Screen", 74, 44, 1736, 982, UIKit.Panel);
            UIKit.Label(rt, "Text_Title", "剧\n情\n回\n顾", 118, 410, 60, 220, 40, Color.white, TextAnchor.UpperCenter);

            RectTransform content;
            UIKit.VScroll(rt, "Scroll", 260, 110, 1480, 840, out content);
            var sb = new System.Text.StringBuilder();
            foreach (Level lv in app.Pack.Levels)
            {
                if (!app.Session.StoryDone.Contains(lv.Index)) continue;
                sb.AppendLine("第 " + (lv.Index + 1) + " 关 · " + lv.Name);
                foreach (StoryLine l in app.Session.StoryLines(lv.Index))
                    sb.AppendLine((l.Speaker.Length > 0 ? l.Speaker + "：" : "") + l.Text);
                sb.AppendLine();
            }
            if (sb.Length == 0) sb.Append("（还没有可以回顾的剧情。点亮一处景象之后，这里会记下那段叙事。）");
            Text t = UIKit.Label(content, "Text_Body", sb.ToString(), 0, 0, 1460, 100, 30, Color.white);
            float h = PopupUtil.TextHeight(t) + 20;
            UIKit.SetRect(t.rectTransform, 0, 0, 1460, h);
            UIKit.SetContentHeight(content, Mathf.Max(840f, h));
        }
    }

    /// <summary>名词解释和组合定义的小弹窗，点空白处关闭。</summary>
    public static class TermPopup
    {
        public static void ShowTerm(GameApp app, string termId)
        {
            NoteEntry n = NotesData.FindTerm(termId);
            if (n == null) return;
            Build(app, n.Name, n.Text, null);
        }

        public static void ShowCombo(GameApp app, string comboId)
        {
            ComboDef def = ComboLibrary.ById[comboId];
            Build(app, def.Name, def.Rule, app.Session.ComboFootprint(comboId, 0, false));
        }

        static void Build(GameApp app, string title, string text, List<ComboCell> shape)
        {
            RectTransform rt = PopupUtil.Open(app, "Popup_Term", UIKit.C(0x000000, 0.12f), true);
            Text probe = UIKit.Label(rt, "probe", text, 0, 0, 430, 10, 22, Color.white);
            float th = PopupUtil.TextHeight(probe);
            UnityEngine.Object.Destroy(probe.gameObject);
            float h = 175 + th + 30;
            Image panel = PopupUtil.Panel(rt, "Panel_Term", 214, 186, 474, h, UIKit.Dark);
            UIKit.Label(panel.transform, "Text_TermName", title, 28, 18, 420, 40, 28, UIKit.Red);
            UIKit.Box(panel.transform, "Underline", 28, 56, Mathf.Min(420, 30 * title.Length), 2, UIKit.Red);
            UIKit.Label(panel.transform, "Text_ExampleLabel", "示例图", 28, 66, 200, 28, 20, Color.white);
            if (shape != null) Wuyuan.Game.MapScreen.DrawMini(panel.transform, shape, 28, 98, 26);
            else
                for (int i = 0; i < 3; i++) UIKit.Box(panel.transform, "Img_Example", 28 + i * 80, 98, 60, 60, UIKit.Light);
            UIKit.Label(panel.transform, "Text_ExplainLabel", "解释：", 28, 168 - 4, 200, 28, 20, Color.white);
            UIKit.Label(panel.transform, "Text_Explain", text, 28, 198 - 4, 430, th + 10, 22, Color.white);
        }
    }

    /// <summary>通关叙事推进：对话框在底部，点击一句一句往下。位置按“通关叙事推进.png”。</summary>
    public static class StoryOverlay
    {
        public static void Show(GameApp app, int li, Action onDone)
        {
            RectTransform rt = PopupUtil.Open(app, "Popup_Story", UIKit.C(0x000000, 0.3f), false);
            List<StoryLine> lines = app.Session.StoryLines(li);
            int index = 0;
            bool typing = false;
            bool finished = false;
            string full = "";
            Text nameText = null, bodyText = null;
            Coroutine co = null;
            Image portrait = null;

            Action finish = () =>
            {
                if (finished) return;
                finished = true;
                if (co != null) app.StopCoroutine(co);
                app.ClosePopup(rt.gameObject);
                onDone();
            };

            Image bar = UIKit.Box(rt, "Panel_Dialogue", 0, 811, 1920, 269, UIKit.C(0xA8A5A6), true);
            UIKit.Box(rt, "Img_NameBar", 256, 734, 294, 77, UIKit.C(0xA8A5A6));
            nameText = UIKit.Label(rt, "Text_Name", "", 256, 734, 294, 77, 32, UIKit.Dark, TextAnchor.MiddleCenter);
            portrait = UIKit.Disc(rt, "Img_Portrait_Head", 96, 499, 100, UIKit.C(0x707070));
            UIKit.Box(rt, "Img_Portrait_Body", 26, 620, 240, 191, UIKit.C(0x707070));
            bodyText = UIKit.Label(rt, "Text_Dialogue", "", 320, 850, 1450, 180, 34, UIKit.Dark);
            UIKit.Label(rt, "Text_Hint", "点击继续 ▸", 1550, 1030, 320, 36, 22, UIKit.C(0x505050), TextAnchor.MiddleRight);

            Action next = null;
            IEnumerator Type()
            {
                typing = true;
                float t = 0f;
                while (bodyText != null && bodyText.text.Length < full.Length)
                {
                    t += Time.unscaledDeltaTime * 45f;
                    bodyText.text = full.Substring(0, Mathf.Min(full.Length, Mathf.FloorToInt(t)));
                    yield return null;
                }
                typing = false;
            }

            next = () =>
            {
                if (finished) return;
                if (typing)
                {
                    if (co != null) app.StopCoroutine(co);
                    bodyText.text = full;
                    typing = false;
                    return;
                }
                if (index >= lines.Count) { finish(); return; }
                StoryLine l = lines[index++];
                nameText.text = l.Speaker;
                Person p = app.Pack.People.FirstOrDefault(x => x.Id == l.Speaker);
                Color pc;
                portrait.color = p != null && ColorUtility.TryParseHtmlString(p.Color, out pc) ? pc : UIKit.C(0x707070);
                full = l.Text;
                bodyText.text = "";
                co = app.StartCoroutine(Type());
            };

            var click = bar.gameObject.AddComponent<Button>();
            click.transition = Selectable.Transition.None;
            click.onClick.AddListener(() => next());
            // 点上半屏也能继续
            Image upper = UIKit.Box(rt, "ClickArea", 0, 0, 1920, 811, new Color(0, 0, 0, 0), true);
            var ub = upper.gameObject.AddComponent<Button>();
            ub.transition = Selectable.Transition.None;
            ub.onClick.AddListener(() => next());

            UIKit.Btn(rt, "Btn_Skip", "跳过", 1542, 53, 350, 62, UIKit.Dark, () => finish(), 30, Color.white);
            next();
        }
    }

    /// <summary>通关奖励：新物件、新组件。位置按“通关奖励.png”。</summary>
    public static class RewardPopup
    {
        public static void Show(GameApp app, int li, StoryResult res, Action onConfirm)
        {
            RectTransform rt = PopupUtil.Open(app, "Popup_Reward", UIKit.C(0x000000, 0.6f), false);
            PopupUtil.Panel(rt, "Panel_Reward", 415, 225, 1090, 630, UIKit.Panel);
            Level done = app.Pack.Levels[li];
            string title = done.RewardTitle ?? (res.Ended ? "顺利通关 - 全园景象已经点亮" : "顺利通关 - 前往" + app.Session.CurrentLevel.Name);
            UIKit.Label(rt, "Text_Title", title, 415, 265, 1090, 70, 44, Color.white, TextAnchor.MiddleCenter);

            UIKit.Label(rt, "Text_NewItemLabel", "新物件", 500, 390, 300, 40, 32, Color.white);
            float x = 500;
            if (res.Supply != null)
            {
                foreach (var kv in res.Supply.Add)
                {
                    Image ic = UIKit.Box(rt, "Slot_RewardItem", x, 445, 100, 100, Palette.Kind(kv.Key));
                    UIKit.Label(ic.transform, "t", kv.Key, 0, 0, 100, 100, 50, Color.white, TextAnchor.MiddleCenter, false);
                    UIKit.Label(rt, "Text_Name", Kinds.DisplayName(kv.Key) + " ×" + kv.Value, x - 10, 552, 120, 30, 20, Color.white, TextAnchor.MiddleCenter, false);
                    x += 125;
                }
            }
            else UIKit.Label(rt, "Text_None", done.RewardEmpty ?? "（这一关没有新物件）", 500, 470, 400, 90, 24, UIKit.C(0xD0D0D0));

            UIKit.Label(rt, "Text_NewComboLabel", "新组件", 1010, 390, 300, 40, 32, Color.white);
            float cx = 1010;
            bool any = false;
            /* 叙事指定了"新组件"就显示指定的；否则显示下一关的新组合 */
            List<string> rewardCombos = done.RewardCombos ?? (res.Advanced ? app.Session.CurrentLevel.Fresh : null);
            if (rewardCombos != null)
            {
                foreach (string id in rewardCombos)
                {
                    any = true;
                    ComboDef def = ComboLibrary.ById[id];
                    Image box = UIKit.Box(rt, "Slot_RewardCombo", cx, 445, 110, 100, UIKit.Light);
                    Wuyuan.Game.MapScreen.DrawMini(box.transform, app.Session.ComboFootprint(id, 0, false), 8, 8, 18);
                    UIKit.Label(rt, "Text_Name", def.Name, cx - 10, 552, 130, 30, 20, Color.white, TextAnchor.MiddleCenter, false);
                    cx += 140;
                }
            }
            if (!any) UIKit.Label(rt, "Text_None", "（暂无）", 1010, 470, 300, 40, 24, UIKit.C(0xD0D0D0));

            if (!string.IsNullOrEmpty(done.RewardNote))
                UIKit.Label(rt, "Text_Note", done.RewardNote, 500, 610, 920, 100, 24, UIKit.C(0xE8E8E8), TextAnchor.UpperCenter);

            GameObject self = rt.gameObject;
            UIKit.Btn(rt, "Btn_Confirm", done.RewardConfirm ?? "确认", 788, 735, 344, 62, UIKit.Light, () =>
            {
                app.ClosePopup(self);
                onConfirm();
            }, 32);
        }
    }

    /// <summary>造景之书：造景（术语）、物件、人物、地点四页。位置按“造景之书*.png”。</summary>
    public static class BookPopup
    {
        static int tab;
        static int subTab;

        public static void Show(GameApp app)
        {
            RectTransform rt = PopupUtil.Open(app, "Popup_Book", UIKit.C(0x000000, 0.35f), true);
            Rebuild(app, rt);
        }

        static void Rebuild(GameApp app, RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 1; i--) UnityEngine.Object.Destroy(rt.GetChild(i).gameObject);
            PopupUtil.Panel(rt, "Panel_Book", 56, 93, 1801, 892, UIKit.Panel);
            string[] names = { "造景", "物件", "人物", "地点" };
            float[] tx = { 466, 700, 931, 1162 };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                bool sel = tab == i;
                UIKit.Btn(rt, "Tab_" + i, names[i], tx[i], sel ? 22 : 50, 200, sel ? 73 : 45, sel ? UIKit.Panel : UIKit.C(0x7A7A7A),
                    () => { tab = idx; subTab = 0; Rebuild(app, rt); }, 28, Color.white);
            }
            switch (tab)
            {
                case 0: BuildTerms(app, rt); break;
                case 1: BuildItems(app, rt); break;
                case 2: BuildPeople(app, rt); break;
                default: BuildPlaces(app, rt); break;
            }
        }

        static void BuildTerms(GameApp app, RectTransform rt)
        {
            Text detailTitle = UIKit.Label(rt, "Text_LegendLabel", "图例", 515, 255, 300, 50, 32, Color.white);
            for (int i = 0; i < 4; i++) UIKit.Box(rt, "Img_Legend_" + i, 515 + i * 235, 340, 159, 159, UIKit.Light);
            UIKit.Label(rt, "Text_ExplainLabel", "解释", 515, 540, 300, 50, 32, Color.white);
            Text explain = UIKit.Label(rt, "Text_Explain", "", 515, 600, 1250, 300, 28, Color.white);
            UIKit.Box(rt, "Divider", 466, 186, 3, 748, Color.white);

            RectTransform list;
            UIKit.VScroll(rt, "Scroll_Terms", 183, 220, 260, 710, out list);
            List<NoteEntry> terms = NotesData.Terms;
            for (int i = 0; i < terms.Count; i++)
            {
                NoteEntry n = terms[i];
                UIKit.Btn(list, "Btn_Term_" + n.Id, n.Name, 0, i * 100, 234, 74, UIKit.Light, () =>
                {
                    detailTitle.text = "图例 · " + n.Name;
                    explain.text = n.Text;
                }, 22);
            }
            UIKit.SetContentHeight(list, Mathf.Max(710f, terms.Count * 100f));
            detailTitle.text = "图例 · " + terms[0].Name;
            explain.text = terms[0].Text;
        }

        static void BuildItems(GameApp app, RectTransform rt)
        {
            UIKit.Box(rt, "Divider", 466, 186, 3, 748, Color.white);
            UIKit.Btn(rt, "SubTab_Atoms", "物件", 183, 244, 234, 74, subTab == 0 ? UIKit.Accent : UIKit.Light, () => { subTab = 0; Rebuild(app, rt); }, 28);
            UIKit.Btn(rt, "SubTab_Combos", "组合", 183, 385, 234, 74, subTab == 1 ? UIKit.Accent : UIKit.Light, () => { subTab = 1; Rebuild(app, rt); }, 28);
            // 说明文字可能有两段（规则 + 叙事说明），多留一些高度，起点往上提
            Text detail = UIKit.Label(rt, "Text_Detail", "点一件物件看说明。", 508, 840, 1250, 130, 24, Color.white);

            float[] ys = { 203, 394, 571, 765 };
            if (subTab == 0)
            {
                Dictionary<string, int> released = app.Session.Released();
                for (int i = 0; i < Kinds.Atoms.Length; i++)
                {
                    string kind = Kinds.Atoms[i];
                    bool unlocked = released.ContainsKey(kind) && released[kind] > 0;
                    float x = 508 + (i % 8) * 160, y = ys[i / 8];
                    if (unlocked)
                    {
                        Button b = UIKit.Btn(rt, "Slot_Item_" + kind, null, x, y, 115, 115, Palette.Kind(kind), () => detail.text = AtomDetail(kind));
                        UIKit.Label(b.transform, "t", kind, 0, 0, 115, 115, 56, Color.white, TextAnchor.MiddleCenter, false);
                    }
                    else
                    {
                        Image q = UIKit.Box(rt, "Slot_Locked", x, y, 115, 115, UIKit.PanelDark);
                        UIKit.Label(q.transform, "t", "?", 0, 0, 115, 115, 70, UIKit.C(0x8A8A8A), TextAnchor.MiddleCenter, false);
                    }
                }
            }
            else
            {
                for (int i = 0; i < ComboLibrary.All.Count; i++)
                {
                    ComboDef def = ComboLibrary.All[i];
                    float x = 508 + (i % 8) * 160, y = ys[i / 8];
                    if (app.Session.Unlocked.Contains(def.Id))
                    {
                        Button b = UIKit.Btn(rt, "Slot_Combo_" + def.Id, null, x, y, 115, 115, UIKit.Light, () => detail.text = def.Name + "：" + def.Rule + (string.IsNullOrEmpty(def.Lore) ? "" : "\n" + def.Lore));
                        Wuyuan.Game.MapScreen.DrawMini(b.transform, app.Session.ComboFootprint(def.Id, 0, false), 10, 10, 20);
                    }
                    else
                    {
                        Image q = UIKit.Box(rt, "Slot_Locked", x, y, 115, 115, UIKit.PanelDark);
                        UIKit.Label(q.transform, "t", "?", 0, 0, 115, 115, 70, UIKit.C(0x8A8A8A), TextAnchor.MiddleCenter, false);
                    }
                }
            }
        }

        static string AtomDetail(string kind)
        {
            KindInfo k = Kinds.Get(kind);
            string h = Kinds.HeightNames[k.H];
            return Kinds.DisplayName(kind) + "：高度“" + h + "”" + (k.Sparse ? "，“疏”（视线能穿过去，后面只看得出高矮）" : "") + (kind == "矶" ? "；只能压在岸边的水上" : "") + "。";
        }

        static bool PersonUnlocked(GameApp app, string id)
        {
            if (app.Session.Notes.ContainsKey("person") && app.Session.Notes["person"].Contains(id)) return true;
            foreach (Level lv in app.Pack.Levels) if (lv.Index <= app.Session.Cur && lv.People.Contains(id)) return true;
            return false;
        }

        static void BuildPeople(GameApp app, RectTransform rt)
        {
            Text detail = UIKit.Label(rt, "Text_Detail", "点一张卡片看介绍。", 194, 880, 1500, 80, 24, Color.white);
            float[] xs = { 194, 527, 860, 1193, 1526 };
            List<NoteEntry> persons = NotesData.PersonsOf(app.Pack);
            for (int i = 0; i < persons.Count && i < xs.Length; i++)
            {
                NoteEntry n = persons[i];
                bool unlocked = PersonUnlocked(app, n.Id);
                Color pc = UIKit.Light;
                Person p = app.Pack.People.FirstOrDefault(x => x.Id == n.Id);
                if (p != null) ColorUtility.TryParseHtmlString(p.Color, out pc);
                Button b = UIKit.Btn(rt, "Card_Person_" + n.Id, null, xs[i], 237, i == 4 ? 166 : 256, 553, unlocked ? pc : UIKit.PanelDark,
                    () => detail.text = unlocked ? n.Name + "：" + n.Text : "还没有遇见这个人。", 20);
                b.interactable = true;
                UIKit.Label(b.transform, "Name", unlocked ? n.Name : "?", 0, 220, i == 4 ? 166 : 256, 80, 48, Color.white, TextAnchor.MiddleCenter, false);
            }
        }

        static void BuildPlaces(GameApp app, RectTransform rt)
        {
            Text detail = UIKit.Label(rt, "Text_Detail", "点一张图看介绍。", 260, 910, 1450, 70, 24, Color.white);
            RectTransform list;
            UIKit.VScroll(rt, "Scroll_Places", 240, 200, 1480, 700, out list);
            List<NoteEntry> places = NotesData.PlacesOf(app.Pack);
            int count = places.Count;
            for (int i = 0; i < count; i++)
            {
                NoteEntry n = places[i];
                bool unlocked = app.Session.Notes.ContainsKey("place") && app.Session.Notes["place"].Contains(n.Id);
                float x = (i % 2) * 733, y = (i / 2) * 362;
                Button b = UIKit.Btn(list, "Card_Place_" + n.Id, null, x + 20, y + 15, 672, 314, unlocked ? UIKit.Light : UIKit.PanelDark,
                    () => detail.text = unlocked ? n.Name + "：" + n.Text : "还没有去过这里。");
                UIKit.Label(b.transform, "Caption", unlocked ? n.Name + " 开宗" : "?", 0, 250, 640, 50, 30, unlocked ? Color.black : UIKit.C(0x8A8A8A), TextAnchor.MiddleRight, false);
            }
            UIKit.SetContentHeight(list, Mathf.Max(700f, ((count + 1) / 2) * 362f + 30));
        }
    }
}
