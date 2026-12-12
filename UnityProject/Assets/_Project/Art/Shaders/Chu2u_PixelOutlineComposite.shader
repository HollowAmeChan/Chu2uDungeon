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
            // Decodes Material Outline Profile ID encoded in _CameraNormalsTexture.a:
            //   0.00 = Scene (deep ink, no internal lines)
            //   0.25 = Soft Chromatic Actor (soft colored ink w/o black anchor, no internal lines)
            //   0.50 = Luminous White Actor (crisp white jelly/glow outer silhouette, no internal lines)
            //   1.00 = Articulated Character (deep ink + character-only internal normal/depth lines)
            float OutlineProfileAt(float2 uv, float d, float farClip)
            {
                if (d >= farClip) return 0.0;
                float2 nuv = UnityStereoTransformScreenSpaceTex(Oriented(uv, _UvFlips.z));
                return saturate(SAMPLE_TEXTURE2D_X(_CameraNormalsTexture, sampler_PointClamp, nuv).a);
            }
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

                    float profileC = OutlineProfileAt(uv, dc, farClip);

                    if (hits > 0.5)
                    {
                        // Layer 1 — Outer Silhouette (Material-Profile Driven via _CameraNormalsTexture.a, ZERO extra RT!):
                        if (profileC >= 0.375 && profileC < 0.75)
                        {
                            // Profile 0.50 — Luminous White Jelly / Glow Silhouette (matches BREAK_URP crisp white sticker rim!)
                            half3 brightTint = saturate(color.rgb * 1.15h);
                            half3 whiteEdge = lerp(brightTint, half3(0.99h, 0.995h, 1.00h), hits > 1.5 ? 0.94h : 0.86h);
                            color.rgb = lerp(color.rgb, whiteEdge, _Ink.z);
                        }
                        else if (profileC >= 0.125 && profileC < 0.375)
                        {
                            // Profile 0.25 — Soft Chromatic Silhouette (gentle deeper hue, zero near-black anchor)
                            float softInk = hits > 1.5 ? 0.46 : 0.58;
                            color.rgb = lerp(color.rgb, color.rgb * softInk, _Ink.z);
                        }
                        else
                        {
                            // Profile 0.00 (Scene) & 1.00 (Articulated Character) — 4-neighbor deep inner ink (linear 0.20 == sRGB 0.48)
                            float ink = hits > 1.5 ? (_Ink.x * 0.48) : _Ink.x;
                            half3 deepAnchor = half3(0.018, 0.012, 0.024);
                            half3 edgeCol = lerp(color.rgb * ink, deepAnchor, 0.18);
                            color.rgb = lerp(color.rgb, edgeCol, _Ink.z);
                        }
                    }
                    else
                    {
                        // Layer 2 — Strictly Articulated-Character-Only Internal Lines (profile >= 0.75):
                        //   Excludes 100% of floor/wall/scene (0.00) AND smooth jelly/round mascots (0.25 / 0.50 -> ZERO dark eye/waist rings!)
                        float internalStrength = _PixelTexel.w;
                        float profileL = OutlineProfileAt(saturate(uv - dx), dL, farClip);
                        float profileR = OutlineProfileAt(saturate(uv + dx), dR, farClip);
                        float profileU = OutlineProfileAt(saturate(uv + dy), dU, farClip);
                        float profileD = OutlineProfileAt(saturate(uv - dy), dD, farClip);

                        // Any actor profile (>= 0.125) shields neighboring scene pixels from floor crease bleed!
                        float isActorC = step(0.125, profileC);
                        float isActorL = step(0.125, profileL);
                        float isActorR = step(0.125, profileR);
                        float isActorU = step(0.125, profileU);
                        float isActorD = step(0.125, profileD);

                        // Only Articulated Characters (>= 0.75) participate in internal depth-jump & concave normal lines!
                        float intC = step(0.75, profileC);
                        float intL = step(0.75, profileL);
                        float intR = step(0.75, profileR);
                        float intU = step(0.75, profileU);
                        float intD = step(0.75, profileD);

                        float internalMask = 0.0;
                        float3 nL = NormalAt(saturate(uv - dx)), nR = NormalAt(saturate(uv + dx));
                        float3 nU = NormalAt(saturate(uv + dy)), nD = NormalAt(saturate(uv - dy));

                        if (intC > 0.5 && internalStrength > 0.01)
                        {
                            // A. One-sided 2nd-derivative depth discontinuity strictly across character-to-character overlaps
                            float jumpR = intR * ((dR - dc) - max(0.0, dc - dL));
                            float jumpL = intL * ((dL - dc) - max(0.0, dc - dR));
                            float jumpU = intU * ((dU - dc) - max(0.0, dc - dD));
                            float jumpD = intD * ((dD - dc) - max(0.0, dc - dU));
                            float lapJump = max(max(jumpR, jumpL), max(jumpU, jumpD));
                            float overlapEdge = smoothstep(0.026, 0.056, lapJump);

                            // B. Depth-continuous concave normal valley strictly inside the character!
                            float sameR = intR * (1.0 - smoothstep(0.03, 0.07, abs(dc - dR)));
                            float sameU = intU * (1.0 - smoothstep(0.03, 0.07, abs(dc - dU)));
                            float3 vn  = normalize(TransformWorldToViewDir(n,  false));
                            float3 vnR = normalize(TransformWorldToViewDir(nR, false));
                            float3 vnU = normalize(TransformWorldToViewDir(nU, false));
                            float concX = sameR * smoothstep(0.06, 0.24, vn.x - vnR.x) * smoothstep(0.18, 0.52, 1.0 - dot(vn, vnR));
                            float concY = sameU * smoothstep(0.06, 0.24, vn.y - vnU.y) * smoothstep(0.18, 0.52, 1.0 - dot(vn, vnU));
                            float concaveEdge = max(concX, concY);

                            // C. Material-driven articulated accent boundary (e.g. profile 0.85 white hair flower vs 1.00 hair):
                            //    Produces a spotless 1px post-process inner outline strictly on the accent part's edge (ZERO mesh shell clipping!)
                            float matDiff = max(
                                max(intL * step(0.08, abs(profileC - profileL)), intR * step(0.08, abs(profileC - profileR))),
                                max(intU * step(0.08, abs(profileC - profileU)), intD * step(0.08, abs(profileC - profileD))));
                            float accentBoundary = matDiff * step(profileC, 0.92);

                            internalMask = max(max(overlapEdge, concaveEdge), accentBoundary);
                        }

                        if (internalMask > 0.04)
                        {
                            // Hierarchical ink: outer contour stays boldest (0.20), internal lines use clean harmonic mid-deep ink!
                            float innerDarken = lerp(0.56, max(_Ink.x * 1.15, 0.23), internalStrength);
                            half3 deepAnchor = half3(0.020, 0.014, 0.028);
                            half3 innerCol = lerp(color.rgb * innerDarken, deepAnchor, 0.14 * internalStrength);
                            color.rgb = lerp(color.rgb, innerCol, saturate(internalMask * (0.55 + 0.45 * internalStrength)) * _Ink.z);
                        }
                        else if (_OutlineMode > 1.5)
                        {
                            // Layer 3 — Subtle convex edge highlight crease (applies to Scene 0.00 & Articulated 1.00;
                            // skips smooth jelly/round mascots 0.25/0.50 and scene pixels touching ANY actor -> ZERO floor bleed!)
                            float sceneNextToActor = (1.0 - isActorC) * max(max(isActorL, isActorR), max(isActorU, isActorD));
                            float isSmoothNoCrease = step(0.125, profileC) * (1.0 - step(0.75, profileC));
                            if (sceneNextToActor < 0.5 && isSmoothNoCrease < 0.5)
                            {
                                float sumDepth = abs(dc - dL) + abs(dc - dR) + abs(dc - dU) + abs(dc - dD);
                                float l = 1 - dot(n, nL), r = 1 - dot(n, nR);
                                float u = 1 - dot(n, nU), d = 1 - dot(n, nD);
                                float crease = Band(_CreaseParameters.x, _CreaseParameters.y, max(abs(l - r), abs(u - d)));
                                crease *= 1 - Band(_CreaseParameters.z, _CreaseParameters.w, sumDepth);
                                color.rgb = lerp(color.rgb, saturate(color.rgb * (1 + _Ink.y * _CreaseTint.rgb)), crease * _Ink.w);
                            }
                        }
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
