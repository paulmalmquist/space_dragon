using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SpaceDragon.Editor
{
    // These static, opaque assets use a subset of glTF metallic/roughness.
    // Bake them onto the same URP/Lit passes as the room, independent of which
    // pipeline the import worker had cached. Never edit an imported subasset.
    internal static class ContactWebMaterials
    {
        public static void Bind(GameObject root, string folder)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("First Contact requires URP/Lit.");
            var materials = new Dictionary<Material, Material>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    var original = slots[i];
                    if (!materials.TryGetValue(original, out var mat))
                    {
                        string path = folder + "/WebLit-" + materials.Count + ".mat";
                        mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (mat == null)
                        {
                            mat = new Material(shader);
                            AssetDatabase.CreateAsset(mat, path);
                        }
                        mat.name = original.name;
                        mat.SetFloat("_Cull", 0);
                        var color = original.HasProperty("baseColorFactor") ? original.GetColor("baseColorFactor") : Color.white;
                        color.a = 1;
                        mat.SetColor("_BaseColor", color);
                        mat.SetFloat("_Metallic", original.HasProperty("metallicFactor") ? original.GetFloat("metallicFactor") : 0);
                        mat.SetFloat("_Smoothness", original.HasProperty("roughnessFactor") ? 1 - original.GetFloat("roughnessFactor") : .35f);
                        CopyTexture(original, "baseColorTexture", mat, "_BaseMap");
                        CopyTexture(original, "normalTexture", mat, "_BumpMap");
                        if (mat.GetTexture("_BumpMap") != null) mat.EnableKeyword("_NORMALMAP");
                        else mat.DisableKeyword("_NORMALMAP");
                        var emission = original.HasProperty("emissiveFactor") ? original.GetColor("emissiveFactor") : Color.black;
                        mat.SetColor("_EmissionColor", emission);
                        if (emission.maxColorComponent > 0) mat.EnableKeyword("_EMISSION");
                        else mat.DisableKeyword("_EMISSION");
                        EditorUtility.SetDirty(mat);
                        materials.Add(original, mat);
                    }
                    slots[i] = mat;
                }
                renderer.sharedMaterials = slots;
                if (PrefabUtility.IsPartOfPrefabInstance(renderer))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            AssetDatabase.SaveAssets();
        }

        private static void CopyTexture(Material original, string source, Material mat, string target)
        {
            var texture = original.HasProperty(source) ? original.GetTexture(source) : null;
            mat.SetTexture(target, texture);
            if (texture == null) return;
            mat.SetTextureScale(target, original.GetTextureScale(source));
            mat.SetTextureOffset(target, original.GetTextureOffset(source));
        }
    }
}
