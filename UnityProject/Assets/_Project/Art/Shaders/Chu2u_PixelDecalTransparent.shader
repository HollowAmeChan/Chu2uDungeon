Shader "Chu2u/PixelDecalTransparent"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Visibility ("Visibility", Range(0,1)) = 1
        _EnableSphereDither ("Foreground Wall Fade", Range(0,1)) = 0
        _DitherFade ("Dither Fade", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "UnlitTransparent"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float4 _Chu2uPlayerPos;
            float4 _Chu2uCamPos;
            float4 _Chu2uDitherParams;
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Visibility;
                half _EnableSphereDither;
                half _DitherFade;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = p.positionCS;
                OUT.positionWS = p.positionWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                half fade = _DitherFade;
                if (_EnableSphereDither > 0.5h && _Chu2uDitherParams.w > 0.5)
                {
                    float3 a = _Chu2uCamPos.xyz;
                    float3 b = _Chu2uPlayerPos.xyz;
                    float3 ab = b - a;
                    float len = max(length(ab), 0.001);
                    float3 dir = ab / len;
                    float t = dot(IN.positionWS - a, dir) / len;
                    if (t > 0.05 && t < 0.996)
                    {
                        float3 center = b - dir * 1.15;
                        float3 rayPoint = a + ab * saturate(t);
                        float dist = min(length(IN.positionWS - center), length(IN.positionWS - rayPoint));
                        fade *= smoothstep(1.35, 3.10, dist);
                    }
                }
                if (fade < 0.999h)
                {
                    float2 p = floor(IN.positionCS.xy * 0.5);
                    float2 q = floor(frac(p * 0.25 + 0.001) * 4.0);
                    float2 b0 = step(1.5, q);
                    float2 b1 = step(0.5, frac(q * 0.5 + 0.001) * 2.0);
                    float value = (abs(b1.x-b1.y)*8.0 + b1.y*4.0 + abs(b0.x-b0.y)*2.0 + b0.y) / 16.0;
                    clip(fade - (value + 0.03125));
                }
                half4 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                half3 luma = dot(col.rgb, half3(0.299,0.587,0.114)).xxx;
                col.rgb = lerp(luma * 0.36h, col.rgb, saturate(_Visibility));
                return col;
            }
            ENDHLSL
        }
    }
}