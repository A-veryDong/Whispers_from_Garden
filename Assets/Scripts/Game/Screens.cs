using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Wuyuan.Logic;

namespace Wuyuan.Game
{
    /// <summary>
    /// 首页：开始（重新开始）、继续、设置。
    /// 有美术图（Resources/UI/Home/）就用美术版；缺图时退回灰色色块草稿，位置按 HOME.png。
    /// </summary>
    public sealed class HomeScreen
    {
        readonly GameApp app;
        Button btnContinue;
        Image continueImg;

        public HomeScreen(GameApp app, RectTransform root)
        {
            this.app = app;
            if (!BuildArt(root)) BuildDraft(root);
        }

        /// <summary>
        /// 美术版。位置来自 page1-cover-relative.csv（1920×1080 画板）：两个按钮在 (133,752) 和 (133,855)，221×68.31，间距 103。
        /// "开始"按钮 CSV 里没有单独一行（和画板同名），按间距 103 推算在 (133,649)——这是推算，等美术确认。
        /// 底图自带标题和标语，所以不再画标题块和简介。底图 3840×2217，上下各有 28、29 像素透明边，裁掉后是 3840×2160。
        /// 按钮图上自带英文（Start Game / Continue / Settings），不是程序写的字。
        /// </summary>
        bool BuildArt(RectTransform root)
        {
            Sprite bg = UIKit.LoadSpriteTrimmed("UI/Home/cover_bg", 3840, 2217, 28, 29);
            Sprite start = UIKit.LoadSprite("UI/Home/btn_start");
            Sprite cont = UIKit.LoadSprite("UI/Home/btn_continue");
            Sprite sett = UIKit.LoadSprite("UI/Home/btn_settings");
            if (bg == null || start == null || cont == null || sett == null) return false;

            Image bgImg = UIKit.Box(root, "Img_Background", 0, 0, 1920, 1080, Color.white, true);
            bgImg.sprite = bg;

            // 位置来自《界面元素位置表_含Unity坐标》（Figma 核对过）：三个按钮 x=120，y=646 / 751 / 856，221×68.309，间距 105
            const float bx = 120f, bw = 221f, bh = 68.309f;
            UIKit.ArtBtn(root, "Btn_Restart", start, UIKit.LoadSprite("UI/Home/btn_start_pressed"), bx, 646f, bw, bh, () => app.StartNewGame());
            btnContinue = UIKit.ArtBtn(root, "Btn_Continue", cont, UIKit.LoadSprite("UI/Home/btn_continue_pressed"), bx, 751f, bw, bh, OnContinue);
            continueImg = btnContinue.GetComponent<Image>();
            UIKit.ArtBtn(root, "Btn_Settings", sett, UIKit.LoadSprite("UI/Home/btn_settings_pressed"), bx, 856f, bw, bh, () => SettingsPopup.Show(app));
            return true;
        }

        /// <summary>灰色色块草稿（没有美术图时用）。</summary>
        void BuildDraft(RectTransform root)
        {
            UIKit.Box(root, "Bg", 0, 0, 1920, 1080, UIKit.Bg, true);

            Image t1 = UIKit.Box(root, "Img_TitleBlock1", 1195, 145, 253, 537, UIKit.Panel);
            UIKit.Label(t1.transform, "Text", "Whispers\nfrom", 0, 40, 253, 480, 110, Color.white, TextAnchor.UpperCenter);
            Image t2 = UIKit.Box(root, "Img_TitleBlock2", 1479, 241, 253, 537, UIKit.Panel);
            UIKit.Label(t2.transform, "Text", "Garden", 0, 40, 253, 480, 110, Color.white, TextAnchor.UpperCenter);

            UIKit.Label(root, "Text_IntroLabel", "About", 1118, 832, 90, 44, 32, Color.black);
            UIKit.Label(root, "Text_IntroBody", "(Intro text to be added.)", 1195, 838, 537, 132, 26, UIKit.Dark);

            btnContinue = UIKit.Btn(root, "Btn_Continue", "Continue", 114, 723, 310, 62, UIKit.Dark, OnContinue, 30, Color.white);
            UIKit.Btn(root, "Btn_Restart", "New Game", 114, 813, 310, 62, UIKit.Dark, () => app.StartNewGame(), 30, Color.white);
            UIKit.Btn(root, "Btn_Settings", "Settings", 114, 903, 310, 62, UIKit.Dark, () => SettingsPopup.Show(app), 30, Color.white);
        }

        void OnContinue()
        {
            app.ContinueGame();
        }

        public void OnShow()
        {
            btnContinue.interactable = SaveStore.Has;
            // 美术没有给"继续"的禁用态图，没有存档时先把按钮压暗
            if (continueImg != null) continueImg.color = SaveStore.Has ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        }
    }

    /// <summary>过场动画页。没有 MP4，先用定时的文字占位。位置按 ANIMATION.png。</summary>
    public sealed class AnimScreen
    {
        readonly GameApp app;
        Text nameText;
        Text bodyText;
        Image portrait;
        Coroutine run;
        bool clicked;

        /// <summary>没有地图小人的说话人（"我""周警官"等）的占位头像色。美术补了头像之后换成图。</summary>
        static readonly Color NoPersonColor = new Color(0.55f, 0.55f, 0.6f, 1f);

        public AnimScreen(GameApp app, RectTransform root)
        {
            this.app = app;
            UIKit.Box(root, "Bg", 0, 0, 1920, 1080, UIKit.Bg, true);
            UIKit.Label(root, "Text_VideoHolder", "(Cutscene video placeholder)", 0, 300, 1920, 60, 36, UIKit.C(0x9A9A9A), TextAnchor.MiddleCenter);

            Image panel = UIKit.Box(root, "Panel_Dialogue", 0, 703, 1920, 377, UIKit.Dark, true);
            var b = panel.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => clicked = true);
            bodyText = UIKit.Label(panel.transform, "Text_Dialogue", "", 300, 60, 1400, 260, 38, Color.white);

            Image bar = UIKit.Box(root, "Img_NameBar", 215, 613, 400, 90, UIKit.Panel);
            nameText = UIKit.Label(bar.transform, "Text_Name", "Name", 0, 0, 400, 90, 34, Color.white, TextAnchor.MiddleCenter);
            portrait = UIKit.Box(root, "Img_Portrait", 19, 499, 225, 524, UIKit.Panel);

            UIKit.Btn(root, "Btn_Back", "←", 67, 63, 67, 75, UIKit.C(0xAAAAAA), () => { Stop(); app.Go(ScreenId.Home); }, 40);
            UIKit.Btn(root, "Btn_Skip", "Skip", 1526, 70, 350, 62, UIKit.Dark, Finish, 30, Color.white);
        }

        public void OnShow()
        {
            Stop();
            if (app.Cfg.SkipStory || app.Pack.Opening.Count == 0) { app.Go(ScreenId.LevelSelect); return; }
            run = app.StartCoroutine(Run());
        }

        void Stop()
        {
            if (run != null) app.StopCoroutine(run);
            run = null;
        }

        void Finish()
        {
            Stop();
            app.Go(ScreenId.LevelSelect);
        }

        IEnumerator Run()
        {
            /* 开场对话来自数据包，句数不限；先复制一份，避免播放中途数据变化 */
            var script = new List<StoryLine>(app.Pack.Opening);
            foreach (StoryLine line in script)
            {
                nameText.text = line.Speaker;
                Person who = app.Pack.FindPerson(line.Speaker);
                portrait.color = who != null ? ParseColor(who.Color) : NoPersonColor;
                bodyText.text = "";
                clicked = false;
                float t = 0f;
                string full = line.Text;
                while (bodyText.text.Length < full.Length)
                {
                    t += Time.unscaledDeltaTime * 40f; // 快速逐字显示
                    int n = Mathf.Min(full.Length, Mathf.FloorToInt(t));
                    if (clicked) { n = full.Length; clicked = false; }
                    bodyText.text = full.Substring(0, n);
                    yield return null;
                }
                float wait = 0f;
                clicked = false;
                while (wait < 1.6f && !clicked) { wait += Time.unscaledDeltaTime; yield return null; }
            }
            run = null;
            app.Go(ScreenId.LevelSelect);
        }

        static Color ParseColor(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : UIKit.Panel;
        }
    }

    /// <summary>每关开场（序幕页）：花窗配图加地点名。点击任意处继续。位置按“第一关卡-序幕.png”。</summary>
    public sealed class IntroScreen
    {
        readonly GameApp app;
        Text caption;
        Text intro;

        public IntroScreen(GameApp app, RectTransform root)
        {
            this.app = app;
            Image bg = UIKit.Box(root, "Bg", 0, 0, 1920, 1080, UIKit.Bg, true);
            var b = bg.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => app.FinishIntro());

            UIKit.Box(root, "Img_WindowFrame", 560, 35, 800, 925, UIKit.C(0xA8A8A8));
            UIKit.Box(root, "Img_Illustration", 592, 70, 736, 855, UIKit.C(0x6E3A24));
            intro = UIKit.Label(root, "Text_Intro", "", 620, 100, 680, 300, 28, UIKit.C(0xF1D9B5), TextAnchor.UpperCenter);
            caption = UIKit.Label(root, "Text_Caption", "", 0, 975, 1920, 60, 38, Color.black, TextAnchor.MiddleCenter);
            UIKit.Label(root, "Text_Hint", "Click anywhere to continue", 1500, 1020, 380, 40, 24, UIKit.C(0x808080), TextAnchor.MiddleRight);
        }

        public void OnShow()
        {
            Level lv = app.Session.CurrentLevel;
            caption.text = lv.Caption ?? lv.Name;
            intro.text = lv.Intro;
        }
    }

    /// <summary>尾声：占位。</summary>
    public sealed class EndScreen
    {
        readonly GameApp app;

        public EndScreen(GameApp app, RectTransform root)
        {
            this.app = app;
            UIKit.Box(root, "Bg", 0, 0, 1920, 1080, UIKit.Bg, true);
            UIKit.Label(root, "Text_Title", "Epilogue", 0, 300, 1920, 120, 90, UIKit.Dark, TextAnchor.MiddleCenter);
            UIKit.Label(root, "Text_Body", app.Pack.EndBody ?? "All five scenes are lit. The story of that night ends here.\n(Epilogue to be added.)", 360, 450, 1200, 200, 34, UIKit.C(0x606060), TextAnchor.UpperCenter);
            UIKit.Btn(root, "Btn_Home", "Back to Home", 805, 700, 310, 62, UIKit.Dark, () => app.Go(ScreenId.Home), 30, Color.white);
        }

        public void OnShow() { }
    }
}
