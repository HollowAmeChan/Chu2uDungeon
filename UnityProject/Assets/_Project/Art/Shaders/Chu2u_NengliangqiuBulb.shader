Shader "Chu2u/NengliangqiuBulb"
{
    Properties
    {
        _MatCapTex ("Glass Bulb Additive MatCap (Black Ground)", 2D) = "black" {}
        [MainColor] _ShellColor ("Creamy White Outer Bulb Shell Color", Color) = (0.98, 0.96, 0.90, 1)
        _ShellShadeTint ("Outer Shell Soft Warm Shadow Tint", Color) = (0.82, 0.80, 0.84, 1)
        _CoreColor ("Glowing Incandescent Core Color", Color) = (1.00, 0.84, 0.34, 1)
        _CoreHotColor ("Incandescent Center Filament Hot Color", Color) = (1.00, 0.96, 0.72, 1)
        _InnerFresnelColor ("Warm Inner Glass Transmission Glow", Color) = (1.00, 0.92, 0.58, 1)
        _RimColor ("Crisp Luminous Outer Glass Rim Color", Color) = (1.00, 0.99, 0.94, 1)

        [Header(Bulb Optics and Multi Layer Glow)]
        _BulbPartMode ("Part Mode (0=UV-Blended Body, 1=Full Glowing Bulb)", Range(0, 1)) = 0.0
        _CoreEmission ("Core Self-Illumination Strength", Range(0.0, 1.8)) = 0.52
        _ShellInnerGlow ("Outer Shell Soft Internal Warm Spill", Range(0.0, 0.8)) = 0.22
        _InnerFresnelPower ("Broad Transmission Fresnel Power", Range(0.8, 5.0)) = 1.75
        _InnerFresnelStrength ("Broad Transmission Fresnel Strength", Range(0.0, 1.0)) = 0.48
        _RimPower ("Outer Glass Rim Power", Range(1.2, 6.0)) = 2.65
        _RimThreshold ("Outer Glass Rim Threshold", Range(0.05, 0.85)) = 0.34
        _RimFeather ("Outer Glass Rim Feather", Range(0.01, 0.35)) = 0.12
        _RimStrength ("Outer Glass Rim Strength", Range(0.0, 1.0)) = 0.60
        _MatCapStrength ("Glass Bulb Specular MatCap Strength", Range(0.0, 1.5)) = 0.58
        _MatCapColor ("MatCap Highlight Tint", Color) = (1.00, 0.98, 0.90, 1)

        [Header(12 FPS Filament Breathing and Live Flash Pulse)]
        _PulseSpeed ("12 FPS Filament Breathing Speed", Range(0.5, 10.0)) = 2.8
        _PulseAmplitude ("12 FPS Filament Breathing Amplitude", Range(0.0, 0.45)) = 0.10
        _FlashBoost ("Live Flash/Dim Pulse Override (-0.7=Dim, 0=Normal, 1.5=Flash)", Range(-0.85, 2.0)) = 0.0

        [Header(Unified Pixel World Integration)]
        _Visibility ("Visibility (0=Explored 1=Visible)", Range(0, 1)) = 1.0
        _UnseenBrightness ("Unseen Brightness", Range(0.05, 1.0)) = 0.36
        _UnseenDesaturate ("Unseen Desaturation", Range(0.0, 1.0)) = 0.58
        _UnseenTint ("Unseen Tint", Color) = (0.56, 0.65, 0.86, 1)
        _InternalOutlineMask ("Outline Profile (0=Scene 0.25=Soft 0.5=LuminousWhite 1=CharInternal)", Range(0, 1)) = 0.50
        [IntRange] _StencilRef ("Stencil Ref", Range(0, 255)) = 0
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
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Chu2u_ShadowGrid.hlsl"

            TEXTURE2D(_MatCapTex);
            SAMPLER(sampler_MatCapTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MatCapTex_ST;
                half4 _ShellColor;
                half4 _ShellShadeTint;
                half4 _CoreColor;
                half4 _CoreHotColor;
                half4 _InnerFresnelColor;
                half4 _RimColor;
                half _BulbPartMode;
                half _CoreEmission;
                half _ShellInnerGlow;
                float _InnerFresnelPower;
                half _InnerFresnelStrength;
                float _RimPower;
                float _RimThreshold;
                float _RimFeather;
                half _RimStrength;
                half _MatCapStrength;
                half4 _MatCapColor;
                float _PulseSpeed;
                half _PulseAmplitude;
                half _FlashBoost;
                half _Visibility;
                half _UnseenBrightness;
                half _UnseenDesaturate;
                half4 _UnseenTint;
                half _InternalOutlineMask;
            CBUFFER_END

            float _Chu2uPixelRampSteps, _Chu2uShadowSteps, _Chu2uBattleLighting;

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
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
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
                OUT.normalWS   = normInputs.normalWS;
                OUT.uv         = IN.uv;
                OUT.fogFactor  = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 nWS = normalize(IN.normalWS);
                float3 vWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float3 nVS = normalize(TransformWorldToViewDir(nWS, false));

                float ndotv = saturate(dot(nWS, vWS));
                float fres = 1.0 - ndotv;

                float2 mcUV = saturate(nVS.xy * 0.485 + 0.5);
                half3 mc = SAMPLE_TEXTURE2D(_MatCapTex, sampler_MatCapTex, mcUV).rgb;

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
                half band = saturate(ndotl * 0.5h + 0.5h) * lerp(0.84h, 1.0h, (half)mainLight.shadowAttenuation);
                band = lerp(band, max(band, 0.88h), saturate((half)_Chu2uBattleLighting));
                if (_Chu2uPixelRampSteps > 1.5)
                {
                    float rInt = _Chu2uPixelRampSteps - 1.0;
                    band = round(band * rInt) / rInt;
                }

                // 12 FPS quantized filament glow breathing + live FlashBurst/SleepyDim override!
                float tick12 = floor(_Time.y * 12.0) / 12.0;
                float breathWave = sin(tick12 * _PulseSpeed) * 0.5 + 0.5;
                breathWave = round(breathWave * 3.0) / 3.0;
                half glowMul = max(0.18h, 1.0h + (half)(breathWave - 0.5) * 2.0h * _PulseAmplitude + _FlashBoost);

                // UV.x encodes smooth CoreMask (0 = creamy-white outer bulb shell, 1 = warm incandescent core face)
                // When _BulbPartMode > 0.5 (antenna mini glowing bulb), entire mesh is glowing core!
                half coreMask = lerp(saturate((half)IN.uv.x), 1.0h, step(0.5h, _BulbPartMode));
                // Soft inner core hot-spot centered on viewer-facing dome (creates authentic glowing bulb depth!)
                half hotCenter = pow(ndotv, 1.35h) * coreMask;
                half3 coreTint = lerp(_CoreColor.rgb, _CoreHotColor.rgb, saturate(hotCenter * 0.72h + max(0.0h, _FlashBoost) * 0.45h));

                // Soft warm subsurface spill from core into creamy-white outer shell
                half3 shellTint = lerp(_ShellColor.rgb, _InnerFresnelColor.rgb, saturate(_ShellInnerGlow * glowMul * (0.45h + 0.55h * (half)fres)));
                half3 baseAlbedo = lerp(shellTint, coreTint, coreMask);

                // Multi-layer broad subsurface Fresnel glass halo (4-step quantized for clean 53 px/m!)
                float innerFres = pow(fres, _InnerFresnelPower);
                if (_Chu2uPixelRampSteps > 1.5)
                {
                    innerFres = round(innerFres * 4.0) / 4.0;
                }
                baseAlbedo = lerp(baseAlbedo, _InnerFresnelColor.rgb, saturate((half)innerFres * _InnerFresnelStrength * lerp(0.55h, 1.0h, coreMask)));

                // Clean luminous lighting + incandescent self-emission
                half3 lightCol = lerp(_ShellShadeTint.rgb * 0.92h, mainLight.color.rgb * 1.04h, band);
                half3 shellLit = baseAlbedo * lightCol;
                half emitAmt = lerp(_ShellInnerGlow * 0.45h, _CoreEmission, coreMask) * glowMul;
                half3 emitTint = lerp(_InnerFresnelColor.rgb, _CoreHotColor.rgb, saturate(hotCenter * 0.65h + max(0.0h, _FlashBoost) * 0.4h));
                half3 shaded = shellLit + emitTint * emitAmt;

                // Additive glass-bulb MatCap highlights (gives cute glossy lightbulb shine!)
                shaded += mc * _MatCapColor.rgb * _MatCapStrength * lerp(0.75h, 1.15h, coreMask);

                // Crisp bright luminous outer glass rim (synergizes with _InternalOutlineMask = 0.50!)
                float rimSignal = pow(fres, _RimPower);
                float rimMask = smoothstep(_RimThreshold - _RimFeather, _RimThreshold + _RimFeather, rimSignal);
                shaded = lerp(shaded, _RimColor.rgb * min(1.35h, glowMul), (half)rimMask * _RimStrength);

                // Extra radiant flash bloom when FlashBurst triggers ("叮！猛地一亮")
                half flashExtra = saturate(_FlashBoost * 0.55h);
                shaded = lerp(shaded, _CoreHotColor.rgb * 1.25h, flashExtra * (0.35h + 0.65h * coreMask));

                // Dungeon FOV visibility dimming parity
                half vis = saturate(_Visibility);
                half luma = dot(shaded, half3(0.299h, 0.587h, 0.114h));
                half3 unseenCol = lerp(shaded, half3(luma, luma, luma), _UnseenDesaturate) * _UnseenBrightness * _UnseenTint.rgb;
                half3 finalColor = MixFog(lerp(unseenCol, saturate(shaded), vis), IN.fogFactor);
                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }

        UsePass "Chu2u/PixelToonLit/ShadowCaster"
        UsePass "Chu2u/PixelToonLit/DepthOnly"

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex VertDN
            #pragma fragment FragDN
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Chu2u_DepthNormals.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MatCapTex_ST;
                half4 _ShellColor;
                half4 _ShellShadeTint;
                half4 _CoreColor;
                half4 _CoreHotColor;
                half4 _InnerFresnelColor;
                half4 _RimColor;
                half _BulbPartMode;
                half _CoreEmission;
                half _ShellInnerGlow;
                float _InnerFresnelPower;
                half _InnerFresnelStrength;
                float _RimPower;
                float _RimThreshold;
                float _RimFeather;
                half _RimStrength;
                half _MatCapStrength;
                half4 _MatCapColor;
                float _PulseSpeed;
                half _PulseAmplitude;
                half _FlashBoost;
                half _Visibility;
                half _UnseenBrightness;
                half _UnseenDesaturate;
                half4 _UnseenTint;
                half _InternalOutlineMask;
            CBUFFER_END

            float _Chu2uEnablePixelDepthNormals;
            struct A { float4 pos : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 nWS : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V VertDN(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.pos = TransformObjectToHClip(i.pos.xyz);
                o.nWS = TransformObjectToWorldNormal(i.n);
                return o;
            }
            PixelNormalsOutput FragDN(V i)
            {
                clip(_Chu2uEnablePixelDepthNormals - 0.5);
                UNITY_SETUP_INSTANCE_ID(i);
                return EncodePixelNormals(i.nWS, _InternalOutlineMask);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
