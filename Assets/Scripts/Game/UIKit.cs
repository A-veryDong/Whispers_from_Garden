using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wuyuan.Game
{
    /// <summary>
    /// 图片按钮的"按下"效果：按下时显示一张更大的"点击"图（带光晕，比平常的图大一圈），松开或移开就隐藏。
    /// 美术的"开始-点击.png"是 273×101，平常的"开始.png"是 221×69，所以不能直接换图，要叠在上面。
    /// </summary>
    public sealed class PressOverlay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public GameObject Overlay;
        void Show(bool on) { if (Overlay != null && Overlay.activeSelf != on) Overlay.SetActive(on); }
        public void OnPointerDown(PointerEventData e) { Show(true); }
        public void OnPointerUp(PointerEventData e) { Show(false); }
        public void OnPointerExit(PointerEventData e) { Show(false); }
        void OnDisable() { Show(false); }
    }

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
            /* 设计稿的字体是 Anonymous Pro（纯英文字体，没有汉字）。优先用它；汉字靠 Unity 导入设置里的"回退字体"
               自动落到 NotoSansSC（见 Editor/FontSetup.cs）。没有 Anonymous Pro 文件就直接用 NotoSansSC。 */
            Font = Resources.Load<Font>("Fonts/AnonymousPro-Regular");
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

        // ------------------------------------------------------------------
        // 美术图片
        // ------------------------------------------------------------------

        static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        /// <summary>从 Resources 读一张图做成 Sprite。图不存在返回 null，调用者据此退回色块占位。</summary>
        public static Sprite LoadSprite(string resPath)
        {
            return LoadSpriteTrimmed(resPath, 0, 0, 0, 0);
        }

        /// <summary>
        /// 读图并裁掉上下的透明边。srcW、srcH 是原图的像素尺寸，trimTop、trimBottom 是原图上下要裁掉的行数。
        /// 导入时图可能被缩小（最大尺寸限制），所以按比例换算。
        /// </summary>
        public static Sprite LoadSpriteTrimmed(string resPath, int srcW, int srcH, int trimTop, int trimBottom)
        {
            Sprite s;
            if (spriteCache.TryGetValue(resPath, out s)) return s;
            var tex = Resources.Load<Texture2D>(resPath);
            if (tex == null) { spriteCache[resPath] = null; return null; }
            Rect rect = new Rect(0, 0, tex.width, tex.height);
            if (srcW > 0 && srcH > 0 && (trimTop > 0 || trimBottom > 0))
            {
                float sy = tex.height / (float)srcH;
                rect = new Rect(0, trimBottom * sy, tex.width, (srcH - trimTop - trimBottom) * sy);
            }
            s = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 100f);
            spriteCache[resPath] = s;
            return s;
        }

        /// <summary>图片按钮：平常显示 normal；按下时叠一张 pressed（比 normal 大一圈，按比例换算）。</summary>
        public static Button ArtBtn(Transform parent, string name, Sprite normal, Sprite pressed, float x, float y, float w, float h, UnityAction onClick)
        {
            Image img = Box(parent, name, x, y, w, h, Color.white, true);
            img.sprite = normal;
            Button b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = img;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onClick != null) b.onClick.AddListener(onClick);
            if (pressed != null)
            {
                float k = w / normal.rect.width;
                float pw = pressed.rect.width * k, ph = pressed.rect.height * k;
                Image ov = Box(img.transform, "Pressed", (w - pw) / 2f, (h - ph) / 2f, pw, ph, Color.white, false);
                ov.sprite = pressed;
                ov.gameObject.SetActive(false);
                img.gameObject.AddComponent<PressOverlay>().Overlay = ov.gameObject;
            }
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
