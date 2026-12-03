Shader "Chu2u/HdrAtmosphereSkybox"
{
    Properties
    {
        [Header(HDR Mood Control)]
        _Exposure ("HDR Exposure", Range(0.2, 4.0)) = 1.15
        [HDR] _ZenithColor ("Zenith Sky Color (HDR)", Color) = (0.09, 0.13, 0.28, 1)
        [HDR] _HorizonColor ("Horizon Atmospheric Glow (HDR)", Color) = (0.28, 0.44, 0.62, 1)
        [HDR] _NadirColor ("Deep Abyss Color (HDR)", Color) = (0.05, 0.07, 0.13, 1)
        [HDR] _NebulaTint ("Cyber Nebula Accent (HDR)", Color) = (0.20, 0.56, 0.52, 1)
        _HorizonPower ("Horizon Falloff Sharpness", Range(0.5, 8.0)) = 2.6

        [Header(Celestial Sun and Pixel Starfield)]
        _SunDirection ("Sun / Beacon Direction", Vector) = (0.42, 0.48, 0.77, 0)
        [HDR] _SunGlowColor ("Sun Halo Color (HDR)", Color) = (0.95, 0.96, 0.64, 1)
        _SunHaloPower ("Sun Halo Focus", Range(4.0, 64.0)) = 18.0
        _StarIntensity ("Starfield Twinkle Intensity", Range(0.0, 2.0)) = 0.75

        [Header(Optional Custom Equirectangular HDRI Panorama)]
        _UsePanorama ("Blend Custom HDRI Panorama (0=Procedural 1=HDRI)", Range(0.0, 1.0)) = 0.0
        [NoScaleOffset] _PanoramaTex ("Custom HDRI Panorama (LatLong)", 2D) = "black" {}
        _PanoramaRotation ("Panorama Rotation Degrees", Range(0.0, 360.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            Name "HdrAtmosphereSky"
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_PanoramaTex);
            SAMPLER(sampler_PanoramaTex);

            CBUFFER_START(UnityPerMaterial)
                half _Exposure;
                half4 _ZenithColor;
                half4 _HorizonColor;
                half4 _NadirColor;
                half4 _NebulaTint;
                half _HorizonPower;
                float4 _SunDirection;
                half4 _SunGlowColor;
                half _SunHaloPower;
                half _StarIntensity;
                half _UsePanorama;
                half _PanoramaRotation;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDirWS  : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.viewDirWS = IN.positionOS.xyz;
                return OUT;
            }

            half Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.viewDirWS);
                half y = (half)dir.y;

                // 1. Procedural HDR Atmospheric Gradient (Nadir -> Horizon Glow -> Zenith Dome)
                half upperT = pow(saturate(y), 1.0h / max(0.25h, _HorizonPower * 0.5h));
                half lowerT = pow(saturate(-y), 0.75h);
                half3 sky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, upperT);
                sky = lerp(sky, _NadirColor.rgb, lowerT);

                // Soft glowing atmospheric horizon band (wraps cleanly around the distant dungeon abyss!)
                half horizonBand = pow(1.0h - abs(y), _HorizonPower);
                sky += _HorizonColor.rgb * (horizonBand * 0.32h);

                // Subtle swirling cyan-mint cyber-nebula ribbons across the outer atmosphere
                float angle = atan2(dir.z, dir.x);
                half nebulaWave = (half)(sin(angle * 2.0 + dir.y * 4.5) * 0.5 + 0.5);
                half nebulaMask = (half)(sin(angle * 3.0 - dir.y * 2.5 + 1.2) * 0.5 + 0.5);
                sky += _NebulaTint.rgb * (nebulaWave * nebulaMask * 0.24h * (1.0h - lowerT * 0.55h));

                // Soft HDR celestial glow
                float3 sunDir = normalize(_SunDirection.xyz + float3(0.0001, 0.0001, 0.0001));
                half sunDot = saturate((half)dot(dir, sunDir));
                sky += _SunGlowColor.rgb * pow(sunDot, _SunHaloPower) * 0.55h;

                // Crisp quantized pixel-art stars across the upper & far-horizon sky dome
                if (_StarIntensity > 0.001h)
                {
                    float2 starUv = float2(angle * 0.31830988, dir.y) * float2(52.0, 26.0);
                    float2 starCell = floor(starUv);
                    half rnd = Hash21(starCell);
                    half starMask = step(0.986h, rnd);
                    half twinkle = 0.65h + 0.35h * sin(_Time.y * 2.4h + rnd * 62.8h);
                    half elevMask = smoothstep(-0.45h, 0.15h, y);
                    sky += lerp(half3(0.76h, 0.90h, 1.0h), _SunGlowColor.rgb, frac(rnd * 17.3h)) * (starMask * twinkle * elevMask * _StarIntensity);
                }

                // 2. Optional Custom Lat-Long HDRI Panorama Texture Blend (drop any .hdr/.exr right in!)
                if (_UsePanorama > 0.001h)
                {
                    float rotRad = _PanoramaRotation * 0.0174532925;
                    float u = frac((angle + rotRad) / (2.0 * 3.14159265) + 0.5);
                    float v = asin(clamp(dir.y, -1.0, 1.0)) / 3.14159265 + 0.5;
                    half3 pano = SAMPLE_TEXTURE2D(_PanoramaTex, sampler_PanoramaTex, float2(u, v)).rgb;
                    sky = lerp(sky, pano, saturate(_UsePanorama));
                }

                return half4(sky * _Exposure, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
