Shader "Chu2u/PixelFacePlate"
{
    Properties
    {
        [MainTexture] _BaseMap ("Common Expression Atlas (4x4)", 2D) = "white" {}
        _UniqueMap ("Unique Expression Atlas (4x2)", 2D) = "black" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Cols ("Common Atlas Columns", Float) = 4
        _Rows ("Common Atlas Rows", Float) = 4
        _UniqueCols ("Unique Atlas Columns", Float) = 4
        _UniqueRows ("Unique Atlas Rows", Float) = 2
        _CommonCount ("Common Slot Count", Float) = 16
        _HasUniqueMap ("Has Unique Atlas (0/1)", Float) = 0
        _ExprIndex ("Expression Index (0..23)", Float) = 0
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

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_UniqueMap);
        SAMPLER(sampler_UniqueMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _UniqueMap_ST;
            half4 _BaseColor;
            float _Cols;
            float _Rows;
            float _UniqueCols;
            float _UniqueRows;
            float _CommonCount;
            float _HasUniqueMap;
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

        Varyings FaceVert(Attributes IN)
        {
            Varyings OUT;
            UNITY_SETUP_INSTANCE_ID(IN);
            UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
            OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
            OUT.localUv = IN.uv;
            return OUT;
        }

        float2 ComputeGridCellUV(float2 localUv, float localIdx, float cols, float rows)
        {
            float safeCols = max(1.0, cols);
            float safeRows = max(1.0, rows);
            float col = fmod(localIdx, safeCols);
            float rowFromTop = floor(localIdx / safeCols);
            // Unity textures have v=0 at bottom, while row 0 in our PNG is the top row!
            float rowBottom = (safeRows - 1.0) - rowFromTop;
            float2 cellSize = float2(1.0 / safeCols, 1.0 / safeRows);
            return (float2(col, rowBottom) + saturate(localUv)) * cellSize;
        }

        half4 SampleDualExpressionAtlas(float2 localUv)
        {
            float idx = floor(max(0.0, _ExprIndex) + 0.001);
            float commonCount = max(1.0, _CommonCount);
            if (idx < commonCount)
            {
                float2 atlasUv = ComputeGridCellUV(localUv, idx, _Cols, _Rows);
                return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, atlasUv) * _BaseColor;
            }
            clip(_HasUniqueMap - 0.5);
            float uniqueIdx = idx - commonCount;
            float2 uniqueUv = ComputeGridCellUV(localUv, uniqueIdx, _UniqueCols, _UniqueRows);
            return SAMPLE_TEXTURE2D(_UniqueMap, sampler_UniqueMap, uniqueUv) * _BaseColor;
        }
        ENDHLSL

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
            #pragma vertex FaceVert
            #pragma fragment frag
            #pragma multi_compile_instancing

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half4 col = SampleDualExpressionAtlas(IN.localUv);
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
            #pragma vertex FaceVert
            #pragma fragment frag
            #pragma multi_compile_instancing

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                // Strictly restrict over-hair priority to upper eyes & eyebrows (mouth & cheeks stay behind side hair!)
                clip(IN.localUv.y - _EyeMaskMinY);
                half4 col = SampleDualExpressionAtlas(IN.localUv);
                clip(col.a - _AlphaCutoff);
                col.a *= _OverHairAlpha;
                return col;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
