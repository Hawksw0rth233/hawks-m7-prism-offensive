using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BuildInspectExtras
{
    public static void Run()
    {
        var assets = new List<string>();
        const string dir = "Assets/Prism/InspectExtras/";
        assets.Add(dir + "HawksWorks.png");
        assets.Add(dir + "Max_Jason.png");
        assets.Add(dir + "Ring.shader");
        string dest = Path.GetFullPath("../Build/inspect-bundle");
        Directory.CreateDirectory(dest);
        if (
            !BuildPipeline.BuildAssetBundles(
                dest,
                new[]
                {
                    new AssetBundleBuild
                    {
                        assetBundleName = "prism-inspect.bundle",
                        assetNames = assets.ToArray(),
                    },
                },
                BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode,
                BuildTarget.StandaloneWindows64
            )
        )
            throw new Exception("Inspect bundle build failed");
    }
}
