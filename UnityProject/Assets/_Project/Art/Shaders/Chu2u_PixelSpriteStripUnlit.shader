Shader "Chu2u/PixelSpriteStripUnlit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Sprite Strip (Cols x Rows)", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint Color", Color) = (0.76, 1.0, 0.80, 1.0)
        _Cols ("Frame Columns", Float) = 6
        _Rows ("Frame Rows", Float) = 1
        _FrameIndex ("Current Frame Index", Float) = 0
        _RowIndex ("Current Row Index (Top=0)", Float) = 0
        _AlphaCutoff ("Alpha Cutoff", Range(0.01, 0.99)) = 0.15
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "SpriteStripUnlit"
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

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Cols;
                float _Rows;
                float _FrameIndex;
                float _RowIndex;
                float _AlphaCutoff;
            CBUFFER_END

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };

            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.pos = TransformObjectToHClip(i.pos.xyz);
                o.uv = i.uv;
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float cols = max(1.0, _Cols);
                float rows = max(1.0, _Rows);
                float idx = floor(fmod(max(0.0, _FrameIndex) + 0.001, cols));
                float rowFromTop = clamp(floor(max(0.0, _RowIndex) + 0.001), 0.0, rows - 1.0);
                float rowBottom = (rows - 1.0) - rowFromTop;
                float2 uv = float2((idx + saturate(i.uv.x)) / cols, (rowBottom + saturate(i.uv.y)) / rows);
                half4 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
                clip(col.a - _AlphaCutoff);
                return col;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
