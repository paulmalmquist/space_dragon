// Compile-only shapes of the URP renderer feature and render graph members that SpaceDragon.Look uses, as in Unity 6 (URP 17). Not shipped.
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace UnityEngine.Rendering
{
    public class RTHandle { }
    public class RasterCommandBuffer { }
    public enum MSAASamples { None = 1, MSAA2x = 2, MSAA4x = 4, MSAA8x = 8 }
    public abstract class ContextItem { public abstract void Reset(); }
    public class ContextContainer { public T Get<T>() where T : ContextItem, new() => null; }
    public static class CoreUtils
    {
        public static void Destroy(Object thing) { }
        public static Material CreateEngineMaterial(Shader shader) => null;
    }
    public static class Blitter
    {
        public static void BlitTexture(RasterCommandBuffer cmd, Vector4 scaleBias, Material material, int pass) { }
        public static void BlitTexture(RasterCommandBuffer cmd, RTHandle source, Vector4 scaleBias, Material material, int pass) { }
    }
}

namespace UnityEngine.Rendering.RenderGraphModule
{
    [System.Flags] public enum AccessFlags { None = 0, Read = 1, Write = 2, Discard = 4, WriteAll = Write | Discard, ReadWrite = Read | Write }
    public struct TextureHandle { public bool IsValid() => false; public static implicit operator RTHandle(TextureHandle texture) => null; }
    public struct TextureDesc
    {
        public int width, height; public string name; public MSAASamples msaaSamples; public bool bindTextureMS, clearBuffer;
        public GraphicsFormat format { get; set; }
        public TextureDesc(RenderTextureDescriptor input) : this() { }
    }
    public delegate void BaseRenderFunc<PassData, ContextType>(PassData data, ContextType context) where PassData : class, new();
    public class RasterGraphContext { public RasterCommandBuffer cmd; }
    public interface IBaseRenderGraphBuilder : System.IDisposable { void UseTexture(in TextureHandle input, AccessFlags flags = AccessFlags.Read); }
    public interface IRasterRenderGraphBuilder : IBaseRenderGraphBuilder
    {
        void SetRenderAttachment(TextureHandle texture, int index, AccessFlags flags = AccessFlags.Write);
        void SetRenderFunc<PassData>(BaseRenderFunc<PassData, RasterGraphContext> render) where PassData : class, new();
    }
    public class RenderGraph
    {
        public TextureHandle CreateTexture(in TextureDesc desc) => default;
        public IRasterRenderGraphBuilder AddRasterRenderPass<PassData>(string name, out PassData data) where PassData : class, new() { data = null; return null; }
    }
}

namespace UnityEngine.Rendering.Universal
{
    public enum RenderPassEvent { BeforeRenderingOpaques = 250, AfterRenderingOpaques = 300, BeforeRenderingTransparents = 450, AfterRenderingTransparents = 500 }
    [System.Flags] public enum ScriptableRenderPassInput { None = 0, Depth = 1, Normal = 2, Color = 4, Motion = 8 }
    public class UniversalResourceData : ContextItem { public TextureHandle activeColorTexture => default; public TextureHandle cameraDepthTexture => default; public override void Reset() { } }
    public class UniversalCameraData : ContextItem { public RenderTextureDescriptor cameraTargetDescriptor; public override void Reset() { } }
    public struct CameraData { public Camera camera; public CameraType cameraType; }
    public struct RenderingData { public CameraData cameraData; }
    public abstract class ScriptableRenderPass
    {
        public RenderPassEvent renderPassEvent { get; set; }
        public void ConfigureInput(ScriptableRenderPassInput input) { }
        public virtual void RecordRenderGraph(RenderGraph graph, ContextContainer frame) { }
    }
    public abstract class ScriptableRenderer { public void EnqueuePass(ScriptableRenderPass pass) { } }
    public abstract class ScriptableRendererFeature : ScriptableObject, System.IDisposable
    {
        public abstract void Create();
        public abstract void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data);
        protected virtual void Dispose(bool disposing) { }
        public void Dispose() { }
    }
}
