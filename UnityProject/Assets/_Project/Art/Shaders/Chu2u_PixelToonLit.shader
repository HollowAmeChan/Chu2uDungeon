Shader "Chu2u/PixelToonLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Palette / Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _ShadowTint ("Shadow Tint (Cool Palette)", Color) = (0.48, 0.53, 0.68, 1)
        _ShadowThreshold ("Toon Band Threshold", Range(-0.5, 0.8)) = 0.08
        _ShadowFeather ("Toon Band Feather", Range(0.001, 0.25)) = 0.025
        _AmbientStrength ("Ambient Bounce", Range(0.0, 1.0)) = 0.32
        _RimColor ("Subtle Rim Color", Color) = (1, 1, 1, 0.22)
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 4.0
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)

        [Header(World Grid Micro Pattern)]
        _PatternType ("Pattern (0=None 1=FloorTile 2=WallPanel)", Range(0, 2)) = 0
        _PatternScale ("Pattern World Scale", Range(0.5, 8.0)) = 2.0
        _PatternStrength ("Pattern Contrast", Range(0.0, 0.35)) = 0.12

        [Header(Minecraft Style World Pixel UV)]
        _UseWorldPixelUV ("Use World Planar Pixel UV (0=MeshUV 1=World)", Range(0, 1)) = 0
        _WorldTileScale ("World Tiles Per Meter", Range(0.1, 4.0)) = 0.5
        _WorldUVOffset ("World UV Offset (XY)", Vector) = (0, 0, 0, 0)
        _ScrollSpeed ("Pixel Texture Scroll (Water)", Vector) = (0, 0, 0, 0)

        [Header(Controlled Multi Scale Macro Surface Overlay)]
        _MacroMap ("Macro Scale Variation Map", 2D) = "white" {}
        _MacroTileScale ("Macro Tiles Per Meter (Large Scale)", Range(0.02, 1.0)) = 0.125
        _MacroStrength ("Macro Blend Strength", Range(0.0, 1.0)) = 0.0
        _MacroTint ("Macro Overlay Tint", Color) = (1, 1, 1, 1)

        [Header(Crisp Chibi Ink Outline)]
        _OutlineWidth ("Outline Width (0=Off)", Range(0.0, 0.08)) = 0.0
        _OutlineColor ("Outline Ink Color", Color) = (0.14, 0.15, 0.21, 1)

        [Header(Shader Visibility Control)]
        _Visibility ("Visibility (0=Explored 1=Visible)", Range(0.0, 1.0)) = 1.0
        _UnseenBrightness ("Unseen Brightness", Range(0.05, 1.0)) = 0.36
        _UnseenDesaturate ("Unseen Desaturation", Range(0.0, 1.0)) = 0.58
        _UnseenTint ("Unseen Atmospheric Tint", Color) = (0.56, 0.65, 0.86, 1)

        [Header(Bayer 4x4 Spherical Foreground Wall Fade)]
        _DitherFade ("Manual Dither Opacity (0=Hidden 1=Solid)", Range(0.0, 1.0)) = 1.0
        _EnableSphereDither ("Spherical Camera-to-Player Bayer Fade (0=Off 1=Wall)", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_MacroMap);
            SAMPLER(sampler_MacroMap);

            float4 _Chu2uPlayerPos;
            float4 _Chu2uCamPos;
            float4 _Chu2uDitherParams; // x=innerR, y=outerR, z=minFade, w=enabled
            float _Chu2uBattleLighting; // 0=Exploration, 1=Uniform bright battle arena lighting

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadowTint;
                half _ShadowThreshold;
                half _ShadowFeather;
                half _AmbientStrength;
                half4 _RimColor;
                half _RimPower;
                half4 _EmissionColor;
                half _PatternType;
                half _PatternScale;
                half _PatternStrength;
                half _UseWorldPixelUV;
                half _WorldTileScale;
                float4 _WorldUVOffset;
                float4 _ScrollSpeed;
                half _MacroTileScale;
                half _MacroStrength;
                half4 _MacroTint;
                half _OutlineWidth;
                half4 _OutlineColor;
                half _Visibility;
                half _UnseenBrightness;
                half _UnseenDesaturate;
                half4 _UnseenTint;
                half _DitherFade;
                half _EnableSphereDither;
            CBUFFER_END

            void ApplyBayerDither4x4(float2 screenPosPx, half fade)
            {
                if (fade >= 0.999h) return;
                if (fade <= 0.001h) clip(-1.0h);

                // Crisp 2x2 screen-pixel Bayer 4x4 ordered dither (100% pure SM3.0 / WebGL2 safe!)
                float2 p = floor(screenPosPx * 0.5);
                float2 q = floor(frac(p * 0.25 + 0.001) * 4.0);
                float2 b0 = step(1.5, q);
                float2 b1 = step(0.5, frac(q * 0.5 + 0.001) * 2.0);
                float xor1 = abs(b1.x - b1.y);
                float xor0 = abs(b0.x - b0.y);
                half bayer = (xor1 * 8.0h + b1.y * 4.0h + xor0 * 2.0h + b0.y) / 16.0h;
                clip(fade - (bayer + 0.03125h));
            }

            half ComputeSphericalBayerFade(float3 posWS)
            {
                if (_EnableSphereDither < 0.5h || _Chu2uDitherParams.w < 0.5) return 1.0h;

                float3 a = _Chu2uCamPos.xyz;
                float3 b = _Chu2uPlayerPos.xyz;
                float3 ab = b - a;
                float abLen = max(length(ab), 0.001);
                float3 abDir = ab / abLen;
                float tRay = dot(posWS - a, abDir) / abLen;

                // Soft axial feather: ONLY dissolve pixels on the camera side of Chu2u (walls behind stay 100% solid!)
                half frontMask = smoothstep(0.992, 0.935, tRay) * smoothstep(0.03, 0.16, tRay);
                if (frontMask <= 0.001h) return 1.0h;

                // True 3D spherical foreground halo centered slightly ahead of Chu2u + sightline capsule for distant tall walls!
                float3 sphereCenter = b - abDir * 1.75;
                float sphereDist = length(posWS - sphereCenter);
                float3 closestOnRay = a + ab * saturate(tRay);
                float rayDist = length(posWS - closestOnRay);
                float dist = min(sphereDist, rayDist * 1.18);

                half radialFade = smoothstep(_Chu2uDitherParams.x, _Chu2uDitherParams.y, dist);
                return lerp(1.0h, max((half)_Chu2uDitherParams.z, radialFade), frontMask);
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                float3 normalWS    : TEXCOORD2;
                half   fogFactor   : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half ComputeMicroPattern(float3 posWS, float3 normalWS)
            {
                if (_PatternType < 0.5h || _PatternStrength <= 0.001h) return 1.0h;

                if (_PatternType < 1.5h)
                {
                    // Floor cobblestone / pixel brick grid anchored in world space (zero camera shimmer!)
                    float2 p = posWS.xz * _PatternScale;
                    float row = floor(p.y);
                    float2 brick = float2(p.x + fmod(abs(row), 2.0) * 0.5, p.y);
                    float2 f = frac(brick);
                    half mortar = step(0.07, f.x) * step(0.07, f.y);
                    float2 cellId = floor(brick);
                    half hash = frac(sin(dot(cellId, float2(12.9898, 78.233))) * 43758.5453);
                    half tileTone = lerp(1.0h - _PatternStrength * 0.45h, 1.0h + _PatternStrength * 0.25h, step(0.5h, hash));
                    return lerp(1.0h - _PatternStrength, tileTone, mortar);
                }
                else
                {
                    // Vertical wall panels / wainscoting lines anchored in world space
                    float horiz = abs(normalWS.x) > 0.5 ? posWS.z : posWS.x;
                    float groove = step(0.09, frac(horiz * _PatternScale * 1.25));
                    float trimBand = step(0.18, frac(posWS.y * 0.5));
                    return lerp(1.0h - _PatternStrength, 1.0h, groove * trimBand);
                }
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half finalFade = _DitherFade * ComputeSphericalBayerFade(IN.positionWS);
                ApplyBayerDither4x4(IN.positionCS.xy, finalFade);

                float3 normalWS = normalize(IN.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // Minecraft / Disgaea crisp uniform-texel planar UV when _UseWorldPixelUV > 0.5!
                float2 sampleUV = IN.uv;
                float2 worldPlanarPos = IN.positionWS.xz;
                if (_UseWorldPixelUV > 0.5h)
                {
                    float3 an = abs(normalWS);
                    if (an.y >= an.x && an.y >= an.z)
                        worldPlanarPos = IN.positionWS.xz;
                    else if (an.x >= an.z)
                        worldPlanarPos = float2(IN.positionWS.z, IN.positionWS.y);
                    else
                        worldPlanarPos = float2(IN.positionWS.x, IN.positionWS.y);

                    sampleUV = worldPlanarPos * _WorldTileScale + _WorldUVOffset.xy;
                    // Quantized pixel-step scrolling for chasm water (crisp retro sparkle!)
                    sampleUV += floor(_Time.y * _ScrollSpeed.xy * 16.0) / 16.0;
                }

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, sampleUV) * _BaseColor;

                // Controlled Multi-Scale Macro Overlay (breaks tiling repetition across large 20x20 rooms!)
                if (_MacroStrength > 0.001h)
                {
                    float2 macroUV = worldPlanarPos * _MacroTileScale + _WorldUVOffset.zw;
                    half3 macroSample = SAMPLE_TEXTURE2D(_MacroMap, sampler_MacroMap, macroUV).rgb * _MacroTint.rgb;
                    texCol.rgb *= lerp(half3(1.0h, 1.0h, 1.0h), macroSample, _MacroStrength);
                }

                half patternMul = ComputeMicroPattern(IN.positionWS, normalWS);
                half3 albedo = texCol.rgb * patternMul;

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(IN.positionCS);
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #endif

                Light mainLight = GetMainLight(shadowCoord);
                half ndotl = dot(normalWS, mainLight.direction);
                half litSignal = ndotl * mainLight.shadowAttenuation;
                half toonBand = smoothstep(_ShadowThreshold - _ShadowFeather, _ShadowThreshold + _ShadowFeather, litSignal);
                // Uniform bright battle stage lighting: lifts dark angled backdrop walls to match floor luminance cleanly!
                toonBand = lerp(toonBand, max(toonBand, 0.82h), saturate((half)_Chu2uBattleLighting));

                half3 ambientBounce = SampleSH(normalWS) * (_AmbientStrength * 0.35h);
                half3 litTerm = mainLight.color.rgb * 0.96h + ambientBounce * 0.22h;
                half3 shadowTerm = _ShadowTint.rgb * 0.76h + ambientBounce * 0.48h;
                half3 lightColor = lerp(shadowTerm, litTerm, toonBand);
                half3 shaded = albedo * lightColor;

                half fresnel = pow(1.0h - saturate(dot(normalWS, viewDirWS)), _RimPower);
                half rimMask = step(0.58h, fresnel) * toonBand;
                shaded += _RimColor.rgb * _RimColor.a * rimMask;
                shaded += _EmissionColor.rgb;

                // Shader-driven visibility dimming (preserves pixel textures & allows per-material unseen art styling!)
                half vis = saturate(_Visibility);
                half luma = dot(shaded, half3(0.299h, 0.587h, 0.114h));
                half3 unseenCol = lerp(shaded, half3(luma, luma, luma), _UnseenDesaturate) * _UnseenBrightness * _UnseenTint.rgb;
                half3 finalColor = lerp(unseenCol, shaded, vis);

                finalColor = MixFog(finalColor, IN.fogFactor);
                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }

        // Crisp 1px dark-ink inverted-hull outline pass (enabled per-material via _OutlineWidth > 0)
        Pass
        {
            Name "PixelOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Chu2uPlayerPos;
            float4 _Chu2uCamPos;
            float4 _Chu2uDitherParams;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadowTint;
                half _ShadowThreshold;
                half _ShadowFeather;
                half _AmbientStrength;
                half4 _RimColor;
                half _RimPower;
                half4 _EmissionColor;
                half _PatternType;
                half _PatternScale;
                half _PatternStrength;
                half _UseWorldPixelUV;
                half _WorldTileScale;
                float4 _WorldUVOffset;
                float4 _ScrollSpeed;
                half _MacroTileScale;
                half _MacroStrength;
                half4 _MacroTint;
                half _OutlineWidth;
                half4 _OutlineColor;
                half _Visibility;
                half _UnseenBrightness;
                half _UnseenDesaturate;
                half4 _UnseenTint;
                half _DitherFade;
                half _EnableSphereDither;
            CBUFFER_END

            void ApplyBayerDither4x4(float2 screenPosPx, half fade)
            {
                if (fade >= 0.999h) return;
                if (fade <= 0.001h) clip(-1.0h);

                float2 p = floor(screenPosPx * 0.5);
                float2 q = floor(frac(p * 0.25 + 0.001) * 4.0);
                float2 b0 = step(1.5, q);
                float2 b1 = step(0.5, frac(q * 0.5 + 0.001) * 2.0);
                float xor1 = abs(b1.x - b1.y);
                float xor0 = abs(b0.x - b0.y);
                half bayer = (xor1 * 8.0h + b1.y * 4.0h + xor0 * 2.0h + b0.y) / 16.0h;
                clip(fade - (bayer + 0.03125h));
            }

            half ComputeSphericalBayerFade(float3 posWS)
            {
                if (_EnableSphereDither < 0.5h || _Chu2uDitherParams.w < 0.5) return 1.0h;
                float3 a = _Chu2uCamPos.xyz;
                float3 b = _Chu2uPlayerPos.xyz;
                float3 ab = b - a;
                float abLen = max(length(ab), 0.001);
                float3 abDir = ab / abLen;
                float tRay = dot(posWS - a, abDir) / abLen;
                half frontMask = smoothstep(0.992, 0.935, tRay) * smoothstep(0.03, 0.16, tRay);
                if (frontMask <= 0.001h) return 1.0h;
                float3 sphereCenter = b - abDir * 1.75;
                float sphereDist = length(posWS - sphereCenter);
                float3 closestOnRay = a + ab * saturate(tRay);
                float rayDist = length(posWS - closestOnRay);
                float dist = min(sphereDist, rayDist * 1.18);
                half radialFade = smoothstep(_Chu2uDitherParams.x, _Chu2uDitherParams.y, dist);
                return lerp(1.0h, max((half)_Chu2uDitherParams.z, radialFade), frontMask);
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings OutlineVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                if (_OutlineWidth <= 0.0001h)
                {
                    OUT.positionCS = float4(0, 0, 0, 0);
                    OUT.positionWS = float3(0, 0, 0);
                    return OUT;
                }

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                posWS += normWS * _OutlineWidth;
                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                return OUT;
            }

            half4 OutlineFrag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                ApplyBayerDither4x4(IN.positionCS.xy, _DitherFade * ComputeSphericalBayerFade(IN.positionWS));
                half vis = saturate(_Visibility);
                half3 unseenCol = _OutlineColor.rgb * _UnseenBrightness * _UnseenTint.rgb;
                half3 col = lerp(unseenCol, _OutlineColor.rgb, vis);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                posWS = ApplyShadowBias(posWS, normWS, _LightDirection);
                OUT.positionCS = TransformWorldToHClip(posWS);
                #if UNITY_REVERSED_Z
                    OUT.positionCS.z = min(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    OUT.positionCS.z = max(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 DepthFrag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
