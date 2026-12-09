Shader "Chu2u/PixelFacePlate"
{
    Properties
    {
        [MainTexture] _BaseMap ("Expression Atlas (4x2)", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Cols ("Atlas Columns", Float) = 4
        _Rows ("Atlas Rows", Float) = 2
        _ExprIndex ("Expression Index (0..7)", Float) = 0
        _EyeMaskMinY ("Eye-Over-Hair Local UV Min Y", Range(0.0, 1.0)) = 0.36
        _OverHairAlpha ("Eyes-Over-Hair Opacity", Range(0.0, 1.0)) = 0.94
        _AlphaCutoff ("Alpha Cutoff", Range(0.01, 0.99)) = 0.15
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent-20"
            "IgnoreProjector" = "True"
        }

        // Pass 1: Standard crisp pixel face (eyes + blush + mouth) rendered on skin surface (ZTest LEqual)
        Pass
        {
            Name "FaceBase"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Cols;
                float _Rows;
                float _ExprIndex;
                float _EyeMaskMinY;
                float _OverHairAlpha;
                float _AlphaCutoff;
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
                float2 localUv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.localUv = IN.uv;
                return OUT;
            }

            float2 ComputeAtlasUV(float2 localUv)
            {
                float cols = max(1.0, _Cols);
                float rows = max(1.0, _Rows);
                float idx = floor(max(0.0, _ExprIndex) + 0.001);
                float col = fmod(idx, cols);
                float rowFromTop = floor(idx / cols);
                // Unity textures have v=0 at bottom, while row 0 in our PNG is the top row!
                float rowBottom = (rows - 1.0) - rowFromTop;
                float2 cellSize = float2(1.0 / cols, 1.0 / rows);
                return (float2(col, rowBottom) + saturate(localUv)) * cellSize;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float2 atlasUv = ComputeAtlasUV(IN.localUv);
                half4 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, atlasUv) * _BaseColor;
                clip(col.a - _AlphaCutoff);
                return col;
            }
            ENDHLSL
        }

        // Pass 2: Anime Eyes-Through-Hair Priority Overlay!
        // Draws ONLY the upper eyes/eyebrows band (localUv.y >= _EyeMaskMinY) strictly where front Hair wrote Stencil Ref 4!
        // Cull Back ensures eyes NEVER bleed through the back of the head; Walls/Props clear Stencil to 0 so eyes NEVER bleed through walls!
        Pass
        {
            Name "EyesOverHair"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Back

            Stencil
            {
                Ref 4
                Comp Equal
                Pass Keep
            }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Cols;
                float _Rows;
                float _ExprIndex;
                float _EyeMaskMinY;
                float _OverHairAlpha;
                float _AlphaCutoff;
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
                float2 localUv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.localUv = IN.uv;
                return OUT;
            }

            float2 ComputeAtlasUV(float2 localUv)
            {
                float cols = max(1.0, _Cols);
                float rows = max(1.0, _Rows);
                float idx = floor(max(0.0, _ExprIndex) + 0.001);
                float col = fmod(idx, cols);
                float rowFromTop = floor(idx / cols);
                float rowBottom = (rows - 1.0) - rowFromTop;
                float2 cellSize = float2(1.0 / cols, 1.0 / rows);
                return (float2(col, rowBottom) + saturate(localUv)) * cellSize;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                // Strictly restrict over-hair priority to upper eyes & eyebrows (mouth & cheeks stay behind side hair!)
                clip(IN.localUv.y - _EyeMaskMinY);
                float2 atlasUv = ComputeAtlasUV(IN.localUv);
                half4 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, atlasUv) * _BaseColor;
                clip(col.a - _AlphaCutoff);
                col.a *= _OverHairAlpha;
                return col;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
