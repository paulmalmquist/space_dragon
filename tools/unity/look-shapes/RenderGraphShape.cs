// Compile-only shapes of the SRP Core render graph and URP renderer-feature members that
// SpaceDragon.Look (Rendering/QuarterOcclusion.cs) uses, so the web player check can compile it.
// Not shipped: Unity compiles that file against the real packages. Matches URP 17 (Unity 6).
namespace UnityEngine.Rendering
{
    public enum MSAASamples { None = 1, MSAA2x = 2, MSAA4x = 4, MSAA8x = 8 }
    public class RTHandle { }
    public class RasterCommandBuffer { }
    public static class CoreUtils
    {
        public static void Destroy(Object obj) { }
        public static Material CreateEngineMaterial(Shader shader) => null;
    }
    public static class Blitter
    {
        public static void BlitTexture(RasterCommandBuffer cmd, Vector4 scaleBias, Material material, int pass) { }
        public static void BlitTexture(RasterCommandBuffer cmd, RTHandle source, Vector4 scaleBias, Material material, int pass) { }
    }
    public class ContextContainer { public T Get<T>() where T : class, new() => null; }
}

namespace UnityEngine.Rendering.RenderGraphModule
{
    using System;
    public enum AccessFlags { None = 0, Read = 1, Write = 2, ReadWrite = 3, Discard = 4, WriteAll = 6 }
    public struct TextureHandle
    {
        public bool IsValid() => false;
        public static explicit operator RTHandle(TextureHandle handle) => null;
    }
    public struct TextureDesc
    {
        public TextureDesc(RenderTextureDescriptor input) : this() { }
        public int width, height;
        public string name;
        public UnityEngine.Experimental.Rendering.GraphicsFormat format;
        public MSAASamples msaaSamples;
        public bool bindTextureMS, clearBuffer;
    }
    public class RasterGraphContext { public RasterCommandBuffer cmd; }
    public delegate void BaseRenderFunc<PassData, ContextType>(PassData data, ContextType renderGraphContext) where PassData : class, new();
    public interface IRasterRenderGraphBuilder : IDisposable
    {
        void UseTexture(in TextureHandle input, AccessFlags flags = AccessFlags.Read);
        void SetRenderAttachment(TextureHandle texture, int index, AccessFlags flags = AccessFlags.Write);
        void SetRenderFunc<PassData>(BaseRenderFunc<PassData, RasterGraphContext> renderFunc) where PassData : class, new();
    }
    public class RenderGraph
    {
        public TextureHandle CreateTexture(in TextureDesc desc) => default;
        public IRasterRenderGraphBuilder AddRasterRenderPass<PassData>(string passName, out PassData passData) where PassData : class, new()
        { passData = null; return null; }
    }
}

namespace UnityEngine.Rendering.Universal
{
    using UnityEngine.Rendering.RenderGraphModule;
    public enum RenderPassEvent { BeforeRenderingOpaques = 250, AfterRenderingOpaques = 300, BeforeRenderingTransparents = 450, AfterRenderingTransparents = 500 }
    [System.Flags] public enum ScriptableRenderPassInput { None = 0, Depth = 1, Normal = 2, Color = 4, Motion = 8 }
    public struct CameraData { public CameraType cameraType; public Camera camera; }
    public struct RenderingData { public CameraData cameraData; }
    public class UniversalResourceData { public TextureHandle cameraDepthTexture, activeColorTexture; }
    public class UniversalCameraData { public RenderTextureDescriptor cameraTargetDescriptor; }
    public abstract class ScriptableRenderPass
    {
        public RenderPassEvent renderPassEvent { get; set; }
        public void ConfigureInput(ScriptableRenderPassInput passInput) { }
        public virtual void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData) { }
    }
    public abstract class ScriptableRenderer { public void EnqueuePass(ScriptableRenderPass pass) { } }
    public abstract class ScriptableRendererFeature : ScriptableObject, System.IDisposable
    {
        public abstract void Create();
        public abstract void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData);
        public void Dispose() { Dispose(true); }
        protected virtual void Dispose(bool disposing) { }
    }
}
