using Android.Content.Res;
using System;
using System.IO;

namespace MinesweeperReborn.Android;

internal static class MobileAssetInstaller
{
    private const string PackagedAssetDirectory = "Themes";

    public static void CopyBundledAssets()
    {
        AssetManager assets = global::Android.App.Application.Context.Assets;
        string destination = Path.Combine(AppContext.BaseDirectory, "Assets", PackagedAssetDirectory);
        CopyDirectory(assets, PackagedAssetDirectory, destination);
    }

    private static void CopyDirectory(AssetManager assets, string assetDirectory, string destinationDirectory)
    {
        Directory.CreateDirectory(destinationDirectory);

        foreach (string entry in assets.List(assetDirectory) ?? Array.Empty<string>())
        {
            string assetPath = assetDirectory + "/" + entry;
            string destinationPath = Path.Combine(destinationDirectory, entry);
            if (Path.HasExtension(entry))
            {
                if (!File.Exists(destinationPath))
                {
                    using Stream source = assets.Open(assetPath);
                    using FileStream destination = File.Create(destinationPath);
                    source.CopyTo(destination);
                }
            }
            else
            {
                CopyDirectory(assets, assetPath, destinationPath);
            }
        }
    }
}
