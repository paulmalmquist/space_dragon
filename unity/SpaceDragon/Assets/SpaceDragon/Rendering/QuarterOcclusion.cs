using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace SpaceDragon.Look
{
    // URP's own Downsample flag stops at half width/height. Only the lite
    // renderer uses this depth-only pass, leaving camera and text resolution alone.
    public sealed class QuarterOcclusion : ScriptableRendererFeature
    {
        public Shader shader;
        Material material;
        OcclusionPass pass;

        public override void Create()
        {
            CoreUtils.Destroy(material);
            material = shader == null ? null : CoreUtils.CreateEngineMaterial(shader);
            pass = new OcclusionPass(material);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            if (material != null && data.cameraData.cameraType == CameraType.Game && !data.cameraData.camera.orthographic)
                renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        sealed class OcclusionPass : ScriptableRenderPass
        {
            readonly Material material;
            public OcclusionPass(Material material)
            {
                this.material = material;
                renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            sealed class Data
            {
                public Material material;
                public TextureHandle occlusion;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                var depth = resources.cameraDepthTexture;
                if (!depth.IsValid()) return;
                var desc = new TextureDesc(frame.Get<UniversalCameraData>().cameraTargetDescriptor)
                {
                    name = "Quarter SSAO + eye depth", format = GraphicsFormat.R16G16_SFloat,
                    msaaSamples = MSAASamples.None, bindTextureMS = false, clearBuffer = false
                };
                desc.width = (desc.width + 3) / 4;
                desc.height = (desc.height + 3) / 4;
                var ao = graph.CreateTexture(desc);
                using (var builder = graph.AddRasterRenderPass<Data>("Quarter SSAO", out var data))
                {
                    data.material = material;
                    builder.UseTexture(depth);
                    builder.SetRenderAttachment(ao, 0, AccessFlags.Write);
                    builder.SetRenderFunc(static (Data d, RasterGraphContext ctx) =>
                        Blitter.BlitTexture(ctx.cmd, new Vector4(1, 1, 0, 0), d.material, 0));
                }
                using (var builder = graph.AddRasterRenderPass<Data>("Apply quarter SSAO", out var data))
                {
                    data.material = material;
                    data.occlusion = ao;
                    builder.UseTexture(depth);
                    builder.UseTexture(ao);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(static (Data d, RasterGraphContext ctx) =>
                        Blitter.BlitTexture(ctx.cmd, (RTHandle)d.occlusion, new Vector4(1, 1, 0, 0), d.material, 1));
                }
            }
        }
    }
}
