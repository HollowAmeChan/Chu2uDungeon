Shader "Chu2u/CosmicJelly"
{
    Properties
    {
        [MainColor] _BaseColor ("Jelly Primary Color", Color) = (0.49, 0.91, 0.46, 1)
        _CoreColor ("Jelly Highlight Color", Color) = (0.82, 0.99, 0.80, 1)
        _RimColor ("Sticker Rim Color", Color) = (1, 1, 1, 1)
        _Alpha ("Base Opacity", Range(0.15, 1.0)) = 0.84
        _RimPower ("Rim Power", Range(1.0, 6.0)) = 2.6
        _RimStrength ("Rim Strength", Range(0.0, 2.0)) = 1.15
        _DiamondDensity ("Harlequin Diamond Density", Range(4.0, 32.0)) = 14.0
        _DiamondHeight ("Lower Skirt Diamond Band", Range(0.0, 1.0)) = 0.48
        _DotDensity ("Diagonal Dot Matrix Density", Range(8.0, 48.0)) = 24.0
        _DotStrength ("Dot Matrix Sheen", Range(0.0, 1.0)) = 0.35
        _GhostAmount ("Next-Wave Ghost Preview", Range(0.0, 1.0)) = 0.0
        _PulseSpeed ("Wave Pulse Speed", Range(0.0, 6.0)) = 2.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "CosmicJellyForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                half4 _RimColor;
                half _Alpha;
                half _RimPower;
                half _RimStrength;
                half _DiamondDensity;
                half _DiamondHeight;
                half _DotDensity;
                half _DotStrength;
                half _GhostAmount;
                half _PulseSpeed;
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
                float3 positionOS : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.uv = IN.uv;
                OUT.positionOS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                float3 normalWS = normalize(IN.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
                Light mainLight = GetMainLight();

                half ndotl = saturate(dot(normalWS, mainLight.direction) * 0.5h + 0.5h);
                half fresnel = pow(1.0h - saturate(dot(normalWS, viewDirWS)), _RimPower);
                half stickerRim = smoothstep(0.45h, 0.65h, fresnel);

                // Normalized height estimate (works nicely on unit spheres/UFO meshes centered around y in [-0.5..0.5] or [0..1])
                half h = saturate(IN.uv.y);

                // Harlequin diamond checkerboard around lower skirt (signature Cosmic Cat motif)
                float2 dCoord = float2(IN.uv.x * _DiamondDensity, IN.uv.y * _DiamondDensity);
                float2 rotD = float2(dCoord.x + dCoord.y, dCoord.x - dCoord.y);
                float2 cell = floor(rotD);
                half checker = fmod(abs(cell.x + cell.y), 2.0);
                half skirtMask = 1.0h - smoothstep(_DiamondHeight - 0.08h, _DiamondHeight + 0.08h, h);

                // Diagonal dotted sheen across upper dome
                float2 dotUv = float2(IN.uv.x * _DotDensity + IN.uv.y * _DotDensity * 0.5, IN.uv.y * _DotDensity);
                float2 dotFrac = frac(dotUv) - 0.5;
                half dotPattern = step(length(dotFrac), 0.16);
                half domeMask = smoothstep(_DiamondHeight - 0.1h, _DiamondHeight + 0.15h, h);

                // Compose vivid jelly albedo (rich base + bright top sheen + harlequin diamond lower skirt)
                half3 bodyCol = lerp(_BaseColor.rgb * 0.85h, _CoreColor.rgb, ndotl * 0.45h + h * 0.15h);
                bodyCol = lerp(bodyCol, _RimColor.rgb * 0.98h, checker * skirtMask * 0.48h);
                bodyCol += _RimColor.rgb * (dotPattern * domeMask * _DotStrength * 0.85h);

                // Specular candy-jelly spot
                float3 halfVec = normalize(mainLight.direction + viewDirWS);
                half spec = step(0.93h, saturate(dot(normalWS, halfVec)));
                bodyCol = lerp(bodyCol, _RimColor.rgb, spec * 0.85h);

                // Crisp sticker outer outline (white for live units, glowing violet-cyan for ghost waves)
                half3 rimCol = lerp(_RimColor.rgb, half3(0.55h, 0.82h, 1.0h), _GhostAmount);
                bodyCol = lerp(bodyCol, rimCol, stickerRim * saturate(_RimStrength));

                // Next-wave ghost preview modulation: distinct spectral violet-blue hologram with diamond grid
                half wavePulse = 0.82h + 0.18h * sin(_Time.y * _PulseSpeed + IN.positionWS.y * 6.0h);
                half ghostDiamond = lerp(0.42h, 1.0h, checker);
                half finalAlpha = lerp(_Alpha, _Alpha * 0.58h * ghostDiamond * wavePulse, _GhostAmount);
                finalAlpha = saturate(finalAlpha + stickerRim * 0.42h);

                half3 spectralBase = lerp(half3(0.32h, 0.44h, 0.88h), half3(0.62h, 0.88h, 1.0h), checker * 0.65h + stickerRim * 0.35h);
                half3 finalRgb = lerp(bodyCol, spectralBase, _GhostAmount * 0.85h);
                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }
}
