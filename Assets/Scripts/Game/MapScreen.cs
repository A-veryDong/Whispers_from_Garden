using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Wuyuan.Logic;

namespace Wuyuan.Game
{
    /// <summary>地图格子、素材的占位色。</summary>
    public static class Palette
    {
        public static Color Fog { get { return UIKit.C(0xBFBFBF); } }

        public static Color Cell(char s)
        {
            switch (s)
            {
                case '・': return UIKit.C(0xE9E1CC);
                case '路': return UIKit.C(0xCDBB92);
                case '廊': return UIKit.C(0xB99F78);
                case '漏': return UIKit.C(0xB99F78);
                case '台': return UIKit.C(0xD3C097);
                case '门': return UIKit.C(0xA9814C);
                case '洞': return UIKit.C(0x6E5A44);
                case '桥': return UIKit.C(0xA8814F);
                case '窗': return UIKit.C(0x7F93A8);
                case '墙': return UIKit.C(0x5E5E5E);
                case '楼': return UIKit.C(0x7B5E57);
                case '厅': return UIKit.C(0x8B6B61);
                case '轩': return UIKit.C(0x80625A);
                case '亭': return UIKit.C(0x8A6A5C);
                case '山': return UIKit.C(0x70806B);
                case '古': case '磊': case '篁': case '峰': return UIKit.C(0xE9E1CC);
                case '水': return UIKit.C(0x7FA8B8);
                case '湾': return UIKit.C(0x8DB6C4);
                // ---- v5.1 / v5.2 新增的符号 ----
                case '假': case '坛': case '凳': case '架': return UIKit.C(0xE9E1CC); // 预置景物，底色同空地，上面另画标记
                case '阶': return UIKit.C(0xD3C097);
                case '蹬': return UIKit.C(0xB6A47E);
                case '栏': return UIKit.C(0x8C6A4E);
                case '靠': return UIKit.C(0x9A7452);
                case '岸': return UIKit.C(0x8C8C7A);
                case '井': return UIKit.C(0x6E7F86);
                case '空': return UIKit.C(0xA8BDCD); // 空窗：比花窗墙浅，视线完全穿过
                default: return Color.magenta;
            }
        }

        public static string Glyph(char s)
        {
            switch (s)
            {
                case '门': case '洞': case '桥': case '窗': case '漏': case '楼': case '厅': case '轩': case '亭': case '台':
                case '阶': case '蹬': case '栏': case '靠': case '岸': case '井': case '空': return s.ToString();
                default: return null;
            }
        }

        public static Color Kind(string k)
        {
            switch (k)
            {
                case "石": return UIKit.C(0x9A9A9A);
                case "竹": return UIKit.C(0x5FAE5F);
                case "树": return UIKit.C(0x2E7D32);
                case "花": return UIKit.C(0xE57BAA);
                case "草": return UIKit.C(0xB7D98F);
                case "蕉": return UIKit.C(0x86C16A);
                case "笋": return UIKit.C(0x8F8F7A);
                case "矶": return UIKit.C(0x6B7F8F);
                case "峰": return UIKit.C(0x555555);
                // ---- v5.2 ----
                case "人": return UIKit.C(0xC8553D);
                case "假": return UIKit.C(0x777777);
                case "坛": return UIKit.C(0xB5688E);
                case "凳": return UIKit.C(0x9A8F7A);
                case "架": return UIKit.C(0x7A5C3A);
                default: return Color.gray;
            }
        }
    }

    /// <summary>
    /// 地图主界面：顶栏、地图视口、物件库、证词清单抽屉、证词气泡。
    /// 位置按“大地图界面.png”和各状态图，骨架阶段全部是色块占位。
    /// </summary>
    public sealed class MapScreen
    {
        const float CS = 100f;               // 一格在地图内容坐标里的边长
        const float VX = 381f, VY = 97f, VW = 1262f, VH = 844f;   // Figma Area_Map
        const float BW = 328f;                // 证词气泡宽度（Figma Bubble 328）

        sealed class NpcView
        {
            public string Who;
            public RectTransform Rt;
            public Image Img;
            public Image Body;   // Q 版小人的身体图（没有图时为 null）
            public Vector2 Pos;
            public Vector2 Target;
            public Color Base;
        }

        readonly GameApp app;
        readonly RectTransform root;
        GameSession S { get { return app.Session; } }
        Engine E { get { return app.Engine; } }
        MapData M { get { return app.Pack.Map; } }
        Level Lv(int i) { return app.Pack.Levels[i]; }

        // 顶栏
        readonly Image[] navLock = new Image[5];     // 5 个地图图标本身，未解锁的调暗
        Image btnAllImg, btnCurImg;

        // 地图
        RectTransform viewport, content;
        RectTransform cellLayer, presetLayer, hlLayer, atomLayer, previewLayer, routeLayer, npcLayer, fxLayer, actionLayer;
        Image[,] cellImg;
        Text[,] cellTxt;
        readonly Dictionary<string, NpcView> npcs = new Dictionary<string, NpcView>();
        Canvas canvas;

        // 镜头
        int viewLevel;
        bool viewAll;
        float scale = 1f, tScale = 1f;
        Vector2 offset, tOffset;

        // 手里拿着的
        string heldKind, heldCombo;
        int heldRot;
        bool hasLastPreview;
        Pos lastPreviewCell;
        int lastPreviewRot = -1;

        // 选中的人物和证词
        string selWho;
        int selSeg = -1;
        GameObject bubble;

        // 底图：Resources/Maps/map_base_p1.png … p5.png，有的话盖住色块，格子仍然只负责逻辑
        RectTransform baseLayer;
        RectTransform gridLayer;
        /// <summary>当前气泡的实际高度（随证词和所想的文字长度变）。</summary>
        float bubbleH_ = 290f;
        /// <summary>每个有底图的 part：底图图片，和校准值（x、y 平移，z 缩放）。</summary>
        readonly Dictionary<int, Image> baseImgs = new Dictionary<int, Image>();
        readonly Dictionary<int, Vector3> baseAdj = new Dictionary<int, Vector3>();
        bool[] partHasBase;
        readonly List<KeyValuePair<GameObject, MapCell>> presetMarks = new List<KeyValuePair<GameObject, MapCell>>();

        // 长按操作
        List<Pos> actionCells;
        string actionCombo;
        Button btnRemove, btnRotate;

        // 点击和拖动
        bool pressing, dragged, longHandled;
        float pressT;
        Vector2 pressPos;

        // 物件库
        /// <summary>物件库里素材格的数量上限：8 种库存素材加上"人"。每关只显示本关可用的那几种。</summary>
        const int SlotCount = 9;
        readonly Button[] atomBtns = new Button[SlotCount];
        readonly Image[] atomImgs = new Image[SlotCount];
        readonly Text[] atomCounts = new Text[SlotCount];
        readonly Image[] atomArt = new Image[SlotCount];
        /// <summary>每个格子当前对应的素材种类（随关卡变化）。</summary>
        readonly string[] slotKind = new string[SlotCount];
        RectTransform comboLayer;

        /// <summary>素材 → 物件库图片名（Resources/UI/Library/atom_xxx[_sel].png）。矶暂时借用石的图。</summary>
        static readonly Dictionary<string, string> AtomArtName = new Dictionary<string, string>
        {
            { "石", "stone" }, { "竹", "bamboo" }, { "树", "tree" }, { "花", "flower" }, { "草", "mondo" },
            { "蕉", "banana" }, { "笋", "spire" }, { "矶", "stone" }, { "人", "person" },
        };
        const float AtomW = 92f, AtomH = 85f;   // 摆在格子里的素材图大小（物件库里是 109×101，按比例缩小一点放进 100 的格子）
        static readonly Dictionary<string, Sprite> atomSprites = new Dictionary<string, Sprite>();

        /// <summary>素材在地图上的图（和物件库同一张），带缓存。没有图返回 null。</summary>
        static Sprite AtomSprite(string kind)
        {
            Sprite sp;
            if (atomSprites.TryGetValue(kind, out sp) && sp != null) return sp;
            string art;
            if (!AtomArtName.TryGetValue(kind, out art)) return null;
            sp = UIKit.LoadSprite("UI/Library/atom_" + art);
            atomSprites[kind] = sp;
            return sp;
        }

        /// <summary>组合 → 卡片图片名。没有图的组合用色块卡片。</summary>
        static readonly Dictionary<string, string> ComboArtName = new Dictionary<string, string>
        {
            { "huatai", "huatai" }, { "qiangjiao", "zhushi" },
        };

        // 抽屉
        GameObject drawer;
        RectTransform drawerContent;
        bool drawerOpen;

        LevelCheck chk;
        int npcLevel = -1;
        static readonly string[] CnNum = { "一", "二", "三", "四", "五", "六", "七", "八", "九" };

        public MapScreen(GameApp app, RectTransform root)
        {
            this.app = app;
            this.root = root;
            canvas = app.ScreenRoot.GetComponentInParent<Canvas>();
            Build();
        }

        // ==================================================================
        // 搭界面
        // ==================================================================

        void Build()
        {
            Image bg = UIKit.Box(root, "Bg", 0, 0, 1920, 1080, UIKit.Bg, true);
            Sprite bgArt = UIKit.LoadSprite("UI/Map/bg_main");
            if (bgArt != null) { bg.sprite = bgArt; bg.color = Color.white; }
            BuildViewport();
            BuildLibrary();      // 旧的右侧物件库，第二阶段换成底部横条；先建它，让顶部图标盖在它上面
            BuildBars();
            BuildActionButtons();
            BuildDrawer();
            tips = new TipLayer(root);
            BuildTipDefs();
        }

        RectTransform Layer(string name)
        {
            return UIKit.Rect(content, name, 0, 0, content.sizeDelta.x, content.sizeDelta.y);
        }

        void BuildViewport()
        {
            viewport = UIKit.Rect(root, "Area_Map", VX, VY, VW, VH);
            var vbg = viewport.gameObject.AddComponent<Image>();
            vbg.color = new Color(0, 0, 0, 0);
            vbg.raycastTarget = false;
            viewport.gameObject.AddComponent<RectMask2D>();

            Image catcher = UIKit.Box(viewport, "InputCatcher", 0, 0, VW, VH, new Color(0, 0, 0, 0), true);
            catcher.gameObject.AddComponent<MapInput>().Owner = this;

            content = UIKit.Rect(viewport, "Content", 0, 0, M.Cols * CS, M.Rows * CS);
            baseLayer = Layer("Base");
            cellLayer = Layer("Cells");
            presetLayer = Layer("Presets");
            hlLayer = Layer("Highlights");
            atomLayer = Layer("Atoms");
            previewLayer = Layer("Preview");
            actionLayer = Layer("Action");
            routeLayer = Layer("Routes");
            npcLayer = Layer("Npcs");
            fxLayer = Layer("Fx");
            gridLayer = Layer("Grid");   // 校准用的格子线，按 G 开关，默认隐藏
            gridLayer.gameObject.SetActive(false);

            BuildBaseImages();

            cellImg = new Image[M.Rows, M.Cols];
            cellTxt = new Text[M.Rows, M.Cols];
            for (int r = 0; r < M.Rows; r++)
                for (int c = 0; c < M.Cols; c++)
                {
                    MapCell cell = M.Cells[r, c];
                    if (cell == null) continue;
                    Image img = UIKit.Box(cellLayer, "c", c * CS, r * CS, CS - 2, CS - 2, Palette.Cell(cell.Sym));
                    cellImg[r, c] = img;
                    string g = Palette.Glyph(cell.Sym);
                    if (g != null) cellTxt[r, c] = UIKit.Label(img.transform, "g", g, 0, 0, CS - 2, CS - 2, 36, UIKit.C(0xFFFFFF, 0.85f), TextAnchor.MiddleCenter, false);

                    SymbolInfo si = SymbolTable.Get(cell.Sym);
                    if (si.Preset != null)
                    {
                        string k = si.Preset;
                        Color pc = Palette.Kind(k) * 0.8f;
                        pc.a = 1f;
                        Image m = UIKit.Box(presetLayer, "preset", c * CS + 12, r * CS + 12, CS - 26, CS - 26, pc);
                        UIKit.Label(m.transform, "t", cell.Sym.ToString(), 0, 0, CS - 26, CS - 26, 40, Color.white, TextAnchor.MiddleCenter, false);
                        presetMarks.Add(new KeyValuePair<GameObject, MapCell>(m.gameObject, cell));
                    }
                }
        }

        /// <summary>
        /// 每个 part 可以有一张底图：Resources/Maps/map_base_p1.png … p5.png，
        /// 尺寸 = 格子数 × 每格像素，铺在这个 part 所在的格子上。有底图的 part，色块地块和预置景物标记会隐藏，
        /// 但格子仍然负责摆放、视线、区域这些逻辑。建筑、假山这类跨多格的东西直接画在底图里。
        /// </summary>
        void BuildBaseImages()
        {
            partHasBase = new bool[M.Parts.Count];
            for (int i = 0; i < M.Parts.Count; i++)
            {
                PartDef p = M.Parts[i];
                Texture2D tex = Resources.Load<Texture2D>("Maps/map_base_" + p.Key.ToLowerInvariant());
                if (tex == null) continue;
                partHasBase[i] = true;
                Image img = UIKit.Box(baseLayer, "base_" + p.Key, p.OriginC * CS, p.OriginR * CS, p.W * CS, p.H * CS, Color.white);
                img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                baseImgs[i] = img;
                baseAdj[i] = LoadBaseAdj(p.Key);
                ApplyBase(i);
            }
        }

        // ------------------------------------------------------------------
        // 底图校准（G 显示格子线；方向键平移，Shift 加快；[ ] 缩放；K 显示数值）。校准值存在本机，不进仓库
        // ------------------------------------------------------------------

        static Vector3 LoadBaseAdj(string key)
        {
            string k = "wuyuan_base2_" + key;   // 换了底图基准，旧的 wuyuan_base_ 校准值作废
            return new Vector3(PlayerPrefs.GetFloat(k + "_dx", 0f), PlayerPrefs.GetFloat(k + "_dy", 0f), PlayerPrefs.GetFloat(k + "_sc", 1f));
        }

        void SaveBaseAdj(string key, Vector3 a)
        {
            string k = "wuyuan_base2_" + key;
            PlayerPrefs.SetFloat(k + "_dx", a.x);
            PlayerPrefs.SetFloat(k + "_dy", a.y);
            PlayerPrefs.SetFloat(k + "_sc", a.z);
            PlayerPrefs.Save();
        }

        void ApplyBase(int part)
        {
            PartDef p = M.Parts[part];
            Vector3 a = baseAdj[part];
            Rect f = BaseRect(p);
            UIKit.SetRect(baseImgs[part].rectTransform, f.x + a.x, f.y + a.y, f.width * a.z, f.height * a.z);
        }

        /// <summary>
        /// 底图在内容坐标里的位置和大小。底图是 1262×844，里面的暗格点量出来：
        /// 12×8 格的左上角在图上 (68.8, 16.9)，格宽 97.3、格高 96.65（像素）。
        /// 换成每格 100 的内容坐标后，整张图就是 1297×873.3，左上角在 (-70.7, -17.5)。
        /// 其他 part 没有量过，先让整张图铺满它自己的格子。
        /// </summary>
        static Rect BaseRect(PartDef p)
        {
            if (p.Key == "P1") return new Rect(p.OriginC * CS - 70.7f, p.OriginR * CS - 17.5f, 1297f, 873.3f);
            return new Rect(p.OriginC * CS, p.OriginR * CS, p.W * CS, p.H * CS);
        }

        void BuildGrid()
        {
            UIKit.ClearChildren(gridLayer);
            PartDef p = M.Parts[Lv(viewLevel).Part];
            Color line = UIKit.C(0xFF2020, 0.8f);
            for (int c = 0; c <= p.W; c++) UIKit.Box(gridLayer, "v", (p.OriginC + c) * CS - 1, p.OriginR * CS, 2, p.H * CS, line);
            for (int r = 0; r <= p.H; r++) UIKit.Box(gridLayer, "h", p.OriginC * CS, (p.OriginR + r) * CS - 1, p.W * CS, 2, line);
        }

        void HandleCalibrate()
        {
            if (Input.GetKeyDown(KeyCode.G))
            {
                bool on = !gridLayer.gameObject.activeSelf;
                gridLayer.gameObject.SetActive(on);
                if (on) BuildGrid();
            }
            if (!gridLayer.gameObject.activeSelf) return;
            int part = Lv(viewLevel).Part;
            if (!baseImgs.ContainsKey(part)) return;

            Vector3 a = baseAdj[part];
            float step = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 5f : 1f;
            bool changed = false;
            if (Input.GetKeyDown(KeyCode.LeftArrow)) { a.x -= step; changed = true; }
            if (Input.GetKeyDown(KeyCode.RightArrow)) { a.x += step; changed = true; }
            if (Input.GetKeyDown(KeyCode.UpArrow)) { a.y -= step; changed = true; }
            if (Input.GetKeyDown(KeyCode.DownArrow)) { a.y += step; changed = true; }
            if (Input.GetKeyDown(KeyCode.LeftBracket)) { a.z -= 0.005f; changed = true; }
            if (Input.GetKeyDown(KeyCode.RightBracket)) { a.z += 0.005f; changed = true; }
            if (changed)
            {
                baseAdj[part] = a;
                ApplyBase(part);
                SaveBaseAdj(M.Parts[part].Key, a);
            }
            if (Input.GetKeyDown(KeyCode.K))
            {
                string msg = "Base art calibration " + M.Parts[part].Key + ": x=" + a.x + " y=" + a.y + " scale=" + a.z.ToString("0.000");
                Debug.Log(msg);
                app.Toast(msg);
            }
        }

        void BuildBars()
        {
            // ---- 左上：设置菜单 Panel_SettingsMenu (32,39) 420×86 ----
            RectTransform menu = UIKit.Rect(root, "Panel_SettingsMenu", 206, 38, 420, 86);   // Figma：左边让给 Return 按钮，菜单移到 (206,38)
            Image menuArt = UIKit.Box(menu, "Img_Menu", 0, 0, 420, 86, Color.white);
            Sprite menuSp = UIKit.LoadSprite("UI/Map/menu_top_left");
            if (menuSp != null) menuArt.sprite = menuSp; else menuArt.color = UIKit.C(0xFFFFFF, 0.15f);

            // 图标圆心大约在 48/134/218/305/392；点击区按图标中心各取 80 宽
            string[] mNames = { "Book", "Playbook", "Recap", "Reset", "Settings" };
            float[] mCx = { 48f, 134f, 218f, 305f, 392f };
            UnityEngine.Events.UnityAction[] mAct =
            {
                () => BookPopup.Show(app), () => PlaybookPopup.Show(app), () => RecapPopup.Show(app), OnReset, () => SettingsPopup.Show(app)
            };
            for (int i = 0; i < 5; i++)
            {
                HitZone(menu, "Btn_" + mNames[i], mCx[i] - 40f, 0f, 80f, 86f, mAct[i]);
            }

            // 左上角 Return 按钮（Figma：(45,24) 155×92），回到关卡页
            Sprite retSp = UIKit.LoadSprite("UI/LevelSelect/return");
            if (retSp != null)
            {
                Image retImg = UIKit.Box(root, "Btn_Return", 45, 24, 155, 92, Color.white, true);
                retImg.sprite = retSp;
                UIKit.MakeButton(retImg).onClick.AddListener(OnBack);
            }
            else UIKit.Btn(root, "Btn_Return", "Return", 60, 40, 130, 56, UIKit.C(0x3A3558), OnBack, 24, Color.white);

            // ---- 右上：关卡导航 Panel_LevelNavigation (1302,32) 557×93 ----
            RectTransform nav = UIKit.Rect(root, "Panel_LevelNavigation", 1302, 32, 557, 93);
            float[] nx = { 0f, 115f, 240f, 360f, 480f };
            float[] nw = { 74f, 77f, 74f, 72f, 77f };
            // 把整张图按图标切成 5 个图标 + 4 段虚线连接，这样可以单独给某个图标变暗或变亮
            Texture2D navTex = Resources.Load<Texture2D>("UI/Map/level_nav");
            float sx = navTex != null ? navTex.width / 557f : 1f;
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                navLock[i] = NavSlice(nav, navTex, sx, "Badge_" + (i + 1), nx[i], nw[i]);
                if (i < 4) NavSlice(nav, navTex, sx, "Link_" + (i + 1), nx[i] + nw[i], nx[i + 1] - nx[i] - nw[i]);
                HitZone(nav, "Btn_Map" + (i + 1), nx[i], 0f, nw[i], 93f, () => OnNavClick(idx));
            }

            // ---- Panel_ViewControls (1760.878,177) 95.122×165.524：Map Overview / Fit Level / 放大缩小 ----
            // 图片比设计稿里的框略大（带发光边），所以按框的中心摆
            btnAllImg = ViewArt("Btn_ViewAll", "UI/Map/view_all", 1760.878f, 177f, 95.122f, 26.951f, 98f, 29f, OnViewAll);
            btnCurImg = ViewArt("Btn_ViewCurrent", "UI/Map/view_fit", 1760.878f, 215.049f, 95.122f, 26.951f, 98f, 29f, OnViewCurrent);
            Image zoomArt = UIKit.Box(root, "Img_Zoom", 1760.878f + 62.122f + 14.9f - 21.5f, 258f + 42.26f - 45f, 43f, 90f, Color.white);
            Sprite zs = UIKit.LoadSprite("UI/Map/zoom");
            if (zs != null) zoomArt.sprite = zs; else zoomArt.color = UIKit.C(0x303048);
            HitZone(root, "Btn_ZoomIn", 1760.878f + 62.122f - 4f, 258f - 4f, 38f, 46f, () => ZoomBy(1.25f));
            HitZone(root, "Btn_ZoomOut", 1760.878f + 62.122f - 4f, 258f + 42f, 38f, 46f, () => ZoomBy(0.8f));
        }

        Image ViewArt(string name, string res, float x, float y, float w, float h, float imgW, float imgH, UnityEngine.Events.UnityAction onClick)
        {
            Image img = UIKit.Box(root, name, x + w / 2f - imgW / 2f, y + h / 2f - imgH / 2f, imgW, imgH, Color.white, true);
            Sprite sp = UIKit.LoadSprite(res);
            if (sp != null) img.sprite = sp; else img.color = UIKit.C(0x303048);
            Button b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(onClick);
            return img;
        }

        /// <summary>以地图区中心为准缩放（和滚轮一样的算法）。</summary>
        void ZoomBy(float factor)
        {
            Vector2 m = new Vector2(VW / 2f, -VH / 2f);
            float s2 = Mathf.Clamp(scale * factor, 0.12f, 2.5f);
            float px = (m.x - offset.x) / scale, py = (m.y - offset.y) / scale;
            scale = tScale = s2;
            offset = tOffset = new Vector2(m.x - px * s2, m.y - py * s2);
            Apply();
        }

        static Image NavSlice(Transform parent, Texture2D tex, float sx, string name, float x, float w)
        {
            Image img = UIKit.Box(parent, name, x, 0f, w, 93f, Color.white);
            if (tex != null)
                img.sprite = Sprite.Create(tex, new Rect(x * sx, 0f, w * sx, tex.height), new Vector2(0.5f, 0.5f), 100f);
            return img;
        }

        /// <summary>透明点击区。</summary>
        static Button HitZone(Transform parent, string name, float x, float y, float w, float h, UnityEngine.Events.UnityAction onClick)
        {
            Image img = UIKit.Box(parent, name, x, y, w, h, new Color(1, 1, 1, 0), true);
            Button b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(onClick);
            return b;
        }

        void OnNavClick(int i)
        {
            if (i >= app.Pack.Levels.Count) { app.Toast("This chapter is not unlocked yet.", true); return; }
            SelectLevel(i);
        }

        void BuildLibrary()
        {
            // 底部物件库横条 Panel_Library (29,871) 1860×173。底板图自带两盏灯和 Limited Items / Item Presets 竖标签
            Image panel = UIKit.Box(root, "Panel_Library", 27, 869, 1872, 181, Color.white, true);
            Sprite panelSp = UIKit.LoadSprite("UI/Library/panel");
            if (panelSp != null) panel.sprite = panelSp; else panel.color = UIKit.C(0x1C1C2E);

            // 底板图里原来画的竖排标签已经抹掉了；用单独的标签牌（label_limited / label_combo）转 90° 横着放
            LabelPlate("Img_LabelLimited", "UI/Library/label_limited", 141f, 904.3f);
            LabelPlate("Img_LabelPresets", "UI/Library/label_combo", 1274f, 904.3f);

            /* 素材格先全部建好，位置、图和数量在 RefreshLibrary 里按本关可用的素材定 */
            for (int i = 0; i < SlotCount; i++)
            {
                int idx = i;
                Image hit = UIKit.Box(root, "Slot_Atom_" + (i + 1), 0, 0, 109, 101, new Color(1, 1, 1, 0), true);
                Button b = hit.gameObject.AddComponent<Button>();
                b.targetGraphic = hit;
                b.transition = Selectable.Transition.None;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.onClick.AddListener(() => ToggleAtom(slotKind[idx]));
                atomBtns[i] = b;
                atomImgs[i] = hit;
                atomArt[i] = UIKit.Box(hit.transform, "Art", 0, 0, 109, 101, Color.white);
                atomCounts[i] = UIKit.Label(hit.transform, "Count", "", 28, 70, 76, 30, 24, Color.white, TextAnchor.MiddleRight, false);
                b.gameObject.SetActive(false);
            }

            comboLayer = UIKit.Rect(root, "Layer_Combos", 0, 0, 1920, 1080);
        }

        /// <summary>标签牌：转 90° 之后，左上角放在 (x, y)（和原来竖排标签牌的左上角位置一致）。</summary>
        void LabelPlate(string name, string res, float x, float y)
        {
            Sprite sp = UIKit.LoadSprite(res);
            if (sp == null) return;
            Image img = UIKit.Box(root, name, 0, 0, 33f, 108f, Color.white);
            img.sprite = sp;
            RectTransform rt = img.rectTransform;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x + 108f * 0.85f / 2f, -(y + 33f * 0.85f / 2f));
            rt.localRotation = Quaternion.Euler(0f, 0f, 90f);   // 逆时针转 90°，竖排的字就变成横排
            rt.localScale = new Vector3(0.85f, 0.85f, 1f);
        }

        void BuildActionButtons()
        {
            btnRemove = UIKit.RoundBtn(root, "Btn_Remove", "✕", 0, 0, 44, UIKit.Light, OnRemoveAction, 26);
            btnRotate = UIKit.RoundBtn(root, "Btn_Rotate", "↻", 0, 0, 44, UIKit.Light, OnRotateAction, 26);
            btnRemove.gameObject.SetActive(false);
            btnRotate.gameObject.SetActive(false);
        }

        void BuildDrawer()
        {
            // 证词清单：常驻在地图左边 (45,216)，图 331×599；列表区在图里的暗色框内
            RectTransform d = UIKit.Rect(root, "Panel_Testimonies", 45, 216, 331, 599);
            var img = d.gameObject.AddComponent<Image>();
            Sprite sp = UIKit.LoadSprite("UI/Map/drawer");
            if (sp != null) img.sprite = sp; else img.color = UIKit.C(0x2A2540);
            img.raycastTarget = true;
            UIKit.VScroll(d, "Scroll", 46, 94, 192, 424, out drawerContent);
            drawer = d.gameObject;
            drawerOpen = false;   // 现在常驻，不再是盖在地图上的抽屉；drawerOpen 恒为 false，别的地方不用再因为它拦截点击
        }

        // ==================================================================
        // 进入和镜头
        // ==================================================================

        public void OnShow()
        {
            viewLevel = S.Cur;
            viewAll = false;
            levelShownAt = lastProgressAt = Time.unscaledTime;
            everSelected = false;
            activeTip = null;
            if (tips != null) tips.Hide();
            sessionTips.Clear();
            ClearHeld();
            HideAction();
            CloseBubble();
            CloseDrawer();
            BuildNpcs();
            FitPart(viewLevel, true);
            Refresh();
            if (!S.Ended && S.IsLit(S.CurrentLevel) && !S.StoryDone.Contains(S.Cur))
                app.StartCoroutine(DelayedStory(S.Cur));
        }

        void Apply()
        {
            content.localScale = new Vector3(scale, scale, 1f);
            content.anchoredPosition = offset;
        }

        void FitRect(float x0, float y0, float w, float h, bool instant, float fill = 0.92f)
        {
            float s = Mathf.Min(VW * fill / w, VH * fill / h);
            tScale = s;
            tOffset = new Vector2((VW - w * s) / 2f - x0 * s, y0 * s - (VH - h * s) / 2f);
            if (instant) { scale = tScale; offset = tOffset; Apply(); }
        }

        void FitPart(int levelIndex, bool instant)
        {
            PartDef p = M.Parts[Lv(levelIndex).Part];
            if (p.Key == "P1") { Rect f = BaseRect(p); FitRect(f.x, f.y, f.width, f.height, instant, 1f); return; }   // 底图正好是地图区大小，整张铺满
            FitRect(p.OriginC * CS, p.OriginR * CS, p.W * CS, p.H * CS, instant);
        }

        void FitAll(bool instant)
        {
            FitRect(0, 0, M.Cols * CS, M.Rows * CS, instant);
        }

        void OnViewAll()
        {
            viewAll = true;
            FitAll(false);
            RefreshTopBar();
        }

        void OnViewCurrent()
        {
            SelectLevel(S.Cur);
        }

        public void SelectLevel(int i)
        {
            if (i > S.Cur) { app.Toast("This area is still under fog. Get here first.", true); return; }
            viewLevel = i;
            viewAll = false;
            ClearHeld();
            HideAction();
            CloseBubble();
            BuildNpcs();
            FitPart(i, false);
            Refresh();
        }

        /// <summary>屏幕坐标 → 地图格子。</summary>
        bool CellAt(Vector2 screen, out Pos cell)
        {
            Vector2 l;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(content, screen, null, out l);
            int c = Mathf.FloorToInt(l.x / CS), r = Mathf.FloorToInt(-l.y / CS);
            cell = new Pos(r, c);
            return r >= 0 && r < M.Rows && c >= 0 && c < M.Cols && M.Cells[r, c] != null;
        }

        /// <summary>地图内容坐标（x, 向下的 y）→ 页面坐标（和 Figma 的 X、Y 同一套）。</summary>
        Vector2 ContentToRoot(float px, float pyDown)
        {
            return new Vector2(VX + offset.x + px * scale, VY - offset.y + pyDown * scale);
        }

        // ==================================================================
        // 刷新
        // ==================================================================

        public void Refresh()
        {
            chk = S.CheckFor(viewLevel);
            hasLastPreview = false;
            // 记录最近一次"有进展"的时间（成立的证词数或摆下的东西变了），卡住提示用
            int okNow = 0;
            foreach (SegResult sr in chk.Segs) if (sr.Result == EvalResult.Ok) okNow++;
            if (okNow != lastOkCount || S.Atoms.Count != lastAtomCount)
            {
                lastOkCount = okNow;
                lastAtomCount = S.Atoms.Count;
                lastProgressAt = Time.unscaledTime;
            }
            RefreshCells();
            RefreshAtoms();
            RefreshNpcTargets();
            RefreshRoutes();
            RefreshHighlights();
            RefreshLibrary();
            RefreshTopBar();
            RefreshDrawer();
            if (bubble != null) BuildBubble();
        }

        bool InViewPart(Pos p)
        {
            MapCell c = M.CellAt(p);
            return c != null && c.Parts.Count == 1 && c.Parts[0] == Lv(viewLevel).Part;
        }

        void RefreshCells()
        {
            bool holding = heldKind != null || heldCombo != null;
            int part = Lv(viewLevel).Part;
            for (int r = 0; r < M.Rows; r++)
                for (int c = 0; c < M.Cols; c++)
                {
                    Image img = cellImg[r, c];
                    if (img == null) continue;
                    MapCell cell = M.Cells[r, c];
                    bool seen = cell.Parts.Any(p => p <= S.Cur);
                    bool hasBase = cell.Parts.Any(p => partHasBase[p]);
                    Color col = !seen ? Palette.Fog : hasBase ? new Color(0, 0, 0, 0) : Palette.Cell(cell.Sym);
                    bool inView = viewAll || cell.Parts.Contains(part);   // 别的关的格子不画，免得从底图透明边缘露出来（橙色描边）
                    if (!inView) col = new Color(0, 0, 0, 0);
                    if (seen && holding && inView)
                    {
                        Slot sl = E.SlotOf(r, c, part);
                        if (sl != Slot.None && !S.Atoms.ContainsKey(new Pos(r, c)))
                            col = hasBase ? UIKit.C(0x6FCF6F, 0.35f) : Color.Lerp(col, UIKit.C(0x6FCF6F), 0.28f);
                    }
                    img.color = col;
                    if (cellTxt[r, c] != null) cellTxt[r, c].enabled = seen && !hasBase && inView;
                }
            foreach (var kv in presetMarks)
                kv.Key.SetActive(!kv.Value.Parts.Any(p => partHasBase[p]));
        }

        void RefreshAtoms()
        {
            UIKit.ClearChildren(atomLayer);
            foreach (var kv in S.Atoms)
            {
                Sprite art = AtomSprite(kv.Value);
                if (art != null)
                {
                    // 摆在地图上的素材直接用物件库里同一张图（109×101），按格子居中
                    Image m = UIKit.Box(atomLayer, "atom", kv.Key.C * CS + (CS - AtomW) / 2f, kv.Key.R * CS + (CS - AtomH) / 2f, AtomW, AtomH, Color.white);
                    m.sprite = art;
                }
                else
                {
                    Image m = UIKit.Box(atomLayer, "atom", kv.Key.C * CS + 12, kv.Key.R * CS + 12, CS - 26, CS - 26, Palette.Kind(kv.Value));
                    UIKit.Label(m.transform, "t", Kinds.DisplayName(kv.Value), 0, 0, CS - 26, CS - 26, 15, Color.white, TextAnchor.MiddleCenter, false);
                }
            }
        }

        void RefreshTopBar()
        {
            for (int i = 0; i < 5; i++)
            {
                bool open = i < app.Pack.Levels.Count && i <= S.Cur;   // 数据里没有的关卡一律当作未解锁
                bool current = open && !viewAll && viewLevel == i;
                navLock[i].color = !open ? new Color(0.35f, 0.35f, 0.4f, 0.8f) : current ? Color.white : new Color(0.8f, 0.8f, 0.85f, 1f);
            }
            btnAllImg.color = viewAll ? Color.white : new Color(0.72f, 0.72f, 0.8f, 1f);
            btnCurImg.color = !viewAll && viewLevel == S.Cur ? Color.white : new Color(0.72f, 0.72f, 0.8f, 1f);
        }

        // ------------------------------------------------------------------
        // 人物、路线、高亮
        // ------------------------------------------------------------------

        Vector2 CellCenter(Pos p)
        {
            return new Vector2(p.C * CS + CS / 2f, p.R * CS + CS / 2f);
        }

        void BuildNpcs()
        {
            UIKit.ClearChildren(npcLayer);
            npcs.Clear();
            npcLevel = viewLevel;
            Level lv = Lv(viewLevel);
            foreach (string who in lv.People)
            {
                string w = who;
                // Q 版小人：有三视图的人物（赵华、张子笑）用图，没有的退回圆点
                string charKey = w == "赵华" ? "zhao" : w == "张子笑" ? "zhang" : null;
                Sprite front = charKey != null ? UIKit.LoadSprite("UI/Chars/" + charKey + "1") : null;
                if (front != null)
                {
                    const float Sc = 1.035f;   // 图是按屏幕像素画的，地图内容比屏幕略大一点点
                    RectTransform holder = UIKit.Rect(npcLayer, "Npc_" + w, 0, 0, 80f, 108f);
                    holder.pivot = new Vector2(0.5f, 0.5f);
                    Image hit = holder.gameObject.AddComponent<Image>();
                    hit.color = new Color(1f, 1f, 1f, 0f);
                    UIKit.MakeButton(hit).onClick.AddListener(() => SelectPerson(w));
                    Sprite shSp = UIKit.LoadSprite("UI/Chars/shadow");
                    if (shSp != null)
                    {
                        Image shadow = UIKit.Box(holder, "Shadow", 0, 0, shSp.rect.width * Sc, shSp.rect.height * Sc, Color.white);
                        shadow.sprite = shSp;
                        BottomCenter(shadow.rectTransform, 0f, -4f);
                    }
                    Image body = UIKit.Box(holder, "Body", 0, 0, front.rect.width * Sc, front.rect.height * Sc, Color.white);
                    body.sprite = front;
                    BottomCenter(body.rectTransform, 0f, 8f);
                    npcs[w] = new NpcView { Who = w, Rt = holder, Img = body, Body = body, Base = Color.white };
                    continue;
                }
                Color pc;
                if (!ColorUtility.TryParseHtmlString(app.Pack.PersonById(w).Color, out pc)) pc = UIKit.Dark;
                Image img = UIKit.Disc(npcLayer, "Npc_" + w, 0, 0, 64, pc, true);
                var rt = img.rectTransform;
                rt.pivot = new Vector2(0.5f, 0.5f);
                Button b = UIKit.MakeButton(img);
                b.onClick.AddListener(() => SelectPerson(w));
                UIKit.Label(img.transform, "t", PName(w).Split(' ')[0], -10, 0, 84, 64, 20, Color.white, TextAnchor.MiddleCenter, false);
                var v = new NpcView { Who = w, Rt = rt, Img = img, Base = pc };
                npcs[w] = v;
            }
            RefreshNpcTargets();
            foreach (NpcView v in npcs.Values) v.Pos = v.Target;
        }

        Pos LatestFrom(Level lv, string who)
        {
            List<int> idx = lv.SegsOf(who);
            int n = Math.Max(1, S.ShownOf(lv, who));
            return lv.Segs[idx[n - 1]].From;
        }

        void RefreshNpcTargets()
        {
            if (npcLevel != viewLevel) BuildNpcs();
            Level lv = Lv(viewLevel);
            foreach (NpcView v in npcs.Values) { v.Target = CellCenter(LatestFrom(lv, v.Who)); UpdateFacing(v); }
        }

        static void BottomCenter(RectTransform r, float x, float y)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
            r.pivot = new Vector2(0.5f, 0f);
            r.anchoredPosition = new Vector2(x, y);
        }

        /// <summary>
        /// 小人朝向：看着证词说的内容。线视朝视线方向；区域证词朝区域中心；相对证词朝被问到的那一格。
        /// 三视图：1 正面（朝下）、2 侧面（朝左）、3 背面（朝上）；朝右就把侧面翻过来。
        /// </summary>
        void UpdateFacing(NpcView v)
        {
            if (v.Body == null) return;
            Level lv = Lv(viewLevel);
            List<int> idx = lv.SegsOf(v.Who);
            int n = Math.Max(1, S.ShownOf(lv, v.Who));
            Segment seg = lv.Segs[idx[n - 1]];
            float dr = 0f, dc = 0f;   // 行向下为正，列向右为正
            if (seg.Type == SegType.Line) { Off o = Dirs.Of(seg.Look); dr = o.R; dc = o.C; }
            else if (seg.Type == SegType.Area && seg.Cells != null && seg.Cells.Count > 0)
            {
                dr = (float)seg.Cells.Average(p => p.R) - seg.From.R;
                dc = (float)seg.Cells.Average(p => p.C) - seg.From.C;
            }
            else if (seg.Type == SegType.Adj) { dr = seg.Target.R - seg.From.R; dc = seg.Target.C - seg.From.C; }

            int view = 1;
            bool flip = false;
            if (Mathf.Abs(dc) > 0.01f && Mathf.Abs(dc) >= Mathf.Abs(dr)) { view = 2; flip = dc > 0f; }
            else if (dr < -0.01f) view = 3;
            Sprite sp = UIKit.LoadSprite("UI/Chars/" + (v.Who == "赵华" ? "zhao" : "zhang") + view);
            if (sp != null) v.Body.sprite = sp;
            v.Body.rectTransform.localScale = new Vector3(flip ? -1f : 1f, 1f, 1f);
        }

        void Dash(Vector2 a, Vector2 b, Color col)
        {
            const float dash = 24f, gap = 16f, th = 8f;
            bool horiz = Mathf.Abs(b.y - a.y) < 0.01f;
            float len = horiz ? Mathf.Abs(b.x - a.x) : Mathf.Abs(b.y - a.y);
            float dir = horiz ? Mathf.Sign(b.x - a.x) : Mathf.Sign(b.y - a.y);
            for (float t = 0; t < len; t += dash + gap)
            {
                float l = Mathf.Min(dash, len - t);
                float x = horiz ? (dir > 0 ? a.x + t : a.x - t - l) : a.x - th / 2f;
                float y = horiz ? a.y - th / 2f : (dir > 0 ? a.y + t : a.y - t - l);
                UIKit.Box(routeLayer, "d", x, y, horiz ? l : th, horiz ? th : l, col);
            }
        }

        void RefreshRoutes()
        {
            UIKit.ClearChildren(routeLayer);
            Level lv = Lv(viewLevel);
            foreach (string who in lv.People)
            {
                Color pc;
                ColorUtility.TryParseHtmlString(app.Pack.PersonById(who).Color, out pc);
                List<int> idx = lv.SegsOf(who);
                int n = S.ShownOf(lv, who);
                var pts = new List<Vector2>();
                for (int i = 0; i < n; i++) pts.Add(CellCenter(lv.Segs[idx[i]].From));
                if (who == selWho)
                {
                    Color dc = pc; dc.a = 0.9f;
                    for (int i = 0; i + 1 < pts.Count; i++)
                    {
                        Vector2 a = pts[i], b = pts[i + 1];
                        if (Mathf.Abs(a.x - b.x) > 0.01f && Mathf.Abs(a.y - b.y) > 0.01f)
                        {
                            var corner = new Vector2(b.x, a.y);
                            Dash(a, corner, dc);
                            Dash(corner, b, dc);
                        }
                        else Dash(a, b, dc);
                    }
                    foreach (Vector2 p in pts) UIKit.Disc(routeLayer, "dot", p.x - 20, p.y - 20, 40, dc);
                }
                else
                {
                    foreach (Vector2 p in pts)
                    {
                        Color sc = pc; sc.a = 0.9f;
                        UIKit.Disc(routeLayer, "dot", p.x - CS / 2f + 10, p.y - CS / 2f + 10, 18, sc);
                    }
                }
            }
        }

        void RefreshHighlights()
        {
            UIKit.ClearChildren(hlLayer);
            PartDef p = M.Parts[Lv(viewLevel).Part];
            // （以前这里画了一圈橙褐色的"关卡边框"，现在地图自带的底图已经有边了，去掉）

            if (selSeg < 0 || chk == null || selSeg >= chk.Segs.Count) return;
            Segment seg = Lv(viewLevel).Segs[selSeg];
            SegResult res = chk.Segs[selSeg];
            Color col = seg.Type == SegType.Line ? UIKit.C(0xC9AE78, 0.7f) : UIKit.C(0xE59AA6, 0.6f);
            int k = 1;
            foreach (Pos c in res.Cells)
            {
                Image h = UIKit.Box(hlLayer, "hl", c.C * CS, c.R * CS, CS - 2, CS - 2, col);
                if (seg.Type == SegType.Line)
                    UIKit.Label(h.transform, "n", k.ToString(), 6, 2, 40, 30, 22, UIKit.Dark, TextAnchor.UpperLeft, false);
                k++;
            }
            Vector2 f = CellCenter(seg.From);
            UIKit.Box(hlLayer, "from", f.x - CS / 2f, f.y - CS / 2f, CS - 2, 6, Color.white);
        }

        // ------------------------------------------------------------------
        // 物件库
        // ------------------------------------------------------------------

        void RefreshLibrary()
        {
            Dictionary<string, int> rem = S.Remaining();
            Level lv = Lv(viewLevel);

            /* 本关可用的素材，按设计稿里的顺序（蕉 树 笋 石 矶 花 草 竹）排，最后是"人" */
            var kinds = new List<string>();
            foreach (string k in new[] { "蕉", "树", "笋", "石", "矶", "花", "草", "竹" }) if (lv.Atoms.Contains(k)) kinds.Add(k);
            if (lv.Atoms.Contains(Kinds.Human)) kinds.Add(Kinds.Human);

            /* 素材格：每格 109×101，间距 127，整排以 x=684（横条里素材区的中线）为中心，y=907 */
            float startX = Mathf.Max(245f, 29f + 684f - (127f * kinds.Count - 18f) / 2f);   // 左边让出标签牌的位置
            slotRectByKind.Clear();
            comboRectById.Clear();
            for (int i = 0; i < SlotCount; i++)
            {
                bool used = i < kinds.Count;
                atomBtns[i].gameObject.SetActive(used);
                if (!used) { slotKind[i] = null; continue; }

                string kind = kinds[i];
                slotKind[i] = kind;
                UIKit.SetRect((RectTransform)atomBtns[i].transform, startX + 127f * i, 907f, 109f, 101f);
                slotRectByKind[kind] = new Rect(startX + 127f * i, 907f, 109f, 101f);

                bool held = heldKind == kind;
                bool free = kind == Kinds.Human;   // "人"免费，可以多放几个当草稿
                int n;
                rem.TryGetValue(kind, out n);
                bool usable = held || ((free || n > 0) && S.Editable(lv));
                atomCounts[i].text = free ? "∞" : "×" + Math.Max(0, n);
                atomBtns[i].interactable = usable;

                string art;
                Sprite sp = AtomArtName.TryGetValue(kind, out art) ? UIKit.LoadSprite("UI/Library/atom_" + art + (held ? "_sel" : "")) : null;
                Image img = atomArt[i];
                if (sp != null)
                {
                    img.sprite = sp;
                    img.color = usable ? Color.white : new Color(0.45f, 0.45f, 0.5f, 1f);
                }
                else   // 没有图的素材退回色块
                {
                    img.sprite = null;
                    img.color = usable ? Palette.Kind(kind) : Palette.Kind(kind) * 0.5f;
                }
                if (held) UIKit.SetRect(img.rectTransform, -8f, -7.5f, 125f, 116f);
                else UIKit.SetRect(img.rectTransform, 0f, 0f, 109f, 101f);
            }

            /* 组合资源：从 x=1371 起，每张 199×101，间距 225，y=907。解锁的组合不到 2 个时，后面补一张"未解锁"卡片。
               超过 2 个时整体缩小，免得溢出横条 */
            UIKit.ClearChildren(comboLayer);
            var defs = ComboLibrary.All.Where(d => S.Unlocked.Contains(d.Id)).ToList();
            int slots = Mathf.Max(2, defs.Count);
            float cs = slots <= 2 ? 1f : Mathf.Clamp((1889f - 1371f - 10f) / (slots * 225f - 26f), 0.4f, 1f);
            float cw = 199f * cs, ch = 101f * cs, cp = 225f * cs;
            for (int i = 0; i < slots; i++)
            {
                float x = 1371f + cp * i;
                float y = 907f + (101f - ch) / 2f;
                if (i >= defs.Count)
                {
                    Image lockImg = UIKit.Box(comboLayer, "Slot_Combo_Locked", x, y, cw, ch, Color.white);
                    Sprite ls = UIKit.LoadSprite("UI/Library/card_locked");
                    if (ls != null) lockImg.sprite = ls; else lockImg.color = UIKit.C(0x303048);
                    continue;
                }
                ComboDef def = defs[i];
                string id = def.Id;
                bool afford = CanAfford(def, rem);
                bool held = heldCombo == id;
                string cardName;
                Sprite cs2 = ComboArtName.TryGetValue(id, out cardName) ? UIKit.LoadSprite("UI/Library/card_" + cardName + (held ? "_sel" : "")) : null;
                comboRectById[id] = new Rect(x, y, cw, ch);
                Image card = UIKit.Box(comboLayer, "Slot_Combo_" + id, x, y, cw, ch, Color.white, true);
                Color tint = afford ? Color.white : new Color(0.5f, 0.5f, 0.55f, 1f);
                if (cs2 != null)
                {
                    card.sprite = cs2;
                    card.color = tint;
                    if (held) UIKit.SetRect(card.rectTransform, x - 6.5f * cs, y - 3f * cs, 212f * cs, 107f * cs);
                }
                else   // 还没有卡片图的组合：色块卡片，写名字和组成
                {
                    card.color = held ? UIKit.Accent : (afford ? UIKit.Light : UIKit.C(0x9C9C9C));
                    UIKit.Label(card.transform, "Name", def.Name, 80, 8, 112, 30, 22, UIKit.Dark);
                    UIKit.Label(card.transform, "Desc", Composition(def), 80, 44, 112, 50, 16, UIKit.C(0x505050));
                    DrawMini(card.transform, S.ComboFootprint(id, 0, false), 10, 10, 16);
                }
                Button cb = card.gameObject.AddComponent<Button>();
                cb.targetGraphic = card;
                cb.transition = Selectable.Transition.None;
                cb.navigation = new Navigation { mode = Navigation.Mode.None };
                cb.onClick.AddListener(() => ToggleCombo(id));
            }
        }
        static string Composition(ComboDef def)
        {
            var counts = new List<KeyValuePair<string, int>>();
            foreach (ComboCell c in def.Cells)
            {
                int i = counts.FindIndex(x => x.Key == c.Kind);
                if (i < 0) counts.Add(new KeyValuePair<string, int>(c.Kind, 1));
                else counts[i] = new KeyValuePair<string, int>(c.Kind, counts[i].Value + 1);
            }
            return string.Join(" ", counts.Select(x => Kinds.DisplayName(x.Key) + "×" + x.Value));
        }

        bool CanAfford(ComboDef def, Dictionary<string, int> rem)
        {
            foreach (var g in def.Cells.GroupBy(c => c.Kind))
            {
                int have;
                rem.TryGetValue(g.Key, out have);
                if (have < g.Count()) return false;
            }
            return true;
        }

        /// <summary>用色块画出组合的形状。</summary>
        public static void DrawMini(Transform parent, List<ComboCell> cells, float x, float y, float cs)
        {
            foreach (ComboCell c in cells)
                UIKit.Box(parent, "mini", x + c.C * (cs + 2), y + c.R * (cs + 2), cs, cs, Palette.Kind(c.Kind));
        }

        void ToggleAtom(string kind)
        {
            if (heldKind == kind) ClearHeld();
            else { heldKind = kind; heldCombo = null; heldRot = 0; }
            HideAction();
            RefreshLibrary();
            RefreshCells();
        }

        void ToggleCombo(string id)
        {
            ComboDef def = ComboLibrary.ById[id];
            if (heldCombo == id) { ClearHeld(); }
            else
            {
                if (!CanAfford(def, S.Remaining()))
                {
                    app.Toast("Not enough materials for the whole piece. You can share pieces already placed, or place single items on the map.", true);
                    return;
                }
                heldCombo = id; heldKind = null; heldRot = 0;
            }
            HideAction();
            RefreshLibrary();
            RefreshCells();
        }

        void ClearHeld()
        {
            bool changed = heldKind != null || heldCombo != null;
            heldKind = null;
            heldCombo = null;
            heldRot = 0;
            ClearPreview();
            if (changed && chk != null) { RefreshLibrary(); RefreshCells(); }
        }

        // ==================================================================
        // 鼠标操作
        // ==================================================================

        public void PointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right) { RotateHeld(); return; }
            if (e.button != PointerEventData.InputButton.Left) return;
            pressing = true;
            dragged = false;
            longHandled = false;
            pressT = Time.unscaledTime;
            pressPos = e.position;
        }

        public void PointerDrag(PointerEventData e)
        {
            if (!pressing || e.button != PointerEventData.InputButton.Left) return;
            if (!dragged && (e.position - pressPos).sqrMagnitude < 64f) return;
            dragged = true;
            offset += e.delta / canvas.scaleFactor;
            tOffset = offset;
            tScale = scale;
            Apply();
        }

        public void PointerUp(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || !pressing) return;
            pressing = false;
            if (dragged || longHandled) return;
            Click(e.position);
        }

        public void PointerScroll(PointerEventData e)
        {
            Vector2 m;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, e.position, null, out m);
            float s2 = Mathf.Clamp(scale * (1f + e.scrollDelta.y * 0.1f), 0.12f, 2.5f);
            float px = (m.x - offset.x) / scale, py = (m.y - offset.y) / scale;
            scale = tScale = s2;
            offset = tOffset = new Vector2(m.x - px * s2, m.y - py * s2);
            Apply();
        }

        void Click(Vector2 screen)
        {
            if (drawerOpen) { CloseDrawer(); return; }
            if (actionCells != null) { HideAction(); return; }
            Pos cell;
            bool inMap = CellAt(screen, out cell);
            if (heldKind != null || heldCombo != null)
            {
                if (inMap) TryPlace(cell);
                return;
            }
            /* 手里没东西时，点一下已经摆好的素材：拿起它（等于取消这次摆放）。回改已点亮的关也一样。 */
            if (inMap && S.Atoms.ContainsKey(cell) && InViewPart(cell) && S.Editable(Lv(viewLevel)))
            {
                PickUp(cell);
                return;
            }
            if (bubble != null) CloseBubble();
        }

        void PickUp(Pos cell)
        {
            string kind = S.Atoms[cell];
            S.Remove(new[] { cell });
            heldKind = kind;
            heldCombo = null;
            heldRot = 0;
            List<GameEvent> ev = S.Progress();
            app.SaveNow();
            app.Toast("Picked up " + Kinds.DisplayName(kind) + ": click a cell to place it elsewhere, or click the same item in the library to put it back.");
            AfterChange(ev);
        }

        void RotateHeld()
        {
            if (heldCombo == null) return;
            heldRot = (heldRot + 1) % 4;
        }

        void TryPlace(Pos cell)
        {
            List<AtomAt> cells = heldKind != null
                ? new List<AtomAt> { new AtomAt(cell, heldKind) }
                : S.HeldCells(heldCombo, heldRot, false, cell);
            if (!S.Drop(cells, viewLevel))
            {
                app.Toast(WhyNot(cells), true);
                return;
            }
            List<GameEvent> ev = S.Progress();
            app.SaveNow();
            ClearHeld();   // 放下之后手里不再拿东西，可以直接点已摆的素材来取消
            AfterChange(ev);
        }

        string WhyNot(List<AtomAt> cells)
        {
            Level lv = Lv(viewLevel);
            if (!S.Editable(lv)) return "You haven't reached this level yet.";
            var need = new Dictionary<string, int>();
            foreach (AtomAt c in cells)
            {
                string a;
                if (S.Atoms.TryGetValue(c.P, out a) && a == c.Kind) continue;
                if (c.Kind == Kinds.Human) continue; // "人"免费，不占库存
                need[c.Kind] = (need.ContainsKey(c.Kind) ? need[c.Kind] : 0) + 1;
            }
            Dictionary<string, int> rem = S.Remaining();
            foreach (var kv in need)
            {
                int have; rem.TryGetValue(kv.Key, out have);
                if (have < kv.Value) return "Not enough materials.";
            }
            foreach (AtomAt c in cells)
            {
                if (S.Atoms.ContainsKey(c.P) && S.Atoms[c.P] != c.Kind) return "This cell is already occupied.";
                if (E.SlotOf(c.P, lv.Part) == Slot.None) return "Items can only go on open ground in this level.";
                if (c.Kind == "矶" && E.SlotOf(c.P, lv.Part) != Slot.Shore) return "Reef Rocks can only be set over water at the shore.";
            }
            return "It doesn't fit here.";
        }

        // ------------------------------------------------------------------
        // 长按：叉号和旋转
        // ------------------------------------------------------------------

        void ShowAction(Pos cell)
        {
            List<Group> gs = chk.Groups.Where(g => g.Cells.Contains(cell)).OrderByDescending(g => g.Cells.Count).ToList();
            if (gs.Count == 0) return;
            actionCells = gs[0].Cells.ToList();
            actionCombo = gs[0].Combo;
            DrawAction();
            btnRemove.gameObject.SetActive(true);
            btnRotate.gameObject.SetActive(actionCombo != null);
        }

        void DrawAction()
        {
            UIKit.ClearChildren(actionLayer);
            if (actionCells == null) return;
            foreach (Pos p in actionCells)
                UIKit.Box(actionLayer, "a", p.C * CS + 4, p.R * CS + 4, CS - 10, CS - 10, UIKit.C(0xFFD060, 0.45f));
        }

        void HideAction()
        {
            actionCells = null;
            actionCombo = null;
            if (actionLayer != null) UIKit.ClearChildren(actionLayer);
            if (btnRemove != null) btnRemove.gameObject.SetActive(false);
            if (btnRotate != null) btnRotate.gameObject.SetActive(false);
        }

        void OnRemoveAction()
        {
            if (actionCells == null) return;
            S.Remove(actionCells);
            HideAction();
            List<GameEvent> ev = S.Progress();
            app.SaveNow();
            AfterChange(ev);
        }

        void OnRotateAction()
        {
            if (actionCells == null) return;
            var old = actionCells.Select(p => new AtomAt(p, S.Atoms[p])).ToList();
            int r0 = old.Min(a => a.P.R), c0 = old.Min(a => a.P.C);
            var rot = old.Select(a => new[] { a.P.C - c0, -(a.P.R - r0) }).ToList();   // 顺时针转 90°
            int mr = rot.Min(x => x[0]), mc = rot.Min(x => x[1]);
            var moved = new List<AtomAt>();
            for (int i = 0; i < old.Count; i++) moved.Add(new AtomAt(new Pos(r0 + rot[i][0] - mr, c0 + rot[i][1] - mc), old[i].Kind));
            S.Remove(old.Select(a => a.P));
            if (S.Drop(moved, viewLevel)) actionCells = moved.Select(a => a.P).ToList();
            else { S.Drop(old, viewLevel); app.Toast("Can't rotate here.", true); }
            List<GameEvent> ev = S.Progress();
            app.SaveNow();
            AfterChange(ev);
            if (actionCells != null) DrawAction();
        }

        // ==================================================================
        // 每帧
        // ==================================================================

        public void Tick()
        {
            float k = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            if ((scale - tScale) != 0f || offset != tOffset)
            {
                scale = Mathf.Lerp(scale, tScale, k);
                offset = Vector2.Lerp(offset, tOffset, k);
                if (Mathf.Abs(scale - tScale) < 0.0005f && (offset - tOffset).sqrMagnitude < 0.01f) { scale = tScale; offset = tOffset; }
                Apply();
            }
            foreach (NpcView v in npcs.Values)
            {
                v.Pos = Vector2.Lerp(v.Pos, v.Target, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
                v.Rt.anchoredPosition = new Vector2(v.Pos.x, -v.Pos.y);
            }

            if (Input.GetKeyDown(KeyCode.R)) RotateHeld();
            HandleCalibrate();

            if (pressing && !dragged && !longHandled && heldKind == null && heldCombo == null && Time.unscaledTime - pressT >= 0.45f)
            {
                longHandled = true;
                Pos cell;
                if (!drawerOpen && CellAt(pressPos, out cell) && S.Atoms.ContainsKey(cell) && InViewPart(cell)) ShowAction(cell);
            }

            UpdatePreview();
            UpdateActionButtons();
            RepositionBubble();
            UpdateTips();
        }

        void ClearPreview()
        {
            if (previewLayer != null) UIKit.ClearChildren(previewLayer);
            hasLastPreview = false;
        }

        void UpdatePreview()
        {
            bool held = heldKind != null || heldCombo != null;
            Pos cell;
            if (!held || drawerOpen || actionCells != null || !RectTransformUtility.RectangleContainsScreenPoint(viewport, Input.mousePosition, null)
                || !CellAt(Input.mousePosition, out cell))
            {
                if (hasLastPreview) ClearPreview();
                return;
            }
            if (hasLastPreview && cell == lastPreviewCell && heldRot == lastPreviewRot) return;
            hasLastPreview = true;
            lastPreviewCell = cell;
            lastPreviewRot = heldRot;
            UIKit.ClearChildren(previewLayer);
            List<AtomAt> cells = heldKind != null
                ? new List<AtomAt> { new AtomAt(cell, heldKind) }
                : S.HeldCells(heldCombo, heldRot, false, cell);
            bool ok = S.CanDrop(cells, viewLevel);
            Color col = ok ? UIKit.C(0x43A047, 0.6f) : UIKit.C(0xE53935, 0.6f);
            foreach (AtomAt a in cells)
            {
                Sprite pa = AtomSprite(a.Kind);
                if (pa != null)
                {
                    // 预览：同一张图，能放绿色调、放不下红色调
                    Image p = UIKit.Box(previewLayer, "p", a.P.C * CS + (CS - AtomW) / 2f, a.P.R * CS + (CS - AtomH) / 2f, AtomW, AtomH,
                        ok ? new Color(0.7f, 1f, 0.7f, 0.85f) : new Color(1f, 0.55f, 0.55f, 0.85f));
                    p.sprite = pa;
                }
                else
                {
                    Image p = UIKit.Box(previewLayer, "p", a.P.C * CS + 4, a.P.R * CS + 4, CS - 10, CS - 10, col);
                    UIKit.Label(p.transform, "t", Kinds.DisplayName(a.Kind), 0, 0, CS - 10, CS - 10, 15, Color.white, TextAnchor.MiddleCenter, false);
                }
            }
        }

        void UpdateActionButtons()
        {
            if (actionCells == null) return;
            int minR = actionCells.Min(p => p.R), minC = actionCells.Min(p => p.C), maxC = actionCells.Max(p => p.C);
            Vector2 tl = ContentToRoot(minC * CS, minR * CS);
            Vector2 tr = ContentToRoot((maxC + 1) * CS, minR * CS);
            UIKit.SetRect((RectTransform)btnRemove.transform, tl.x - 22, tl.y - 22, 44, 44);
            UIKit.SetRect((RectTransform)btnRotate.transform, tr.x - 22, tr.y - 22, 44, 44);
        }

        // ==================================================================
        // 摆放之后：提示、动画、反馈
        // ==================================================================

        void AfterChange(List<GameEvent> events)
        {
            Refresh();
            HandleEvents(events);
        }

        string SegName(Level lv, int seg)
        {
            Segment s = lv.Segs[seg];
            int n = lv.SegsOf(s.Who).IndexOf(seg);
            return PName(s.Who) + " · testimony " + (n + 1);
        }

        void HandleEvents(List<GameEvent> events)
        {
            foreach (GameEvent e in events)
            {
                Level lv = Lv(e.Level);
                bool here = e.Level == viewLevel;
                switch (e.Type)
                {
                    case GameEventType.SegVerified:
                        if (!here) break;
                        app.Toast("Testimony holds: " + SegName(lv, e.Seg));
                        PulseNpc(e.Who, UIKit.C(0x43A047));
                        FlashCells(chk.Segs[e.Seg].Cells, UIKit.C(0x43A047, 0.55f));
                        break;
                    case GameEventType.SegBroken:
                        if (!here) break;
                        app.Toast("Reverted: " + SegName(lv, e.Seg) + " held before, but no longer matches.", true);
                        PulseNpc(e.Who, UIKit.Red);
                        break;
                    case GameEventType.PersonAdvanced:
                        if (!here) break;
                        app.Toast(PName(e.Who) + " moves on and recalls the next testimony.");
                        if (selWho == e.Who) { selSeg = e.Seg; BuildBubble(); RefreshRoutes(); RefreshHighlights(); }
                        break;
                    case GameEventType.ComboDiscovered:
                        app.Toast("New combo discovered: " + ComboLibrary.ById[e.Combo].Name + ". You can now take it from the library as a whole.");
                        foreach (Group g in chk.Groups.Where(g => g.Combo == e.Combo)) FlashCells(g.Cells, UIKit.C(0xFFC107, 0.6f));
                        break;
                    case GameEventType.LevelLit:
                        app.Toast("Scene aligned: " + lv.Name + " is lit.");
                        app.StartCoroutine(DelayedStory(e.Level));
                        break;
                    case GameEventType.LevelDimmed:
                        app.Toast("Level " + (e.Level + 1) + " · " + lv.Name + " dimmed: its testimonies no longer all hold.", true);
                        break;
                    case GameEventType.LevelRelit:
                        app.Toast("Level " + (e.Level + 1) + " · " + lv.Name + " is lit again.");
                        break;
                }
            }
        }

        IEnumerator DelayedStory(int li)
        {
            yield return new WaitForSeconds(0.8f);
            if (app.Current != ScreenId.Map || S.StoryDone.Contains(li) || !S.IsLit(Lv(li))) yield break;
            ClearHeld();
            CloseBubble();
            HideAction();
            CloseDrawer();
            BeginStory(li);
        }

        void BeginStory(int li)
        {
            Action finish = () =>
            {
                StoryResult res = S.FinishStory(li);
                app.SaveNow();
                RewardPopup.Show(app, li, res, () => app.AfterReward(res));
            };
            if (app.Cfg.SkipStory) finish();
            else StoryOverlay.Show(app, li, finish);
        }

        void PulseNpc(string who, Color c)
        {
            NpcView v;
            if (npcs.TryGetValue(who, out v)) app.StartCoroutine(PulseRoutine(v, c));
        }

        IEnumerator PulseRoutine(NpcView v, Color c)
        {
            float t = 0f;
            while (t < 0.6f && v.Rt != null)
            {
                t += Time.unscaledDeltaTime;
                float u = t / 0.6f;
                float s = 1f + 0.5f * Mathf.Sin(u * Mathf.PI);
                v.Rt.localScale = new Vector3(s, s, 1f);
                v.Img.color = Color.Lerp(c, v.Base, u);
                yield return null;
            }
            if (v.Rt != null) { v.Rt.localScale = Vector3.one; v.Img.color = v.Base; }
        }

        void FlashCells(IEnumerable<Pos> cells, Color c)
        {
            var list = new List<Image>();
            foreach (Pos p in cells.Take(40))
                list.Add(UIKit.Box(fxLayer, "fx", p.C * CS + 2, p.R * CS + 2, CS - 6, CS - 6, c));
            app.StartCoroutine(FadeRoutine(list, 1.1f));
        }

        IEnumerator FadeRoutine(List<Image> imgs, float secs)
        {
            float t = 0f;
            var start = imgs.Select(i => i.color.a).ToList();
            while (t < secs)
            {
                t += Time.unscaledDeltaTime;
                for (int i = 0; i < imgs.Count; i++)
                    if (imgs[i] != null) { Color c = imgs[i].color; c.a = start[i] * (1f - t / secs); imgs[i].color = c; }
                yield return null;
            }
            foreach (Image i in imgs) if (i != null) Destroy(i.gameObject);
        }

        static void Destroy(UnityEngine.Object o) { UnityEngine.Object.Destroy(o); }

        // ==================================================================
        // 顶栏按钮
        // ==================================================================

        void OnBack()
        {
            app.SaveNow();
            app.Go(ScreenId.LevelSelect);   // 返回关卡页（不是首页）
        }

        void OnReset()
        {
            S.ResetLevel(viewLevel);
            ClearHeld();
            HideAction();
            List<GameEvent> ev = S.Progress();
            app.SaveNow();
            Refresh();
            app.Toast("This level's placements were reset.");
            HandleEvents(ev.Where(x => x.Type == GameEventType.LevelDimmed).ToList());
        }

        // ==================================================================
        // 人物与证词气泡
        // ==================================================================

        void SelectPerson(string who)
        {
            Level lv = Lv(viewLevel);
            List<int> idx = lv.SegsOf(who);
            SelectSeg(who, idx[Math.Max(1, S.ShownOf(lv, who)) - 1]);
        }

        void SelectSeg(string who, int seg)
        {
            ClearHeld();
            HideAction();
            everSelected = true;
            selWho = who;
            selSeg = seg;
            BuildBubble();
            RefreshRoutes();
            RefreshHighlights();
        }

        void CloseBubble()
        {
            if (bubble != null) Destroy(bubble);
            bubble = null;
            bool had = selSeg >= 0;
            selWho = null;
            selSeg = -1;
            if (had && chk != null) { RefreshRoutes(); RefreshHighlights(); }
        }

        /// <summary>
        /// 证词气泡，按 Figma：底图 328×134（自带头像圈、两条横线、状态标签、翻页箭头、关闭叉），
        /// 名字图 (14,20)，进度 (161,20)，正文从 y=53 起，每行 22 像素（正好落在底图两条横线上）。
        /// 证词比设计稿里的两行长，所以把底图切成上、中、下三段：中间一小条纸面拉长，最后两行文字压在下段的横线上。
        /// </summary>
        void BuildBubble()
        {
            if (bubble != null) Destroy(bubble);
            bubble = null;
            bubbleChipCount = 0;
            if (selSeg < 0 || chk == null) return;
            Level lv = Lv(viewLevel);
            if (selSeg >= lv.Segs.Count) return;
            Segment seg = lv.Segs[selSeg];
            SegResult res = chk.Segs[selSeg];
            List<int> idx = lv.SegsOf(seg.Who);
            int shown = S.ShownOf(lv, seg.Who);
            int pos = idx.IndexOf(selSeg);
            bool ok = res.Result == EvalResult.Ok;

            const float LineH = 22f;
            string think = ok && !string.IsNullOrEmpty(seg.Think) ? seg.Think : null;
            string body = seg.See + (think != null ? "\n<color=#7A5C2E>" + think + "</color>" : "");

            // 先量正文要几行，再决定气泡加长多少
            RectTransform b = UIKit.Rect(root, "Bubble", 0, 0, BW, 300);
            bubble = b.gameObject;
            // 正文起点比设计稿略靠下（第一行别碰到名字）。行距按字体实际行高换算成正好 22 像素，最后两行才会落在底图的两条横线上
            const float TextTop = 57f;
            Text probe = UIKit.Label(b, "Text_Body", body, 19, TextTop, 290, 3000, 18, UIKit.C(0x3A3347));
            probe.supportRichText = true;
            probe.lineSpacing = 1f;
            float h1 = PopupUtil.TextHeight(probe);
            // 单行高度：拿一个单字的同字号文字量一次，比读文字生成器的行数可靠
            Text oneLine = UIKit.Label(b, "Measure", "A", 0, 0, 290, 100, 18, Color.white);
            float baseLine = Mathf.Max(8f, PopupUtil.TextHeight(oneLine));
            Destroy(oneLine.gameObject);
            int n = Mathf.Max(1, Mathf.RoundToInt(h1 / baseLine));
            probe.lineSpacing = Mathf.Max(0.6f, LineH / baseLine);
            int lines = Mathf.Max(2, n);
            float extra = (lines - 2) * LineH;
            UIKit.SetRect(probe.rectTransform, 19, TextTop, 290, lines * LineH + 4);

            // 底图三段
            Texture2D tex = Resources.Load<Texture2D>(ok ? "UI/Map/bubble_ok" : "UI/Map/bubble_no");
            Image top = UIKit.Box(b, "Base_Top", 0, 7, 328, 54, tex != null ? Color.white : UIKit.C(0xE2DCE8), true);
            Image mid = UIKit.Box(b, "Base_Mid", 0, 61, 328, 4 + extra, tex != null ? Color.white : UIKit.C(0xE2DCE8), true);
            Image bot = UIKit.Box(b, "Base_Bottom", 0, 65 + extra, 328, 76, tex != null ? Color.white : UIKit.C(0xE2DCE8), true);
            if (tex != null)
            {
                float sx = tex.width / 328f, sy = tex.height / 134f;
                top.sprite = Sprite.Create(tex, new Rect(0, tex.height - 54 * sy, 328 * sx, 54 * sy), new Vector2(0.5f, 0.5f), 100f);
                mid.sprite = Sprite.Create(tex, new Rect(0, tex.height - 58 * sy, 328 * sx, 4 * sy), new Vector2(0.5f, 0.5f), 100f);
                bot.sprite = Sprite.Create(tex, new Rect(0, 0, 328 * sx, 76 * sy), new Vector2(0.5f, 0.5f), 100f);
            }
            probe.transform.SetAsLastSibling();

            // 人物名（带头像的图）
            string nameRes = seg.Who == "赵华" ? "UI/Map/name_zhaohua" : seg.Who == "张子笑" ? "UI/Map/name_zhang" : null;
            Sprite nameSp = nameRes != null ? UIKit.LoadSprite(nameRes) : null;
            if (nameSp != null)
            {
                Image nm = UIKit.Box(b, "Img_Speaker", 14, 20, seg.Who == "赵华" ? 97 : 122, 25, Color.white);
                nm.sprite = nameSp;
            }
            else UIKit.Label(b, "Text_Speaker", PName(seg.Who).ToUpperInvariant(), 44, 22, 110, 22, 16, UIKit.C(0x3A3347), TextAnchor.MiddleLeft, false);

            // 步骤：N STEPS IN TOTAL + 小圆点（当前步骤实心）
            int total = idx.Count;
            UIKit.Label(b, "Text_Steps", total + " STEPS", 161, 20, 100, 22, 14, UIKit.C(0x8E83A8), TextAnchor.MiddleLeft, false);
            Sprite on = UIKit.LoadSprite("UI/Map/step_on"), off = UIKit.LoadSprite("UI/Map/step_off");
            for (int i = 0; i < total; i++)
            {
                Image d = UIKit.Box(b, "Step_" + (i + 1), 299 - 12 * (total - i), 27, 8, 8, Color.white);
                Sprite s = i == pos ? on : off;
                if (s != null) d.sprite = s; else d.color = i == pos ? UIKit.C(0xA48CC8) : UIKit.C(0xD6CDE4);
            }

            // 关闭和翻页：图上已经画了叉和箭头，只放点击区
            HitZone(b, "Btn_Close", 306, 6, 22, 24, CloseBubble);
            float yArrows = 104 + extra;
            HitZone(b, "Btn_Prev", 254, yArrows, 26, 24, () => { if (pos > 0) SelectSeg(seg.Who, idx[pos - 1]); });
            HitZone(b, "Btn_Next", 282, yArrows, 26, 24, () => { if (pos < shown - 1) SelectSeg(seg.Who, idx[pos + 1]); });

            // 气泡下面：对上几项 + 术语按钮（设计稿里没有，英文证词里的规则词靠它们点开解释）
            float yBelow = 141 + extra + 6;
            string prog;
            if (ok) prog = "All matched";
            else if (seg.Type == SegType.Line) prog = "What the line of sight shows doesn't match";
            else prog = "Matched " + res.Entries.Count(x => x.Ok) + " / " + res.Entries.Count;
            Image strip = UIKit.Box(b, "Strip_Below", 0, yBelow, 328, 28, UIKit.C(0x1B1830, 0.8f));
            UIKit.Label(strip.transform, "Text_Progress", prog, 8, 0, 312, 28, 15, ok ? UIKit.C(0x9BE29B) : UIKit.C(0xF0C080), TextAnchor.MiddleLeft, false);

            float cx = 0f, cy = yBelow + 34f;
            bubbleChipsY = cy;
            var usedTerms = new HashSet<string>();
            int chips = 0;
            foreach (TermWord tw in NotesData.TermWords)
            {
                if (chips >= 4 || seg.See.IndexOf(tw.Word, StringComparison.OrdinalIgnoreCase) < 0 || usedTerms.Contains(tw.TermId)) continue;
                float w = 22 + 10.5f * tw.Word.Length;
                if (cx + w > 328f) { cx = 0f; cy += 36f; }
                usedTerms.Add(tw.TermId);
                string tid = tw.TermId;
                UIKit.Btn(b, "Chip_" + tid, tw.Word, cx, cy, w, 30, UIKit.C(0xE8E8E8), () => TermPopup.ShowTerm(app, tid), 17, UIKit.Red);
                cx += w + 6; chips++;
            }
            foreach (ComboDef def in ComboLibrary.All)
            {
                if (chips >= 4 || seg.See.IndexOf(def.Name, StringComparison.OrdinalIgnoreCase) < 0) continue;
                float w = 22 + 10.5f * def.Name.Length;
                if (cx + w > 328f) { cx = 0f; cy += 36f; }
                string cid = def.Id;
                UIKit.Btn(b, "Chip_" + cid, def.Name, cx, cy, w, 30, UIKit.C(0xE8E8E8), () => TermPopup.ShowCombo(app, cid), 17, UIKit.Red);
                cx += w + 6; chips++;
            }

            bubbleChipCount = chips;
            bubbleChipsH = cy - bubbleChipsY + 34f;
            bubbleH_ = cy + 38f;
            RepositionBubble();
        }

        void RepositionBubble()
        {
            if (bubble == null || selWho == null) return;
            NpcView v;
            if (!npcs.TryGetValue(selWho, out v)) return;
            Vector2 sp = ContentToRoot(v.Pos.x, v.Pos.y);
            const float Gap = 40f;
            bool onRight = sp.x + Gap + BW <= VX + VW - 10f;      // 右边放得下就放右边，否则翻到左边
            float x = Mathf.Clamp(onRight ? sp.x + Gap : sp.x - Gap - BW, VX + 10f, VX + VW - BW - 10f);
            float y = Mathf.Clamp(sp.y - 60f, VY + 10f, Mathf.Max(VY + 10f, VY + VH - bubbleH_ - 10f));
            UIKit.SetRect((RectTransform)bubble.transform, x, y, BW, bubbleH_);
        }

        // ==================================================================
        // 证词清单抽屉
        // ==================================================================

        void ToggleDrawer()
        {
            if (drawerOpen) CloseDrawer(); else OpenDrawer();
        }

        void OpenDrawer()
        {
            drawerOpen = true;
            drawer.SetActive(true);
            drawer.transform.SetAsLastSibling();
            RefreshDrawer();
        }

        void CloseDrawer()
        {
            drawerOpen = false;
        }

        void RefreshDrawer()
        {
            UIKit.ClearChildren(drawerContent);
            Level lv = Lv(viewLevel);
            bool[] shown = S.ShownMask(lv);
            Sprite dot = UIKit.LoadSprite("UI/Map/dot_unlocked");
            Sprite div = UIKit.LoadSprite("UI/Map/divider");
            const float Pitch = 54.5f;
            drawerRowRects.Clear();
            drawerRowSegs.Clear();
            int row = 0;
            for (int i = 0; i < lv.Segs.Count; i++)
            {
                if (!shown[i]) continue;
                int seg = i;
                Segment s = lv.Segs[i];
                bool ok = chk.Segs[i].Result == EvalResult.Ok;
                float y = 7f + row * Pitch;
                drawerRowRects.Add(new Rect(45f + 46f, 216f + 94f + y - 4f, 190f, 54f));   // 引导用：这一行在页面上的位置（不考虑滚动）
                drawerRowSegs.Add(seg);

                // 状态点：成立的点亮，没成立的暗
                Image d = UIKit.Box(drawerContent, "Dot_" + (row + 1), 4, y + 3f, 11, 11, Color.white);
                if (dot != null) d.sprite = dot; else d.color = UIKit.C(0xE8B04A);
                if (!ok) d.color = new Color(1f, 1f, 1f, 0.3f);

                UIKit.Label(drawerContent, "Text_Name_" + (row + 1), PName(s.Who), 22, y - 1f, 168, 24, 19, ok ? Color.white : UIKit.C(0xD6D2E8), TextAnchor.UpperLeft, false);
                UIKit.Label(drawerContent, "Text_Place_" + (row + 1), SegLabel(s), 22, y + 21f, 168, 22, 15, UIKit.C(0xA9A4C4), TextAnchor.UpperLeft, false);

                if (div != null)
                {
                    Image dv = UIKit.Box(drawerContent, "Divider_" + (row + 1), 8.5f, y + 49f, 181, 1, Color.white);
                    dv.sprite = div;
                }
                HitZone(drawerContent, "Item_Testimony_" + (row + 1), 0, y - 4f, 190, 54, () => SelectSeg(s.Who, seg));
                row++;
            }
            UIKit.SetContentHeight(drawerContent, Mathf.Max(424f, row * Pitch + 20f));
        }

        // ==================================================================
        // 新手引导：什么时候出现、框住什么。画面部分在 Tutorial.cs（TipLayer）
        // ==================================================================

        sealed class TipDef
        {
            public string Id;                     // "~" 开头：只在这次进入地图时有效，不存档
            public Func<bool> When;               // 出现条件
            public Func<bool> Done;               // 玩家做到了就自动关闭；null：只靠 Got it 或超时
            public Func<List<Rect>> Targets;      // 要框住的东西（页面坐标）
            public Func<string> Text;
            public string Story;                  // 叙事里的内心旁白（U1~U5），金色斜体；只在第一关显示
            public float AutoClose;               // >0：显示这么多秒后自动关闭
        }

        TipLayer tips;
        List<TipDef> tipDefs;
        TipDef activeTip;
        float tipShownAt, tipEndedAt, levelShownAt, lastProgressAt;
        int lastOkCount, lastAtomCount;
        bool everSelected;
        float bubbleChipsY, bubbleChipsH;
        int bubbleChipCount;
        readonly Dictionary<string, Rect> slotRectByKind = new Dictionary<string, Rect>();
        readonly Dictionary<string, Rect> comboRectById = new Dictionary<string, Rect>();
        readonly List<Rect> drawerRowRects = new List<Rect>();
        readonly List<int> drawerRowSegs = new List<int>();
        readonly HashSet<string> sessionTips = new HashSet<string>();

        bool TipSeen(string id) { return id[0] == '~' ? sessionTips.Contains(id) : TipStore.Seen(id); }
        void TipMark(string id) { if (id[0] == '~') sessionTips.Add(id); else TipStore.Mark(id); }

        static List<Rect> One(Rect r) { return new List<Rect> { r }; }

        Rect CellRectRoot(Pos p)
        {
            Vector2 tl = ContentToRoot(p.C * CS, p.R * CS);
            return new Rect(tl.x, tl.y, CS * scale, CS * scale);
        }

        List<Rect> FirstNpcRect()
        {
            foreach (NpcView v in npcs.Values)
            {
                Vector2 c = ContentToRoot(v.Pos.x, v.Pos.y);
                return One(new Rect(c.x - 40f * scale, c.y - 54f * scale, 80f * scale, 108f * scale));
            }
            return new List<Rect>();
        }

        List<Rect> BubbleChipsRect()
        {
            if (bubble == null || bubbleChipCount == 0) return new List<Rect>();
            RectTransform rt = (RectTransform)bubble.transform;
            return One(new Rect(rt.anchoredPosition.x, -rt.anchoredPosition.y + bubbleChipsY - 2f, 328f, bubbleChipsH));
        }

        List<Rect> BubbleRect()
        {
            if (bubble == null) return new List<Rect>();
            RectTransform rt = (RectTransform)bubble.transform;
            return One(new Rect(rt.anchoredPosition.x, -rt.anchoredPosition.y, BW, Mathf.Max(150f, bubbleH_ - 70f)));
        }

        List<Rect> SlotRect(string kind)
        {
            Rect r;
            if (kind != null && slotRectByKind.TryGetValue(kind, out r)) return One(r);
            foreach (Rect any in slotRectByKind.Values) return One(any);
            return new List<Rect>();
        }

        List<Rect> PlaceCellRects()
        {
            var l = new List<Rect>();
            int si = selSeg >= 0 ? selSeg : 0;
            if (chk != null && si < chk.Segs.Count)
            {
                int n = 0;
                foreach (Pos c in chk.Segs[si].Cells) { l.Add(CellRectRoot(c)); if (++n >= 6) break; }
            }
            return l;
        }

        List<Rect> FirstAtomRect()
        {
            foreach (Pos p in S.Atoms.Keys) return One(CellRectRoot(p));
            return new List<Rect>();
        }

        /// <summary>某种素材放下过、但库存已经 0 了：返回它的键。</summary>
        string OutOfStockKind()
        {
            Dictionary<string, int> rem = S.Remaining();
            foreach (var kv in slotRectByKind)
            {
                if (kv.Key == Kinds.Human) continue;
                int n;
                rem.TryGetValue(kv.Key, out n);
                if (n > 0) continue;
                foreach (string placed in S.Atoms.Values) if (placed == kv.Key) return kv.Key;
            }
            return null;
        }

        int FirstUnverifiedRow()
        {
            if (chk == null) return -1;
            for (int i = 0; i < drawerRowSegs.Count; i++)
                if (chk.Segs[drawerRowSegs[i]].Result != EvalResult.Ok) return i;
            return -1;
        }

        void BuildTipDefs()
        {
            tipDefs = new List<TipDef>
            {
                new TipDef
                {
                    Id = "goal",
                    When = () => viewLevel == 0 && S.Atoms.Count == 0 && selSeg < 0 && !everSelected,
                    Done = () => selSeg >= 0,
                    Targets = FirstNpcRect,
                    Text = () => "Goal: place plants and stones so every testimony holds and the scene lights up. Click a person to hear their testimony.",
                    Story = "Let's hear what Director Zhao saw when he came through the gate at six-forty.",
                },
                new TipDef
                {
                    Id = "terms",
                    When = () => selSeg >= 0 && bubbleChipCount > 0 && S.Atoms.Count == 0,
                    Done = () => selSeg < 0 || heldKind != null || heldCombo != null,
                    Targets = BubbleChipsRect,
                    Text = () => "Click a highlighted term to read what it means.",
                    Story = "A clump of bamboo right beside the path, and a figure behind it? Then the bamboo and the person must have been here...",
                },
                new TipDef
                {
                    Id = "pick",
                    When = () => everSelected && heldKind == null && heldCombo == null && S.Atoms.Count == 0,
                    Done = () => heldKind != null || heldCombo != null || S.Atoms.Count > 0,
                    Targets = () => SlotRect(Lv(viewLevel).TipKind),
                    Text = () => "Pick up " + Kinds.DisplayName(Lv(viewLevel).TipKind ?? "石") + " from the bar below. Click the same item again to put it back.",
                },
                new TipDef
                {
                    Id = "place",
                    When = () => heldKind != null && S.Atoms.Count == 0,
                    Done = () => S.Atoms.Count > 0 || heldKind == null,
                    Targets = PlaceCellRects,
                    Text = () => "Click a gold cell to place it. Cells along the line of sight are marked when a testimony is open.",
                },
                new TipDef
                {
                    Id = "pickup",
                    When = () => S.Atoms.Count >= 1 && heldKind == null && heldCombo == null,
                    Targets = FirstAtomRect,
                    Text = () => "Click a placed item to pick it up. Hold it for a moment to rotate or remove it.",
                    AutoClose = 14f,
                },
                new TipDef
                {
                    Id = "verified",
                    When = () => chk != null && chk.Segs.Any(x => x.Result == EvalResult.Ok),
                    Targets = () => One(new Rect(45f, 216f, 331f, 599f)),
                    Text = () => "That testimony holds. The person moves on and tells the next one. Click a line here to jump back to any testimony.",
                    AutoClose = 18f,
                },
                new TipDef
                {
                    Id = "combo",
                    When = () => comboRectById.Count > 0 && heldCombo == null,
                    Done = () => heldCombo != null,
                    Targets = () => { var l = new List<Rect>(); foreach (Rect r in comboRectById.Values) { l.Add(r); break; } return l; },
                    Text = () => "New combo unlocked. Click it to take the whole piece from the bar.",
                    Story = "A Flower Stand is two blooms set side by side. Good thing I kept my notes in the underlined terms.",
                },
                new TipDef
                {
                    Id = "rotate",
                    When = () => heldCombo != null,
                    Done = () => heldCombo == null || heldRot != 0,
                    Targets = () => { Rect r; return comboRectById.TryGetValue(heldCombo ?? "", out r) ? One(r) : new List<Rect>(); },
                    Text = () => "Press R or right-click to rotate the piece, then click a cell to place it.",
                },
                new TipDef
                {
                    Id = "closeup",
                    When = () => viewLevel == 0 && selSeg == 5,
                    Done = () => selSeg != 5,
                    Targets = BubbleRect,
                    Text = () => "A testimony given up close names exactly what stands there. Use it to decide what the earlier shadows really were.",
                    Story = "Ms. Zhang walked right up and saw clearly: there was only a Corner Bamboo & Stone in the West Wing Corner.",
                },
                new TipDef
                {
                    Id = "person",
                    When = () => viewLevel == 0 && chk != null && chk.Segs.Count > 6 && chk.Segs[6].Result == EvalResult.Ok && slotRectByKind.ContainsKey(Kinds.Human),
                    Targets = () => SlotRect(Kinds.Human),
                    Text = () => "Person is free to place. Keep exactly one when the scene is done.",
                    Story = "The first two shadows turned out to be bamboo and stone. Only the spot behind the Vine Trellis went unchecked up close...",
                    AutoClose = 20f,
                },
                new TipDef
                {
                    Id = "stock",
                    When = () => OutOfStockKind() != null,
                    Targets = () => SlotRect(OutOfStockKind()),
                    Text = () => "You are out of " + Kinds.DisplayName(OutOfStockKind() ?? "石") + ". Pick up placed ones to reuse them.",
                    AutoClose = 12f,
                },
                new TipDef
                {
                    Id = "view",
                    When = () => Time.unscaledTime - levelShownAt > 60f && S.Atoms.Count == 0 && selSeg < 0,
                    Targets = () => One(new Rect(1750f, 170f, 115f, 190f)),
                    Text = () => "Scroll to zoom and drag empty ground to pan. These buttons fit the map to your screen.",
                    AutoClose = 15f,
                },
                new TipDef
                {
                    Id = "~stuck",
                    When = () => S.Atoms.Count > 0 && Time.unscaledTime - lastProgressAt > 90f && FirstUnverifiedRow() >= 0 && !S.IsLit(Lv(viewLevel)),
                    Done = () => Time.unscaledTime - lastProgressAt < 1f,
                    Targets = () => { int i = FirstUnverifiedRow(); return i >= 0 ? One(drawerRowRects[i]) : new List<Rect>(); },
                    Text = () => "Stuck? Open this testimony and compare it with the grid.",
                    AutoClose = 20f,
                },
            };
        }

        void UpdateTips()
        {
            if (tips == null || chk == null || tipDefs == null) return;
            if (!app.Cfg.Tips)
            {
                if (activeTip != null) { activeTip = null; tips.Hide(); }
                return;
            }
            float now = Time.unscaledTime;
            if (activeTip != null)
            {
                bool done = (activeTip.Done != null && activeTip.Done()) || (activeTip.AutoClose > 0f && now - tipShownAt > activeTip.AutoClose);
                List<Rect> targets = done ? null : activeTip.Targets();
                if (done || targets.Count == 0)
                {
                    if (done) TipMark(activeTip.Id);
                    activeTip = null;
                    tips.Hide();
                    tipEndedAt = now;
                    return;
                }
                tips.SetTargets(targets);
                tips.Tick(Time.unscaledDeltaTime, targets[0]);
                return;
            }

            if (now - tipEndedAt < 0.5f) return;
            foreach (TipDef def in tipDefs)
            {
                if (TipSeen(def.Id) || !def.When()) continue;
                List<Rect> targets = def.Targets();
                if (targets.Count == 0) continue;
                TipDef shown = def;
                activeTip = def;
                tipShownAt = now;
                tips.Show(def.Id, def.Text(), viewLevel == 0 ? def.Story : null, targets,
                    () => { TipMark(shown.Id); activeTip = null; tips.Hide(); tipEndedAt = Time.unscaledTime; },
                    () => { app.Cfg.Tips = false; app.Cfg.Save(); activeTip = null; tips.Hide(); });
                return;
            }
        }

        /// <summary>人物的显示名（数据里的 Id 是中文键，显示用 Person.Name）。</summary>
        string PName(string who)
        {
            Person p = app.Pack.FindPerson(who);
            return p != null ? p.Name : who;
        }

        /// <summary>证词的短标签：线视写站点，区域写区域名，相对写锚点说法。</summary>
        static string SegLabel(Segment s)
        {
            switch (s.Type)
            {
                case SegType.Line: return s.Short;
                case SegType.Area: return s.RName;
                default: return s.AName;
            }
        }
    }
}
