using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class NearOrbitShaderTests
    {
        [TestCase("Surface", "_BaseMap", "_RegionMap", "_TerrainMap", "_CloudMap", "_CloudDetailMap")]
        [TestCase("Clouds", "_CloudMap", "_CloudDetailMap")]
        [TestCase("Atmosphere")]
        public void PlanetLayerKeepsItsExistingTextureBudgetAndGlobalComparisonSwitch(string layer, params string[] expected)
        {
            var shader = Shader.Find("SpaceDragon/Dogfight/Near Orbit " + layer);
            Assert.NotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), shader.name);
            Assert.That(shader.FindPropertyIndex("_SDOrbitLegacy"), Is.EqualTo(-1),
                "A material property would override the shared player comparison flag.");

            var textures = new List<string>();
            for (int i = 0; i < shader.GetPropertyCount(); i++)
                if (shader.GetPropertyType(i) == ShaderPropertyType.Texture)
                    textures.Add(shader.GetPropertyName(i));
            CollectionAssert.AreEquivalent(expected, textures);
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                Assert.That(shader.passCount, Is.EqualTo(1), "One forward pass per planet layer");
        }
    }
}
