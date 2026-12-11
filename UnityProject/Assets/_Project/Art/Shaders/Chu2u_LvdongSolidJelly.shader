Shader "Chu2u/LvdongSolidJelly"
{
    Properties
    {
        _MatCapTex ("Bubble-Jelly Additive MatCap (Black Ground)", 2D) = "black" {}
        [MainColor] _BaseColor ("Uniform Jelly Body Color (No Belly Gradient)", Color) = (0.28, 0.80, 0.44, 1)
        _CoreTint ("Center Thick-Jelly Core Tint", Color) = (0.18, 0.66, 0.36, 1)
        _CoreDepthStrength ("Center Core Depth Blend", Range(0, 1)) = 0.36
        _ShadowTint ("Cool Jelly Shadow Tint", Color) = (0.58, 0.82, 0.78, 1)

        [Header(Multi Layer Fresnel Jelly Optics)]
        _InnerFresnelColor ("Broad Subsurface Fresnel Glow Color", Color) = (0.62, 0.98, 0.66, 1)
        _InnerFresnelPower ("Broad Fresnel Power", Range(0.8, 5.0)) = 1.65
        _InnerFresnelStrength ("Broad Fresnel Strength", Range(0, 1.0)) = 0.64
        _RimColor ("Crisp Glassy Outer Rim Color", Color) = (0.93, 1.00, 0.95, 1)
        _RimPower ("Outer Rim Fresnel Power", Range(1.2, 6.0)) = 2.60
        _RimThreshold ("Outer Rim Band Threshold", Range(0.05, 0.85)) = 0.34
        _RimFeather ("Outer Rim Band Feather", Range(0.01, 0.35)) = 0.11
        _RimStrength ("Outer Rim Strength", Range(0, 1.0)) = 0.62

        [Header(Bubble Jelly MatCap and Optional Screen Halftone)]
        _MatCapStrength ("Additive Bubble MatCap Strength", Range(0, 1.5)) = 0.72
        _MatCapColor ("MatCap Tint Color", Color) = (0.94, 1.00, 0.96, 1)
        _DotStrength ("Optional Root-Anchored Screen Dot Sheen", Range(0, 1)) = 0.0
        _DotScale ("Halftone Dot Density (per root-screen m)", Range(6, 36)) = 14.0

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
                half _DotStrength;
                float _DotScale;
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

                // Root-anchored view/screen-space offset (zero camera/bounce swim!)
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

                // Multi-point bubble-jelly MatCap lookup (additive on black ground)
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
                half band = saturate(ndotl * 0.5h + 0.5h) * lerp(0.80h, 1.0h, (half)mainLight.shadowAttenuation);
                band = lerp(band, max(band, 0.86h), saturate((half)_Chu2uBattleLighting));
                if (_Chu2uPixelRampSteps > 1.5)
                {
                    float rInt = _Chu2uPixelRampSteps - 1.0;
                    band = round(band * rInt) / rInt;
                }

                // 1. Uniform jelly body base (ZERO vertical belly gradient!) with view-thickness core depth
                float coreWeight = pow(ndotv, 1.5);
                half3 jellyCol = lerp(_BaseColor.rgb, _CoreTint.rgb, (half)(coreWeight * _CoreDepthStrength));

                // 2. Primary Broad Fresnel Subsurface Transmission Glow (translucent gummy edges!)
                float innerFres = pow(fres, _InnerFresnelPower);
                if (_Chu2uPixelRampSteps > 1.5)
                {
                    // Gentle 4-step pixel quantization on the broad Fresnel shell for crisp 53 px/m readability
                    innerFres = round(innerFres * 4.0) / 4.0;
                }
                jellyCol = lerp(jellyCol, _InnerFresnelColor.rgb, saturate((half)innerFres * _InnerFresnelStrength));

                // 3. Optional subtle root-anchored 45-deg halftone sheen (off by default, tunable in Inspector)
                if (_DotStrength > 0.01h)
                {
                    float2 p = IN.relScreenM;
                    float2 rotP = float2(p.x + p.y, p.y - p.x) * 0.70710678 * _DotScale;
                    float rowDist = abs(frac(rotP.y) - 0.5);
                    float dashCell = frac(rotP.x * 1.45);
                    float isLine = 1.0 - smoothstep(0.06, 0.13, rowDist);
                    float isDot  = step(0.42, dashCell) * step(dashCell, 0.78);
                    jellyCol = lerp(jellyCol, half3(0.96h, 1.00h, 0.96h), isLine * isDot * _DotStrength);
                }

                // 4. Clean luminous pastel jelly lighting (keeps shadows bright cool-emerald, never grey!)
                half3 lightCol = lerp(_ShadowTint.rgb * 0.92h, mainLight.color.rgb * 1.04h, band);
                half3 shaded = jellyCol * lightCol;

                // 5. Additive Bubble-Jelly MatCap glints across ears, cheeks & round limbs
                shaded += mc * _MatCapColor.rgb * _MatCapStrength;

                // 6. Secondary Crisp Glassy Outer Fresnel Rim (signature translucent jelly edge shine!)
                float rimSignal = pow(fres, _RimPower);
                float rimMask = smoothstep(_RimThreshold - _RimFeather, _RimThreshold + _RimFeather, rimSignal);
                shaded = lerp(shaded, _RimColor.rgb, (half)rimMask * _RimStrength);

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
                half _DotStrength;
                float _DotScale;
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
