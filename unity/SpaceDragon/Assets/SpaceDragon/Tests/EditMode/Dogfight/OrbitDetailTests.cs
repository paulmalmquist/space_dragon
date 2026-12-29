using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public sealed class OrbitDetailTests
    {
        [TestCase("OrbitStars")]
        [TestCase("OrbitSky")]
        public void BackdropShaderIsAvailable(string name)
        {
            var shader = Resources.Load<Shader>(name);
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
        }

        [Test]
        public void SingleBatchHasStableBearingsAndMoreFaintThanBrightStars()
        {
            Mesh stars = OrbitDetail.BuildStars();
            try
            {
                Assert.AreEqual(1, stars.subMeshCount);
                Assert.Less(stars.vertexCount, 65536);
                Assert.AreEqual(stars.vertexCount / 4 * 6, stars.triangles.Length);
                var positions = stars.vertices;
                var colors = stars.colors32;
                var corners = stars.uv;
                int faint = 0, bright = 0, amber = 0, blue = 0;
                for (int i = 0; i < positions.Length; i += 4)
                {
                    if (positions[i] != positions[i+1] || positions[i] != positions[i+2] ||
                        positions[i] != positions[i+3] || Mathf.Abs(positions[i].magnitude - 20000) > .1f ||
                        corners[i] + corners[i+2] != Vector2.zero) Assert.Fail("Invalid bearing at " + i);
                    if (colors[i].a <= 45) faint++;
                    if (colors[i].a >= 210) bright++;
                    if (colors[i].r > colors[i].b) amber++;
                    if (colors[i].r < colors[i].b) blue++;
                }
                Assert.Greater(faint, 10 * bright);
                Assert.Greater(bright, 100);
                Assert.Greater(amber, 1000);
                Assert.Greater(blue, 1000);
            }
            finally { Object.DestroyImmediate(stars); }
        }
    }
}
