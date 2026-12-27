#if UNITY_CLOUD_BUILD
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// Unity serves StreamingAssets via URLs in a browser. Stage the same chapter
// under Resources so its synchronous readers never try to open an HTTP path.
public sealed class SpaceDragonWebStory : AssetPostprocessor
{
    const string Destination = "Assets/SpaceDragon/Generated/WebStory/Resources/WebStory/";

    public static void Prepare()
    {
        if (!File.Exists("StoryData/motion.sda") || !File.Exists("StoryData/NOTICE.md"))
            throw new BuildFailedException("The Hum requires chapter motion and attribution.");

        Directory.CreateDirectory(Destination);
        foreach (string path in Directory.GetFiles("StoryData"))
        {
            string name = Path.GetFileName(path);
            // Sky faces are read back on the CPU to construct the HDR cubemap.
            // The two screen reels are also decoded by the chapter at runtime.
            string extension = Path.GetExtension(name);
            bool picture = (extension == ".jpg" || extension == ".png") && !name.StartsWith("sky_", StringComparison.Ordinal);
            string target = Destination + name.Replace('.', '_') + (picture ? extension : ".bytes");
            if (new FileInfo(path).Length == 0) throw new BuildFailedException("Empty story input " + name);
            File.Copy(path, target, true);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (string file in Directory.GetFiles(Destination))
        {
            string path = file.Replace('\\', '/');
            if (path.EndsWith(".meta", StringComparison.Ordinal)) continue;
            if (path.EndsWith(".bytes", StringComparison.Ordinal))
            {
                if (AssetDatabase.LoadAssetAtPath<TextAsset>(path) == null)
                    throw new BuildFailedException("Could not import chapter data " + path);
            }
            else if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
                throw new BuildFailedException("Could not import chapter texture " + path);
        }
    }

    // A single source light map can expand to 64 MiB. Let the importer make
    // GPU textures up front, keeping all source and Windows images untouched.
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Destination, StringComparison.Ordinal)) return;
        var texture = (TextureImporter)assetImporter;
        texture.textureType = TextureImporterType.Default;
        texture.textureShape = TextureImporterShape.Texture2D;
        texture.npotScale = TextureImporterNPOTScale.None;
        texture.alphaSource = TextureImporterAlphaSource.FromInput;
        texture.sRGBTexture = !assetPath.EndsWith("_m_png.png", StringComparison.Ordinal) &&
                              !assetPath.EndsWith("_n_jpg.jpg", StringComparison.Ordinal);
        texture.maxTextureSize = 1024;
        texture.anisoLevel = 8;
        texture.mipmapEnabled = true;
        texture.isReadable = false;
    }
}
#endif
