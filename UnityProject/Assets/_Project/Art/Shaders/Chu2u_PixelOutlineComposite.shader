Shader "Hidden/Chu2u/PixelOutlineComposite"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_BlitTexture);
            float4 _UvFlips, _PixelTexel, _DepthParameters, _CreaseParameters, _Ink;
            float4 _CreaseTint;
            float _OutlineMode;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(uint id : SV_VertexID)
            {
                Varyings o;
                o.pos = GetFullScreenTriangleVertexPosition(id);
                o.uv = GetFullScreenTriangleTexCoord(id);
                return o;
            }
            float2 Oriented(float2 uv, float flip)
            {
                return float2(uv.x, lerp(uv.y, 1-uv.y, flip));
            }
            float3 NormalAt(float2 uv) { return SampleSceneNormals(Oriented(uv, _UvFlips.z)); }
            float Eye(float2 uv)
            {
                float raw = SampleSceneDepth(Oriented(uv, _UvFlips.y));
                return unity_OrthoParams.w > .5 ? LinearDepthToEyeDepth(raw) : LinearEyeDepth(raw,_ZBufferParams);
            }
            half4 ColorAt(float2 uv) { return SAMPLE_TEXTURE2D(_BlitTexture,sampler_PointClamp,Oriented(uv, _UvFlips.x)); }
            float Band(float a,float b,float v) { return smoothstep(a,max(b,a+.00001),v); }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float dc = Eye(uv), nearest = dc, sumDepth = 0;
                float2 closest = uv;
                [unroll] for (int y=-1;y<=1;y++)
                {
                    [unroll] for (int x=-1;x<=1;x++)
                    {
                        if (x==0 && y==0) continue;
                        float2 at = saturate(uv+float2(x,y)*_PixelTexel.xy);
                        float d = Eye(at);
                        if (d < nearest) { nearest = d; closest = at; }
                        if (x==0 || y==0) sumDepth += abs(dc-d);
                    }
                }
                half4 color = ColorAt(uv);
                if (nearest > _DepthParameters.w) return color;
                float3 n = NormalAt(uv);
                float grazing = 1-abs(TransformWorldToViewDir(n,false).z);
                float threshold = _DepthParameters.x*(1+max(0,grazing-_DepthParameters.y)*_DepthParameters.z);
                if (dc-nearest > threshold)
                    color.rgb = lerp(color.rgb,ColorAt(closest).rgb*_Ink.x,_Ink.z);
                else if (_OutlineMode > 1.5 && dc < _ProjectionParams.z*.999 && dc <= _DepthParameters.w)
                {
                    float2 dx=float2(_PixelTexel.x,0), dy=float2(0,_PixelTexel.y);
                    float l=1-dot(n,NormalAt(uv-dx)), r=1-dot(n,NormalAt(uv+dx));
                    float u=1-dot(n,NormalAt(uv+dy)), d=1-dot(n,NormalAt(uv-dy));
                    float crease=Band(_CreaseParameters.x,_CreaseParameters.y,max(abs(l-r),abs(u-d)));
                    crease *= 1-Band(_CreaseParameters.z,_CreaseParameters.w,sumDepth);
                    color.rgb=lerp(color.rgb,saturate(color.rgb*(1+_Ink.y*_CreaseTint.rgb)),crease*_Ink.w);
                }
                return color;
            }
            ENDHLSL
        }
    }
}
