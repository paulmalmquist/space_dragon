using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SpaceDragon.TownDrive.Runtime
{
    /// <summary>
    /// Small-scale response on the untextured hall finishes and ground wear
    /// over the existing scans. Nothing here writes a source material, reads
    /// mesh data back from the GPU, or runs during the simulation tick.
    /// </summary>
    internal sealed class TownDriveSurfaces : IDisposable
    {
        // Match the modes in TownDriveSurfaces.shader.
        private enum Finish { None, Road, Gutter, Parking, Facade, Nursery }
        private readonly Dictionary<Finish, Material> layers = new Dictionary<Finish, Material>();
        private readonly Dictionary<Material, Material> entry = new Dictionary<Material, Material>();
        private readonly Dictionary<MeshRenderer, (Material[] old, Material[] applied)> bindings =
            new Dictionary<MeshRenderer, (Material[], Material[])>();
        private readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
        private readonly List<Material> slots = new List<Material>(16);
        private readonly Shader weather;
        private Texture2D variation, mineral, relief;
        internal Texture2D StreetAggregate => variation ? variation : (variation = Tile("Street aggregate", Field(), true));
        private bool disposed;

        private readonly bool roadContrast;

        public TownDriveSurfaces(Transform host, bool roadContrast = true)
        {
            if (!host) throw new ArgumentNullException(nameof(host));
            this.roadContrast = roadContrast;
            weather = Resources.Load<Shader>("TownDriveSurfaces");
            try
            {
                // Some imported road chunks live beside the experience host.
                foreach (var root in host.gameObject.scene.GetRootGameObjects())
                    Apply(root.transform);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // Called once more for the hall and the nursery on their first use.
        public void Apply(Transform root)
        {
            if (disposed || !root) return;
            bool layerAvailable = weather && weather.isSupported;
            root.GetComponentsInChildren(true, renderers);
            foreach (var renderer in renderers)
            {
                if (bindings.ContainsKey(renderer)) continue;
                renderer.GetSharedMaterials(slots);
                if (slots.Count == 0) continue;
                bool changed = false;
                if (layerAvailable && slots.Count == 1 && slots[0])
                {
                    var finish = Identify(slots[0].name, renderer.name);
                    if (finish != Finish.None && renderer.TryGetComponent(out MeshFilter filter) &&
                        filter.sharedMesh && filter.sharedMesh.subMeshCount == 1)
                    {
                        // Unity draws the last submesh again for the extra
                        // material. Its own LOD, visibility, depth and geometry
                        // remain authoritative. Only single-section meshes qualify.
                        slots.Add(Layer(finish));
                        changed = true;
                    }
                }
                if (!changed && (renderer.name == "TownDrive.EntryHall" || renderer.name == "Entry · brass hinge"))
                {
                    for (int i = 0; i < slots.Count; i++)
                    {
                        if (!slots[i]) continue;
                        var copy = EntryFinish(slots[i]);
                        if (!copy) continue;
                        slots[i] = copy;
                        changed = true;
                    }
                }
                if (!changed) continue;
                var applied = slots.ToArray();
                bindings.Add(renderer, (renderer.sharedMaterials, applied));
                renderer.sharedMaterials = applied;
            }
            slots.Clear();
            renderers.Clear();
        }

        private static Finish Identify(string material, string geometry)
        {
            switch (material)
            {
                case "drive.pbr.asphalt.surface-art.after-rain":
                case "drive.pbr.asphalt.surface-art": return Finish.Road;
                case "drive.pbr.concrete.surface-art.after-rain": return Finish.Gutter;
                case "Plaza · asphalt": return Finish.Parking;
                case "Plaza · architectural finishes": return Finish.Facade;
                case "Nursery finishes":
                    // No extra pass on the flower tables, spinning fan or piece.
                    return geometry == "Concrete and overhead structure" || geometry == "Garden 55"
                        ? Finish.Nursery : Finish.None;
                default: return Finish.None;
            }
        }

        private Material Layer(Finish finish)
        {
            if (layers.TryGetValue(finish, out var material)) return material;
            if (!variation) variation = Tile("Weather · aggregate and water", Field(), true);
            material = new Material(weather) { name = "Weather · " + finish };
            layers.Add(finish, material);
            material.SetTexture("_Variation", variation);
            material.SetFloat("_Finish", (float)finish);
            // Keep scattered water at the curb without a continuous sky-blue stripe.
            float contrast = finish == Finish.Road ? 1f : finish == Finish.Gutter ? .8f : 0f;
            material.SetFloat("_RoadContrast", roadContrast ? contrast : 0f);
            return material;
        }

        private Material EntryFinish(Material source)
        {
            if (entry.TryGetValue(source, out var cached)) return cached;
            float period, strength, polish;
            switch (source.name)
            {
                // These are the untextured paints from EntryHall.Submit.
                // Leave scan normals, oak grain, brass, glass and cloth intact.
                case "Entry.F5F0E2": period = 1.57f; strength = .27f; polish = .44f; break;
                case "Entry.E9D9BD": period = 1.13f; strength = .66f; polish = .21f; break;
                case "Entry.205056": period = .73f; strength = .31f; polish = .52f; break;
                case "Entry.B96948": period = .94f; strength = .89f; polish = .17f; break;
                default: return null;
            }
            if (!source.shader || source.shader.name != "Universal Render Pipeline/Lit" ||
                source.GetTexture("_BaseMap") || source.GetTexture("_BumpMap")) return null;
            if (!mineral) EntryMaps();
            // Keep the normal + albedo-alpha gloss variant in player builds.
            var template = Resources.Load<Material>("TownDriveSurfacesTile");
            var copy = new Material(template ? template : source) { name = source.name + ".mineral" };
            entry.Add(source, copy);
            copy.SetColor("_BaseColor", source.GetColor("_BaseColor"));
            copy.SetTexture("_BaseMap", mineral);
            copy.SetTexture("_BumpMap", relief);
            copy.SetFloat("_BumpScale", strength);
            copy.SetFloat("_SmoothnessTextureChannel", 1);
            copy.SetFloat("_Smoothness", polish);
            copy.EnableKeyword("_NORMALMAP");
            copy.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            // EntryHall supplies a UV unit per two metres. Its hinge moves
            // in object coordinates, so painted detail travels with the door.
            float scale = 2 / period;
            copy.SetTextureScale("_BaseMap", new Vector2(scale, scale));
            return copy;
        }

        private const int Size = 256;
        private const int Mask = Size - 1;

        private static Texture2D Tile(string name, Color32[] pixels, bool linear)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true, linear)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        // Four independent scales of tileable value noise. The large-scale
        // variation comes from a second, rotated sample in world metres.
        internal static Color32[] Field()
        {
            var values = new byte[Size * Size];
            var pixels = new Color32[values.Length];
            uint state = 0x4b752f;
            for (int i = 0; i < values.Length; i++)
            {
                state = unchecked(state * 1664525u + 1013904223u);
                values[i] = (byte)(state >> 24);
            }
            byte Sample(int x, int y, int step)
            {
                int a = x & ~(step - 1), b = y & ~(step - 1);
                int c = (a + step) & Mask, d = (b + step) & Mask;
                float u = (x - a) / (float)step, v = (y - b) / (float)step;
                u *= u * (3 - 2 * u);
                v *= v * (3 - 2 * v);
                float s = values[a + b * Size] * (1 - u) + values[c + b * Size] * u;
                float t = values[a + d * Size] * (1 - u) + values[c + d * Size] * u;
                return (byte)(s + (t - s) * v);
            }
            for (int y = 0, i = 0; y < Size; y++)
            for (int x = 0; x < Size; x++, i++)
                pixels[i] = new Color32(values[i], Sample((x + 37) & Mask, y, 4),
                    Sample(x, (y + 61) & Mask, 16), Sample(x, y, 32));
            return pixels;
        }

        private void EntryMaps()
        {
            var field = Field();
            var color = new Color32[field.Length];
            var normal = new Color32[field.Length];
            float Height(int x, int y)
            {
                Color32 f = field[(x & Mask) + (y & Mask) * Size];
                return (f.r + f.g * 1.75f + f.b * 1.3f) / 1024f;
            }
            for (int y = 0, i = 0; y < Size; y++)
            for (int x = 0; x < Size; x++, i++)
            {
                Color32 f = field[i];
                int pore = f.r < 15 && f.g < 100 ? 18 : 0;
                byte value = (byte)(225 + (f.r + f.g + f.b + f.a) / 36 - pore);
                color[i] = new Color32(value, value, (byte)(value - 1), (byte)(149 + f.g / 4 + f.b / 6 - pore));
                Vector3 n = new Vector3(Height(x - 1, y) - Height(x + 1, y),
                    Height(x, y - 1) - Height(x, y + 1), 1).normalized;
                normal[i] = new Color32((byte)(128 + n.x * 127), (byte)(128 + n.y * 127),
                    (byte)(128 + n.z * 127), 255);
            }
            mineral = Tile("Entry · mineral and gloss", color, false);
            relief = Tile("Entry · stipple normal", normal, true);
        }

        private static void Release(Object asset)
        {
            if (!asset) return;
            if (Application.isPlaying) Object.Destroy(asset);
            else Object.DestroyImmediate(asset);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var pair in bindings)
            {
                if (!pair.Key) continue;
                pair.Key.GetSharedMaterials(slots);
                var (original, applied) = pair.Value;
                // Remove only our layer, even if someone repainted slot zero.
                if (applied.Length > original.Length && slots.Count > 1 &&
                    slots[1] == applied[1]) slots.RemoveAt(1);
                for (int i = 0; i < original.Length && i < slots.Count; i++)
                    if (slots[i] == applied[i]) slots[i] = original[i];
                pair.Key.sharedMaterials = slots.ToArray();
            }
            bindings.Clear();
            slots.Clear();
            foreach (var paint in entry.Values) Release(paint);
            foreach (var layer in layers.Values) Release(layer);
            entry.Clear();
            layers.Clear();
            Release(mineral);
            Release(relief);
            Release(variation);
        }
    }
}
