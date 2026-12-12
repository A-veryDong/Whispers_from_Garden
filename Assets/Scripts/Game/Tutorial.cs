using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Wuyuan.Game
{
    /// <summary>已经看过的新手引导（本机，PlayerPrefs）。"~"开头的 id 只在本次进入地图时有效，不存。</summary>
    public static class TipStore
    {
        const string Key = "wuyuan_tips_seen_v52";
        static HashSet<string> seen;

        static void Load()
        {
            if (seen != null) return;
            seen = new HashSet<string>();
            foreach (string s in PlayerPrefs.GetString(Key, "").Split(','))
                if (s.Length > 0) seen.Add(s);
        }

        public static bool Seen(string id) { Load(); return seen.Contains(id); }

        public static void Mark(string id)
        {
            Load();
            if (!seen.Add(id)) return;
            PlayerPrefs.SetString(Key, string.Join(",", new List<string>(seen).ToArray()));
            PlayerPrefs.Save();
        }

        /// <summary>设置里的"Replay Tips"：把所有引导重新打开。</summary>
        public static void Reset()
        {
            seen = new HashSet<string>();
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// 新手引导的画面部分：金色脉冲边框（可以框多个目标）、一个弹跳的小箭头、一张提示卡（可带一句金色斜体的旁白）。
    /// 整层不拦截点击，只有提示卡和它的按钮可以点。什么时候出现、框什么由调用者（MapScreen）决定。
    /// </summary>
    public sealed class TipLayer
    {
        // 统一的字号，所有提示都用这一套
        public const int BodySize = 22, StorySize = 20, ButtonSize = 20, SkipSize = 17;
        static readonly Color Gold = new Color(0.91f, 0.69f, 0.29f, 1f);

        readonly RectTransform layer;
        readonly RectTransform frames;
        readonly CanvasGroup framesGroup;
        Text arrow;
        GameObject card;
        readonly List<Image[]> frameParts = new List<Image[]>();
        float t;

        public string Current { get; private set; }

        public TipLayer(RectTransform parent)
        {
            layer = UIKit.Rect(parent, "Layer_Tips", 0, 0, 1920, 1080);
            frames = UIKit.Rect(layer, "Frames", 0, 0, 1920, 1080);
            framesGroup = frames.gameObject.AddComponent<CanvasGroup>();
            framesGroup.blocksRaycasts = false;
            framesGroup.interactable = false;
            arrow = UIKit.Label(layer, "Arrow", "▼", 0, 0, 40, 48, 40, Gold, TextAnchor.MiddleCenter, false);
            arrow.gameObject.SetActive(false);
        }

        public void Show(string id, string text, string story, List<Rect> targets, Action onGotIt, Action onSkip)
        {
            Hide();
            Current = id;
            layer.SetAsLastSibling();
            SetTargets(targets);
            BuildCard(text, story, targets[0], onGotIt, onSkip);
        }

        public void Hide()
        {
            Current = null;
            if (card != null) UnityEngine.Object.Destroy(card);
            card = null;
            UIKit.ClearChildren(frames);
            frameParts.Clear();
            arrow.gameObject.SetActive(false);
        }

        /// <summary>目标会随镜头移动，每帧更新边框位置。数量变了就重建。</summary>
        public void SetTargets(List<Rect> targets)
        {
            if (targets == null || targets.Count == 0) return;
            if (frameParts.Count != targets.Count)
            {
                UIKit.ClearChildren(frames);
                frameParts.Clear();
                for (int i = 0; i < targets.Count; i++)
                {
                    var parts = new Image[5];
                    parts[0] = UIKit.Box(frames, "Fill", 0, 0, 10, 10, new Color(Gold.r, Gold.g, Gold.b, 0.14f));
                    for (int k = 1; k < 5; k++) parts[k] = UIKit.Box(frames, "Edge", 0, 0, 10, 10, Gold);
                    frameParts.Add(parts);
                }
            }
            const float T = 4f, Pad = 4f;
            for (int i = 0; i < targets.Count; i++)
            {
                Rect r = targets[i];
                float x = r.x - Pad, y = r.y - Pad, w = r.width + Pad * 2f, h = r.height + Pad * 2f;
                Image[] p = frameParts[i];
                UIKit.SetRect(p[0].rectTransform, x, y, w, h);
                UIKit.SetRect(p[1].rectTransform, x, y, w, T);
                UIKit.SetRect(p[2].rectTransform, x, y + h - T, w, T);
                UIKit.SetRect(p[3].rectTransform, x, y, T, h);
                UIKit.SetRect(p[4].rectTransform, x + w - T, y, T, h);
            }
            PlaceArrow(targets[0]);
        }

        void PlaceArrow(Rect r)
        {
            arrow.gameObject.SetActive(true);
            bool above = r.y > 110f;   // 目标靠上边就把箭头放到下面
            arrow.text = above ? "▼" : "▲";
            float bob = Mathf.Sin(t * 5f) * 7f;
            float ax = r.x + r.width / 2f - 20f;
            float ay = above ? r.y - 58f + bob : r.yMax + 8f - bob;
            UIKit.SetRect(arrow.rectTransform, ax, ay, 40f, 48f);
        }

        public void Tick(float dt, Rect firstTarget)
        {
            t += dt;
            if (layer.GetSiblingIndex() != layer.parent.childCount - 1) layer.SetAsLastSibling();   // 证词气泡是后建的，别让它盖住提示
            framesGroup.alpha = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(t * 4f));
            if (Current != null) PlaceArrow(firstTarget);
        }

        void BuildCard(string text, string story, Rect target, Action onGotIt, Action onSkip)
        {
            const float W = 460f, Pad = 22f;
            card = UIKit.Rect(layer, "Card_Tip", 0, 0, W, 200f).gameObject;
            RectTransform rt = (RectTransform)card.transform;

            // 先量文字高度
            float tw = W - Pad * 2f;
            Text bodyProbe = UIKit.Label(rt, "m1", text, Pad, 0, tw, 1000, BodySize, Color.white);
            float hb = bodyProbe.preferredHeight;
            UnityEngine.Object.Destroy(bodyProbe.gameObject);
            float hs = 0f;
            if (!string.IsNullOrEmpty(story))
            {
                Text storyProbe = UIKit.Label(rt, "m2", story, Pad, 0, tw, 1000, StorySize, Gold);
                storyProbe.fontStyle = FontStyle.Italic;
                hs = storyProbe.preferredHeight;
                UnityEngine.Object.Destroy(storyProbe.gameObject);
            }
            float h = Pad + (hs > 0f ? hs + 12f : 0f) + hb + 16f + 44f + Pad;

            UIKit.Box(rt, "Bg", 0, 0, W, h, UIKit.C(0x141022, 0.96f), true);
            Color gold = Gold;
            UIKit.Box(rt, "Top", 0, 0, W, 3, gold);
            UIKit.Box(rt, "Bottom", 0, h - 3, W, 3, gold);
            UIKit.Box(rt, "Left", 0, 0, 3, h, gold);
            UIKit.Box(rt, "Right", W - 3, 0, 3, h, gold);

            float y = Pad;
            if (hs > 0f)
            {
                Text st = UIKit.Label(rt, "Text_Story", story, Pad, y, tw, hs + 4f, StorySize, Gold);
                st.fontStyle = FontStyle.Italic;
                y += hs + 12f;
            }
            UIKit.Label(rt, "Text_Body", text, Pad, y, tw, hb + 4f, BodySize, Color.white);
            y += hb + 16f;

            UIKit.Btn(rt, "Btn_GotIt", "Got it", W - Pad - 130f, y, 130f, 40f, UIKit.C(0xE8B04A), () => { if (onGotIt != null) onGotIt(); }, ButtonSize, UIKit.C(0x1B1830));
            UIKit.Btn(rt, "Btn_SkipTips", "Skip tips", Pad, y, 130f, 40f, UIKit.C(0x3A3558), () => { if (onSkip != null) onSkip(); }, SkipSize, UIKit.C(0xC9C4DC));

            // 位置：目标在屏幕下半部分（物件库）时放到它上面；否则放在它右边，放不下放左边
            float x, py;
            if (target.y > 700f)
            {
                x = Mathf.Clamp(target.x + target.width / 2f - W / 2f, 20f, 1900f - W);
                py = target.y - h - 70f;
            }
            else
            {
                x = target.xMax + 28f + W <= 1900f ? target.xMax + 28f : Mathf.Max(20f, target.x - 28f - W);
                py = Mathf.Clamp(target.y, 110f, 1060f - h);
            }
            UIKit.SetRect(rt, x, py, W, h);
        }
    }
}
