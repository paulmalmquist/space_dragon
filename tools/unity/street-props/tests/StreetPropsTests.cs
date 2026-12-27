using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using NUnit.Framework;
using SpaceDragon.TownDrive.Editor;
using SpaceDragon.TownDrive.Runtime;
using UnityEditor;
using UnityEngine;

/// <summary>The street props' import and placement, run on the real models without Unity.</summary>
public sealed class StreetPropsTests
{
    static readonly string Repo = Root();
    static string Root([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here), "../../../.."));
    static JsonElement Json(string path) => JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo, path))).RootElement;
    static readonly string[] Slots = TownDriveStreetPropsImport.Known.Keys.ToArray();

    // A small copy of the repository, so that a test can switch props and damage files.
    string home, before;

    [SetUp]
    public void Borrow()
    {
        before = Environment.CurrentDirectory;
        home = Directory.CreateTempSubdirectory("street-props-").FullName;
        Directory.CreateDirectory(home + "/unity/SpaceDragon");
        foreach (var (folder, _) in TownDriveStreetPropsImport.Known.Values)
        {
            Directory.CreateDirectory(Model(folder));
            foreach (string file in Directory.GetFiles(Path.Combine(Repo, "assets/game/night-shift/v1", folder)))
                File.Copy(file, Path.Combine(Model(folder), Path.GetFileName(file)));
        }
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

    string Model(string folder) => home + "/assets/game/night-shift/v1/" + folder;
    void SwitchOn(params string[] on) => File.WriteAllText(home + "/assets/game/night-shift/street.json",
        JsonSerializer.Serialize(new { enabled = true, slots = Slots.Select(name => new { name, version = on.Contains(name) ? 1 : 0 }) }));

    [Test]
    public void OnlyThePropsThatAreOnReachTheGame()
    {
        SwitchOn(Slots);
        Assert.That(TownDriveStreetPropsImport.Prepare(), Is.EquivalentTo(Slots));
        foreach (string slot in Slots)
        {
            var levels = Resources.Load<GameObject>("StreetProps/" + slot).GetComponent<LODGroup>().GetLODs();
            Assert.That(levels.Length, Is.EqualTo(3), slot);
            Assert.That(levels.All(level => level.renderers.Length > 0), Is.True, slot);
        }
        foreach (var (path, importer) in AssetImporter.All.Where(pair => pair.Value is TextureImporter))
        {
            var picture = (TextureImporter)importer;
            Assert.That(picture.textureType, Is.EqualTo(path.EndsWith("-normal.jpg") ? TextureImporterType.NormalMap : TextureImporterType.Default), path);
            Assert.That(picture.sRGBTexture, Is.EqualTo(path.EndsWith("-color.jpg")), path);
        }

        // The Lenovo builds in the same folder again and again. A prop that has been switched off must not stay.
        SwitchOn("street.bin");
        Assert.That(TownDriveStreetPropsImport.Prepare(), Is.EqualTo(new[] { "street.bin" }));
        foreach (string slot in Slots) Assert.That(Resources.Load<GameObject>("StreetProps/" + slot) != null, Is.EqualTo(slot == "street.bin"), slot);
        SwitchOn();
        Assert.That(TownDriveStreetPropsImport.Prepare(), Is.Empty);
        Assert.That(TownDriveStreetProps.Place("street.bin", new GameObject("street").transform, Vector3.zero, Vector3.forward), Is.Null);
    }

    [Test]
    public void ABrokenModelLeavesTodaysShapeAndTheBuildGoesOn()
    {
        SwitchOn(Slots);
        File.Delete(Model("mailbox") + "/mailbox-normal.jpg");
        File.Delete(Model("bin") + "/lod1.gltf");
        void Stretch(string file, int axis, string to)
        {
            var positions = JsonDocument.Parse(File.ReadAllText(file)).RootElement.GetProperty("accessors").EnumerateArray().First(a => a.TryGetProperty("max", out _));
            string was = positions.GetProperty("max")[axis].GetRawText();
            File.WriteAllText(file, File.ReadAllText(file).Replace(was, to));
        }
        Stretch(Model("pole") + "/lod2.gltf", 1, "9.5");      // taller, so its middle moves too
        Stretch(Model("fence") + "/lod0.gltf", 0, "1.7");     // wider on both sides
        Assert.That(TownDriveStreetPropsImport.Prepare(), Is.EqualTo(new[] { "garden.fence" }));

        File.WriteAllText(home + "/assets/game/night-shift/street.json", "{ not json");
        Assert.That(TownDriveStreetPropsImport.Prepare(), Is.Empty);
        File.Delete(home + "/assets/game/night-shift/street.json");
        Assert.That(TownDriveStreetPropsImport.Prepare(), Is.Empty);
    }

    [Test]
    public void AMailboxFlagGoesDownBesideTheBox()
    {
        SwitchOn("street.mailbox");
        TownDriveStreetPropsImport.Prepare();
        Bounds Seen(GameObject prop, string material)
        {
            Bounds all = default;
            bool any = false;
            foreach (var renderer in prop.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.sharedMaterial.name.StartsWith(material)))
            {
                var box = renderer.GetComponent<MeshFilter>().sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = renderer.transform.TransformPoint(new Vector3((i & 1) == 0 ? box.min.x : box.max.x, (i & 2) == 0 ? box.min.y : box.max.y, (i & 4) == 0 ? box.min.z : box.max.z));
                    var dot = new Bounds(corner, corner, true);
                    if (any) all.Encapsulate(dot); else all = dot;
                    any = true;
                }
            }
            Assert.That(any, Is.True, material);
            return all;
        }
        var street = new GameObject("street").transform;
        var up = TownDriveStreetProps.Place("street.mailbox", street, Vector3.zero, Vector3.forward);
        var down = TownDriveStreetProps.Place("street.mailbox", street, Vector3.zero, Vector3.forward);
        TownDriveStreetProps.LowerFlag(down);
        Bounds tin = Seen(up, "street.paint"), raised = Seen(up, "street.flag"), lowered = Seen(down, "street.flag");
        Assert.That(raised.max.y, Is.GreaterThan(tin.max.y + .1f));
        // Down means flat along the side: inside the box's length and height, and as close to the tin as before.
        Assert.That(lowered.max.y, Is.LessThan(tin.max.y));
        Assert.That(lowered.min.y, Is.GreaterThan(tin.min.y));
        Assert.That(lowered.min.z, Is.GreaterThan(tin.min.z));
        Assert.That(lowered.max.z, Is.LessThan(tin.max.z));
        Assert.That(lowered.center.x, Is.EqualTo(raised.center.x).Within(.001f));
        // And only the flag has moved.
        Assert.That((Seen(down, "street.paint").center - tin.center).magnitude, Is.LessThan(.0001f));
    }

    [Test]
    public void PaintIsSharedAndLeavesTheRestAlone()
    {
        SwitchOn("street.mailbox", "street.bin");
        TownDriveStreetPropsImport.Prepare();
        var street = new GameObject("street").transform;
        var cans = new Dictionary<(Material, int), Material>();
        GameObject Box(int color)
        {
            var prop = TownDriveStreetProps.Place("street.mailbox", street, Vector3.zero, Vector3.forward);
            TownDriveStreetProps.Paint(prop, "street.paint", color, cans);
            return prop;
        }
        Material Worn(GameObject prop, string name) => prop.GetComponentsInChildren<MeshRenderer>(true).Select(r => r.sharedMaterial).First(m => m.name.StartsWith(name));
        GameObject teal = Box(0x2a5462), chalk = Box(0xebe9db), alsoTeal = Box(0x2a5462), plain = TownDriveStreetProps.Place("street.mailbox", street, Vector3.zero, Vector3.forward);
        Assert.That(Worn(alsoTeal, "street.paint"), Is.SameAs(Worn(teal, "street.paint")));
        Assert.That(Worn(chalk, "street.paint"), Is.Not.SameAs(Worn(teal, "street.paint")));
        Assert.That(Worn(teal, "street.plain"), Is.SameAs(Worn(plain, "street.plain")));
        Assert.That(Worn(teal, "street.flag"), Is.SameAs(Worn(plain, "street.flag")));
        var shade = Worn(chalk, "street.paint").GetColor("baseColorFactor");
        Assert.That(new[] { shade.r, shade.g, shade.b }, Is.EqualTo(new[] { 0xeb / 255f, 0xe9 / 255f, 0xdb / 255f }).Within(.0001f));
        Assert.That(Worn(plain, "street.paint").GetColor("baseColorFactor").r, Is.EqualTo(1), "the model's own paint has changed");
        Assert.That(cans.Count, Is.EqualTo(2 * 3), "two colors on three levels");
        var bin = TownDriveStreetProps.Place("street.bin", street, Vector3.zero, Vector3.forward);
        TownDriveStreetProps.Paint(bin, "street.lid", 0x317347, cans);
        Assert.That(cans.Count, Is.EqualTo(3 * 3));
    }

    [Test]
    public void EveryPropFacesTheRoadOnTheGround()
    {
        SwitchOn(Slots);
        TownDriveStreetPropsImport.Prepare();
        var street = new GameObject("street").transform;
        foreach (string slot in Slots)
            foreach (var front in new[] { Vector3.forward, Vector3.back, new Vector3(.6f, 0, -.8f) })
            {
                var prop = TownDriveStreetProps.Place(slot, street, new Vector3(5, 0, 7), front).transform;
                Assert.That((prop.TransformPoint(Vector3.forward) - prop.TransformPoint(Vector3.zero) - front).magnitude, Is.LessThan(.0001f), slot);
                Assert.That(prop.TransformPoint(Vector3.up).y, Is.EqualTo(1).Within(.0001f), slot);
            }
    }

    [Test]
    public void OneSwitchShowsTodaysShapes()
    {
        bool Shown(string slot, params string[] args) => TownDriveStreetProps.Wanted(slot, args);
        const string box = TownDriveStreetProps.Mailbox, bin = TownDriveStreetProps.Bin;
        Assert.That(Shown(box, "SpaceDragon.exe"), Is.True);
        Assert.That(Shown(box, "SpaceDragon.exe", "-oldStreetProps"), Is.False);
        Assert.That(Shown(box, "SpaceDragon.exe", "-oldStreetProps", "-screen-width", "1920"), Is.False);
        Assert.That(Shown(box, "SpaceDragon.exe", "-oldStreetProps", "all"), Is.False);
        Assert.That(Shown(box, "SpaceDragon.exe", "-oldStreetProps", "street.pole,street.mailbox"), Is.False);
        Assert.That(Shown(bin, "SpaceDragon.exe", "-oldStreetProps", "street.pole,street.mailbox"), Is.True);
    }

    [Test]
    public void TheGameTheListAndTheBriefsNameTheSameProps()
    {
        var briefs = Json("tools/night_shift/briefs.json");
        Assert.That(Slots, Is.EquivalentTo(Json("assets/game/night-shift/street.json").GetProperty("slots").EnumerateArray().Select(s => s.GetProperty("name").GetString())));
        Assert.That(Slots, Is.EquivalentTo(new[] { TownDriveStreetProps.Mailbox, TownDriveStreetProps.Bin, TownDriveStreetProps.Pole, TownDriveStreetProps.GateFence, TownDriveStreetProps.GardenFence }));
        foreach (var (slot, (folder, size)) in TownDriveStreetPropsImport.Known)
        {
            var brief = briefs.GetProperty(slot);
            Assert.That(folder, Is.EqualTo(brief.GetProperty("id").GetString()));
            Assert.That(new[] { size.x, size.z, size.y }, Is.EqualTo(brief.GetProperty("size").EnumerateArray().Select(n => n.GetSingle())), slot);
        }
    }

    [Test]
    public void TheNewFenceStandsOverTheOldOne()
    {
        // Today's fence comes with the imported street, so any part that the new one misses would show beside it.
        var gate = Json("unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Data/town-drive-v001.json").GetProperty("neighborhood").GetProperty("gate");
        double x = gate.GetProperty("x").GetDouble(), z = gate.GetProperty("z").GetDouble(), yaw = gate.GetProperty("yaw").GetDouble();
        var size = TownDriveStreetPropsImport.Known[TownDriveStreetProps.GateFence].size;
        var bays = TownDriveStreetProps.GateBays().ToArray();
        // As in neighborhood-world.ts: a post every three meters, and rails from each one to the next.
        int posts = 0;
        foreach (double side in new[] { -15.2, 9.4 })
            for (int post = -27; post <= 27; post += 3)
            {
                if (Math.Abs(post) < 6) continue;
                posts++;
                foreach (double along in new[] { post - .08, post + .08, post + 1.5, post + 3.075 })
                    foreach (double across in new[] { side - .08, side + .08 })
                    {
                        var p = new Vector3((float)(x + Math.Cos(yaw) * across + Math.Sin(yaw) * along), 0, (float)(z - Math.Sin(yaw) * across + Math.Cos(yaw) * along));
                        Assert.That(bays.Any(bay =>
                        {
                            var off = p - bay.at;
                            return Math.Abs(Vector3.Dot(off, Vector3.Cross(Vector3.up, bay.front))) < size.x / 2 && Math.Abs(Vector3.Dot(off, bay.front)) < size.z / 2;
                        }), Is.True, $"side {side}, {along} m along");
                    }
            }
        Assert.That(bays.Length, Is.EqualTo(posts));
        Assert.That(size.y, Is.GreaterThan(1.44f));
        foreach (var (at, front) in bays)
            Assert.That(Vector3.Dot(new Vector3((float)x, 0, (float)z) - at, front), Is.GreaterThan(9), "a bay turns its back on the road");
    }
}
