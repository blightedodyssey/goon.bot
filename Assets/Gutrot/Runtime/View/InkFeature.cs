using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Gutrot
{
    /// <summary>One fullscreen pass. Outlines from the resolved (non-MSAA) camera depth.</summary>
    [DisallowMultipleRendererFeature("Gut Ink")]
    [SupportedOnRenderer(typeof(UniversalRendererData))]
    public sealed class InkFeature : ScriptableRendererFeature
    {
        InkPass _pass;
        Material _mat;

        public override void Create()
        {
            CoreUtils.Destroy(_mat);
            _pass = null;
            Shader sh = Resources.Load<Shader>("GutInk");
            if (sh == null) sh = Shader.Find("Hidden/Gutrot/Ink");
            if (sh == null) return;
            _mat = CoreUtils.CreateEngineMaterial(sh);
            _pass = new InkPass(_mat);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (_pass == null) return;
            CameraType cam = renderingData.cameraData.cameraType;
            if (cam == CameraType.Preview || cam == CameraType.Reflection) return;
            _pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(_mat);

        sealed class InkPass : ScriptableRenderPass
        {
            readonly Material _mat;

            public InkPass(Material mat)
            {
                _mat = mat;
                renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
                requiresIntermediateTexture = true;
                profilingSampler = new ProfilingSampler("GutInk");
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalResourceData resources = frameData.Get<UniversalResourceData>();
                if (!resources.cameraDepthTexture.IsValid() || !resources.activeColorTexture.IsValid()) return;

                using (var builder = renderGraph.AddRasterRenderPass<Data>(passName, out Data data))
                {
                    data.mat = _mat;
                    builder.UseTexture(resources.cameraDepthTexture, AccessFlags.Read);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(static (Data d, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.DrawProcedural(Matrix4x4.identity, d.mat, 0, MeshTopology.Triangles, 3, 1);
                    });
                }
            }

            class Data { public Material mat; }
        }
    }
}
