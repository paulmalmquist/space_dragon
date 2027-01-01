using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SpaceDragon.TownDrive.Editor
{
    public static partial class TownDriveProject
    {
        [Serializable] sealed class WeatherCubeFaceInspection
        { public string face; public int size, mip; public Color minimum, maximum, mean; }
        [Serializable] sealed class WeatherCubeInspection
        { public string result = "Succeeded", format, skyTexture; public int width, mipCount; public WeatherCubeFaceInspection[] faces; }

        // Small guarded asset diagnostic: no scene rebuild or shared-asset writes.
        public static void InspectWeather()
        {
            string path = WeatherInputs + "/overcast-sky.hdr";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path); bool wasReadable = importer.isReadable;
            var report = new WeatherCubeInspection();
            try
            {
                importer.isReadable = true; importer.SaveAndReimport();
                var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
                report.width = cube.width; report.mipCount = cube.mipmapCount; report.format = cube.format.ToString();
                var material = AssetDatabase.LoadAssetAtPath<Material>(WeatherGenerated + "/FilmedSky.mat");
                report.skyTexture = AssetDatabase.GetAssetPath(material.GetTexture("_Tex"));
                report.faces = Enumerable.Range(0, 6).SelectMany(face => new[] { 0, cube.mipmapCount - 1 }.Select(mip =>
                {
                    var pixels = cube.GetPixels((CubemapFace)face, mip); var mean = new Color();
                    var minimum = new Color(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
                    var maximum = new Color(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
                    minimum.a = float.PositiveInfinity; maximum.a = float.NegativeInfinity;
                    foreach (var pixel in pixels) for (int c = 0; c < 4; c++) { mean[c] += pixel[c] / pixels.Length; minimum[c] = Mathf.Min(minimum[c], pixel[c]); maximum[c] = Mathf.Max(maximum[c], pixel[c]); }
                    return new WeatherCubeFaceInspection { face = ((CubemapFace)face).ToString(), mip = mip, size = Mathf.Max(1, cube.width >> mip), minimum = minimum, maximum = maximum, mean = mean };
                })).ToArray();
            }
            finally { importer.isReadable = wasReadable; importer.SaveAndReimport(); }
            Directory.CreateDirectory("Builds"); File.WriteAllText("Builds/town-drive-weather-inspection.json", JsonUtility.ToJson(report, true));
        }
    }
}
