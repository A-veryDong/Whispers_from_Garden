using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Wuyuan.Logic;

namespace Wuyuan.Game
{
    public enum ScreenId { Home, Anim, Intro, Map, End, LevelSelect }

    /// <summary>设置：目前只保存状态，没有接音效和震动。</summary>
    public sealed class GameSettings
    {
        public bool Vibration;
        public bool Sound = true;
        public bool SkipStory;
        /// <summary>新手引导开关。</summary>
        public bool Tips = true;

        public static GameSettings Load()
        {
            return new GameSettings
            {
                Tips = PlayerPrefs.GetInt("wuyuan_tips", 1) == 1,
                Vibration = PlayerPrefs.GetInt("wuyuan_vib", 0) == 1,
                Sound = PlayerPrefs.GetInt("wuyuan_snd", 1) == 1,
                SkipStory = PlayerPrefs.GetInt("wuyuan_skip", 0) == 1,
            };
        }

        public void Save()
        {
            PlayerPrefs.SetInt("wuyuan_vib", Vibration ? 1 : 0);
            PlayerPrefs.SetInt("wuyuan_snd", Sound ? 1 : 0);
            PlayerPrefs.SetInt("wuyuan_skip", SkipStory ? 1 : 0);
            PlayerPrefs.SetInt("wuyuan_tips", Tips ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static class SaveStore
    {
        /// <summary>v4 和 v5.2 的存档分开存，坐标和人物都不同，不能混读。</summary>
        static string Key { get { return GameApp.UseV52 ? "wuyuan_save_v52" : "wuyuan_save_v1"; } }

        public static bool Has { get { return PlayerPrefs.HasKey(Key); } }

        public static void Save(GameSession s)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(s.ToSave()));
            PlayerPrefs.Save();
        }

        public static bool Load(GameSession s)
        {
            if (!Has) return false;
            try
            {
                SaveData d = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
                if (d == null) return false;
                s.LoadFrom(d);
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("读档失败，已忽略：" + e.Message);
                return false;
            }
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// 游戏入口：进入 Play 就自动建出整个界面，不依赖场景里摆什么。
    /// 持有关卡数据、进度、设置，负责页面切换、弹窗栈和提示条。
    /// </summary>
    public sealed class GameApp : MonoBehaviour
    {
        public static GameApp I { get; private set; }

        /// <summary>
        /// true：用 v5.2 的规则和数据（目前只有第 1 关）；false：回到 demo v4 的五关和旧规则，用来对照排查。
        /// </summary>
        public const bool UseV52 = true;

        public LevelPack Pack;
        public Engine Engine;
        public GameSession Session;
        public GameSettings Cfg;

        public RectTransform ScreenRoot;
        public RectTransform PopupRoot;
        RectTransform toastRoot;
        Text toastText;
        Image toastBg;
        Coroutine toastCo;

        readonly Dictionary<ScreenId, GameObject> screens = new Dictionary<ScreenId, GameObject>();
        readonly List<GameObject> popupStack = new List<GameObject>();

        public HomeScreen Home;
        public AnimScreen Anim;
        public IntroScreen Intro;
        public MapScreen Map;
        public EndScreen End;
        public LevelSelectScreen LevelSelect;
        public ScreenId Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null || FindObjectOfType<GameApp>() != null) return;
            var go = new GameObject("GameApp");
            DontDestroyOnLoad(go);
            go.AddComponent<GameApp>();
        }

        void Awake()
        {
            I = this;
            UIKit.LoadFont();
            Pack = UseV52 ? V52Pack.Create() : DemoV4Pack.Create();
            Engine = new Engine(Pack.Map, UseV52 ? RuleSet.V52() : RuleSet.Game());
            Session = new GameSession(Pack, Engine);
            Cfg = GameSettings.Load();
            BuildCanvas();

            Home = new HomeScreen(this, Register(ScreenId.Home));
            Anim = new AnimScreen(this, Register(ScreenId.Anim));
            Intro = new IntroScreen(this, Register(ScreenId.Intro));
            Map = new MapScreen(this, Register(ScreenId.Map));
            End = new EndScreen(this, Register(ScreenId.End));
            LevelSelect = new LevelSelectScreen(this, Register(ScreenId.LevelSelect));
            BuildToast();
            Go(ScreenId.Home);
        }

        RectTransform Register(ScreenId id)
        {
            RectTransform rt = UIKit.FullRect(ScreenRoot, "Screen_" + id);
            screens[id] = rt.gameObject;
            return rt;
        }

        void BuildCanvas()
        {
            var cgo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(UIKit.W, UIKit.H);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            ScreenRoot = UIKit.FullRect(cgo.transform, "Screens");
            PopupRoot = UIKit.FullRect(cgo.transform, "Popups");
            toastRoot = UIKit.FullRect(cgo.transform, "Toast");

            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(transform, false);
            }
        }

        void BuildToast()
        {
            toastBg = UIKit.Box(toastRoot, "ToastBg", 560, 100, 800, 56, UIKit.C(0x303030, 0.92f));
            toastText = UIKit.Label(toastBg.transform, "Text", "", 0, 0, 800, 56, 26, Color.white, TextAnchor.MiddleCenter);
            toastBg.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------
        // 页面
        // ------------------------------------------------------------------

        public void Go(ScreenId id)
        {
            foreach (var kv in screens) kv.Value.SetActive(kv.Key == id);
            Current = id;
            switch (id)
            {
                case ScreenId.Home: Home.OnShow(); break;
                case ScreenId.Anim: Anim.OnShow(); break;
                case ScreenId.Intro: Intro.OnShow(); break;
                case ScreenId.Map: Map.OnShow(); break;
                case ScreenId.End: End.OnShow(); break;
                case ScreenId.LevelSelect: LevelSelect.OnShow(); break;
            }
        }

        public void SaveNow()
        {
            SaveStore.Save(Session);
        }

        public void StartNewGame()
        {
            SaveStore.Clear();
            Session.Reset();
            TipStore.Reset();   // 重新开始：新手引导也从头来，并且重新打开 Tips 开关
            Cfg.Tips = true;
            Cfg.Save();
            Go(ScreenId.Anim);
        }

        public void ContinueGame()
        {
            if (!SaveStore.Load(Session)) return;
            if (Session.Ended) Go(ScreenId.End); else Go(ScreenId.LevelSelect);
        }

        /// <summary>
        /// 在关卡页点了一关：这一关的序幕还没看过就先看序幕，看过了直接进地图。
        /// 目前关卡页每个标记是一"大关"，只有第一章可点，它对应当前正在进行的那一关（Session.Cur）。
        /// </summary>
        public void EnterLevel()
        {
            if (Session.Ended) { Go(ScreenId.End); return; }
            if (!Session.IntroSeen.Contains(Session.Cur)) Go(ScreenId.Intro); else Go(ScreenId.Map);
        }

        /// <summary>序幕（关卡开场）结束，进入地图。</summary>
        public void FinishIntro()
        {
            Session.IntroSeen.Add(Session.Cur);
            SaveNow();
            Go(ScreenId.Map);
        }

        /// <summary>叙事和奖励都结束之后：下一关的序幕，或者尾声。</summary>
        public void AfterReward(StoryResult res)
        {
            SaveNow();
            // 奖励确认之后回关卡页（下一关已解锁），由玩家自己点进去；最后一关则进尾声
            if (res.Ended) Go(ScreenId.End);
            else Go(ScreenId.LevelSelect);
        }

        // ------------------------------------------------------------------
        // 弹窗栈
        // ------------------------------------------------------------------

        readonly HashSet<GameObject> noEsc = new HashSet<GameObject>();

        /// <summary>escClosable 为 false 的弹窗（叙事、奖励）不能用 Esc 关掉，否则流程会卡住。</summary>
        public RectTransform PushPopup(string name, bool escClosable = true)
        {
            RectTransform rt = UIKit.FullRect(PopupRoot, name);
            popupStack.Add(rt.gameObject);
            if (!escClosable) noEsc.Add(rt.gameObject);
            return rt;
        }

        public void ClosePopup(GameObject go)
        {
            popupStack.Remove(go);
            noEsc.Remove(go);
            if (go != null) Destroy(go);
        }

        public bool CloseTopPopup()
        {
            for (int i = popupStack.Count - 1; i >= 0; i--)
            {
                GameObject g = popupStack[i];
                if (g == null) { popupStack.RemoveAt(i); continue; }
                if (noEsc.Contains(g)) return false;
                popupStack.RemoveAt(i);
                Destroy(g);
                return true;
            }
            return false;
        }

        public bool HasPopup
        {
            get
            {
                popupStack.RemoveAll(g => g == null);
                return popupStack.Count > 0;
            }
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) CloseTopPopup();
            if (Current == ScreenId.Map && Map != null) Map.Tick();
            if (Current == ScreenId.LevelSelect && LevelSelect != null) LevelSelect.Tick();
        }

        // ------------------------------------------------------------------
        // 提示条
        // ------------------------------------------------------------------

        public void Toast(string msg, bool warn = false)
        {
            if (toastCo != null) StopCoroutine(toastCo);
            toastCo = StartCoroutine(ToastRoutine(msg, warn));
        }

        IEnumerator ToastRoutine(string msg, bool warn)
        {
            toastBg.gameObject.SetActive(true);
            toastBg.color = warn ? UIKit.C(0x7A2A2A, 0.94f) : UIKit.C(0x303030, 0.92f);
            toastText.text = msg;
            toastRoot.SetAsLastSibling();
            yield return new WaitForSeconds(2.2f);
            toastBg.gameObject.SetActive(false);
            toastCo = null;
        }
    }
}
