Shader "Chu2u/PixelLuminousWing"
{
    Properties
    {
        [MainTexture] _BaseMap ("Luminous Wing Pattern (RGBA)", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Wing Tint", Color) = (1.0, 1.0, 1.0, 1.0)
        _ShadowTint ("Cool Lilac Shadow Tint", Color) = (0.76, 0.72, 0.92, 1.0)
        _RimColor ("Luminous Butterfly Rim Color", Color) = (1.00, 0.96, 1.00, 1.0)
        _RimPower ("Fresnel Rim Power", Range(1.0, 6.0)) = 2.0
        _RimStrength ("Fresnel Rim Strength", Range(0.0, 1.0)) = 0.65

        [Header(12 FPS Luminous Wing Pulse)]
        _EmissionStrength ("Base Wing Self-Emission", Range(0.0, 1.5)) = 0.42
        _PulseSpeed ("12 FPS Wing Shimmer Speed", Range(0.5, 10.0)) = 3.2
        _PulseAmplitude ("12 FPS Shimmer Amplitude", Range(0.0, 0.45)) = 0.14

        [Header(Unified Pixel Outline and Double Sided)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode (0=Off 2=Back)", Float) = 0
        [IntRange] _StencilRef ("Stencil Ref", Range(0, 255)) = 0
        _InternalOutlineMask ("Outline Profile (0.50=LuminousWhiteActor)", Range(0, 1)) = 0.50
        _Visibility ("Visibility (0=Explored 1=Visible)", Range(0.0, 1.0)) = 1.0
        _UnseenBrightness ("Unseen Brightness", Range(0.05, 1.0)) = 0.36
        _UnseenDesaturate ("Unseen Desaturation", Range(0.0, 1.0)) = 0.58
        _UnseenTint ("Unseen Tint", Color) = (0.56, 0.65, 0.86, 1.0)
        _DitherFade ("Manual Dither Opacity", Range(0.0, 1.0)) = 1.0
        _EnableSphereDither ("Spherical Camera-to-Player Bayer Fade", Range(0, 1)) = 0.0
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
            Cull [_Cull]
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
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Chu2u_SphereDither.hlsl"
            #include "Chu2u_ShadowGrid.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            float _Chu2uPixelRampSteps, _Chu2uShadowSteps, _Chu2uBattleLighting;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadowTint;
                half4 _RimColor;
                float _RimPower;
                half _RimStrength;
                half _EmissionStrength;
                float _PulseSpeed;
                half _PulseAmplitude;
                half _InternalOutlineMask;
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
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                half   fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes IN)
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

            half4 Frag(Varyings IN, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half sphereFade = _EnableSphereDither > 0.5h ? ComputeSphericalBayerFade(IN.positionWS) : 1.0h;
                ApplyBayerDither4x4(IN.positionCS.xy, _DitherFade * sphereFade);

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                float3 nWS = normalize(IN.normalWS);
                nWS = IS_FRONT_VFACE(facing, nWS, -nWS);
                float3 vWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float fres = 1.0 - saturate(dot(nWS, vWS));

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(IN.positionCS);
                #else
                    float4 shadowCoord = SnapShadowCoord(IN.positionWS);
                #endif
                Light mainLight = GetMainLight(shadowCoord);
                if (_Chu2uShadowSteps > 0.5)
                {
                    float sInt = max(1.0, _Chu2uShadowSteps - 1.0);
                    mainLight.shadowAttenuation = round(mainLight.shadowAttenuation * sInt) / sInt;
                }

                half ndotl = dot(nWS, mainLight.direction);
                half band = saturate(ndotl * 0.5h + 0.5h) * lerp(0.86h, 1.0h, (half)mainLight.shadowAttenuation);
                band = lerp(band, max(band, 0.88h), saturate((half)_Chu2uBattleLighting));
                if (_Chu2uPixelRampSteps > 1.5)
                {
                    float rInt = _Chu2uPixelRampSteps - 1.0;
                    band = round(band * rInt) / rInt;
                }

                // 12 FPS discrete butterfly wing luminescence pulse
                float tick12 = floor(_Time.y * 12.0) / 12.0;
                float pulseWave = sin(tick12 * _PulseSpeed + IN.uv.x * 2.2) * 0.5 + 0.5;
                pulseWave = round(pulseWave * 3.0) / 3.0;
                half pulseMul = 1.0h + (half)(pulseWave - 0.5) * 2.0h * _PulseAmplitude;

                half3 lightCol = lerp(_ShadowTint.rgb * 0.92h, mainLight.color.rgb * 1.04h, band);
                half3 shaded = texCol.rgb * lightCol + texCol.rgb * (_EmissionStrength * pulseMul);

                // Soft glowing semi-translucent rim sheen along edges
                float rimSignal = pow(fres, _RimPower);
                float rimMask = smoothstep(0.18, 0.54, rimSignal);
                shaded = lerp(shaded, _RimColor.rgb * pulseMul, (half)rimMask * _RimStrength);

                half vis = saturate(_Visibility);
                half luma = dot(shaded, half3(0.299h, 0.587h, 0.114h));
                half3 unseenCol = lerp(shaded, half3(luma, luma, luma), _UnseenDesaturate) * _UnseenBrightness * _UnseenTint.rgb;
                half3 finalColor = MixFog(lerp(unseenCol, saturate(shaded), vis), IN.fogFactor);
                return half4(finalColor, 1.0h);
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
            Cull [_Cull]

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
            half4 ShadowFrag(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex VertDO
            #pragma fragment FragDO
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Chu2u_SphereDither.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadowTint;
                half4 _RimColor;
                float _RimPower;
                half _RimStrength;
                half _EmissionStrength;
                float _PulseSpeed;
                half _PulseAmplitude;
                half _InternalOutlineMask;
                half _Visibility;
                half _UnseenBrightness;
                half _UnseenDesaturate;
                half4 _UnseenTint;
                half _DitherFade;
                half _EnableSphereDither;
            CBUFFER_END

            struct A { float4 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 posWS : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V VertDO(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                VertexPositionInputs pi = GetVertexPositionInputs(i.pos.xyz);
                o.pos = pi.positionCS;
                o.posWS = pi.positionWS;
                return o;
            }
            half4 FragDO(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half sphereFade = _EnableSphereDither > 0.5h ? ComputeSphericalBayerFade(i.posWS) : 1.0h;
                ApplyBayerDither4x4(i.pos.xy, _DitherFade * sphereFade);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex VertDN
            #pragma fragment FragDN
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Chu2u_SphereDither.hlsl"
            #include "Chu2u_DepthNormals.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadowTint;
                half4 _RimColor;
                float _RimPower;
                half _RimStrength;
                half _EmissionStrength;
                float _PulseSpeed;
                half _PulseAmplitude;
                half _InternalOutlineMask;
                half _Visibility;
                half _UnseenBrightness;
                half _UnseenDesaturate;
                half4 _UnseenTint;
                half _DitherFade;
                half _EnableSphereDither;
            CBUFFER_END

            float _Chu2uEnablePixelDepthNormals;
            struct A { float4 pos : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 posWS : TEXCOORD0; float3 nWS : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V VertDN(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                VertexPositionInputs pi = GetVertexPositionInputs(i.pos.xyz);
                o.pos = pi.positionCS;
                o.posWS = pi.positionWS;
                o.nWS = TransformObjectToWorldNormal(i.n);
                return o;
            }
            PixelNormalsOutput FragDN(V i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC)
            {
                clip(_Chu2uEnablePixelDepthNormals - 0.5);
                UNITY_SETUP_INSTANCE_ID(i);
                half sphereFade = _EnableSphereDither > 0.5h ? ComputeSphericalBayerFade(i.posWS) : 1.0h;
                ApplyBayerDither4x4(i.pos.xy, _DitherFade * sphereFade);
                float3 nWS = IS_FRONT_VFACE(facing, i.nWS, -i.nWS);
                return EncodePixelNormals(nWS, _InternalOutlineMask);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
