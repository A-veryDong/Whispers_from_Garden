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

        /// <summary>说话人（显示名）→ 立绘。"Me" 没有立绘，不显示人物。</summary>
        readonly Dictionary<string, Sprite> portraits = new Dictionary<string, Sprite>();

        /// <summary>
        /// 开场对话页，按 Figma「对话」：深色底（原型里是主界面截图压暗，这里没有过场视频，先用纯色代替）、
        /// 左边立绘、底部大对话框、左上返回、右上跳过。只有张子笑有立绘，其他说话人先用色块代替。
        /// </summary>
        public AnimScreen(GameApp app, RectTransform root)
        {
            this.app = app;
            // 背景：主界面的底图 + 地图底图（地图区 381,97 1262×844），上面盖一层半透明灰色遮罩
            Image bgImg = UIKit.Box(root, "Bg", 0, 0, 1920, 1080, UIKit.C(0x15121F), true);
            Sprite bgSp = UIKit.LoadSprite("UI/Map/bg_main");
            if (bgSp != null) { bgImg.sprite = bgSp; bgImg.color = Color.white; }
            Image mapImg = UIKit.Box(root, "Img_MapBase", 381, 97, 1262, 844, Color.white);
            Sprite mapSp = UIKit.LoadSprite("Maps/map_base_p1");
            if (mapSp != null) mapImg.sprite = mapSp; else mapImg.color = new Color(0, 0, 0, 0);
            UIKit.Box(root, "Img_Mask", 0, 0, 1920, 1080, UIKit.C(0x1A1A22, 0.8f));
            portraits["Zhang Zixiao"] = UIKit.LoadSprite("UI/Dialogue/portrait_zhang");
            portraits["Zhao Hua"] = UIKit.LoadSprite("UI/Dialogue/portrait_zhao");
            portraits["Officer Zhou"] = UIKit.LoadSprite("UI/Dialogue/portrait_police");
            portrait = UIKit.Box(root, "Img_Portrait", 237, 151, 394, 929, Color.white);

            Image panel = UIKit.Box(root, "Panel_Dialogue", 19, 661, 1877, 380, Color.white, true);
            Sprite boxSp = UIKit.LoadSprite("UI/Dialogue/box");
            if (boxSp != null) panel.sprite = boxSp; else panel.color = UIKit.Dark;
            var b = panel.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => clicked = true);

            Image bar = UIKit.Box(root, "Img_NameBar", 24, 593, 674, 142, Color.white);
            Sprite barSp = UIKit.LoadSprite("UI/Dialogue/namebar");
            if (barSp != null) bar.sprite = barSp; else bar.color = UIKit.Panel;
            nameText = UIKit.Label(root, "Text_Name", "", 152, 622, 420, 50, 34, Color.white, TextAnchor.MiddleLeft, false);

            bodyText = UIKit.Label(root, "Text_Dialogue", "", 155, 735, 1580, 270, 28, UIKit.C(0xF0D6F5));
            bodyText.lineSpacing = 1.3f;

            Sprite btnSp = UIKit.LoadSprite("UI/Dialogue/btn_back");
            ShapeButton(root, "Btn_Back", btnSp, 32, 33, "Back", () => { Stop(); app.Go(ScreenId.Home); });
            ShapeButton(root, "Btn_Skip", btnSp, 1764, 33, "Skip", Finish);
        }

        internal static void ShapeButton(RectTransform root, string name, Sprite sp, float x, float y, string label, UnityEngine.Events.UnityAction onClick)
        {
            Image img = UIKit.Box(root, name, x, y, 130, 46, Color.white, true);
            if (sp != null) img.sprite = sp; else img.color = UIKit.C(0x3A3558);
            Button bt = UIKit.MakeButton(img);
            bt.onClick.AddListener(onClick);
            UIKit.Label(img.transform, "Text", label, 0, 0, 130, 46, 22, Color.white, TextAnchor.MiddleCenter, false);
        }

        /// <summary>张子笑有立绘；其他人用色块占位（人物表里的颜色，没有的用灰色）。</summary>
        void ShowPortrait(string speaker)
        {
            Sprite sp;
            if (portraits.TryGetValue(speaker, out sp) && sp != null)
            {
                // 立绘按高度 929 放在左边，水平中心和张子笑的立绘对齐（x≈434），宽度跟着图的比例走
                float h = speaker == "Zhang Zixiao" ? 929f : 1040f;   // 赵华和警官的立绘再大一些：脚底（屏幕底边）不动，向上放大
                float w = h * sp.rect.width / sp.rect.height;
                portrait.enabled = true;
                portrait.sprite = sp;
                portrait.color = Color.white;
                UIKit.SetRect(portrait.rectTransform, 434f - w / 2f, 1080f - h, w, h);
            }
            else portrait.enabled = false;   // "Me" 等没有立绘的说话人：不显示人物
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
                ShowPortrait(line.Speaker);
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
            // 序幕页：主界面的底图做背景，中间一块半透明深色底放地点名和序幕文字（正式的序幕插图还没有）
            Image bg = UIKit.Box(root, "Bg", 0, 0, 1920, 1080, UIKit.C(0x15121F), true);
            Sprite bgSp = UIKit.LoadSprite("UI/Map/bg_main");
            if (bgSp != null) { bg.sprite = bgSp; bg.color = Color.white; }
            var b = bg.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => app.FinishIntro());

            UIKit.Box(root, "Img_TextPanel", 460, 130, 1000, 800, UIKit.C(0x0D0B18, 0.72f));
            UIKit.Box(root, "Img_TitleRule", 560, 262, 800, 2, UIKit.C(0xC9AE78, 0.8f));
            caption = UIKit.Label(root, "Text_Caption", "", 460, 170, 1000, 70, 40, UIKit.C(0xE9D8A6), TextAnchor.MiddleCenter, false);
            intro = UIKit.Label(root, "Text_Intro", "", 560, 295, 800, 560, 26, UIKit.C(0xE8E0F4), TextAnchor.UpperLeft);
            intro.lineSpacing = 1.3f;
            UIKit.Label(root, "Text_Hint", "Click anywhere to continue", 460, 880, 1000, 36, 20, UIKit.C(0x9A94B0), TextAnchor.MiddleCenter, false);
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
