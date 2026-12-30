using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SpaceDragon.Dogfight
{
    // A mask of the posed airframe, downsampled twice. Depth-test both
    // reconstructions behind the ship so the paint and wing detail stay clear.
    internal sealed class ShieldGlow : System.IDisposable
    {
        readonly Camera camera;
        readonly Transform model;
        readonly GameObject root;
        readonly Material stamp, core, halo;
        readonly Mesh plane;
        readonly CommandBuffer pass = new CommandBuffer { name = "Evenfall / shield silhouette" };
        readonly List<(Renderer renderer, int count)> parts = new List<(Renderer,int)>();
        RenderTexture mask, narrow, broad;

        public ShieldGlow(Transform parent, Transform model, Camera camera)
        {
            this.camera = camera;
            this.model = model;
            root = new GameObject("Evenfall / shield");
            root.SetActive(false);
            root.transform.SetParent(parent,false);
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            stamp = new Material(shader) { name = "Shield silhouette" };
            stamp.SetColor("_BaseColor", Color.white);
            plane = new Mesh {
                name = "Shield light",
                vertices = new[] { new Vector3(-1,-1), new Vector3(-1,1), new Vector3(1,1), new Vector3(1,-1) },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0,1,2, 0,2,3 }
            };
            core = Layer("Shield edge");
            halo = Layer("Shield falloff");
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = renderer is SkinnedMeshRenderer skin ? skin.sharedMesh :
                    renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
                if (mesh == null) continue;
                // Exclude transparent exhaust and energy effects from the outline.
                int count = 0;
                foreach (var material in renderer.sharedMaterials)
                {
                    if (!material || material.renderQueue >= 3000) break;
                    count++;
                }
                if (count > 0) parts.Add((renderer, Mathf.Min(count, mesh.subMeshCount)));
            }
        }

        Material Layer(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform,false);
            go.AddComponent<MeshFilter>().sharedMesh = plane;
            var surface = go.AddComponent<MeshRenderer>();
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            surface.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            var mat = new Material(stamp) { name = name, renderQueue = 3004 };
            mat.SetFloat("_Surface",1);
            mat.SetFloat("_SrcBlend",(float)BlendMode.One);
            mat.SetFloat("_DstBlend",(float)BlendMode.One);
            mat.SetFloat("_ZWrite",0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType","Transparent");
            surface.sharedMaterial = mat;
            return mat;
        }

        static RenderTexture Target(int w, int h) => new RenderTexture(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)
        {
            name = "Evenfall shield mask", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
        };

        public void Hide()
        {
            if (root.activeSelf) root.SetActive(false);
        }

        public void Draw(FlightState flight, ShieldState state, Vector3 impact, float boost, float pulse,
            bool reflected, bool reduced, float wave)
        {
            float depth = Vector3.Dot(flight.Position-camera.transform.position,camera.transform.forward);
            if (depth < 1 || !model.gameObject.activeInHierarchy) { Hide(); return; }
            int width = Mathf.Clamp(Mathf.RoundToInt(camera.aspect*72),40,256);
            if (!mask || mask.width != width*4)
            {
                ReleaseTargets();
                mask = Target(width*4,288);
                narrow = Target(width*2,144);
                broad = Target(width,72);
                core.SetTexture("_BaseMap",narrow);
                halo.SetTexture("_BaseMap",broad);
            }
            pass.Clear();
            pass.SetRenderTarget(mask);
            pass.ClearRenderTarget(false,true,Color.clear);
            pass.SetViewProjectionMatrices(camera.worldToCameraMatrix,GL.GetGPUProjectionMatrix(camera.projectionMatrix,false));
            foreach (var part in parts)
            {
                if (!part.renderer || !part.renderer.enabled || !part.renderer.gameObject.activeInHierarchy) continue;
                for (int i=0; i<part.count; i++) pass.DrawRenderer(part.renderer,stamp,i,0);
            }
            pass.Blit(mask,narrow);
            pass.Blit(narrow,broad);
            Graphics.ExecuteCommandBuffer(pass);

            float z = depth + 9;
            float h = z*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
            root.transform.SetPositionAndRotation(camera.transform.position+camera.transform.forward*z,camera.transform.rotation);
            root.transform.localScale = new Vector3(h*camera.aspect,h,1);
            float active = 0;
            for (int i=0;i<4;i++) if (state.Health((ShieldArc)i)>0) active+=.25f;
            float intensity = (boost*active*(.86f+.06f*wave)+pulse)*(reduced ? .65f : 1);
            Color light = Color.Lerp(new Color(.43f,.23f,1.28f),new Color(.06f,1.12f,1.25f),reflected ? pulse : 0);
            core.SetColor("_BaseColor",light*(intensity*1.65f));
            halo.SetColor("_BaseColor",light*(intensity*.95f));
            if (!root.activeSelf) root.SetActive(true);
        }

        void ReleaseTargets()
        {
            Object.Destroy(mask); Object.Destroy(narrow); Object.Destroy(broad);
        }

        public void Dispose()
        {
            pass.Release();
            ReleaseTargets();
            Object.Destroy(root); Object.Destroy(plane);
            Object.Destroy(stamp); Object.Destroy(core); Object.Destroy(halo);
        }
    }
}
