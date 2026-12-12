Shader "Chu2u/YuzhulingFlameHorn"
{
    Properties
    {
        [MainColor] _BaseColor ("Spiral Base Lavender Color", Color) = (0.71, 0.75, 0.94, 1)
        _MidColor ("Mid Spectral Ice-Blue Color", Color) = (0.66, 0.89, 0.98, 1)
        _TipColor ("Luminous Mint-Cyan Flame Tip Color", Color) = (0.68, 0.99, 0.94, 1)
        _RimColor ("Ghost-Flame Fresnel Edge Color", Color) = (0.93, 1.00, 1.00, 1)
        _ShadowTint ("Cool Periwinkle Shadow Tint", Color) = (0.58, 0.64, 0.86, 1)

        [Header(12 FPS Ghost Flame Pulsation)]
        _EmissionStrength ("Flame Self-Emission Strength", Range(0.0, 1.5)) = 0.42
        _TipEmissionBoost ("Extra Flame-Tip Glow Boost", Range(0.0, 1.5)) = 0.48
        _PulseSpeed ("12 FPS Flame Pulse Speed", Range(0.5, 10.0)) = 3.4
        _PulseAmplitude ("12 FPS Flame Pulse Amplitude", Range(0.0, 0.45)) = 0.16
        _RimPower ("Fresnel Rim Power", Range(1.0, 6.0)) = 2.15
        _RimStrength ("Fresnel Rim Strength", Range(0.0, 1.0)) = 0.68

        [Header(Unified Pixel World Integration)]
        _Visibility ("Visibility (0=Explored 1=Visible)", Range(0, 1)) = 1.0
        _UnseenBrightness ("Unseen Brightness", Range(0.05, 1.0)) = 0.36
        _UnseenDesaturate ("Unseen Desaturation", Range(0.0, 1.0)) = 0.58
        _UnseenTint ("Unseen Tint", Color) = (0.56, 0.65, 0.86, 1)
        _InternalOutlineMask ("Outline Profile (0=Scene 0.25=Soft 0.5=WhiteJelly 1=CharInternal)", Range(0, 1)) = 0.50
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

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _MidColor;
                half4 _TipColor;
                half4 _RimColor;
                half4 _ShadowTint;
                half _EmissionStrength;
                half _TipEmissionBoost;
                float _PulseSpeed;
                half _PulseAmplitude;
                float _RimPower;
                half _RimStrength;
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
                half band = saturate(ndotl * 0.5h + 0.5h) * lerp(0.84h, 1.0h, (half)mainLight.shadowAttenuation);
                band = lerp(band, max(band, 0.88h), saturate((half)_Chu2uBattleLighting));
                if (_Chu2uPixelRampSteps > 1.5)
                {
                    float rInt = _Chu2uPixelRampSteps - 1.0;
                    band = round(band * rInt) / rInt;
                }

                // 12 FPS discrete ghost-flame flicker/pulsation!
                float tick12 = floor(_Time.y * 12.0) / 12.0;
                float pulseWave = sin(tick12 * _PulseSpeed - IN.uv.y * 2.4) * 0.5 + 0.5;
                pulseWave = round(pulseWave * 3.0) / 3.0;
                half pulseMul = 1.0h + (half)(pulseWave - 0.5) * 2.0h * _PulseAmplitude;

                // Smooth 3-stop spectral gradient: lavender spiral base -> icy sky mid -> glowing mint-cyan flame tip!
                float g = saturate(IN.uv.y);
                half3 flameCol = lerp(_BaseColor.rgb, _MidColor.rgb, (half)smoothstep(0.18, 0.62, g));
                flameCol = lerp(flameCol, _TipColor.rgb, (half)smoothstep(0.55, 0.96, g));

                half3 lightCol = lerp(_ShadowTint.rgb * 0.90h, mainLight.color.rgb * 1.05h, band);
                half tipMask = (half)smoothstep(0.35, 1.0, g);
                half3 shaded = flameCol * lightCol + flameCol * (_EmissionStrength + tipMask * _TipEmissionBoost) * pulseMul;

                // Crisp ghost-flame Fresnel outer aura
                float rimSignal = pow(fres, _RimPower);
                float rimMask = smoothstep(0.24, 0.56, rimSignal);
                shaded = lerp(shaded, _RimColor.rgb * pulseMul, (half)rimMask * _RimStrength);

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
                half4 _BaseColor;
                half4 _MidColor;
                half4 _TipColor;
                half4 _RimColor;
                half4 _ShadowTint;
                half _EmissionStrength;
                half _TipEmissionBoost;
                float _PulseSpeed;
                half _PulseAmplitude;
                float _RimPower;
                half _RimStrength;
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
