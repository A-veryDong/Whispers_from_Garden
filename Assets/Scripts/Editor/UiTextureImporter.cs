using UnityEditor;
using UnityEngine;

namespace Wuyuan.EditorTools
{
    /// <summary>
    /// 导入 Assets/Resources/UI/ 和 Resources/Maps/（地图底图）下的美术图时统一设置：Sprite、不压缩、不生成 mipmap、最大 4096（封面底图是 3840 宽）。
    /// 运行时用 Resources.Load&lt;Texture2D&gt; 读取，所以即使导入设置没生效（默认最大 2048）也能显示，只是清晰度略低。
    /// 想让已有的图按这个设置重新导入：Project 窗口里右键 Resources/UI → Reimport。
    /// </summary>
    public sealed class UiTextureImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/UI/") && !assetPath.StartsWith("Assets/Resources/Maps/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = 4096;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
