Shader "Chu2u/RongrongminDreamJelly"
{
    Properties
    {
        _MatCapTex ("Bubble-Jelly Additive MatCap (Black Ground)", 2D) = "black" {}
        [MainColor] _BaseColor ("Dream Cloud Body Base Color", Color) = (0.98, 0.94, 0.94, 1)
        _CoreTint ("Inner Creamy-Blush Core Tint", Color) = (0.95, 0.84, 0.88, 1)
        _CoreDepthStrength ("Inner Core Depth Blend", Range(0, 1)) = 0.34
        _ShadowTint ("Soft Dream Shadow Tint", Color) = (0.82, 0.75, 0.84, 1)

        [Header(Multi Layer Fresnel Dream Cloud Optics)]
        _InnerFresnelColor ("Sakura-Pink Subsurface Glow Color", Color) = (1.00, 0.78, 0.87, 1)
        _InnerFresnelPower ("Broad Fresnel Power", Range(0.8, 5.0)) = 1.55
        _InnerFresnelStrength ("Broad Fresnel Strength", Range(0, 1.0)) = 0.66
        _RimColor ("High-Brightness Pink-White Rim Color", Color) = (1.00, 0.96, 0.99, 1)
        _RimPower ("Outer Rim Fresnel Power", Range(1.2, 6.0)) = 2.45
        _RimThreshold ("Outer Rim Band Threshold", Range(0.05, 0.85)) = 0.32
        _RimFeather ("Outer Rim Band Feather", Range(0.01, 0.35)) = 0.12
        _RimStrength ("Outer Rim Strength", Range(0, 1.0)) = 0.68

        [Header(MatCap and 12 FPS Dream Starlight Mist)]
        _MatCapStrength ("Additive MatCap Sheen Strength", Range(0, 1.5)) = 0.56
        _MatCapColor ("MatCap Tint Color", Color) = (1.00, 0.95, 0.98, 1)
        _DreamCloudStrength ("Subtle Root-Anchored Cloud Mist", Range(0, 0.5)) = 0.14
        _DreamSparkleStrength ("12 FPS Dream Starlight Twinkle", Range(0, 1.0)) = 0.32
        _DreamSparkleScale ("Starlight Grid Density (per root m)", Range(4, 24)) = 10.5
        _DreamSparkleColor ("Dream Starlight Color", Color) = (1.00, 0.97, 1.00, 1)
        _EmissionBoost ("Soft Self-Luminous Dream Glow", Range(0, 0.45)) = 0.12

        [Header(Independent Dream Eye Mode)]
        _IsEye ("Part Mode (0=DreamBody 1=DreamEye)", Range(0, 1)) = 0.0
        _EyeColor ("Berry-Pink Dream Eye Color", Color) = (0.64, 0.25, 0.39, 1)
        _EyeRimColor ("Soft Creamy-Pink Eye Rim", Color) = (1.00, 0.92, 0.96, 1)
        _EyeMatCapStrength ("Eye Focused Glint Strength", Range(0, 1.2)) = 0.36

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

            TEXTURE2D(_MatCapTex);
            SAMPLER(sampler_MatCapTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MatCapTex_ST;
                half4 _BaseColor;
                half4 _CoreTint;
                half _CoreDepthStrength;
                half4 _ShadowTint;
                half4 _InnerFresnelColor;
                float _InnerFresnelPower;
                half _InnerFresnelStrength;
                half4 _RimColor;
                float _RimPower;
                float _RimThreshold;
                float _RimFeather;
                half _RimStrength;
                half _MatCapStrength;
                half4 _MatCapColor;
                half _DreamCloudStrength;
                half _DreamSparkleStrength;
                float _DreamSparkleScale;
                half4 _DreamSparkleColor;
                half _EmissionBoost;
                half _IsEye;
                half4 _EyeColor;
                half4 _EyeRimColor;
                half _EyeMatCapStrength;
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
                float2 relScreenM : TEXCOORD2;
                half   fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float DreamHash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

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

                // Root-anchored view/screen-space offset (zero camera/hover swim!)
                float3 rootWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float2 posVS  = TransformWorldToView(posInputs.positionWS).xy;
                float2 rootVS = TransformWorldToView(rootWS).xy;
                float objScale = max(0.05, length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)));
                OUT.relScreenM = (posVS - rootVS) / objScale;

                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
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

                half3 shaded;
                if (_IsEye > 0.5h)
                {
                    half3 eyeBase = _EyeColor.rgb * lerp(half3(0.92h, 0.90h, 0.96h), half3(1.04h, 1.02h, 1.02h), band);
                    half3 eyeGlint = pow(max(mc, 0.0001h), 1.85h) * _MatCapColor.rgb * _EyeMatCapStrength;
                    eyeBase += eyeGlint;
                    float eyeRim = smoothstep(0.58, 0.78, fres);
                    shaded = lerp(eyeBase, _EyeRimColor.rgb, (half)eyeRim * 0.78h);
                }
                else
                {
                    // 1. Creamy-to-blush translucent dream core
                    float coreWeight = pow(ndotv, 1.45);
                    half3 dreamCol = lerp(_BaseColor.rgb, _CoreTint.rgb, (half)(coreWeight * _CoreDepthStrength));

                    // 2. Broad sakura-pink subsurface Fresnel transmission glow (4-step quantized for crisp 53 px/m!)
                    float innerFres = pow(fres, _InnerFresnelPower);
                    if (_Chu2uPixelRampSteps > 1.5)
                    {
                        innerFres = round(innerFres * 4.0) / 4.0;
                    }
                    dreamCol = lerp(dreamCol, _InnerFresnelColor.rgb, saturate((half)innerFres * _InnerFresnelStrength));

                    // 3. Subtle 12 FPS quantized dream cloud mist & twinkling starlight motes (root-anchored, ZERO swim!)
                    float tick12 = floor(_Time.y * 12.0) / 12.0;
                    if (_DreamCloudStrength > 0.005h)
                    {
                        float2 cp = IN.relScreenM * 4.2 + float2(tick12 * 0.18, -tick12 * 0.12);
                        float cloudWave = sin(cp.x * 2.1 + cos(cp.y * 1.9)) * 0.5 + 0.5;
                        cloudWave = round(cloudWave * 3.0) / 3.0;
                        dreamCol = lerp(dreamCol, _InnerFresnelColor.rgb, (half)(cloudWave * _DreamCloudStrength * (0.35 + 0.65 * fres)));
                    }

                    // 4. Luminous dream-cloud shading (soft sakura-lavender shadows, bright airy highlights)
                    half3 lightCol = lerp(_ShadowTint.rgb * 0.94h, mainLight.color.rgb * 1.04h, band);
                    shaded = dreamCol * lightCol + dreamCol * _EmissionBoost;

                    // 5. Additive bubble/silk MatCap sheen
                    shaded += mc * _MatCapColor.rgb * _MatCapStrength;

                    // 6. Subtle 12 FPS pinpoint dream starlight sparkles (root-anchored grid!)
                    if (_DreamSparkleStrength > 0.005h)
                    {
                        float2 sp = IN.relScreenM * _DreamSparkleScale;
                        float2 cell = floor(sp);
                        float2 fuv = frac(sp) - 0.5;
                        float rnd = DreamHash21(cell);
                        float phase = sin(tick12 * 3.2 + rnd * 25.1327);
                        float activeCell = step(0.80, rnd) * step(0.55, phase);
                        float crossDist = min(abs(fuv.x), abs(fuv.y));
                        float radDist = max(abs(fuv.x), abs(fuv.y));
                        float starMask = step(crossDist, 0.11) * step(radDist, 0.28) * activeCell;
                        shaded += _DreamSparkleColor.rgb * (half)(starMask * _DreamSparkleStrength);
                    }

                    // 7. Crisp high-brightness pink-white outer Fresnel dream halo rim
                    float rimSignal = pow(fres, _RimPower);
                    float rimMask = smoothstep(_RimThreshold - _RimFeather, _RimThreshold + _RimFeather, rimSignal);
                    shaded = lerp(shaded, _RimColor.rgb, (half)rimMask * _RimStrength);
                }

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
                half4 _BaseColor;
                half4 _CoreTint;
                half _CoreDepthStrength;
                half4 _ShadowTint;
                half4 _InnerFresnelColor;
                float _InnerFresnelPower;
                half _InnerFresnelStrength;
                half4 _RimColor;
                float _RimPower;
                float _RimThreshold;
                float _RimFeather;
                half _RimStrength;
                half _MatCapStrength;
                half4 _MatCapColor;
                half _DreamCloudStrength;
                half _DreamSparkleStrength;
                float _DreamSparkleScale;
                half4 _DreamSparkleColor;
                half _EmissionBoost;
                half _IsEye;
                half4 _EyeColor;
                half4 _EyeRimColor;
                half _EyeMatCapStrength;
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
