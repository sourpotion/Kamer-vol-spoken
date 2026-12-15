using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// Gameplay is paused, but each eye still sees the room from its current tracked pose.
public sealed class DeathBackdrop : ScriptableRenderPass, System.IDisposable
{
    const float FadeSeconds = 2.5f;
    static readonly int Fade = Shader.PropertyToID("_Fade");
    readonly Camera camera;
    readonly Material filter;
    double previousFrameTime;
    float elapsed;

    public DeathBackdrop(Camera camera, Shader shader)
    {
        this.camera = camera;
        filter = CoreUtils.CreateEngineMaterial(shader);
        previousFrameTime = Time.unscaledTimeAsDouble;
        renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
        ConfigureInput(ScriptableRenderPassInput.Color);
        RenderPipelineManager.beginCameraRendering += Enqueue;
    }

    void Enqueue(ScriptableRenderContext context, Camera current)
    {
        if (current == camera)
            current.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(this);
    }

    sealed class DrawData
    {
        public TextureHandle image;
        public Material filter;
    }

    public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
    {
        var resources = frameData.Get<UniversalResourceData>();
        // A rendering hitch must not skip the soft lead-in. Both eyes use the same frame time.
        double now = Time.unscaledTimeAsDouble;
        elapsed += Mathf.Clamp((float)(now - previousFrameTime), 0f, .05f);
        previousFrameTime = now;
        filter.SetFloat(Fade, Mathf.SmoothStep(0f, 1f, elapsed / FadeSeconds));

        using var pass = graph.AddRasterRenderPass<DrawData>("Soften death backdrop", out var data);
        data.image = resources.cameraOpaqueTexture;
        data.filter = filter;
        pass.UseTexture(data.image);
        pass.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.Write);
        pass.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.WriteAll);
        pass.SetRenderFunc(static (DrawData draw, RasterGraphContext context) =>
        {
            // Nearby scenery must not occlude the menu.
            context.cmd.ClearRenderTarget(RTClearFlags.Depth, Color.clear, 1f, 0);
            Blitter.BlitTexture(context.cmd, draw.image, new Vector4(1, 1, 0, 0), draw.filter, 0);
        });
    }

    public void Dispose()
    {
        RenderPipelineManager.beginCameraRendering -= Enqueue;
        CoreUtils.Destroy(filter);
    }
}
