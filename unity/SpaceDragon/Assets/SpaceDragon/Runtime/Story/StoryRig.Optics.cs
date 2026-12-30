using System.Collections.Generic;
using UnityEngine;
using SpaceDragon.Family;

namespace SpaceDragon.FirstContact
{
    internal sealed partial class StoryRig
    {
        private readonly Cornea cornea;

        // The original fitted eyes share one aperture. Give them independent
        // reflection positions without adding a renderer or another draw call.
        private sealed class Cornea
        {
            private const int W = 256, H = 80;
            private const float Density = 4; // pixels per chart millimetre
            private readonly Texture2D page;
            private readonly Color32[] clean, pixels;
            private Vector2 offset, openness;
            private bool lit;

            public static Cornea Create(Material eyes, FamilyMember person, Mesh head, StoryPaint paint)
            {
                string path = person == FamilyMember.Paul ? "cornea_hazel.png" : "cornea_brown.png";
                if (eyes == null || head.subMeshCount < 2 || !StoryFiles.Has(path)) return null;
                var source = StoryFiles.Picture(path, false, true);
                if (!source.isReadable || source.width != W*2 || source.height != H*2) return null;
                var chart = new List<Vector3>();
                head.GetUVs(1, chart);
                var uv = head.uv;
                if (chart.Count != head.vertexCount || uv.Length != chart.Count) return null;
                var used = new bool[uv.Length];
                foreach (int index in head.GetTriangles(1))
                {
                    if (used[index]) continue;
                    used[index] = true;
                    uv[index].y = .5f * (uv[index].y + (chart[index].x > 0 ? 1 : 0));
                }
                head.uv = uv;
                return new Cornea(eyes, source, paint);
            }

            private Cornea(Material eyes, Texture2D source, StoryPaint paint)
            {
                page = paint.Keep(new Texture2D(W, H*2, TextureFormat.RGBA32, true, false)
                {
                    name = "Story / corneal reflections", wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Trilinear, anisoLevel = 4
                });
                clean = source.GetPixels32(1);
                // Light transmitted through the iris gathers opposite the lid.
                // Keep the dark pupil and outer ring, warm the lower iris and
                // mute the surrounding white where it rolls towards the socket.
                for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    float x = (i + .5f - W*.5f) / Density;
                    float y = (j + .5f - H*.5f) / Density;
                    float r = Mathf.Sqrt(x*x + y*y);
                    if (r > 17) continue;
                    int k = j*W+i;
                    Color32 c = clean[k];
                    float arc = Mathf.InverseLerp(1.85f, 2.55f, r) * Mathf.InverseLerp(5.1f, 4.3f, r)
                        * Mathf.InverseLerp(1, -3.2f, y);
                    float rim = Mathf.Exp(-3.8f * (r-5.1f)*(r-5.1f));
                    float fall = 1 - .19f * rim - .12f * Mathf.InverseLerp(5.4f, 7, r);
                    byte Tone(byte value, float lift) => (byte)Mathf.Clamp(value * fall + lift * arc, 0, 255);
                    clean[k] = new Color32(Tone(c.r, 22), Tone(c.g, 18), Tone(c.b, 12), 255);
                }
                pixels = new Color32[W*H*2];
                Upload(false);
                eyes.SetTexture("_BaseMap", page);
            }

            public void Aim(Material eyes, Vector2 direction, float left, float right)
            {
                FamilyFigure.Gaze(eyes, direction);
                offset = eyes.GetTextureOffset("_BaseMap");
                eyes.SetTextureOffset("_BaseMap", new Vector2(offset.x, offset.y * .5f));
                // The fitted blinkL vertices occupy negative chart X (lower atlas half).
                openness = new Vector2(1 - left, 1 - right);
            }

            private void Clear()
            {
                clean.CopyTo(pixels, 0);
                clean.CopyTo(pixels, W*H);
            }

            private void Upload(bool visible)
            {
                if (!visible) Clear();
                page.SetPixelData(pixels, 0);
                page.Apply(true, false);
                lit = visible;
            }

            public void Update(Vector3 centre, Quaternion frame, float separation, Vector3 camera,
                float coverage, Light key, Dictionary<string, Light> lamps)
            {
                bool active = false;
                if (coverage > .01f && openness.sqrMagnitude > .03f)
                {
                    var inverse = Quaternion.Inverse(frame);
                    Vector3 view = inverse * (camera - centre);
                    if (view.z > 0)
                    {
                        Clear();
                        void Reflect(Light lamp, bool panel, bool directional)
                        {
                            if (lamp == null || !lamp.isActiveAndEnabled || lamp.intensity <= 0 ||
                                (lamp.cullingMask & (1 << StoryLook.Actors)) == 0) return;
                            Vector3 source = inverse * (directional ? -lamp.transform.forward : lamp.transform.position - centre);
                            float power = lamp.intensity;
                            if (!directional)
                            {
                                float d2 = source.sqrMagnitude;
                                float range = lamp.range;
                                if (d2 >= range * range) return;
                                float fade = 1 - d2 / (range * range);
                                power *= fade * fade / (.45f + d2);
                            }
                            if (power < .012f) return;
                            Color tint = lamp.color;
                            float strength = coverage * Mathf.Min(1, Mathf.Sqrt(power * 1.65f));
                            for (int eye = 0; eye < 2; eye++)
                            {
                                float blink = Mathf.SmoothStep(0, 1, openness[eye]);
                                if (blink < .02f) continue;
                                Vector3 at = Vector3.right * ((eye - .5f) * separation);
                                Vector3 v = (view - at).normalized;
                                Vector3 l = (directional ? source : source - at).normalized;
                                // For a convex spherical cap the surface normal at the
                                // reflection bisects the incident and viewing directions.
                                Vector3 half = (v + l).normalized;
                                float gain = strength * blink * Mathf.InverseLerp(.12f, .65f, half.z)
                                    * Mathf.InverseLerp(-.22f, .32f, l.z) * Mathf.InverseLerp(.12f, .50f, v.z);
                                if (gain < .02f) continue;
                                // Offset into moving diffuse UVs so reflections stay in
                                // head space while the iris slides through a saccade.
                                Vector2 pos = new Vector2(half.x, half.y) * 7.8f;
                                pos += new Vector2(64 * offset.x, 20 * offset.y) * .68f;
                                Stamp(eye, pos, tint, gain, panel);
                                active = true;
                            }
                        }
                        // A broad, low energy sky reflection remains in shade.
                        // Track view angle separately at each eye, fading into a blink.
                        for (int eye = 0; eye < 2; eye++)
                        {
                            var v = (view - Vector3.right * ((eye - .5f) * separation)).normalized;
                            var h = (v + inverse * Vector3.up).normalized;
                            float fill = coverage * Mathf.SmoothStep(0, 1, openness[eye])
                                * Mathf.InverseLerp(.22f, .82f, v.z);
                            if (fill < .02f) continue;
                            var xy = new Vector2(h.x * 6, h.y * 3.05f) + new Vector2(64*offset.x, 20*offset.y)*.74f;
                            Stamp(eye, xy, new Color(.68f, .83f, 1), .56f * fill, true);
                            active = true;
                        }
                        Reflect(key, false, true);
                        foreach (var pair in lamps)
                            Reflect(pair.Value, pair.Key == "screen" || pair.Key == "fill", false);
                    }
                }
                if (active || lit) Upload(active);
            }

            private static byte Add(byte basis, float light)
            {
                return (byte)Mathf.Min(255, Mathf.Sqrt(basis*basis + light));
            }

            private void Stamp(int eye, Vector2 mm, Color tint, float gain, bool panel)
            {
                float x = W*.5f - .5f + mm.x*Density;
                float y = H*.5f - .5f + mm.y*Density;
                float rx = panel ? 7.2f : 3.6f, ry = panel ? 3.65f : 3.6f;
                int right = Mathf.Min(W-1, Mathf.CeilToInt(x+2*rx));
                int top = Mathf.Min(H-1, Mathf.CeilToInt(y+2*ry));
                for (int j = Mathf.Max(0, (int)(y-2*ry)); j <= top; j++)
                for (int i = Mathf.Max(0, (int)(x-2*rx)); i <= right; i++)
                {
                    float u = (i-x)/rx, v = (j-y)/ry;
                    float shape = panel ? u*u*u*u + v*v*v*v : u*u + v*v;
                    float energy = (panel ? 29300 : 86500) * gain * Mathf.Exp(-2.1f*shape);
                    // Upper lid masks the top of a reflection as it descends.
                    float belowLid = Mathf.Lerp(-2, 5.4f, openness[eye]) - (j+.5f-H*.5f)/Density + 20*offset.y;
                    energy *= Mathf.SmoothStep(0, 1, belowLid / 1.25f);
                    int index = (eye*H+j)*W+i;
                    var c = pixels[index];
                    pixels[index] = new Color32(Add(c.r, energy*tint.r), Add(c.g, energy*tint.g),
                        Add(c.b, energy*tint.b), 255);
                }
            }
        }

        public void ReflectEyes(Transform camera, float focal, float tanX, float tanY, Light key, Dictionary<string, Light> lamps)
        {
            if (cornea == null && enamelStrip.Count == 0) return;
            var centre = Eyes;
            Vector3 local = camera.InverseTransformPoint(centre);
            // Leave a generous margin for the entire head at a frame edge.
            // Simulation and hair keep advancing. Refresh shading before re-entry.
            if (local.z < -.2f || Mathf.Abs(local.x) > local.z * tanX + .25f ||
                Mathf.Abs(local.y) > local.z * tanY + .25f)
            {
                if (wisps != null) wisps.enabled = false;
                return;
            }
            float distance = Mathf.Max(.01f, (camera.position-centre).magnitude);
            float size = .011f * member.FaceScale * member.BodyScale * focal / distance;
            if (wisps != null)
                wisps.enabled = skin.enabled && !skin.forceRenderingOff && size > (wisps.enabled ? 3.2f : 4);
            LightMouth(size);
            if (cornea == null) return;
            cornea.Update(centre, Quaternion.LookRotation(HeadForward, HeadUp),
                Vector3.Distance(bone[eyeL].position, bone[eyeR].position), camera.position,
                Mathf.InverseLerp(1.5f, 5, size), key, lamps);
        }
    }
}
