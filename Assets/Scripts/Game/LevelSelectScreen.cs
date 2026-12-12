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
    /// 关卡页（S16）：开场对话之后、进入地图之前。
    ///
    /// 底图里有 5 扇悬空的窗，就是 5 个大关的入口。底图把第三扇画成了"选中"（橙色描边加灯笼），
    /// 这是美术画死在底图里的，程序去不掉；真正开放的是最左边（第一扇，窗里有白衣人影）。
    /// 点开放的窗：序幕还没看过就先看序幕，否则直接进地图（见 GameApp.EnterLevel）。其余的窗锁住。
    ///
    /// 窗的点击区是从底图上目测的矩形（1920×1080 坐标），不是美术给的数据；按 H 可以显示点击区核对。
    /// CSV 里那几个竖条标记的坐标和窗对不上（应该是相对某个父级的），所以这一版没有用它们。
    /// 左上角 5 个圆钮按 CSV 放在 (36,34)；注意底图自带一个喇叭图标在 (33,31) 附近，两者会重叠。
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
            new Rect(752, 218, 192, 236),   // 3 底图里画成了选中状态
            new Rect(1032, 154, 140, 198),  // 4
            new Rect(1238, 296, 136, 194),  // 5
        };

        public LevelSelectScreen(GameApp app, RectTransform root)
        {
            this.app = app;

            Sprite bg = UIKit.LoadSprite(Res + "level_bg");
            Image bgImg = UIKit.Box(root, "Img_Background", 0, 0, 1920, 1080, bg != null ? Color.white : UIKit.Bg, true);
            if (bg != null) bgImg.sprite = bg;

            BuildWindows(root);
            BuildToolbar(root);

            // 回首页：美术稿里没有这个按钮的位置，先放右上角做草稿
            UIKit.Btn(root, "Btn_Home", "首页", 1780, 34, 110, 52, UIKit.C(0x000000, 0.45f), () => app.Go(ScreenId.Home), 24, Color.white);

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
                b.onClick.AddListener(() =>
                {
                    if (idx == 0) app.EnterLevel();
                    else app.Toast("这一章还没有解锁。");
                });

                // 悬停描边（橙色，和底图里第三扇窗的描边同色）：只有开放的窗才有
                if (open)
                {
                    GameObject outline = BuildOutline(hit.transform, w.width, w.height);
                    outline.SetActive(false);
                    hit.gameObject.AddComponent<HoverOverlay>().Overlay = outline;
                }
            }

            // 草稿文字：第一扇窗下方写章名
            Rect w0 = Windows[0];
            firstLabel = UIKit.Label(root, "Text_Level_1", "第一章", w0.x - 20, w0.y + w0.height + 14, w0.width + 40, 70, 28,
                Color.white, TextAnchor.UpperCenter);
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

        /// <summary>左上角 5 个圆钮：一张合成图（420×86），上面叠 5 个透明点击区，每个 84 宽。缺图时用 5 个圆钮草稿。</summary>
        void BuildToolbar(RectTransform root)
        {
            Sprite tb = UIKit.LoadSprite(Res + "toolbar");
            System.Action[] acts =
            {
                () => BookPopup.Show(app),
                () => PlaybookPopup.Show(app),
                () => RecapPopup.Show(app),
                () => app.Toast("重置在地图里使用：进入关卡后点重置，只清空正在看的这一关。"),
                () => SettingsPopup.Show(app),
            };
            string[] names = { "Btn_Book", "Btn_Playbook", "Btn_Recap", "Btn_Reset", "Btn_Settings" };
            string[] labels = { "造景\n之书", "玩法", "剧情\n回放", "重置", "设置" };

            if (tb != null)
            {
                Image img = UIKit.Box(root, "Img_Toolbar", 36, 34, 420, 86, Color.white, false);
                img.sprite = tb;
                for (int i = 0; i < 5; i++)
                {
                    var act = acts[i];
                    Image hit = UIKit.Box(root, names[i], 36 + i * 84, 34, 84, 86, new Color(0, 0, 0, 0), true);
                    UIKit.MakeButton(hit).onClick.AddListener(() => act());
                }
            }
            else
            {
                for (int i = 0; i < 5; i++)
                {
                    var act = acts[i];
                    UIKit.RoundBtn(root, names[i], labels[i], 36 + i * 84, 34, 58, UIKit.Light, () => act(), 17);
                }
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
            hitDebug.SetActive(false);
        }

        public void Tick()
        {
            if (Input.GetKeyDown(KeyCode.H) && hitDebug != null) hitDebug.SetActive(!hitDebug.activeSelf);
        }

        public void OnShow()
        {
            // 第一章下方显示这一关的名字和是否点亮
            if (firstLabel == null || app.Pack.Levels.Count == 0) return;
            Level lv = app.Pack.Levels[0];
            firstLabel.text = "第一章\n" + lv.Name + (app.Session.IsLit(lv) ? " ✓" : "");
        }
    }
}
