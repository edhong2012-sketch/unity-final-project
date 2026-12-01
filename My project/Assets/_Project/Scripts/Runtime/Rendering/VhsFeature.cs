using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace LowSignal
{
    // Runs the VHS material once per frame, on the last camera of a stack, so the
    // overlay viewmodel is filtered together with the world.
    public sealed class VhsFeature : ScriptableRendererFeature
    {
        public Material material;
        VhsPass pass;

        public override void Create() => pass = new VhsPass
        {
            renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing,
            requiresIntermediateTexture = true
        };

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!material) return;
            pass.material = material;
            renderer.EnqueuePass(pass);
        }

        sealed class VhsPass : ScriptableRenderPass
        {
            public Material material;

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var camera = frameData.Get<UniversalCameraData>();
                var resources = frameData.Get<UniversalResourceData>();
                if (!camera.resolveFinalTarget || camera.cameraType == CameraType.Preview ||
                    camera.cameraType == CameraType.Reflection || resources.isActiveTargetBackBuffer) return;
                var source = resources.activeColorTexture;
                var description = renderGraph.GetTextureDesc(source);
                description.name = "VHS";
                description.clearBuffer = false;
                var destination = renderGraph.CreateTexture(description);
                renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, destination, material, 0), "VHS");
                resources.cameraColor = destination;
            }
        }
    }
}
