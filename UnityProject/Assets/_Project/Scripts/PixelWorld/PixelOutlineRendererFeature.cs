using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Chu2uDungeon.PixelWorld
{
    public sealed class PixelOutlineRendererFeature : ScriptableRendererFeature
    {
        public Shader outlineCompositeShader;
        Material material;
        PixelOutlinePass pass;

        /// <summary>
        /// Injection point of the screen-space pixel outline pass (strictly BeforeRenderingTransparents
        /// so emotion bubbles, VFX strips, translucent veils, energy shields & FacePlate render cleanly
        /// over opaque outlines without outline bleed-through while keeping Hair Stencil Ref 4 intact).
        /// </summary>
        public RenderPassEvent OutlinePassEvent => pass != null ? pass.renderPassEvent : RenderPassEvent.BeforeRenderingTransparents;

        public override void Create()
        {
            CoreUtils.Destroy(material);
            material = outlineCompositeShader ? CoreUtils.CreateEngineMaterial(outlineCompositeShader) : null;
            pass = new PixelOutlinePass(material);
        }
        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (material && PixelCameraRegistry.TryGet(renderingData.cameraData.camera, out var dir) && dir.ShouldRenderPixelOutline)
                renderer.EnqueuePass(pass);
        }

        sealed class PixelOutlinePass : ScriptableRenderPass
        {
            readonly Material material;
            readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
            public PixelOutlinePass(Material material)
            {
                this.material = material;
                // Run after Opaques + Skybox and strictly BEFORE Transparents so opaque silhouettes & internal lines
                // composite underneath emotion bubbles, VFX strips, translucent veils, force fields & FacePlate
                // while preserving intermediate cameraDepth + Hair Stencil (Ref 4) for DrawTransparentObjects!
                renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
                requiresIntermediateTexture = true;
                ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
            }
            sealed class PassData
            {
                public TextureHandle color, depth, normals, destination;
                public Vector4 depthParameters, creaseParameters, ink, texel;
                public Color creaseTint;
                public float mode;
                public Texture importedColor;
                public Material material;
                public MaterialPropertyBlock properties;
            }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                var camera = frameData.Get<UniversalCameraData>();
                if (!PixelCameraRegistry.TryGet(camera.camera, out var dir) || !dir.ShouldRenderPixelOutline) return;
                var src = resources.activeColorTexture;
                var depth = resources.cameraDepthTexture;
                var normals = resources.cameraNormalsTexture;
                if (!src.IsValid() || !depth.IsValid() || !normals.IsValid()) return;
                bool alreadyAtTarget = resources.isActiveTargetBackBuffer;
                // A swapchain image cannot be sampled. A persistent camera RenderTexture can.
                if (alreadyAtTarget && !camera.camera.targetTexture) return;

                var desc = src.GetDescriptor(graph);
                desc.depthBufferBits = DepthBits.None;
                desc.name = "Pixel outline composite";
                var dst = graph.CreateTexture(desc);

                using (var builder = graph.AddRasterRenderPass<PassData>("Pixel world outline", out var data))
                {
                    data.destination = dst;
                    // Imported backbuffers are RT identifiers and can lack an underlying RTHandle texture.
                    data.importedColor = alreadyAtTarget ? camera.camera.targetTexture : null;
                    data.color = src;
                    data.depth = depth;
                    data.normals = normals;
                    data.material = material;
                    data.properties = properties;
                    var s = dir.Settings;
                    data.depthParameters = new Vector4(s.depthThreshold,s.angleZCutoff,s.angleZScale,s.outlineMaxDistance);
                    data.creaseParameters = new Vector4(s.normalSmoothLow,s.normalSmoothHigh,s.creaseDepthLow,s.creaseDepthHigh);
                    data.ink = new Vector4(s.lineDarken,s.creaseBrighten,s.lineAlpha,s.creaseAlpha);
                    data.creaseTint = s.creaseTint;
                    data.mode = (float)dir.Outline;
                    data.texel = new Vector4(1f / camera.cameraTargetDescriptor.width, 1f / camera.cameraTargetDescriptor.height, s.outerDilateOutline ? 1f : 0f, Mathf.Clamp01(s.internalLineStrength));
                    builder.UseTexture(src);
                    builder.UseTexture(depth);
                    builder.UseTexture(normals);
                    builder.SetRenderAttachment(dst,0,AccessFlags.WriteAll);
                    builder.SetRenderFunc(static (PassData p, RasterGraphContext ctx) =>
                    {
                        var block = p.properties;
                        block.Clear();
                        block.SetTexture("_BlitTexture",p.importedColor ? p.importedColor : (Texture)p.color);
                        block.SetTexture("_CameraDepthTexture",p.depth);
                        block.SetTexture("_CameraNormalsTexture",p.normals);
                        var targetOrigin = ctx.GetTextureUVOrigin(p.destination);
                        block.SetVector("_UvFlips", new Vector4(
                            ctx.GetTextureUVOrigin(p.color) == targetOrigin ? 0 : 1,
                            ctx.GetTextureUVOrigin(p.depth) == targetOrigin ? 0 : 1,
                            ctx.GetTextureUVOrigin(p.normals) == targetOrigin ? 0 : 1, 0));
                        block.SetVector("_DepthParameters",p.depthParameters);
                        block.SetVector("_CreaseParameters",p.creaseParameters);
                        block.SetVector("_Ink",p.ink);
                        block.SetVector("_PixelTexel",p.texel);
                        block.SetColor("_CreaseTint", p.creaseTint);
                        block.SetFloat("_OutlineMode",p.mode);
                        ctx.cmd.DrawProcedural(Matrix4x4.identity,p.material,0,MeshTopology.Triangles,3,1,block);
                    });
                }

                // Never call SwitchActiveTexturesToBackbuffer() here: DrawTransparentObjects runs next and
                // requires the active intermediate cameraDepth attachment (with Hair Stencil Ref 4) intact!
                if (alreadyAtTarget)
                    graph.AddBlitPass(dst, resources.backBufferColor, Vector2.one, Vector2.zero, passName: "Resolve pixel outline");
                else
                    resources.cameraColor = dst;
            }
        }
    }
}
