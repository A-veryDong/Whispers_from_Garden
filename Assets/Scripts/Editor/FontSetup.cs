using UnityEditor;
using UnityEngine;

namespace Wuyuan.EditorTools
{
    /// <summary>
    /// 把 Anonymous Pro（设计稿字体，纯英文）的"回退字体"设成 NotoSansSC，这样界面里的英文用 Anonymous Pro，
    /// 汉字自动用 NotoSansSC，不会显示成方块。编辑器每次加载脚本时检查一次，已经设好就什么都不做。
    /// 也可以手动运行：菜单 Wuyuan/Setup Fonts。
    /// 用的是 TrueTypeFontImporter.fontReferences（Unity 官方 API：用于查找回退字符的其他字体）。
    /// </summary>
    public static class FontSetup
    {
        const string Primary = "Assets/Resources/Fonts/AnonymousPro-Regular.ttf";
        const string Fallback = "Assets/Resources/Fonts/NotoSansSC.ttf";

        [InitializeOnLoadMethod]
        static void Auto()
        {
            // 等编辑器启动完再做，避免在导入过程中改导入设置
            EditorApplication.delayCall += () => Apply(false);
        }

        [MenuItem("Wuyuan/Setup Fonts")]
        static void Manual() { Apply(true); }

        static void Apply(bool verbose)
        {
            var importer = AssetImporter.GetAtPath(Primary) as TrueTypeFontImporter;
            if (importer == null)
            {
                if (verbose) Debug.LogWarning("没有找到 " + Primary + "。请把 AnonymousPro-Regular.ttf 放到 Assets/Resources/Fonts/。");
                return;
            }
            var noto = AssetDatabase.LoadAssetAtPath<Font>(Fallback);
            if (noto == null)
            {
                if (verbose) Debug.LogWarning("没有找到 " + Fallback + "，汉字会显示成方块。");
                return;
            }
            Font[] refs = importer.fontReferences;
            bool has = false;
            if (refs != null) foreach (Font f in refs) if (f == noto) has = true;
            if (has) { if (verbose) Debug.Log("字体回退已经设好。"); return; }

            importer.fontReferences = new[] { noto };
            importer.SaveAndReimport();
            Debug.Log("已把 NotoSansSC 设为 AnonymousPro 的回退字体。");
        }
    }
}
