using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Wuyuan.Logic;

namespace Wuyuan.Game
{
    /// <summary>鼠标移进来显示、移出隐藏的覆盖层（关卡页窗户的高亮描边）。</summary>
    public sealed class HoverOverlay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public GameObject Overlay;
        void Show(bool on) { if (Overlay != null && Overlay.activeSelf != on) Overlay.SetActive(on); }
        public void OnPointerEnter(PointerEventData e) { Show(true); }
        public void OnPointerExit(PointerEventData e) { Show(false); }
        void OnDisable() { Show(false); }
    }

    /// <summary>
    /// 关卡页（S16）：开场对话之后、进入地图之前。初始形态按美术给的参考图（1024×576 缩放稿）。
    ///
    /// 底图里有 5 扇悬空的窗，每扇窗右边挂一个竖条标记，从左到右对应 5 个大关：
    /// 第一个是亮的（金色装饰，竖排写着章名"楼廊小院"），其余四个是暗紫色锁定态。
    /// 第三扇窗的橙色描边和灯笼是美术画在底图里的，参考图里也保留，不是 bug。
    /// 点第一扇窗或第一个标记：序幕还没看过就先看序幕，否则直接进地图（GameApp.EnterLevel）。其余的锁住。
    ///
    /// 位置来源：
    ///   标记：关卡 CSV（page1-level-relative.csv）。注意 CSV 里 X≥1000 的值丢了千位（154 实为 1154，370 实为 1370，
    ///         和封面标题 363 实为 1363 同一个问题），已按参考图改回。第 3 个标记 CSV 里没有，位置从参考图量出（约 962,202）。
    ///   窗的点击区：从底图目测的矩形，不是美术给的数据；按 H 可以显示点击区核对。
    ///   左上角 5 个圆钮：CSV (36,34) 420×86，图标下方的英文文字是程序写的（参考图里有）。
    /// 底图里原有一个喇叭图标在 (33,31)，参考图里没有，工程里的底图副本已把它盖掉（原文件没动，等美术出新底图）。
    /// </summary>
    public sealed class LevelSelectScreen
    {
        const string Res = "UI/LevelSelect/";

        readonly GameApp app;
        Text firstLabel;
        GameObject hitDebug;

        // 5 扇窗在底图上的外接矩形（x, y, 宽, 高），从左到右。目测值。
        static readonly Rect[] Windows =
        {
            new Rect(293, 312, 196, 202),   // 1 左边，窗里有白衣人影
            new Rect(494, 124, 172, 212),   // 2
            new Rect(752, 218, 192, 236),   // 3 底图里自带橙色描边
            new Rect(1032, 154, 140, 198),  // 4
            new Rect(1238, 296, 136, 194),  // 5
        };

        // 5 个竖条标记的左上角，对应上面 5 扇窗
        static readonly Vector2[] Markers =
        {
            new Vector2(499, 364),    // CSV "选中状态"
            new Vector2(676, 139),    // CSV
            new Vector2(960, 202),    // 位置表 S16-01（旧 CSV 里没有，我曾从参考图量成 962）
            new Vector2(1154, 295),   // CSV 写的是 154，补回千位
            new Vector2(1370, 392),   // CSV 写的是 370，补回千位
        };

        public LevelSelectScreen(GameApp app, RectTransform root)
        {
            this.app = app;

            Sprite bg = UIKit.LoadSprite(Res + "level_bg");
            Image bgImg = UIKit.Box(root, "Img_Background", 0, 0, 1920, 1080, bg != null ? Color.white : UIKit.Bg, true);
            if (bg != null) bgImg.sprite = bg;

            BuildWindows(root);
            BuildMarkers(root);
            BuildToolbar(root);

            // 回首页：美术稿里没有这个按钮的位置，先放右上角做草稿
            UIKit.Btn(root, "Btn_Home", "Home", 1780, 34, 110, 52, UIKit.C(0x000000, 0.45f), () => app.Go(ScreenId.Home), 24, Color.white);

            BuildHitDebug(root);
        }

        void BuildWindows(RectTransform root)
        {
            for (int i = 0; i < Windows.Length; i++)
            {
                bool open = i == 0;
                Rect w = Windows[i];
                int idx = i;

                // 透明的点击区
                Image hit = UIKit.Box(root, "Btn_Level_" + (i + 1), w.x, w.y, w.width, w.height, new Color(0, 0, 0, 0), true);
                Button b = hit.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.onClick.AddListener(() => OnLevelClicked(idx));

                // 悬停描边（橙色，和底图里第三扇窗的描边同色）：只有开放的窗才有
                if (open)
                {
                    GameObject outline = BuildOutline(hit.transform, w.width, w.height);
                    outline.SetActive(false);
                    hit.gameObject.AddComponent<HoverOverlay>().Overlay = outline;
                }
            }
        }

        void OnLevelClicked(int idx)
        {
            if (idx == 0) app.EnterLevel();
            else app.Toast("This chapter is not unlocked yet.");
        }

        static GameObject BuildOutline(Transform parent, float w, float h)
        {
            var go = UIKit.Rect(parent, "Outline", 0, 0, w, h).gameObject;
            Color c = UIKit.C(0xFFA03C, 0.95f);
            const float t = 4f;
            UIKit.Box(go.transform, "t", 0, 0, w, t, c);
            UIKit.Box(go.transform, "b", 0, h - t, w, t, c);
            UIKit.Box(go.transform, "l", 0, 0, t, h, c);
            UIKit.Box(go.transform, "r", w - t, 0, t, h, c);
            return go;
        }

        /// <summary>
        /// 竖条标记：第 1 个用"点击"图（带金色装饰，59×252）并竖排写章名；其余用"未点击"图（31×224，暗紫）。
        /// 章名的字是程序写的（美术的竖排书法字没有导出），先用默认字体。
        /// </summary>
        void BuildMarkers(RectTransform root)
        {
            Sprite normal = UIKit.LoadSprite(Res + "marker");
            Sprite selected = UIKit.LoadSprite(Res + "marker_selected");

            for (int i = 0; i < Markers.Length; i++)
            {
                bool open = i == 0;
                Vector2 p = Markers[i];
                string name = "Btn_Marker_" + (i + 1);
                int idx = i;

                if (open)
                {
                    // 美术"选中状态"的尺寸是 50.75×251，图本身 59×252（含光晕）；图的左边缘对齐 CSV 的 X 往左半个差值
                    float w = selected != null ? 59f : 51f, h = 252f;
                    float x = p.x - (w - 51f) / 2f;
                    Image img = UIKit.Box(root, name, x, p.y, w, h, selected != null ? Color.white : UIKit.C(0xC9AE78, 0.9f), true);
                    if (selected != null) img.sprite = selected;
                    Button b = img.gameObject.AddComponent<Button>();
                    b.transition = Selectable.Transition.None;
                    b.navigation = new Navigation { mode = Navigation.Mode.None };
                    b.onClick.AddListener(() => OnLevelClicked(idx));

                    // 章名：英文名横着写太长，顺时针转 90° 竖着放在标记的下半段（上面是金色装饰）
                    firstLabel = UIKit.Label(root, "Text_Level_1", "", 0, 0, 190, 36, 17, Color.white, TextAnchor.MiddleCenter, false);
                    RectTransform lr = firstLabel.rectTransform;
                    lr.pivot = new Vector2(0.5f, 0.5f);
                    lr.anchoredPosition = new Vector2(x + w / 2f, -(p.y + 52f + 95f));
                    lr.localRotation = Quaternion.Euler(0f, 0f, -90f);
                }
                else
                {
                    Image img = UIKit.Box(root, name, p.x, p.y, 31, 224, normal != null ? Color.white : UIKit.C(0x9A82B0, 0.55f), true);
                    if (normal != null) img.sprite = normal;
                    Button b = img.gameObject.AddComponent<Button>();
                    b.transition = Selectable.Transition.None;
                    b.navigation = new Navigation { mode = Navigation.Mode.None };
                    b.onClick.AddListener(() => OnLevelClicked(idx));
                }
            }
        }

        /// <summary>
        /// 左上角 5 个圆钮：一张合成图（420×86，圆钮在上半部分），上面叠 5 个透明点击区，每个 84 宽，
        /// 图标下面写英文名（参考图里有）。缺图时用 5 个圆钮草稿。
        /// </summary>
        void BuildToolbar(RectTransform root)
        {
            Sprite tb = UIKit.LoadSprite(Res + "toolbar");
            System.Action[] acts =
            {
                () => BookPopup.Show(app),
                () => PlaybookPopup.Show(app),
                () => RecapPopup.Show(app),
                () => app.Toast("Reset is used inside a level: it clears only the level you are viewing."),
                () => SettingsPopup.Show(app),
            };
            string[] names = { "Btn_Book", "Btn_Playbook", "Btn_Recap", "Btn_Reset", "Btn_Settings" };
            string[] english = { "Garden Guide", "How To Play", "Story Replay", "Reset", "Settings" };

            if (tb != null)
            {
                Image img = UIKit.Box(root, "Img_Toolbar", 36, 34, 420, 86, Color.white, false);
                img.sprite = tb;
            }
            for (int i = 0; i < 5; i++)
            {
                var act = acts[i];
                float x = 36 + i * 84;
                if (tb != null)
                {
                    Image hit = UIKit.Box(root, names[i], x, 34, 84, 86, new Color(0, 0, 0, 0), true);
                    UIKit.MakeButton(hit).onClick.AddListener(() => act());
                }
                else
                {
                    UIKit.RoundBtn(root, names[i], null, x + 13, 34, 58, UIKit.Light, () => act(), 17);
                }
                if (tb == null) UIKit.Label(root, "Text_" + names[i], english[i], x - 4, 34 + 66, 92, 22, 14, Color.white, TextAnchor.UpperCenter, false);   // 工具栏图自带英文标签，只有没图的时候才自己写
            }
        }

        /// <summary>按 H 显示/隐藏所有点击区（半透明红色），用来核对位置。</summary>
        void BuildHitDebug(RectTransform root)
        {
            hitDebug = UIKit.Rect(root, "HitDebug", 0, 0, 1920, 1080).gameObject;
            for (int i = 0; i < Windows.Length; i++)
            {
                Rect w = Windows[i];
                Image b = UIKit.Box(hitDebug.transform, "w" + (i + 1), w.x, w.y, w.width, w.height, UIKit.C(0xFF2020, 0.28f), false);
                UIKit.Label(b.transform, "n", (i + 1).ToString(), 0, 0, w.width, w.height, 48, Color.white, TextAnchor.MiddleCenter, false);
            }
            for (int i = 0; i < Markers.Length; i++)
            {
                Vector2 m = Markers[i];
                UIKit.Box(hitDebug.transform, "m" + (i + 1), m.x, m.y, 31, 224, UIKit.C(0x2080FF, 0.28f), false);
            }
            hitDebug.SetActive(false);
        }

        public void Tick()
        {
            if (Input.GetKeyDown(KeyCode.H) && hitDebug != null) hitDebug.SetActive(!hitDebug.activeSelf);
        }

        public void OnShow()
        {
            // 第一个标记上竖排写章名，一个字一行；已点亮的关末尾加一个对勾
            if (firstLabel == null || app.Pack.Levels.Count == 0) return;
            Level lv = app.Pack.Levels[0];
            string vertical = lv.Name;
            if (app.Session.IsLit(lv)) vertical += " ✓";
            firstLabel.text = vertical;
        }
    }
}
