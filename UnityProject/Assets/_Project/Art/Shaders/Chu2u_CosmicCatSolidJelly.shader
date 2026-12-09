Shader "Chu2u/CosmicCatSolidJelly"
{
    Properties
    {
        _MatCapTex ("Solid-Jelly MatCap (R=Spec G=Subsurface B=Rim)", 2D) = "gray" {}
        _TopColor ("Top Jelly Color", Color) = (0.45, 0.80, 0.44, 1)
        _MidColor ("Mid Jelly Color", Color) = (0.58, 0.88, 0.54, 1)
        _BottomColor ("Bottom Creamy Color", Color) = (0.90, 0.96, 0.85, 1)
        _DiamondColor ("Harlequin Diamond Color", Color) = (0.99, 1.00, 0.95, 1)
        _RimColor ("Glassy Jelly Rim Color", Color) = (0.96, 1.00, 0.95, 1)
        _ShadowTint ("Shadow Tint (Cool)", Color) = (0.64, 0.72, 0.84, 1)

        [Header(Object Space Jelly Pattern)]
        _HeightMin ("Object Height Min", Float) = 0.0
        _HeightMax ("Object Height Max", Float) = 0.64
        _DiamondStrength ("Diamond Skirt Strength", Range(0, 1)) = 0.72
        _DiamondBandTop ("Diamond Band Top (0..1)", Range(0.1, 0.9)) = 0.48
        _DiamondCount ("Diamond Circumference Count", Range(6, 24)) = 14.0
        _DotStrength ("Upper Sparkle Dot Strength", Range(0, 1)) = 0.22

        [Header(MatCap Jelly Sheen)]
        _SpecStrength ("MatCap Specular Gloss", Range(0, 1.2)) = 0.50
        _SubsurfaceStrength ("Fake Subsurface Glow", Range(0, 1.0)) = 0.42
        _RimStrength ("Glassy Rim Strength", Range(0, 1.0)) = 0.24

        [Header(Eye Sub Part Mode)]
        _IsEye ("Part Mode (0=JellyBody 1=HighContrastEye)", Range(0, 1)) = 0.0
        _EyeTopColor ("Eye Top Deep Jewel Color", Color) = (0.14, 0.58, 0.25, 1)
        _EyeBotColor ("Eye Bottom Bright Glow Color", Color) = (0.56, 0.95, 0.52, 1)
        _EyeRimColor ("Eye Crisp Outer Border", Color) = (0.98, 1.00, 0.97, 1)

        [Header(Unified Pixel World Integration)]
        _Visibility ("Visibility (0=Explored 1=Visible)", Range(0, 1)) = 1.0
        _UnseenBrightness ("Unseen Brightness", Range(0.05, 1.0)) = 0.36
        _UnseenDesaturate ("Unseen Desaturation", Range(0.0, 1.0)) = 0.58
        _UnseenTint ("Unseen Tint", Color) = (0.56, 0.65, 0.86, 1)
        _InternalOutlineMask ("Character Internal Outline Mask (0=Scene 1=Actor)", Range(0, 1)) = 1.0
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
                half4 _TopColor;
                half4 _MidColor;
                half4 _BottomColor;
                half4 _DiamondColor;
                half4 _RimColor;
                half4 _ShadowTint;
                float _HeightMin;
                float _HeightMax;
                half _DiamondStrength;
                half _DiamondBandTop;
                float _DiamondCount;
                half _DotStrength;
                half _SpecStrength;
                half _SubsurfaceStrength;
                half _RimStrength;
                half _IsEye;
                half4 _EyeTopColor;
                half4 _EyeBotColor;
                half4 _EyeRimColor;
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
                float3 positionOS : TEXCOORD1;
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
                OUT.positionOS = IN.positionOS.xyz;
                OUT.normalWS   = normInputs.normalWS;
                OUT.fogFactor  = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 nWS = normalize(IN.normalWS);
                float3 vWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float3 nVS = normalize(TransformWorldToViewDir(nWS, false));

                // Solid-Jelly MatCap lookup (stable across 16-dir quantized rotations!)
                float2 mcUV = saturate(nVS.xy * 0.49 + 0.5);
                half3 mc = SAMPLE_TEXTURE2D(_MatCapTex, sampler_MatCapTex, mcUV).rgb;

                float hSpan = max(0.001, _HeightMax - _HeightMin);
                float h = saturate((IN.positionOS.y - _HeightMin) / hSpan);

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
                half band = saturate(ndotl * 0.5h + 0.5h) * lerp(0.72h, 1.0h, (half)mainLight.shadowAttenuation);
                band = lerp(band, max(band, 0.80h), saturate((half)_Chu2uBattleLighting));
                if (_Chu2uPixelRampSteps > 1.5)
                {
                    float rInt = _Chu2uPixelRampSteps - 1.0;
                    band = round(band * rInt) / rInt;
                }

                half3 shaded;
                if (_IsEye > 0.5h)
                {
                    // High-contrast vivid alien almond eye with crisp, UNIFORM thin white border (no 3/4 blowout!)
                    float fres = 1.0 - saturate(dot(nWS, vWS));
                    float thinRim = smoothstep(0.56, 0.72, fres);
                    half3 eyeFill = lerp(_EyeBotColor.rgb, _EyeTopColor.rgb, smoothstep(0.32, 0.68, h));
                    eyeFill *= lerp(half3(0.84h, 0.88h, 0.94h), half3(1.06h, 1.05h, 1.03h), band);
                    eyeFill += half3(1.0h, 1.0h, 0.98h) * mc.r * 0.22h;
                    shaded = lerp(eyeFill, _EyeRimColor.rgb, thinRim * 0.92h);
                }
                else
                {
                    // Vertical solid-jelly body gradient (creamy pastel skirt -> vibrant mint/blue/purple/red/yellow dome)
                    half3 body = lerp(_BottomColor.rgb, _MidColor.rgb, smoothstep(0.06, 0.42, h));
                    body = lerp(body, _TopColor.rgb, smoothstep(0.42, 0.88, h));

                    // Object-space azimuthal Harlequin Diamond skirt (zero crawl during rotation/hop!)
                    if (_DiamondStrength > 0.01h)
                    {
                        float ang = atan2(IN.positionOS.x, IN.positionOS.z);
                        float u = ang / (2.0 * 3.14159265) * _DiamondCount;
                        float v = h * 7.2;
                        float dia = smoothstep(0.45, 0.53, abs(frac(u) - 0.5) + abs(frac(v) - 0.5));
                        float bandMask = 1.0 - smoothstep(_DiamondBandTop * 0.52, _DiamondBandTop, h);
                        body = lerp(body, _DiamondColor.rgb, dia * bandMask * _DiamondStrength);
                    }

                    // Subtle diagonal sparkle dots on upper jelly dome (object-space locked!)
                    if (_DotStrength > 0.01h)
                    {
                        float ang = atan2(IN.positionOS.x, IN.positionOS.z);
                        float2 g = float2(ang * 4.8 + h * 10.5, h * 14.0 - ang * 3.2);
                        float dotVal = 1.0 - smoothstep(0.11, 0.17, length(frac(g) - 0.5));
                        float upperMask = smoothstep(0.40, 0.62, h) * (1.0 - smoothstep(0.86, 0.96, h));
                        body = lerp(body, half3(1.0h, 1.0h, 0.98h), dotVal * upperMask * _DotStrength);
                    }

                    // Quantized pixel toon shading + MatCap fake subsurface gummy glow + crisp gloss beans + rim!
                    half3 lightCol = lerp(_ShadowTint.rgb * 0.88h, mainLight.color.rgb * 1.04h, band);
                    shaded = body * lightCol;
                    shaded = lerp(shaded, shaded * 1.14h + _BottomColor.rgb * 0.16h, mc.g * _SubsurfaceStrength);
                    // Crisp quantized MatCap gloss beans so solid-jelly highlights never flicker at 53 px/m!
                    half crispSpec = step(0.42h, mc.r) * 0.85h + smoothstep(0.18h, 0.42h, mc.r) * 0.25h;
                    shaded += half3(1.0h, 1.0h, 0.98h) * crispSpec * _SpecStrength;
                    shaded = lerp(shaded, _RimColor.rgb, mc.b * _RimStrength);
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
                half4 _TopColor;
                half4 _MidColor;
                half4 _BottomColor;
                half4 _DiamondColor;
                half4 _RimColor;
                half4 _ShadowTint;
                float _HeightMin;
                float _HeightMax;
                half _DiamondStrength;
                half _DiamondBandTop;
                float _DiamondCount;
                half _DotStrength;
                half _SpecStrength;
                half _SubsurfaceStrength;
                half _RimStrength;
                half _IsEye;
                half4 _EyeTopColor;
                half4 _EyeBotColor;
                half4 _EyeRimColor;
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
