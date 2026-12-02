Shader "Chu2u/GradientSky"
{
    Properties
    {
        _TopColor ("Sky Top Color", Color) = (0.49, 0.78, 0.95, 1)
        _HorizonColor ("Horizon Color", Color) = (0.91, 0.96, 0.98, 1)
        _BottomColor ("Ground Color", Color) = (0.77, 0.83, 0.87, 1)
        _Exponent ("Horizon Curve", Range(0.2, 4.0)) = 1.25
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                half _Exponent;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir        : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dir = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half y = normalize(IN.dir).y;
                half up = pow(saturate(y), _Exponent);
                half down = pow(saturate(-y), _Exponent);
                half3 col = lerp(_HorizonColor.rgb, _TopColor.rgb, up);
                col = lerp(col, _BottomColor.rgb, down);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
