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

        [Header(Eyes Through Hair Stencil Mask)]
        [IntRange] _StencilRef ("Stencil Ref (0=Default 4=FrontHair)", Range(0, 255)) = 0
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

            Stencil
            {
                Ref [_StencilRef]
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Chu2u_PixelToonLitGeometry.hlsl"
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

            #include "Chu2u_ShadowGrid.hlsl"
            float _Chu2uPixelRampSteps, _Chu2uShadowSteps;
            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half finalFade = _DitherFade * MaterialSphereFade(IN.positionWS);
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
                    float4 shadowCoord = SnapShadowCoord(IN.positionWS);
                #endif

                Light mainLight = GetMainLight(shadowCoord);
                if (_Chu2uShadowSteps > 0.5)
                {
                    float intervals = max(1, _Chu2uShadowSteps - 1);
                    mainLight.shadowAttenuation = round(mainLight.shadowAttenuation * intervals) / intervals;
                }
                half ndotl = dot(normalWS, mainLight.direction);
                half litSignal = ndotl * mainLight.shadowAttenuation;
                half toonBand = smoothstep(_ShadowThreshold - _ShadowFeather, _ShadowThreshold + _ShadowFeather, litSignal);
                // Uniform bright battle stage lighting: lifts dark angled backdrop walls to match floor luminance cleanly!
                toonBand = lerp(toonBand, max(toonBand, 0.82h), saturate((half)_Chu2uBattleLighting));

                if (_Chu2uPixelRampSteps > 1.5)
                {
                    float intervals = _Chu2uPixelRampSteps - 1;
                    toonBand = round(saturate(ndotl * .5 + .5) * mainLight.shadowAttenuation * intervals) / intervals;
                    albedo *= lerp(half3(.89,.91,1.04),half3(1.04,1.01,.95),toonBand);
                }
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

        // Crisp dark-ink inverted-hull outline pass (rendered via RenderGraph InvertedHullPass when Lab Hull A/B is active!)
        Pass
        {
            Name "PixelOutline"
            Tags { "LightMode" = "Chu2uInvertedHull" }

            Cull Front
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma multi_compile_instancing

            #include "Chu2u_PixelToonLitGeometry.hlsl"
            float _Chu2uLabHullScale;

            struct OutlineAttributes
            {
                float4 positionOS     : POSITION;
                float3 normalOS       : NORMAL;
                float2 uv             : TEXCOORD0;
                float3 smoothNormalOS : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct OutlineVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv         : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            OutlineVaryings OutlineVert(OutlineAttributes IN)
            {
                OutlineVaryings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                // In Lab A/B hull experiment (_Chu2uLabHullScale > 0), extrude character materials (_OutlineWidth > 0) alongside screen outline!
                float width = (_Chu2uLabHullScale > 0.001)
                    ? (_OutlineWidth * _Chu2uLabHullScale)
                    : (_Chu2uPixelScreenOutlineActive > 0.5 ? 0.0 : _OutlineWidth);

                if (width <= 0.0001)
                {
                    OUT.positionCS = float4(0, 0, 0, 0);
                    OUT.positionWS = float3(0, 0, 0);
                    OUT.uv = float2(0, 0);
                    return OUT;
                }

                float3 extrudeOS = dot(IN.smoothNormalOS, IN.smoothNormalOS) > 0.25 ? normalize(IN.smoothNormalOS) : IN.normalOS;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = normalize(TransformObjectToWorldNormal(extrudeOS));
                posWS += normWS * width;
                OUT.positionWS = posWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.positionCS = TransformWorldToHClip(posWS);
                return OUT;
            }

            half4 OutlineFrag(OutlineVaryings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                ApplyBayerDither4x4(IN.positionCS.xy, _DitherFade * MaterialSphereFade(IN.positionWS));
                half3 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;
                half3 deepAnchor = half3(0.018, 0.012, 0.024);
                half3 baseInk = (_Chu2uLabHullScale > 0.001)
                    ? lerp(texCol * 0.20h, deepAnchor, 0.24h)
                    : _OutlineColor.rgb;
                half vis = saturate(_Visibility);
                half3 unseenCol = baseInk * _UnseenBrightness * _UnseenTint.rgb;
                half3 col = lerp(unseenCol, baseInk, vis);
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

            #include "Chu2u_ShadowGrid.hlsl"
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
                OUT.positionCS = SnapCasterClip(TransformWorldToHClip(posWS));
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
            #pragma vertex vert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #include "Chu2u_PixelToonLitGeometry.hlsl"

            half4 DepthFrag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                ApplyBayerDither4x4(IN.positionCS.xy, _DitherFade * MaterialSphereFade(IN.positionWS));
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment Normals
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Chu2u_PixelToonLitGeometry.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Chu2u_DepthNormals.hlsl"
            float _Chu2uEnablePixelDepthNormals;
            PixelNormalsOutput Normals(Varyings IN)
            {
                clip(_Chu2uEnablePixelDepthNormals - 0.5);
                UNITY_SETUP_INSTANCE_ID(IN);
                half finalFade = _DitherFade * MaterialSphereFade(IN.positionWS);
                ApplyBayerDither4x4(IN.positionCS.xy, finalFade);
                return EncodePixelNormals(IN.normalWS);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
