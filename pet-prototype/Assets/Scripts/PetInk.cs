using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PetProto
{
    // One camera pass per active game. The selection persists across map changes.
    public sealed class PetInk : MonoBehaviour
    {
        public enum Style { Original, Soft, Defined }
        public static Style Mode { get; set; } = Style.Soft;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStyle() => Mode = Style.Soft;
        PetGame game;
        Material material;
        ContourPass pass;

        public void Bind(PetGame owner)
        {
            game = owner;
            material = CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("Cozy/PetInk"));
            pass = new ContourPass(material);
            Subscribe();
        }

        void Subscribe()
        {
            RenderPipelineManager.beginCameraRendering -= Queue;
            RenderPipelineManager.beginCameraRendering += Queue;
        }
        void OnEnable() { if (pass != null) Subscribe(); }
        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Queue;
        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= Queue;
            CoreUtils.Destroy(material);
        }
        void Update()
        {
            if (!game) return;
            if (Input.GetKeyDown(KeyCode.F6)) Mode = Style.Original;
            if (Input.GetKeyDown(KeyCode.F7)) Mode = Style.Soft;
            if (Input.GetKeyDown(KeyCode.F8)) Mode = Style.Defined;
        }
        void Queue(ScriptableRenderContext ctx, Camera cam)
        {
            // EditMode 重建房間時可能在同一輪繪製中收到前一台相機的回呼。
            if (!this) { RenderPipelineManager.beginCameraRendering -= Queue; return; }
            if (!isActiveAndEnabled || !game || Mode == Style.Original ||
                game.Rig.Camera != cam) return;
            material.SetFloat("_InkStrength", Mode == Style.Soft ? .48f : .78f);
            material.SetFloat("_Outdoor", game.IsRedEarth || game.IsGreybox || game.IsGlade ? 1f : 0f);
            cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
        }

        sealed class ContourPass : ScriptableRenderPass
        {
            readonly Material ink;
            static readonly int Surface = Shader.PropertyToID("_PetInkSurface");
            static readonly ShaderTagId Forward = new ShaderTagId("UniversalForward");
            static readonly ShaderTagId Unlit = new ShaderTagId("SRPDefaultUnlit");
            static readonly ShaderTagId Only = new ShaderTagId("UniversalForwardOnly");

            public ContourPass(Material mat)
            {
                ink = mat;
                renderPassEvent = RenderPassEvent.AfterRenderingOpaques;
            }

            public override void Execute(ScriptableRenderContext ctx, ref RenderingData data)
            {
                var cmd = CommandBufferPool.Get("Pet contours");
                var desc = data.cameraData.cameraTargetDescriptor;
                cmd.GetTemporaryRT(Surface, desc.width, desc.height, 24, FilterMode.Point, RenderTextureFormat.ARGBHalf);
                cmd.SetRenderTarget(Surface);
                cmd.ClearRenderTarget(true, true, new Color(0,0,0,250));
                ctx.ExecuteCommandBuffer(cmd);
                cmd.Clear();
                var draw = CreateDrawingSettings(Forward, ref data, SortingCriteria.CommonOpaque);
                draw.SetShaderPassName(1, Unlit);
                draw.SetShaderPassName(2, Only);
                draw.overrideMaterial = ink;
                draw.overrideMaterialPassIndex = 0;
                var filter = new FilteringSettings(RenderQueueRange.opaque);
                ctx.DrawRenderers(data.cullResults, ref draw, ref filter);
                var renderer = data.cameraData.renderer;
                CoreUtils.SetRenderTarget(cmd, renderer.cameraColorTargetHandle, renderer.cameraDepthTargetHandle, ClearFlag.None, Color.clear);
                cmd.DrawProcedural(Matrix4x4.identity, ink, 1, MeshTopology.Triangles, 3);
                cmd.ReleaseTemporaryRT(Surface);
                ctx.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }
        }
    }
}
