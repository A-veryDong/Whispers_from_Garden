using UnityEngine;
using UnityEngine.UI;
using Wuyuan.Logic;

namespace Wuyuan.Game
{
    /// <summary>
    /// 关卡页（S16）：开场对话之后、进入地图之前。每个标记是一"大关"，目前只有第一章一个可点，其余锁住。
    /// 点第一章：序幕还没看过就先看序幕，否则直接进地图（见 GameApp.EnterLevel）。
    ///
    /// 位置来自 page1-level-relative.csv（1920×1080 画板）：
    ///   左上角 5 个圆钮图 (36,34) 420×86；关卡竖条标记 (676,139)、(370,392)、(154,295)，31×224；另有一个"选中态"在 (499,364)。
    /// CSV 里 4 个标记按 X 从左到右排开：154、370、499、676。哪个标记对应第几章美术没说，这里按从左到右当第 1~4 章，
    /// 只有最左边的开放。标记上的文字（章名）美术没给图，先用程序写的草稿文字。
    /// 缺图时退回色块草稿。
    /// </summary>
    public sealed class LevelSelectScreen
    {
        const string Res = "UI/LevelSelect/";

        readonly GameApp app;
        Text firstLabel;

        // 4 个标记的左上角位置（CSV），按从左到右排
        static readonly Vector2[] MarkerPos =
        {
            new Vector2(154, 295),
            new Vector2(370, 392),
            new Vector2(499, 364),
            new Vector2(676, 139),
        };

        public LevelSelectScreen(GameApp app, RectTransform root)
        {
            this.app = app;

            Sprite bg = UIKit.LoadSprite(Res + "level_bg");
            Image bgImg = UIKit.Box(root, "Img_Background", 0, 0, 1920, 1080, bg != null ? Color.white : UIKit.Bg, true);
            if (bg != null) bgImg.sprite = bg;

            BuildToolbar(root);
            BuildMarkers(root);

            // 回首页：美术稿里没有这个按钮的位置，先放右上角做草稿
            UIKit.Btn(root, "Btn_Home", "首页", 1780, 34, 110, 52, UIKit.C(0x000000, 0.45f), () => app.Go(ScreenId.Home), 24, Color.white);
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

        void BuildMarkers(RectTransform root)
        {
            Sprite normal = UIKit.LoadSprite(Res + "marker");
            Sprite selected = UIKit.LoadSprite(Res + "marker_selected");

            for (int i = 0; i < MarkerPos.Length; i++)
            {
                bool open = i == 0;
                Vector2 p = MarkerPos[i];
                string name = "Btn_Level_" + (i + 1);

                if (normal != null)
                {
                    if (open)
                    {
                        UIKit.ArtBtn(root, name, normal, selected, p.x, p.y, 31, 224, () => app.EnterLevel());
                    }
                    else
                    {
                        // 锁住的关：压暗，不响应点击
                        Image locked = UIKit.Box(root, name, p.x, p.y, 31, 224, new Color(1f, 1f, 1f, 0.4f), false);
                        locked.sprite = normal;
                    }
                }
                else
                {
                    if (open) UIKit.Btn(root, name, null, p.x, p.y, 31, 224, UIKit.Light, () => app.EnterLevel());
                    else UIKit.Box(root, name, p.x, p.y, 31, 224, UIKit.C(0x6F6F6F, 0.6f), false);
                }

                // 草稿文字：标记下方写章名（美术的标题文字没有导出）
                Text t = UIKit.Label(root, "Text_Level_" + (i + 1), open ? "第一章" : "？", p.x - 90, p.y + 232, 211, 70, 26,
                    Color.white, TextAnchor.UpperCenter);
                if (open) firstLabel = t;
            }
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
