using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Wuyuan.Game
{
    /// <summary>
    /// 搭界面用的小工具。所有坐标都是 1920×1080 参考分辨率下的像素，
    /// 以父级左上角为原点，X 向右、Y 向下，和 Figma 面板里的 X、Y 一致。
    /// </summary>
    public static class UIKit
    {
        public const float W = 1920f;
        public const float H = 1080f;

        public static Font Font;

        public static Color C(int rgb, float a = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
        }

        // 低保真图里的灰色系
        public static readonly Color Bg = C(0xD9D9D9);
        public static readonly Color Panel = C(0x858585);
        public static readonly Color PanelDark = C(0x6F6F6F);
        public static readonly Color Dark = C(0x454545);
        public static readonly Color TopBar = C(0x9A9A9A);
        public static readonly Color SubBar = C(0xB0B0B0);
        public static readonly Color Light = C(0xDCDCDC);
        public static readonly Color White = Color.white;
        public static readonly Color Red = C(0xE02020);
        public static readonly Color Tan = C(0xC9AE78);
        public static readonly Color Accent = C(0xE8B04A);

        public static void LoadFont()
        {
            if (Font != null) return;
            Font = Resources.Load<Font>("Fonts/NotoSansSC");
            if (Font == null) Font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "Arial" }, 28);
        }

        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static void SetRect(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        public static RectTransform FullRect(Transform parent, string name)
        {
            var rt = Rect(parent, name, 0, 0, W, H);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Box(Transform parent, string name, float x, float y, float w, float h, Color c, bool raycast = false)
        {
            RectTransform rt = Rect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = raycast;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, float x, float y, float w, float h, int size, Color color,
            TextAnchor align = TextAnchor.UpperLeft, bool wrap = true)
        {
            RectTransform rt = Rect(parent, name, x, y, w, h);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.1f;
            t.raycastTarget = false;
            return t;
        }

        public static Button Btn(Transform parent, string name, string label, float x, float y, float w, float h, Color bg,
            UnityAction onClick, int size = 28, Color? textColor = null)
        {
            Image img = Box(parent, name, x, y, w, h, bg, true);
            Button b = MakeButton(img);
            if (onClick != null) b.onClick.AddListener(onClick);
            if (!string.IsNullOrEmpty(label))
                Label(img.transform, "Text", label, 0, 0, w, h, size, textColor ?? Dark, TextAnchor.MiddleCenter);
            return b;
        }

        public static Button MakeButton(Image img)
        {
            Button b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = C(0xEDEDED);
            cb.pressedColor = C(0xC4C4C4);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.62f, 0.62f, 0.62f, 0.75f);
            cb.fadeDuration = 0.05f;
            b.colors = cb;
            return b;
        }

        /// <summary>整屏遮罩。点击空白处触发 onClick（可为 null，只拦截点击）。</summary>
        public static Image Overlay(Transform parent, string name, Color c, UnityAction onClick)
        {
            RectTransform rt = FullRect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = true;
            if (onClick != null)
            {
                var b = rt.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.onClick.AddListener(onClick);
            }
            return img;
        }

        /// <summary>竖向滚动区域。content 的宽度和视口一致，高度由调用者设置。</summary>
        public static ScrollRect VScroll(Transform parent, string name, float x, float y, float w, float h, out RectTransform content)
        {
            RectTransform rt = Rect(parent, name, x, y, w, h);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0);
            var sr = rt.gameObject.AddComponent<ScrollRect>();
            RectTransform vp = Rect(rt, "Viewport", 0, 0, w, h);
            vp.anchorMin = Vector2.zero;
            vp.anchorMax = Vector2.one;
            vp.offsetMin = Vector2.zero;
            vp.offsetMax = Vector2.zero;
            vp.gameObject.AddComponent<RectMask2D>();
            content = Rect(vp, "Content", 0, 0, w, h);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0, 1);
            content.offsetMin = new Vector2(0, -h);
            content.offsetMax = new Vector2(0, 0);
            sr.viewport = vp;
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 40f;
            return sr;
        }

        public static void SetContentHeight(RectTransform content, float h)
        {
            content.offsetMin = new Vector2(0, -h);
            content.offsetMax = new Vector2(0, 0);
        }

        static Sprite circle;

        /// <summary>程序生成的圆形精灵，用来画圆形按钮、头像、圆点。</summary>
        public static Sprite CircleSprite()
        {
            if (circle != null) return circle;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color[n * n];
            float r = n / 2f - 1f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(r - d + 1f));
                }
            tex.SetPixels(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return circle;
        }

        public static Image Disc(Transform parent, string name, float x, float y, float d, Color c, bool raycast = false)
        {
            Image img = Box(parent, name, x, y, d, d, c, raycast);
            img.sprite = CircleSprite();
            return img;
        }

        /// <summary>圆形按钮。</summary>
        public static Button RoundBtn(Transform parent, string name, string label, float x, float y, float d, Color bg, UnityAction onClick, int size = 20)
        {
            Image img = Disc(parent, name, x, y, d, bg, true);
            Button b = MakeButton(img);
            if (onClick != null) b.onClick.AddListener(onClick);
            if (!string.IsNullOrEmpty(label)) Label(img.transform, "Text", label, 0, 0, d, d, size, Dark, TextAnchor.MiddleCenter);
            return b;
        }

        public static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Object.Destroy(t.GetChild(i).gameObject);
        }

        public static void SetActive(Component c, bool on)
        {
            if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
        }
    }
}
