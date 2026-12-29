using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public class PortraitMaterialTests
    {
        [Test]
        public void PortraitLookupPreservesTheFourDataChannelsAtAllDistances()
        {
            var map = Resources.Load<Texture2D>("PortraitWeave");
            Assert.That(map, Is.Not.Null);
            Assert.That(map.width, Is.EqualTo(512));
            Assert.That(map.height, Is.EqualTo(512));
            Assert.That(map.mipmapCount, Is.EqualTo(10));
            Assert.That(map.wrapMode, Is.EqualTo(TextureWrapMode.Repeat));
            Assert.That(map.filterMode, Is.EqualTo(FilterMode.Trilinear));
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(map));
            Assert.That(importer.sRGBTexture, Is.False);
            Assert.That(importer.alphaIsTransparency, Is.False);
            Assert.That(importer.alphaSource, Is.EqualTo(TextureImporterAlphaSource.FromInput));
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
        }

        [Test]
        public void SharedFaceMaterialSupportsTheDeckAndStoryLightingPaths()
        {
            var shader = Resources.Load<Shader>("CabinPortrait");
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);
            try
            {
                foreach (string parameter in new[] { "_PortraitId", "_PortraitMap", "_Station", "_Story", "_Kind" })
                    Assert.That(material.HasProperty(parameter), Is.True, parameter);
                Assert.That(material.GetFloat("_Story"), Is.Zero);
                Assert.That(material.FindPass("ShadowCaster"), Is.GreaterThanOrEqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }
    }
}
