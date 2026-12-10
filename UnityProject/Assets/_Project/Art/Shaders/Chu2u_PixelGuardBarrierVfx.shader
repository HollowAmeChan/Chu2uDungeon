Shader "Chu2u/PixelGuardBarrierVfx"
{
    Properties
    {
        [MainTexture] _BaseMap ("Unused Fallback Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Barrier Tint", Color) = (1.0, 1.0, 1.0, 1.0)
        _Cols ("Frame Columns", Float) = 4
        _Rows ("Frame Rows", Float) = 1
        _FrameIndex ("Current Frame Index", Float) = 0
        _RowIndex ("Palette Mode Row", Float) = 0
        _AnimTick ("12 FPS Discrete Tick", Float) = 0
        _PixelGridU ("Shield Pixel Width", Float) = 42
        _PixelGridV ("Shield Pixel Height", Float) = 44
        _FillAlpha ("Interior Translucent Alpha", Range(0.05, 0.70)) = 0.28
        _RimAlpha ("Perimeter Energy Rim Alpha", Range(0.25, 0.98)) = 0.84
        _HexAlpha ("Hex Grid Energy Alpha", Range(0.05, 0.85)) = 0.48
        _GlowLift ("Luminous Rim Lift", Range(0.0, 0.85)) = 0.30
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+14"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "GuardForceField"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Cols;
                float _Rows;
                float _FrameIndex;
                float _RowIndex;
                float _AnimTick;
                float _PixelGridU;
                float _PixelGridV;
                float _FillAlpha;
                float _RimAlpha;
                float _HexAlpha;
                float _GlowLift;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                return o;
            }

            // Rounded hexagonal shield SDF in [-1..+1] UV coordinates (point-top sleek digital energy barrier!)
            float SdHexShield(float2 p, float r)
            {
                float2 q = abs(p);
                // Slightly taller sleek octagon/hex crest shape so it reads unmistakably as a defensive energy shield!
                float dOct = max(q.x * 1.04, max(q.y * 0.96, (q.x * 0.72 + q.y * 0.70)));
                return dOct - r;
            }

            // Clean tiled hexagonal honeycomb distance (0 on cell border, >0 inside cell)
            float HexEdgeMask(float2 uv, float scale)
            {
                float2 p = uv * scale;
                float2 r = float2(1.0, 1.7320508);
                float2 h = r * 0.5;
                float2 a = fmod(p, r) - h;
                float2 b = fmod(p - h, r) - h;
                float2 gv = dot(a, a) < dot(b, b) ? a : b;
                float2 q = abs(gv);
                float edgeDist = 0.5 - max(dot(q, normalize(float2(1.0, 1.7320508))), q.x);
                return smoothstep(0.11, 0.025, edgeDist);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                // Strict pixel-art texel grid quantization (crisp 53 px/m pixel barrier!)
                float2 grid = max(float2(16.0, 16.0), float2(_PixelGridU, _PixelGridV));
                float2 puv = (floor(saturate(input.uv) * grid) + 0.5) / grid;

                float2 centered = (puv - 0.5) * 2.0;
                float tick = floor(_AnimTick + 0.001);
                float frame = floor(max(0.0, _FrameIndex) + 0.001);

                // Subtle 12 FPS breathing pulse on barrier radius (deploy expansion on frame 0 -> rhythmic hum!)
                float breath = 0.87 + 0.03 * sin(tick * 0.78);
                float d = SdHexShield(centered, breath);
                if (d > 0.045) discard;

                // 1. Crisp luminous outer perimeter rim + inner double tech frame
                float outerRim = smoothstep(0.045, -0.015, d) * smoothstep(-0.145, -0.045, d);
                float innerFrame = smoothstep(0.045, 0.0, abs(d + 0.19));
                float insideMask = smoothstep(0.01, -0.035, d);

                // 2. Digital Space honeycomb hex grid scrolling gently upward at 12 FPS
                float2 hexUv = puv + float2(0.0, -tick * 0.018);
                float hexLines = HexEdgeMask(hexUv + float2(12.0, 12.0), 6.2) * insideMask;

                // 3. Diagonal 12 FPS energy scan glint sweeping across the shield surface
                float sweepPos = frac(tick * 0.075) * 2.4 - 1.2;
                float diagCoord = centered.x * 0.65 + centered.y * 0.75;
                float glint = smoothstep(0.26, 0.0, abs(diagCoord - sweepPos)) * insideMask;

                // 4. Center diamond emblem / energy focus right in front of the braced hands
                float centerDist = abs(centered.x) + abs(centered.y);
                float centerCrest = smoothstep(0.055, 0.0, abs(centerDist - (0.30 + 0.025 * sin(tick * 0.78)))) * insideMask;
                float centerGlow = smoothstep(0.45, 0.0, length(centered)) * insideMask;

                // 5. Crisp 4-band pixel-art energy palette (Digital Space cyan-azure -> luminous aqua -> white-cyan highlight)
                half3 colDeep  = half3(0.14, 0.56, 0.96);
                half3 colMid   = half3(0.32, 0.86, 1.00);
                half3 colCore  = half3(0.86, 0.99, 1.00);

                float energy = saturate(
                    insideMask * 0.30 +
                    hexLines * 0.38 +
                    innerFrame * 0.40 +
                    centerCrest * 0.55 +
                    glint * 0.45 +
                    centerGlow * 0.25 +
                    outerRim * 0.95);
                float band = floor(energy * 4.0 + 0.25) / 4.0;

                half3 col = lerp(colDeep, colMid, smoothstep(0.20, 0.62, band));
                col = lerp(col, colCore, saturate(outerRim * 0.85 + glint * 0.55 + centerCrest * 0.70));

                // Translucent interior so character behind barrier remains 100% readable, with crisp bright perimeter!
                float alpha = insideMask * _FillAlpha;
                alpha = max(alpha, hexLines * _HexAlpha);
                alpha = max(alpha, (innerFrame * 0.72 + centerCrest * 0.80 + glint * 0.55) * _HexAlpha * 1.15);
                alpha = max(alpha, outerRim * _RimAlpha);
                alpha = saturate(alpha);
                if (alpha < 0.04) discard;

                float lift = 1.0 + _GlowLift * saturate(outerRim + centerCrest * 0.7 + glint * 0.6);
                half3 premul = col * (alpha * lift);
                return half4(premul * _BaseColor.rgb, alpha * _BaseColor.a);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
