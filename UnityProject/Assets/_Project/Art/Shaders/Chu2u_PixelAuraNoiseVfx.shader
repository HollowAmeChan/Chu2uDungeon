Shader "Chu2u/PixelAuraNoiseVfx"
{
    Properties
    {
        [MainTexture] _BaseMap ("Unused Fallback Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Global Tint", Color) = (1.0, 1.0, 1.0, 1.0)
        _Cols ("Frame Columns", Float) = 6
        _Rows ("Frame Rows", Float) = 3
        _FrameIndex ("Current Frame Index", Float) = 0
        _RowIndex ("Mode Row (0=LvUp Pillars, 1=Blue Flame, 2=Red Flame)", Float) = 0
        _AnimTick ("12 FPS Discrete Tick", Float) = 0
        _PixelGridU ("Cylinder Pixel Width", Float) = 96
        _PixelGridV ("Cylinder Pixel Height", Float) = 72
        _PillarAlpha ("LevelUp Pillar Max Alpha", Range(0.05, 0.95)) = 0.62
        _FlameAlpha ("SkillCast Flame Max Alpha", Range(0.05, 0.95)) = 0.64
        _FrontAlphaScale ("Front Wall Alpha Multiplier", Range(0.25, 1.0)) = 0.72
        _GlowLift ("Luminous Additive Lift", Range(0.0, 0.85)) = 0.22
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+12"
            "IgnoreProjector" = "True"
        }

        HLSLINCLUDE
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
            float _PillarAlpha;
            float _FlameAlpha;
            float _FrontAlphaScale;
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

        // WebGL2-safe trig-free hash (zero precision drift across DirectX / Metal / ANGLE GLES3)
        float Hash12(float2 p)
        {
            float3 p3 = frac(float3(p.xyx) * 0.1031);
            p3 += dot(p3, p3.yzx + 33.33);
            return frac((p3.x + p3.y) * p3.z);
        }

        // Seamless horizontally periodic value noise on cylinder [0..periodX)
        float PeriodicNoise(float2 uv, float periodX)
        {
            float2 cell = floor(uv);
            float2 f = frac(uv);
            float2 u = f * f * (3.0 - 2.0 * f);

            float x0 = fmod(fmod(cell.x, periodX) + periodX, periodX);
            float x1 = fmod(x0 + 1.0, periodX);
            float y0 = cell.y;
            float y1 = cell.y + 1.0;

            float a = Hash12(float2(x0, y0));
            float b = Hash12(float2(x1, y0));
            float c = Hash12(float2(x0, y1));
            float d = Hash12(float2(x1, y1));

            return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
        }

        float PeriodicFbm(float uNorm, float yCoord, float basePeriod)
        {
            float n = 0.0;
            n += 0.54 * PeriodicNoise(float2(uNorm * basePeriod, yCoord), basePeriod);
            n += 0.30 * PeriodicNoise(float2(uNorm * basePeriod * 2.0 + 1.7, yCoord * 2.05 - 0.8), basePeriod * 2.0);
            n += 0.16 * PeriodicNoise(float2(uNorm * basePeriod * 4.0 - 0.9, yCoord * 4.10 + 1.3), basePeriod * 4.0);
            return n;
        }

        float WrappedDist(float a, float b)
        {
            float d = abs(a - b);
            return min(d, 1.0 - d);
        }

        // Row 0: LevelUp — 9 asymmetrically staggered translucent golden light pillars (varied heights, widths & shimmering ascent!)
        half4 EvalLevelUpPillars(float2 puv, float phase, float tick, float wallScale)
        {
            // Asymmetric staggered pillar layout: (angleU, halfWidth, maxHeight, phaseOffset)
            // Carefully angled around the 360-deg ring so tall / mid / short shafts never overlap from front 26-34 deg view!
            static const float4 PILLARS[9] = {
                float4(0.055, 0.044, 0.98, 0.00), // Tall hero #1 (front-left)
                float4(0.165, 0.026, 0.34, 0.20), // Short ribbon #1
                float4(0.255, 0.036, 0.64, 0.08), // Mid shaft #1 (left flank)
                float4(0.365, 0.025, 0.28, 0.28), // Short ribbon #2
                float4(0.470, 0.048, 0.94, 0.04), // Tall hero #2 (back-left)
                float4(0.590, 0.034, 0.56, 0.14), // Mid shaft #2 (back-right)
                float4(0.715, 0.046, 0.88, 0.06), // Tall hero #3 (right flank)
                float4(0.825, 0.027, 0.36, 0.24), // Short ribbon #3
                float4(0.925, 0.036, 0.60, 0.10)  // Mid shaft #3 (front-right)
            };

            float accumBody = 0.0;
            float accumCore = 0.0;
            float moteAccum = 0.0;

            // Stay luminous across the full jump + celebratory hold, gently easing only at the very start/end
            float lifeFade = smoothstep(0.0, 0.14, phase + 0.14) * lerp(1.0, 0.72, smoothstep(0.88, 1.0, phase));
            float shimmerScroll = tick * 0.52;

            // Soft translucent golden mist ring rooted right at the ground magic circle (0..18% height)
            float baseVeilNoise = PeriodicNoise(float2(puv.x * 12.0, puv.y * 4.5 - shimmerScroll * 0.5), 12.0);
            float baseVeil = smoothstep(0.20, 0.0, puv.y) * smoothstep(0.0, 0.035, puv.y) * (0.34 + 0.18 * baseVeilNoise) * lifeFade;

            [unroll]
            for (int i = 0; i < 9; i++)
            {
                float4 cfg = PILLARS[i];
                float uCenter = cfg.x;
                float hw = cfg.y;
                float peakH = cfg.z;
                float delay = cfg.w;

                // Staggered rise + 12 FPS gentle living height breath so tall/mid/short rhythms pop unmistakably!
                float rise = smoothstep(0.0, 0.48, saturate((phase + 0.22 - delay * 0.45) / max(0.35, 1.0 - delay * 0.35)));
                float wavePulse = 0.90 + 0.10 * sin(tick * 0.58 + i * 2.1);
                float yBot = saturate(smoothstep(0.72, 1.0, phase) * 0.10 * (1.2 - peakH * 0.4));
                float yTop = min(0.99, yBot + peakH * (0.52 + 0.48 * rise) * wavePulse);

                float dx = WrappedDist(puv.x, uCenter);
                if (dx < hw * 1.15 && puv.y >= yBot && puv.y <= yTop)
                {
                    float nx = dx / hw;
                    // Crisp soft-edged translucent ribbon (single smoothstep falloff — NO double-squaring attenuation!)
                    float radialBody = smoothstep(1.12, 0.18, nx);
                    float radialCore = smoothstep(0.48, 0.0, nx);

                    float vSpan = max(0.06, yTop - yBot);
                    float tV = saturate((puv.y - yBot) / vSpan);
                    // Hold rich translucent brightness across lower 55% of beam, then dissolve smoothly upward into air!
                    float vFade = smoothstep(0.0, 0.08, tV) * smoothstep(1.0, 0.36, tV);

                    // Flowing upward noise highlights inside the light column (brightens color rather than crushing alpha!)
                    float streamN = PeriodicNoise(float2(puv.x * 20.0 + i * 3.1, puv.y * 5.0 - shimmerScroll), 20.0);
                    float bodyVal = radialBody * vFade * (0.84 + 0.16 * streamN) * lifeFade;
                    float coreVal = radialCore * vFade * (0.78 + 0.28 * streamN) * lifeFade;

                    accumBody = max(accumBody, bodyVal);
                    accumCore = max(accumCore, coreVal);
                }

                // Crisp ascending golden pixel sparkles dancing above each staggered pillar tip
                float moteU = frac(uCenter + ((i % 2 == 0) ? 0.026 : -0.026));
                float moteY = frac(0.22 + delay * 1.2 + tick * 0.068 + i * 0.19) * min(0.98, peakH + 0.12);
                float mdx = WrappedDist(puv.x, moteU) * _PixelGridU;
                float mdy = abs(puv.y - moteY) * _PixelGridV;
                if (mdx + mdy < 1.65)
                {
                    moteAccum = max(moteAccum, lifeFade * smoothstep(0.98, 0.10, moteY));
                }
            }

            // 5-band pixel-art stepped translucency preserving real alpha (0.24..0.54!)
            float rawBody = max(accumBody, baseVeil);
            float bodyBand = floor(rawBody * 5.0 + 0.35) / 5.0;
            float coreBand = floor(accumCore * 4.0 + 0.30) / 4.0;

            // Rich sunlit amber-gold rim -> luminous warm gold body -> creamy bright white-gold inner core
            half3 goldOuter = half3(1.00, 0.66, 0.08);
            half3 goldMid   = half3(1.00, 0.90, 0.28);
            half3 goldCore  = half3(1.00, 1.00, 0.86);
            half3 col = lerp(goldOuter, goldMid, smoothstep(0.15, 0.65, bodyBand));
            col = lerp(col, goldCore, saturate(coreBand * 1.05 + moteAccum));

            // True glowing translucent range: ~0.28..0.62 on back wall, ~0.20..0.45 on front wall!
            float alpha = saturate(max(bodyBand * _PillarAlpha, coreBand * (_PillarAlpha * 1.08)));
            alpha = max(alpha, moteAccum * (_PillarAlpha * 1.35)) * wallScale;
            if (alpha < 0.04) discard;

            float coreLift = 1.0 + _GlowLift * (0.45 + 0.85 * saturate(coreBand + moteAccum));
            half3 premul = col * (alpha * coreLift);
            return half4(premul * _BaseColor.rgb, alpha * _BaseColor.a);
        }

        // Rows 1 & 2: SkillCast — Vivid semi-transparent organic swirling pixel FBM noise flame ring (12 FPS lockstep!)
        half4 EvalNoiseFlames(float2 puv, float phase, float tick, float isRed, float wallScale)
        {
            // Dynamic vertical reach: swells from ground (frames 0..1) -> billowing flames (frames 2..3) -> ember dissolve (frames 4..5)
            float reach = lerp(0.46, 0.82, sin(saturate(phase * 1.10) * 3.14159));
            float tailDissolve = smoothstep(0.64, 1.0, phase);
            float baseLift = tailDissolve * 0.22;

            float scrollY = tick * 0.40;
            float swirlU = tick * 0.020 * (isRed > 0.5 ? 1.0 : -1.0);

            // Organic domain warp so flame tongues dance & curl seamlessly around the 360-deg ring
            float warp = (PeriodicNoise(float2(puv.x * 6.0 + swirlU * 6.0, puv.y * 2.4 - scrollY * 0.65), 6.0) - 0.5) * 0.085;
            float uWarped = frac(puv.x + warp + swirlU);

            // Slightly vertically stretched FBM produces sharper, more flame-like upward licking silhouettes!
            float fbm = PeriodicFbm(uWarped, puv.y * 3.3 - scrollY, 8.0);
            float fineSparks = PeriodicNoise(float2(frac(puv.x - swirlU * 1.6) * 28.0, puv.y * 11.0 - scrollY * 1.65), 28.0);

            float yRel = (puv.y - baseLift) / max(0.20, reach);
            float floorSoft = smoothstep(0.0, 0.12, puv.y - baseLift * 0.5);
            float heightFalloff = saturate(1.0 - yRel);

            // Erode flame field with FBM so upper crests break into jagged organic pixel tongues!
            float flameField = fbm * (0.42 + 0.92 * heightFalloff) * floorSoft - (yRel * 0.38 + tailDissolve * 0.22);
            float flameDensity = saturate(flameField * 2.45);

            // 4 crisp stylized pixel-art flame tiers
            float band = floor(flameDensity * 4.0) / 4.0;

            // Crackling detached embers rising above the flame tips
            float emberZone = smoothstep(0.26, 0.60, yRel) * smoothstep(1.24, 0.72, yRel);
            float ember = step(0.875, fineSparks) * emberZone * (1.0 - tailDissolve * 0.40);

            // Vivid high-chroma elemental palettes that stay rich even over bright Lab checker tiles!
            half3 cOuter = isRed > 0.5 ? half3(0.88, 0.10, 0.14) : half3(0.10, 0.36, 0.98);
            half3 cMid   = isRed > 0.5 ? half3(1.00, 0.40, 0.10) : half3(0.20, 0.80, 1.00);
            half3 cCore  = isRed > 0.5 ? half3(1.00, 0.90, 0.46) : half3(0.80, 0.98, 1.00);

            half3 col = lerp(cOuter, cMid, smoothstep(0.18, 0.55, band));
            col = lerp(col, cCore, smoothstep(0.62, 0.96, band));
            col = lerp(col, cCore, ember);

            // Semi-transparent wisps (outer ~0.24, mid ~0.46, core ~0.62) — character remains crisp inside!
            float lifeAlpha = lerp(1.0, 0.44, tailDissolve);
            float alpha = max(band * _FlameAlpha * lifeAlpha, ember * _FlameAlpha * 0.95) * wallScale;
            if (alpha < 0.03) discard;

            // Only boost core brightness slightly so saturated outer crimson/cobalt doesn't wash pale!
            float coreBoost = 1.0 + _GlowLift * smoothstep(0.45, 1.0, band + ember);
            half3 premul = col * (alpha * coreBoost);
            return half4(premul * _BaseColor.rgb, alpha * _BaseColor.a);
        }

        half4 EvalAura(Varyings input, float wallScale)
        {
            UNITY_SETUP_INSTANCE_ID(input);
            float2 grid = max(float2(16.0, 16.0), float2(_PixelGridU, _PixelGridV));
            float2 puv = (floor(saturate(input.uv) * grid) + 0.5) / grid;

            float cols = max(1.0, _Cols);
            float phase = saturate(_FrameIndex / max(1.0, cols - 1.0));
            float tick = floor(_AnimTick + 0.001);
            float row = floor(max(0.0, _RowIndex) + 0.001);

            if (row < 0.5)
                return EvalLevelUpPillars(puv, phase, tick, wallScale);
            else
                return EvalNoiseFlames(puv, phase, tick, row > 1.5 ? 1.0 : 0.0, wallScale);
        }
        ENDHLSL

        // Pass 1: Back inside wall of aura cylinder (renders cleanly BEHIND character & front wall)
        Pass
        {
            Name "AuraBackWall"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Front

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment FragBack
            #pragma multi_compile_instancing

            half4 FragBack(Varyings input) : SV_Target
            {
                return EvalAura(input, 1.0);
            }
            ENDHLSL
        }

        // Pass 2: Front outside wall of aura cylinder (renders semi-transparently OVER character & back wall)
        Pass
        {
            Name "AuraFrontWall"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment FragFront
            #pragma multi_compile_instancing

            half4 FragFront(Varyings input) : SV_Target
            {
                return EvalAura(input, _FrontAlphaScale);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
