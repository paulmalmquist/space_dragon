using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SpaceDragon.Dogfight;
using UnityEngine;

/// <summary>What the Earth's light does to the scene, on call-recording stand-ins (Shim/LightShim.cs).</summary>
public class EarthLightTests
{
    // The scene's own numbers, from Editor/Dogfight/DogfightProject.cs.
    static readonly Vector3 Middle = new Vector3(0, -26800, 0), Sun = new Vector3(-30, 45, 25).normalized;
    static readonly Color Sunlight = new Color(1, .94f, .86f), Side = new Color(.11f, .115f, .125f), Ground = new Color(.055f, .05f, .045f);
    Light lamp; Texture nebula;
    EarthLight On() => new EarthLight(Middle, 26000, Sun, Sunlight, 2.6f, lamp);

    [SetUp] public void Scene()
    {
        lamp = new Light { color = new Color(.56f, .69f, .9f), intensity = .4f }; nebula = new Texture { name = "nebula" };
        RenderSettings.customReflection = nebula; RenderSettings.reflectionIntensity = .25f;
        RenderSettings.ambientSkyColor = new Color(.2f, .21f, .23f); RenderSettings.ambientEquatorColor = Side; RenderSettings.ambientGroundColor = Ground;
    }

    [TestCase(true)] [TestCase(false)]
    public void SwitchingItOffPutsTheSceneBackExactly(bool lampOn)
    {
        lamp.enabled = lampOn;
        var light = On();
        Assert.That(RenderSettings.customReflection, Is.Not.SameAs(nebula));
        Assert.That(lamp.enabled, Is.False, "the lamp and the Earth never add up");
        light.Dispose(); light.Dispose();
        Assert.That(RenderSettings.customReflection, Is.SameAs(nebula));
        Assert.That(RenderSettings.reflectionIntensity, Is.EqualTo(.25f));
        Assert.That(RenderSettings.ambientEquatorColor, Is.EqualTo(Side)); Assert.That(RenderSettings.ambientGroundColor, Is.EqualTo(Ground));
        Assert.That(lamp.enabled, Is.EqualTo(lampOn));
    }

    [Test] public void ItNeedsNoLamp()
    {
        lamp = null; var light = On(); light.Dispose();
        Assert.That(RenderSettings.customReflection, Is.SameAs(nebula));
    }

    [Test] public void TheUndersideGetsAFifthOfTheSunAndTheSkyStaysAsItWas()
    {
        using var light = On(); float below = Bright(light.Below), sun = Bright(new Vector3(Sunlight.linear.r, Sunlight.linear.g, Sunlight.linear.b)) * 2.6f;
        var ground = RenderSettings.ambientGroundColor.linear; var side = RenderSettings.ambientEquatorColor.linear;
        TestContext.WriteLine($"Sun {sun:F2}, from below {below:F2}, from the side {Bright(side):F2}, before {Bright(Ground.linear):F4}");
        Assert.That(below / sun, Is.InRange(.17f, .24f));
        Assert.That(Bright(ground), Is.EqualTo(below + Bright(Ground.linear)).Within(.002f));
        Assert.That(Bright(side) / Bright(ground), Is.InRange(.3f, .5f), "less from the side than from below");
        Assert.That(RenderSettings.ambientSkyColor, Is.EqualTo(new Color(.2f, .21f, .23f)));
    }

    [Test] public void MetalMirrorsTheEarthBelowAndSpaceAbove()
    {
        using var light = On(); var mirror = (Cubemap)RenderSettings.customReflection;
        Assert.That(mirror.Sent); Assert.That(mirror.Dots, Has.Count.EqualTo(42), "six faces, seven copies");
        for (int copy = 0; copy < 7; copy++) for (int face = 0; face < 6; face++)
        {
            int size = 64 >> copy; var dots = mirror.Dots[(copy, (CubemapFace)face)];
            Assert.That(dots, Has.Length.EqualTo(size * size * 4));
            Assert.That(dots.All(dot => Mathf.HalfToFloat(dot) <= 1.0001f), "no brighter than sunlit ground");
        }
        float Row(int copy, CubemapFace face, int row) => Bright(Dot(mirror, copy, face, (64 >> copy) / 2, row));
        foreach (var side in new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveZ, CubemapFace.NegativeZ })
        {
            Assert.That(Row(0, side, 0), Is.LessThan(.005f), side + " looks up into space from its top row");
            Assert.That(Row(0, side, 32), Is.LessThan(.005f), side + " sees space level with the ship");
            Assert.That(Row(0, side, 41), Is.GreaterThan(.2f), side + " sees the Earth 15 degrees down");
            Assert.That(Row(4, side, 3), Is.GreaterThan(Row(4, side, 0) * 5), "a rough mirror still knows which way is down");
        }
        Assert.That(Row(0, CubemapFace.NegativeY, 32), Is.GreaterThan(.3f)); Assert.That(Row(0, CubemapFace.PositiveY, 32), Is.LessThan(.005f));
    }

    [Test] public void TheSceneAndShadersStillHaveTheseNamesAndTheLooksWait()
    {
        var root = TestContext.CurrentContext.TestDirectory;
        while (!Directory.Exists(Path.Combine(root, "unity/SpaceDragon"))) root = Path.GetDirectoryName(root);
        string Read(string file) => File.ReadAllText(Path.Combine(root, "unity/SpaceDragon/Assets/SpaceDragon", file));
        string scene = Read("Editor/Dogfight/DogfightProject.cs"), hook = Read("Runtime/Dogfight/DogfightLooks.cs");
        foreach (var name in new[] { "\"Near orbit planet.visual-only\"", "\"Space.fill.planet-bounce\"" })
        { Assert.That(scene, Does.Contain(name)); Assert.That(hook, Does.Contain(name)); }
        foreach (var (shader, name) in new[] { ("NearOrbitSurface", "_HazeColor"), ("NearOrbitClouds", "_HazeColor"), ("NearOrbitAtmosphere", "_AtmosphereColor"), ("NearOrbitAtmosphere", "_Density") })
        { Assert.That(Read($"Runtime/Dogfight/{shader}.shader"), Does.Contain(name + "(\"")); Assert.That(hook, Does.Contain($"\"{name}\"")); }
        // The mix that TheHazeIsAsBrightAsCleanAir counts on.
        Assert.That(Read("Runtime/Dogfight/NearOrbitSurface.shader"), Does.Contain("_HazeColor.rgb*(.15h+daylight*.8h),max(limb*.3h,aerial*.75h)"));
        var tuning = ScriptableObject.CreateInstance<DogfightTuning>();
        Assert.That(tuning.EnableEarthLight || tuning.EnableEarthPassing || tuning.EnableCloseBreakup, Is.False, "off until they win in a Windows player");
    }

    [Test] public void ItIsReadyInAFractionOfASecond()
    {
        On().Dispose(); var clock = System.Diagnostics.Stopwatch.StartNew(); On().Dispose();
        TestContext.WriteLine($"Worked out in {clock.ElapsedMilliseconds} ms here"); Assert.That(clock.ElapsedMilliseconds, Is.LessThan(500));
    }

    static float Bright(Vector3 light) => Vector3.Dot(light, new Vector3(.2126f, .7152f, .0722f));
    static float Bright(Color light) => Bright(new Vector3(light.r, light.g, light.b));
    static Vector3 Dot(Cubemap map, int copy, CubemapFace face, int x, int y)
    {
        var dots = map.Dots[(copy, face)]; int k = (y * (64 >> copy) + x) * 4;
        return new Vector3(Mathf.HalfToFloat(dots[k]), Mathf.HalfToFloat(dots[k + 1]), Mathf.HalfToFloat(dots[k + 2]));
    }
}
