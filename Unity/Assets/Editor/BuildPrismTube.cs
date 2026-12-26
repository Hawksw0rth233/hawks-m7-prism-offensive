using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BuildPrismTube
{
    public static void Run()
    {
        var shader = Shader.Find("Hawks/Prism15921/Tube_Icon");
        if (!shader || ShaderUtil.ShaderHasError(shader))
            throw new Exception("Prism tube shader failed to import");
        var xm = Shader.Find("Hawks/Prism15921/Xm157_Icon");
        if (!xm || ShaderUtil.ShaderHasError(xm))
            throw new Exception("XM157 shader import failed");
        var mask =
            Path.GetDirectoryName(AssetDatabase.GetAssetPath(xm)).Replace('\\', '/')
            + "/Xm157Mask.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(mask);
        importer.sRGBTexture = false;
        importer.maxTextureSize = 4096;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
        var entry = new AssetBundleBuild
        {
            assetBundleName = "prism-tube.bundle",
            assetNames = new[]
            {
                AssetDatabase.GetAssetPath(shader),
                AssetDatabase.GetAssetPath(xm),
                mask,
            },
        };
        Directory.CreateDirectory("TubeBuild");
        if (
            !BuildPipeline.BuildAssetBundles(
                "TubeBuild",
                new[] { entry },
                BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode,
                BuildTarget.StandaloneWindows64
            )
        )
            throw new Exception("Prism tube bundle build failed");
    }
}
