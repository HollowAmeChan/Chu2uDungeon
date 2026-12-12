Shader "Chu2u/PixelTranslucentVeil"
{
    Properties
    {
        [MainTexture] _BaseMap ("Veil RGBA Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Veil Tint", Color) = (1.0, 1.0, 1.0, 1.0)
        _AlphaScale ("Overall Alpha Scale", Range(0.10, 1.25)) = 1.00
        _FresnelColor ("Edge Rim Glow Color", Color) = (0.96, 0.98, 1.0, 1.0)
        _FresnelPower ("Fresnel Rim Power", Range(1.0, 6.0)) = 2.6
        _FresnelStrength ("Fresnel Rim Strength", Range(0.0, 0.85)) = 0.28
        _ShadowTint ("Shadow Tint", Color) = (0.76, 0.78, 0.90, 1.0)
        _AmbientLift ("Ambient Lift", Range(0.0, 0.65)) = 0.28
        _EmissionColor ("Subtle Emission", Color) = (0.04, 0.05, 0.08, 0.0)
        _WaveAmp ("12 FPS Chiffon Wind Ripple Amp", Range(0.0, 0.05)) = 0.0
        _WaveSpeed ("Wind Ripple Speed", Float) = 2.6
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        // Deliberately NO DepthNormals pass: per Pixel_Rendering_And_Outline_Architecture.md,
        // translucent veils & lantern glass must NOT write depth/normals so the screen-space
        // outline composite keeps them airy and luminous instead of boxing them in hard black ink!
        Pass
        {
            Name "TranslucentVeilForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _AlphaScale;
                half4 _FresnelColor;
                half _FresnelPower;
                half _FresnelStrength;
                half4 _ShadowTint;
                half _AmbientLift;
                half4 _EmissionColor;
                float _WaveAmp;
                float _WaveSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                float3 posOS = input.positionOS.xyz;
                // Subtle 12 FPS quantized chiffon wind wave strictly on veil skirt (uv.y < 0.78; VeilCap uv.y >= 0.80 stays locked!)
                if (_WaveAmp > 0.0001 && input.uv.y < 0.78)
                {
                    float t12 = floor(_Time.y * 12.0) / 12.0;
                    float weight = saturate((0.78 - input.uv.y) / 0.76);
                    weight = weight * weight;
                    float phase = t12 * _WaveSpeed + input.uv.x * 6.28318 + posOS.y * 4.5;
                    posOS.z -= sin(phase) * _WaveAmp * weight;
                    posOS.x += cos(phase * 0.75) * (_WaveAmp * 0.55) * weight;
                }
                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                o.positionCS = posInputs.positionCS;
                o.positionWS = posInputs.positionWS;
                o.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half4 Frag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half4 texSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = texSample.rgb * _BaseColor.rgb;

                half3 nWS = normalize(input.normalWS);
                if (!isFrontFace)
                {
                    nWS = -nWS;
                }
                half3 vWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                Light mainLight = GetMainLight();
                half ndl = dot(nWS, normalize(mainLight.direction));
                // Soft 2-band stepped pixel-toon wrap lighting so chiffon feels airy, never harsh
                half litBand = step(-0.18h, ndl);
                half3 shadeFactor = lerp(_ShadowTint.rgb, half3(1.0h, 1.0h, 1.0h), litBand);
                half3 lightColor = max(mainLight.color.rgb, half3(0.72h, 0.74h, 0.80h));

                // Luminous rim Fresnel makes sheer veil folds & glass silhouettes read cleanly at 53 px/m
                half ndv = saturate(abs(dot(nWS, vWS)));
                half fresnel = pow(1.0h - ndv, _FresnelPower);
                // Quantize Fresnel into 2 soft steps for cohesive pixel-art aesthetic
                half fresnelStep = step(0.32h, fresnel) * 0.55h + step(0.66h, fresnel) * 0.45h;

                half3 color = albedo * (shadeFactor * lightColor + _AmbientLift)
                            + _FresnelColor.rgb * (fresnelStep * _FresnelStrength)
                            + _EmissionColor.rgb;

                half alpha = saturate(texSample.a * _BaseColor.a * _AlphaScale + fresnelStep * _FresnelStrength * 0.45h);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
