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
                float dc = Eye(uv);
                half4 color = ColorAt(uv);
                float2 dx = float2(_PixelTexel.x, 0), dy = float2(0, _PixelTexel.y);
                float farClip = _ProjectionParams.z * .995;

                // Mode 0 (DEFAULT): Crisp 4-Neighbor INNER Silhouette Outline (zero outward bloat on hands & stick limbs!)
                if (_PixelTexel.z < 0.5)
                {
                    if (dc >= farClip || dc > _DepthParameters.w) return color;

                    float3 n = NormalAt(uv);
                    float grazing = 1 - abs(TransformWorldToViewDir(n, false).z);
                    float threshold = _DepthParameters.x * (1 + max(0, grazing - _DepthParameters.y) * _DepthParameters.z);

                    float dL = Eye(saturate(uv - dx));
                    float dR = Eye(saturate(uv + dx));
                    float dU = Eye(saturate(uv + dy));
                    float dD = Eye(saturate(uv - dy));

                    float hits = 0;
                    hits += (dL >= farClip || (dL - dc) > threshold) ? 1 : 0;
                    hits += (dR >= farClip || (dR - dc) > threshold) ? 1 : 0;
                    hits += (dU >= farClip || (dU - dc) > threshold) ? 1 : 0;
                    hits += (dD >= farClip || (dD - dc) > threshold) ? 1 : 0;

                    if (hits > 0.5)
                    {
                        // Linear-space calibrated deep pixel ink (0.20 linear == 0.48 sRGB, matching first-preview punch!).
                        // 1-side straight edge uses _Ink.x; 2+ sides (sharp hair spikes / 1px stick limbs) deepens cleanly!
                        float ink = hits > 1.5 ? (_Ink.x * 0.48) : _Ink.x;
                        half3 deepAnchor = half3(0.018, 0.012, 0.024);
                        half3 edgeCol = lerp(color.rgb * ink, deepAnchor, 0.18);
                        color.rgb = lerp(color.rgb, edgeCol, _Ink.z);
                    }
                    else if (_PixelTexel.w > 0.5)
                    {
                        // Experimental Screen-Space Dark Internal Lines (shallow internal depth overlap + sharp >60 deg normal creases, ZERO outer bloat!)
                        float3 nL = NormalAt(saturate(uv - dx)), nR = NormalAt(saturate(uv + dx));
                        float3 nU = NormalAt(saturate(uv + dy)), nD = NormalAt(saturate(uv - dy));
                        float maxInternalStep = max(max(dL - dc, dR - dc), max(dU - dc, dD - dc));
                        // Shallow internal depth overlap (strictly above 53 px/m 34-deg flat floor gradient ~0.028m!)
                        float depthIn = smoothstep(0.048, 0.072, maxInternalStep);
                        // Sharp internal normal break (only on one side: dR/dD bias avoids muddy 2px double lines, ignores flat floor where dot==1!)
                        float ndR = 1.0 - dot(n, nR);
                        float ndD = 1.0 - dot(n, nD);
                        float sharpNormal = smoothstep(0.42, 0.68, max(ndR, ndD));
                        float internalMask = max(depthIn, sharpNormal * 0.85);
                        if (internalMask > 0.05)
                        {
                            half3 deepAnchor = half3(0.020, 0.014, 0.028);
                            half3 innerInk = lerp(color.rgb * max(_Ink.x * 1.45, 0.28), deepAnchor, 0.14);
                            color.rgb = lerp(color.rgb, innerInk, internalMask * 0.78 * _Ink.z);
                        }
                    }
                    else if (_OutlineMode > 1.5)
                    {
                        float sumDepth = abs(dc - dL) + abs(dc - dR) + abs(dc - dU) + abs(dc - dD);
                        float l = 1 - dot(n, NormalAt(saturate(uv - dx))), r = 1 - dot(n, NormalAt(saturate(uv + dx)));
                        float u = 1 - dot(n, NormalAt(saturate(uv + dy))), d = 1 - dot(n, NormalAt(saturate(uv - dy)));
                        float crease = Band(_CreaseParameters.x, _CreaseParameters.y, max(abs(l - r), abs(u - d)));
                        crease *= 1 - Band(_CreaseParameters.z, _CreaseParameters.w, sumDepth);
                        color.rgb = lerp(color.rgb, saturate(color.rgb * (1 + _Ink.y * _CreaseTint.rgb)), crease * _Ink.w);
                    }
                    return color;
                }

                // Mode 1 (LEGACY A/B COMPARISON): Old 8-neighbor outer dilation outline
                float nearest = dc, sumDepthOld = 0;
                float2 closest = uv;
                [unroll] for (int y=-1;y<=1;y++)
                {
                    [unroll] for (int x=-1;x<=1;x++)
                    {
                        if (x==0 && y==0) continue;
                        float2 at = saturate(uv+float2(x,y)*_PixelTexel.xy);
                        float d = Eye(at);
                        if (d < nearest) { nearest = d; closest = at; }
                        if (x==0 || y==0) sumDepthOld += abs(dc-d);
                    }
                }
                if (nearest > _DepthParameters.w) return color;
                float3 nOld = NormalAt(uv);
                float grazingOld = 1-abs(TransformWorldToViewDir(nOld,false).z);
                float thresholdOld = _DepthParameters.x*(1+max(0,grazingOld-_DepthParameters.y)*_DepthParameters.z);
                if (dc-nearest > thresholdOld)
                    color.rgb = lerp(color.rgb,ColorAt(closest).rgb*_Ink.x,_Ink.z);
                else if (_OutlineMode > 1.5 && dc < farClip && dc <= _DepthParameters.w)
                {
                    float l=1-dot(nOld,NormalAt(uv-dx)), r=1-dot(nOld,NormalAt(uv+dx));
                    float u=1-dot(nOld,NormalAt(uv+dy)), d=1-dot(nOld,NormalAt(uv-dy));
                    float crease=Band(_CreaseParameters.x,_CreaseParameters.y,max(abs(l-r),abs(u-d)));
                    crease *= 1-Band(_CreaseParameters.z,_CreaseParameters.w,sumDepthOld);
                    color.rgb=lerp(color.rgb,saturate(color.rgb*(1+_Ink.y*_CreaseTint.rgb)),crease*_Ink.w);
                }
                return color;
            }
            ENDHLSL
        }
    }
}
