using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace GearLife.Rendering
{
    /// <summary>
    /// Screen-space toon outline. One full-screen draw per camera, cost does not grow with object count.
    /// Only pixels drawn by GearLife/ToonLit with "Screen Outline" = On (stencil bit 64) get lines.
    /// </summary>
    public class ToonOutlineFeature : ScriptableRendererFeature
    {
        [System.Serializable]
        public class Settings
        {
            public Shader shader;
            public RenderPassEvent passEvent = RenderPassEvent.BeforeRenderingTransparents;
            public Color color = new Color(0.05f, 0.05f, 0.08f, 1f);
            [Range(0.5f, 4f)] public float thickness = 1f;
            [Tooltip("Relative depth jump (per meter of distance) that counts as an edge")]
            [Range(0.001f, 0.5f)] public float depthThreshold = 0.04f;
            [Tooltip("How sharp a corner must be to draw a line (0 = any bend, 1 = only 90 deg+)")]
            [Range(0.01f, 1f)] public float normalThreshold = 0.35f;
            [Tooltip("Lines start fading at this distance (m)")]
            public float fadeStart = 60f;
            [Tooltip("Lines fully gone at this distance (m)")]
            public float fadeEnd = 140f;
        }

        public Settings settings = new Settings();

        Material material;
        OutlinePass pass;

        public override void Create()
        {
            var shader = settings.shader != null ? settings.shader : Shader.Find("Hidden/GearLife/ToonOutlineScreen");
            if (shader == null) return;
            material = CoreUtils.CreateEngineMaterial(shader);
            pass = new OutlinePass(material, settings) { renderPassEvent = settings.passEvent };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (material == null || pass == null) return;
            var type = renderingData.cameraData.cameraType;
            if (type == CameraType.Preview || type == CameraType.Reflection) return;
            pass.renderPassEvent = settings.passEvent;
            pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(material);
        }

        class OutlinePass : ScriptableRenderPass
        {
            static readonly int ColorId = Shader.PropertyToID("_OutlineColor");
            static readonly int ParamsId = Shader.PropertyToID("_OutlineParams");
            static readonly int FadeId = Shader.PropertyToID("_OutlineFade");

            readonly Material mat;
            readonly Settings s;

            class PassData { public Material mat; }

            public OutlinePass(Material m, Settings settings)
            {
                mat = m;
                s = settings;
                profilingSampler = new ProfilingSampler("Toon Outline");
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var res = frameData.Get<UniversalResourceData>();
                if (res.isActiveTargetBackBuffer) return;
                if (!res.activeDepthTexture.IsValid() || !res.cameraDepthTexture.IsValid()) return;

                mat.SetColor(ColorId, s.color);
                mat.SetVector(ParamsId, new Vector4(s.thickness, s.depthThreshold, s.normalThreshold, 0f));
                mat.SetVector(FadeId, new Vector4(s.fadeStart, s.fadeEnd, 0f, 0f));

                using (var builder = renderGraph.AddRasterRenderPass<PassData>("Toon Outline", out var data, profilingSampler))
                {
                    data.mat = mat;
                    builder.SetRenderAttachment(res.activeColorTexture, 0, AccessFlags.ReadWrite);
                    builder.SetRenderAttachmentDepth(res.activeDepthTexture, AccessFlags.Read); // stencil test
                    builder.UseTexture(res.cameraDepthTexture, AccessFlags.Read);               // _CameraDepthTexture
                    builder.SetRenderFunc((PassData d, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.DrawProcedural(Matrix4x4.identity, d.mat, 0, MeshTopology.Triangles, 3, 1);
                    });
                }
            }
        }
    }
}
