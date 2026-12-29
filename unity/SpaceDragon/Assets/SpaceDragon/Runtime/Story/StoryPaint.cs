using System.Collections.Generic;
using UnityEngine;
using SpaceDragon.Family;

namespace SpaceDragon.FirstContact
{
    /// <summary>
    /// Materials for the story, copied from ones the scene already ships so the
    /// engine keeps the shader versions they need.
    /// </summary>
    internal sealed class StoryPaint
    {
        private readonly Material skin, glow, plain;
        private readonly Shader projected, shade;
        private readonly List<Object> owned = new List<Object>();

        public StoryPaint(Transform hero, Transform environment)
        {
            foreach (var renderer in hero.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                    if (material != null && material.IsKeywordEnabled("_NORMALMAP") && material.IsKeywordEnabled("_METALLICSPECGLOSSMAP")) skin = material;
            foreach (var renderer in environment.GetComponentsInChildren<Renderer>(true))
            {
                var material = renderer.sharedMaterial;
                if (material == null || material.shader == null || !material.shader.name.EndsWith("/Lit")) continue;
                if (material.IsKeywordEnabled("_EMISSION")) glow = glow ? glow : material;
                else if (material.IsKeywordEnabled("_NORMALMAP")) skin = skin ? skin : material;
                else plain = plain ? plain : material;
            }
            projected = Resources.Load<Shader>("ContactProjection");
            shade = Resources.Load<Shader>("ContactShade");
        }

        public bool Ready => skin != null && glow != null && plain != null && projected != null;

        private T Own<T>(T thing) where T : Object { owned.Add(thing); return thing; }

        /// <summary>Color, bumps and shine, all from pictures.</summary>
        public Material Textured(string color, string bumps, string shine, float smooth = 1, float bump = 1)
            => Textured(color, new[] { StoryFiles.Picture(color), StoryFiles.Picture(bumps, true),
                StoryFiles.Picture(shine, true) }, 0, smooth, bump);

        private Texture2D[] suitMaps;
        public Material SuitSurface(string name, int offset, float bump)
        {
            suitMaps ??= FamilyFigure.SuitMaps(item => Own(item));
            return Textured(name, suitMaps, offset, 1, bump);
        }

        public Material Portrait(FamilyFigure figure, Texture2D[] maps, Material fabric, out Material eyes)
        {
            var iris = Own(figure.IrisMap());
            var shader = Resources.Load<Shader>("CabinPortrait");
            if (shader != null && shader.FindPropertyIndex("_Story") >= 0)
            {
                Material Surface(string label, float kind, Texture2D image)
                {
                    var mat = Own(new Material(shader) { name = figure.Id + label });
                    mat.SetFloat("_Story", 1);
                    mat.SetFloat("_Kind", kind);
                    mat.SetTexture("_BaseMap", image);
                    return mat;
                }
                eyes = Surface(".eyes", 3, iris);
                var head = Surface(".head", 0, maps[0]);
                head.SetTexture("_SurfaceNormal", maps[1]);
                head.SetTexture("_SurfaceData", maps[2]);
                figure.SetPortrait(head);
                return head;
            }
            // Older render pipelines have only the cabin's station lighting.
            // Use the house lights for the same maps and corneas in those builds.
            eyes = Flat(figure.Id + ".eyes", Color.white, .54f, 0, iris);
            return fabric;
        }

        public Material Textured(string color, Texture2D[] maps, int offset, float smooth, float bump)
        {
            var paint = Own(new Material(skin) { name = color });
            paint.SetTexture("_BaseMap", maps[offset]);
            paint.SetColor("_BaseColor", Color.white);
            paint.SetTexture("_BumpMap", maps[offset + 1]);
            paint.SetFloat("_BumpScale", bump);
            paint.SetTexture("_MetallicGlossMap", maps[offset + 2]);
            paint.SetFloat("_Smoothness", smooth);
            paint.SetFloat("_Metallic", 0);
            paint.SetTextureScale("_BaseMap", Vector2.one); paint.SetTextureOffset("_BaseMap", Vector2.zero);
            return paint;
        }

        public Material Flat(string name, Color color, float smooth = .3f, float metal = 0, Texture picture = null)
        {
            var paint = Own(new Material(plain) { name = name });
            paint.SetTexture("_BaseMap", picture);
            paint.SetColor("_BaseColor", color);
            paint.SetFloat("_Smoothness", smooth); paint.SetFloat("_Metallic", metal);
            paint.SetTextureScale("_BaseMap", Vector2.one); paint.SetTextureOffset("_BaseMap", Vector2.zero);
            return paint;
        }

        public Material Lit(string name, Color color, Color light, float smooth = .4f, float metal = 0, Texture picture = null, Texture lightPicture = null)
        {
            var paint = Own(new Material(glow) { name = name });
            paint.SetTexture("_BaseMap", picture);
            paint.SetColor("_BaseColor", color);
            paint.SetTexture("_EmissionMap", lightPicture);
            paint.SetColor("_EmissionColor", light);
            paint.SetFloat("_Smoothness", smooth); paint.SetFloat("_Metallic", metal);
            paint.SetTextureScale("_BaseMap", Vector2.one); paint.SetTextureOffset("_BaseMap", Vector2.zero);
            return paint;
        }

        /// <summary>Light with no surface: ribbons, sparks, screens in the air.</summary>
        public Material Air(string name)
        {
            var paint = Own(new Material(projected) { name = name });
            paint.SetVector("_SignalState", new Vector4(0, 1e5f, -1e5f, 0));
            return paint;
        }

        public Material Shade(string name) => Own(new Material(shade) { name = name });
        public T Keep<T>(T thing) where T : Object => Own(thing);
        public int Count => owned.Count;
        /// <summary>Lets go of everything made since then. A chapter does this on its way out.</summary>
        public void Release(int since = 0)
        {
            for (int i = since; i < owned.Count; i++) if (owned[i] != null) Object.Destroy(owned[i]);
            owned.RemoveRange(since, owned.Count - since);
        }
    }
}
