Shader "Chu2u/PixelCutoutLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Cutout Pixel Sprite (RGBA)", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint Color", Color) = (1, 1, 1, 1)
        _Cutoff ("Alpha Cutoff", Range(0.1, 0.9)) = 0.5
        [HideInInspector] _AlphaCutoff ("Alpha Cutoff Override", Float) = -1
        _ShadowTint ("Shadow Tint", Color) = (0.52, 0.57, 0.72, 1)
        _ShadowThreshold ("Toon Band Threshold", Range(-0.5, 0.8)) = -0.05
        _ShadowFeather ("Toon Band Feather", Range(0.001, 0.25)) = 0.05
        _AmbientStrength ("Ambient Bounce", Range(0.0, 1.0)) = 0.45
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _WindSway ("Gentle Wind Sway Amplitude", Range(0.0, 0.15)) = 0.025
        _WindSpeed ("Wind Sway Speed", Range(0.0, 6.0)) = 2.1
        [Header(Shader Visibility Control)]
        _Visibility ("Visibility (0=Explored 1=Visible)", Range(0.0, 1.0)) = 1.0
        _UnseenBrightness ("Unseen Brightness", Range(0.05, 1.0)) = 0.34
        _UnseenDesaturate ("Unseen Desaturation", Range(0.0, 1.0)) = 0.62
        _UnseenTint ("Unseen Atmospheric Tint", Color) = (0.54, 0.63, 0.84, 1)

        [Header(Bayer 4x4 Spherical Foreground Wall Fade)]
        _DitherFade ("Manual Dither Opacity (0=Hidden 1=Solid)", Range(0.0, 1.0)) = 1.0
        _EnableSphereDither ("Spherical Camera-to-Player Bayer Fade (0=Off 1=Wall)", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
        }

        Pass
        {
            Name "ForwardLitCutout"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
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

            #include "Chu2u_PixelCutoutLitGeometry.hlsl"
            #include "Chu2u_ShadowGrid.hlsl"
            float _Chu2uPixelRampSteps, _Chu2uShadowSteps;
            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                ApplyBayerDither4x4(IN.positionCS.xy, _DitherFade * ComputeSphericalBayerFade(IN.positionWS));
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                clip(texCol.a - (_AlphaCutoff >= 0.0h ? _AlphaCutoff : _Cutoff));

                float3 normalWS = normalize(IN.normalWS);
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
                half litSignal = ndotl * lerp(0.55h, 1.0h, mainLight.shadowAttenuation);
                half toonBand = smoothstep(_ShadowThreshold - _ShadowFeather, _ShadowThreshold + _ShadowFeather, litSignal);
                toonBand = lerp(toonBand, max(toonBand, 0.84h), saturate((half)_Chu2uBattleLighting));

                if (_Chu2uPixelRampSteps > 1.5)
                {
                    float intervals = _Chu2uPixelRampSteps - 1;
                    toonBand = round(saturate(ndotl * .5 + .5) * mainLight.shadowAttenuation * intervals) / intervals;
                    texCol.rgb *= lerp(half3(.89,.91,1.04),half3(1.04,1.01,.95),toonBand);
                }
                half3 ambientBounce = SampleSH(normalWS) * (_AmbientStrength * 0.35h);
                half3 litTerm = mainLight.color.rgb * 0.98h + ambientBounce * 0.25h;
                half3 shadowTerm = _ShadowTint.rgb * 0.80h + ambientBounce * 0.50h;
                half3 shaded = texCol.rgb * lerp(shadowTerm, litTerm, toonBand) + _EmissionColor.rgb;

                half vis = saturate(_Visibility);
                half luma = dot(shaded, half3(0.299h, 0.587h, 0.114h));
                half3 unseenCol = lerp(shaded, half3(luma, luma, luma), _UnseenDesaturate) * _UnseenBrightness * _UnseenTint.rgb;
                half3 finalColor = lerp(unseenCol, shaded, vis);
                finalColor = MixFog(finalColor, IN.fogFactor);
                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCasterCutout"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Cutoff;
                half _AlphaCutoff;
                half4 _ShadowTint;
                half _ShadowThreshold;
                half _ShadowFeather;
                half _AmbientStrength;
                half4 _EmissionColor;
                half _WindSway;
                half _WindSpeed;
                half _Visibility;
                half _UnseenBrightness;
                half _UnseenDesaturate;
                half4 _UnseenTint;
                half _DitherFade;
                half _EnableSphereDither;
            CBUFFER_END

            #include "Chu2u_ShadowGrid.hlsl"
            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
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
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * _BaseColor.a;
                clip(alpha - (_AlphaCutoff >= 0.0h ? _AlphaCutoff : _Cutoff));
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnlyCutout"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Cutoff;
                half _AlphaCutoff;
                half4 _ShadowTint;
                half _ShadowThreshold;
                half _ShadowFeather;
                half _AmbientStrength;
                half4 _EmissionColor;
                half _WindSway;
                half _WindSpeed;
                half _Visibility;
                half _UnseenBrightness;
                half _UnseenDesaturate;
                half4 _UnseenTint;
                half _DitherFade;
                half _EnableSphereDither;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 DepthFrag(Varyings IN) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * _BaseColor.a;
                clip(alpha - (_AlphaCutoff >= 0.0h ? _AlphaCutoff : _Cutoff));
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment Normals
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Chu2u_PixelCutoutLitGeometry.hlsl"
            float _Chu2uPixelScreenOutlineActive;
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Chu2u_DepthNormals.hlsl"
            PixelNormalsOutput Normals(Varyings IN)
            {
                clip(_Chu2uPixelScreenOutlineActive - 0.5);
                UNITY_SETUP_INSTANCE_ID(IN);
                ApplyBayerDither4x4(IN.positionCS.xy, _DitherFade * ComputeSphericalBayerFade(IN.positionWS));
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                clip(texCol.a - (_AlphaCutoff >= 0.0h ? _AlphaCutoff : _Cutoff));
                return EncodePixelNormals(IN.normalWS);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
