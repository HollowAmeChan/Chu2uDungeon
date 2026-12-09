Shader "Chu2u/CosmicCatSolidJelly"
{
    Properties
    {
        _MatCapTex ("Bubble-Jelly Additive MatCap (Black Ground)", 2D) = "black" {}
        _TopColor ("Top Jelly Color", Color) = (0.50, 0.84, 0.48, 1)
        _MidColor ("Mid Jelly Color", Color) = (0.64, 0.90, 0.60, 1)
        _BottomColor ("Bottom Creamy Skirt Color", Color) = (0.93, 0.98, 0.89, 1)
        _DiamondColor ("Harlequin Diamond Color", Color) = (0.99, 1.00, 0.96, 1)
        _RimColor ("Glassy Jelly Rim Color", Color) = (1.00, 1.00, 1.00, 1)
        _ShadowTint ("Pastel Shadow Tint", Color) = (0.76, 0.84, 0.92, 1)

        [Header(Root Anchored Screen Space Anime Patterns)]
        _HeightMin ("Object Height Min", Float) = 0.0
        _HeightMax ("Object Height Max", Float) = 0.64
        _DiamondStrength ("Screen-Space Diamond Skirt Strength", Range(0, 1)) = 0.86
        _DiamondBandTop ("Diamond Band Top (0..1)", Range(0.1, 0.9)) = 0.54
        _DiamondScale ("Diamond Density (per root-screen m)", Range(3, 18)) = 5.6
        _DotStrength ("Screen-Space 45deg Halftone Line Strength", Range(0, 1)) = 0.34
        _DotScale ("Halftone Line Density (per root-screen m)", Range(6, 36)) = 14.0

        [Header(Bubble Jelly MatCap and Glassy Rim)]
        _MatCapStrength ("Additive Bubble MatCap Strength", Range(0, 1.5)) = 0.78
        _MatCapColor ("MatCap Tint Color", Color) = (0.94, 0.98, 0.96, 1)
        _RimPower ("Fresnel Rim Power", Range(1.2, 6.0)) = 2.9
        _RimStrength ("Glassy Rim Strength", Range(0, 1.0)) = 0.42

        [Header(Flat Deeper Eye Mode)]
        _IsEye ("Part Mode (0=JellyBody 1=FlatDeeperEye)", Range(0, 1)) = 0.0
        _EyeColor ("Flat Deeper Eye Color (No Heavy Gradient)", Color) = (0.30, 0.72, 0.36, 1)
        _EyeRimColor ("Crisp Eye White Outline", Color) = (0.99, 1.00, 0.99, 1)
        _EyeMatCapStrength ("Eye Crisp MatCap Glint", Range(0, 1.2)) = 0.52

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
                float _DiamondScale;
                half _DotStrength;
                float _DotScale;
                half _MatCapStrength;
                half4 _MatCapColor;
                float _RimPower;
                half _RimStrength;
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
                float3 positionOS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float2 relScreenM : TEXCOORD3; // Root-anchored screen/view-space offset (meters, scale-normalized, ZERO camera/hop swim!)
                half   fogFactor  : TEXCOORD4;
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

                // Root-anchored View/Screen-Space coordinates:
                //   - Strictly screen-aligned (crisp graphic anime harlequin diamonds & 45-deg halftone lines, ZERO UV pinching!)
                //   - Subtracting object root's view-space center locks pattern 100% to the cat during camera pan, hop & patrol!
                //   - Dividing by object scale keeps Giant Boss (1.65x) pattern visually proportional to regular Cosmic Cats!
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

                // Multi-point Bubble-Jelly MatCap lookup (additive on black ground, matching BREAK_URP Metal_Matcap (3)!)
                float2 mcUV = saturate(nVS.xy * 0.485 + 0.5);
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
                half band = saturate(ndotl * 0.5h + 0.5h) * lerp(0.78h, 1.0h, (half)mainLight.shadowAttenuation);
                band = lerp(band, max(band, 0.84h), saturate((half)_Chu2uBattleLighting));
                if (_Chu2uPixelRampSteps > 1.5)
                {
                    float rInt = _Chu2uPixelRampSteps - 1.0;
                    band = round(band * rInt) / rInt;
                }

                float fres = 1.0 - saturate(dot(nWS, vWS));
                half3 shaded;

                if (_IsEye > 0.5h)
                {
                    // Clean FLAT deeper-toned alien eye (zero dark vertical gradient!) + crisp MatCap sparkle glint + thin white rim!
                    half3 eyeBase = _EyeColor.rgb * lerp(half3(0.93h, 0.95h, 0.98h), half3(1.03h, 1.02h, 1.01h), band);
                    // Focused MatCap glint (pow isolates crisp bubble sparkles without washing out flat deep eye color!)
                    half3 eyeGlint = pow(max(mc, 0.0001h), 1.75h) * _MatCapColor.rgb * _EyeMatCapStrength;
                    eyeBase += eyeGlint;
                    // Uniform crisp creamy-white outer contour rim (now unobstructed with 0.50 profile -> zero black internal circle!)
                    float eyeRim = smoothstep(0.56, 0.74, fres);
                    shaded = lerp(eyeBase, _EyeRimColor.rgb, eyeRim * 0.92h);
                }
                else
                {
                    // Luminous pastel jelly vertical gradient (creamy pale skirt -> bright fresh jelly dome!)
                    half3 body = lerp(_BottomColor.rgb, _MidColor.rgb, smoothstep(0.06, 0.44, h));
                    body = lerp(body, _TopColor.rgb, smoothstep(0.44, 0.88, h));

                    // Root-anchored screen-space coordinates!
                    float2 p = IN.relScreenM;

                    // 1. Crisp Root-Anchored Screen-Space Harlequin Diamond Skirt (exact graphic look of BREAK_URP 1.png, ZERO camera swim!)
                    if (_DiamondStrength > 0.01h)
                    {
                        float2 dp = p * _DiamondScale;
                        float diaMask = step(0.5, abs(frac(dp.x) - 0.5) + abs(frac(dp.y * 0.86) - 0.5));
                        // Covers lower belly & scalloped frill skirt cleanly, tapering smoothly into upper jelly dome
                        float bandMask = 1.0 - smoothstep(_DiamondBandTop * 0.58, _DiamondBandTop, h);
                        // Alternating vivid pastel jelly color vs crisp cream-white (high contrast, never white-on-white!)
                        half3 diaColored = lerp(_MidColor.rgb, _TopColor.rgb, 0.35h);
                        half3 diaAlt = lerp(diaColored, _DiamondColor.rgb, diaMask);
                        body = lerp(body, diaAlt, bandMask * _DiamondStrength);
                    }

                    // 2. Crisp Root-Anchored 45-Degree Diagonal Dotted-Dash Halftone Screen-Tone (delicate BREAK_URP 2.png look!)
                    if (_DotStrength > 0.01h)
                    {
                        float2 rotP = float2(p.x + p.y, p.y - p.x) * 0.70710678 * _DotScale;
                        // Delicate diagonal rows of pinpoint halftone dots
                        float rowDist = abs(frac(rotP.y) - 0.5);
                        float dashCell = frac(rotP.x * 1.45);
                        float isLine = 1.0 - smoothstep(0.06, 0.13, rowDist);
                        float isDot  = step(0.42, dashCell) * step(dashCell, 0.78);
                        float upperMask = smoothstep(0.32, 0.54, h) * (1.0 - smoothstep(0.93, 0.99, h));
                        body = lerp(body, half3(1.0h, 1.0h, 0.98h), isLine * isDot * upperMask * _DotStrength);
                    }

                    // Clean luminous pastel jelly shading (keeps shadow bright & gummy, never muddy grey!)
                    half3 lightCol = lerp(_ShadowTint.rgb * 0.90h, mainLight.color.rgb * 1.03h, band);
                    shaded = body * lightCol;

                    // Additive Multi-Point Bubble-Jelly MatCap (slightly attenuated on lowest frill so diamonds stay razor-crisp!)
                    half mcHeightMask = lerp(0.55h, 1.0h, smoothstep(0.12, 0.42, h));
                    shaded += mc * _MatCapColor.rgb * (_MatCapStrength * mcHeightMask);

                    // Crisp glassy Fresnel jelly rim (matches BREAK_URP _RimFresnelPower = 2.9!)
                    float rimMask = smoothstep(0.24, 0.44, pow(fres, _RimPower));
                    shaded = lerp(shaded, _RimColor.rgb, rimMask * _RimStrength);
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
                float _DiamondScale;
                half _DotStrength;
                float _DotScale;
                half _MatCapStrength;
                half4 _MatCapColor;
                float _RimPower;
                half _RimStrength;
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
