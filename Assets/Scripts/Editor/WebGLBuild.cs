using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Wuyuan.EditorTools
{
    /// <summary>
    /// 网页版（WebGL）打包。菜单：Wuyuan → Build WebGL（一键按下面的设置打包并压成 zip，可直接传 itch.io），
    /// 或 Wuyuan → Apply WebGL Settings（只改设置，不打包）。
    /// 需要先在 Unity Hub 里给这个版本的 Unity 装上 "WebGL Build Support" 模块。
    /// </summary>
    public static class WebGLBuild
    {
        /// <summary>网页模板在 Assets/WebGLTemplates/Wuyuan。</summary>
        const string TemplateName = "PROJECT:Wuyuan";

        [MenuItem("Wuyuan/Apply WebGL Settings")]
        public static void ApplySettings()
        {
            // Gzip + 解压回退：不用改服务器响应头，itch.io 和 GitHub Pages 都能直接跑（Brotli 需要服务器配合）
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = TemplateName;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            // 内存：默认初始内存偏小，启动时要载入大字体和一批贴图，容易 "memory access out of bounds"
            PlayerSettings.WebGL.initialMemorySize = 512;
            PlayerSettings.WebGL.maximumMemorySize = 2048;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.defaultWebScreenWidth = 1920;
            PlayerSettings.defaultWebScreenHeight = 1080;
            PlayerSettings.runInBackground = false;
            UnityEngine.Debug.Log("WebGL settings applied: Gzip + decompression fallback, template Wuyuan, 1920x1080.");
        }

        [MenuItem("Wuyuan/Build WebGL")]
        public static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog("WebGL Build Support is not installed",
                    "Open Unity Hub → Installs → this Unity version → Add Modules, tick \"WebGL Build Support\", install it, then try again.", "OK");
                return;
            }

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
                scenes = AssetDatabase.FindAssets("t:Scene").Select(AssetDatabase.GUIDToAssetPath).Where(p => p.StartsWith("Assets/")).Take(1).ToArray();
            if (scenes.Length == 0)
            {
                EditorUtility.DisplayDialog("No scene found", "Add a scene to File → Build Settings first.", "OK");
                return;
            }

            string parent = EditorUtility.SaveFolderPanel("Choose a folder for the WebGL build", Directory.GetParent(Application.dataPath).FullName, "");
            if (string.IsNullOrEmpty(parent)) return;
            string outDir = Path.Combine(parent, "WuyuanWebGL");

            ApplySettings();

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                EditorUtility.DisplayDialog("WebGL build failed", "See the Console for the errors.", "OK");
                return;
            }

            // 压成 zip：index.html 在 zip 的最外层，itch.io 要求这样
            string zip = outDir + ".zip";
            if (File.Exists(zip)) File.Delete(zip);
            // 不用 PowerShell 的 Compress-Archive：它会把路径写成反斜杠（Build\xxx），itch.io 解压后找不到 Build/ 下的文件
            bool zipped = false;
            try
            {
                using (var fs = new FileStream(zip, FileMode.Create, FileAccess.Write))
                using (var archive = new ZipArchive(fs, ZipArchiveMode.Create))
                {
                    string root = outDir.TrimEnd('\\', '/');
                    foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                    {
                        string rel = file.Substring(root.Length).TrimStart('\\', '/').Replace('\\', '/');
                        var entry = archive.CreateEntry(rel, System.IO.Compression.CompressionLevel.Fastest);
                        using (var es = entry.Open())
                        using (var src = File.OpenRead(file))
                            src.CopyTo(es);
                    }
                }
                zipped = File.Exists(zip);
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError("Zip failed: " + e.Message);
            }

            UnityEngine.Debug.Log("WebGL build done: " + outDir + (zipped ? "\nZip for itch.io: " + zip : "\n(zip failed: compress the contents of that folder yourself)"));
            EditorUtility.RevealInFinder(zipped ? zip : outDir);
        }
    }
}
