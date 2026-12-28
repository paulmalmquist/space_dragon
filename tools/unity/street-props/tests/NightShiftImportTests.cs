using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using NUnit.Framework;
using SpaceDragon.Editor;
using UnityEditor;
using UnityEngine;

/// <summary>The import of the night shift's eight models, run on the real files without Unity.</summary>
public sealed class NightShiftImportTests
{
    static readonly string Repo = Root();
    static string Root([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here), "../../../.."));
    const string Models = "Assets/SpaceDragon/Generated/NightShiftStage/Models/";

    string home, before;
    Dictionary<string, string> folders;

    [SetUp]
    public void Borrow()
    {
        before = Environment.CurrentDirectory;
        home = Directory.CreateTempSubdirectory("night-shift-").FullName;
        const string pins = "tools/night_shift/unity-v1.json", slots = "assets/game/night-shift/slots.json";
        folders = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo, pins))).RootElement.GetProperty("models").EnumerateArray()
            .ToDictionary(model => model.GetProperty("slot").GetString(), model => model.GetProperty("folder").GetString());
        var files = folders.Values.SelectMany(folder => Directory.GetFiles(Path.Combine(Repo, "assets/game/night-shift/v1", folder)))
            .Select(file => Path.GetRelativePath(Repo, file)).Append(pins).Append(slots);
        foreach (string file in files)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(home, file)));
            File.Copy(Path.Combine(Repo, file), Path.Combine(home, file));
        }
        Directory.CreateDirectory(home + "/unity/SpaceDragon");
        Environment.CurrentDirectory = home + "/unity/SpaceDragon";
        PrefabUtility.Saved.Clear();
        AssetImporter.All.Clear();
    }

    [TearDown]
    public void GiveBack()
    {
        Environment.CurrentDirectory = before;
        Directory.Delete(home, true);
    }

    [Test]
    public void EveryPictureIsReadAsWhatItsModelUsesItFor()
    {
        NightShiftImport.Prepare();
        int bumps = 0;
        foreach (var (slot, folder) in folders)
        {
            Assert.That(Resources.Load<GameObject>("NightShift/v1/" + slot) != null, Is.True, slot + " fell back to today's shape");
            var doc = JsonDocument.Parse(File.ReadAllText(Models + folder + "/lod0.gltf")).RootElement;
            foreach (var material in doc.GetProperty("materials").EnumerateArray())
            {
                var pbr = material.GetProperty("pbrMetallicRoughness");
                foreach (var (holder, use) in new[] { (material, "normalTexture"), (pbr, "metallicRoughnessTexture"), (pbr, "baseColorTexture") })
                {
                    if (!holder.TryGetProperty(use, out var texture)) continue;
                    int image = doc.GetProperty("textures")[texture.GetProperty("index").GetInt32()].GetProperty("source").GetInt32();
                    string path = Models + folder + "/" + doc.GetProperty("images")[image].GetProperty("uri").GetString();
                    var picture = (TextureImporter)AssetImporter.GetAtPath(path);
                    Assert.That(picture.textureType, Is.EqualTo(use == "normalTexture" ? TextureImporterType.NormalMap : TextureImporterType.Default), path);
                    Assert.That(picture.sRGBTexture, Is.EqualTo(use == "baseColorTexture"), path);
                    if (use == "normalTexture") bumps++;
                }
            }
        }
        Assert.That(bumps, Is.GreaterThan(3), "the sofa, the fighter, the sedan and the van have bump maps");
    }

    [Test]
    public void AModelThatIsNotThePinnedOneFallsBackAlone()
    {
        File.AppendAllText(home + "/assets/game/night-shift/v1/sofa/lod0.bin", " ");
        NightShiftImport.Prepare();
        foreach (string slot in folders.Keys)
            Assert.That(Resources.Load<GameObject>("NightShift/v1/" + slot) != null, Is.EqualTo(slot != "home.sofa"), slot);
    }
}
