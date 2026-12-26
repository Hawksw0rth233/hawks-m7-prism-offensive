using UnityEditor;
using UnityEngine;

public static class CoatBuild
{
    public static void Run()
    {
        const string path = "Assets/Prism/Coat.shader";
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
        if (!shader || ShaderUtil.ShaderHasError(shader))
            throw new System.Exception("Invalid coat shader");
        System.IO.Directory.CreateDirectory("CoatBuild");
        if (
            !BuildPipeline.BuildAssetBundles(
                "CoatBuild",
                new[]
                {
                    new AssetBundleBuild
                    {
                        assetBundleName = "prism-coat.bundle",
                        assetNames = new[]
                        {
                            path,
                            "Assets/Prism/protect0.png",
                            "Assets/Prism/protect1.png",
                            "Assets/Prism/protect2.png",
                            "Assets/Prism/protect3.png",
                            "Assets/Prism/protect4.png",
                            "Assets/Prism/protect5.png",
                            "Assets/Prism/protect6.png",
                            "Assets/Prism/protect7.png",
                            "Assets/Prism/protect8.png",
                            "Assets/Prism/protect9.png",
                            "Assets/Prism/protect10.png",
                            "Assets/Prism/protect11.png",
                            "Assets/Prism/protect12.png",
                            "Assets/Prism/protect13.png",
                            "Assets/Prism/protect14.png",
                            "Assets/Prism/protect15.png",
                            "Assets/Prism/protect16.png",
                            "Assets/Prism/protect17.png",
                        },
                    },
                },
                BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode,
                BuildTarget.StandaloneWindows64
            )
        )
            throw new System.Exception("Build failed");
    }
}
