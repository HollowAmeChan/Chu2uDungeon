Shader "Chu2u/CosmicCatPixelLab"
{
    Properties
    {
        _CheckerDensity ("Reference checker cells per metre",Float)=0
        [MainTexture] _BaseMap ("Cat atlas",2D)="white"{}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Name "Jelly" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Chu2u_ShadowGrid.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float _CheckerDensity;
            float _Chu2uPixelRampSteps, _Chu2uShadowSteps;
            struct Mesh { float4 pos:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct Varyings { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
            Varyings Vert(Mesh v)
            {
                Varyings o; o.world=TransformObjectToWorld(v.pos.xyz); o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(v.normal); o.uv=v.uv; return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float3 n=normalize(i.n), v=GetWorldSpaceNormalizeViewDir(i.world);
                Light sun=GetMainLight(SnapShadowCoord(i.world));
                float shadow=sun.shadowAttenuation;
                if (_Chu2uShadowSteps>1) shadow=round(shadow*(_Chu2uShadowSteps-1))/(_Chu2uShadowSteps-1);
                float band=saturate(.42+.58*dot(n,sun.direction))*lerp(.65,1.,shadow);
                if (_Chu2uPixelRampSteps>1.5) band=round(band*(_Chu2uPixelRampSteps-1))/(_Chu2uPixelRampSteps-1);
                half3 baseColor=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                if (_CheckerDensity > 0)
                {
                    float2 cell=floor(i.world.xz*_CheckerDensity);
                    baseColor=lerp(half3(.12,.15,.18),half3(.82,.86,.86),frac((cell.x+cell.y)*.5)*2);
                }
                float rim=pow(1-saturate(dot(n,v)),3);
                float gloss=smoothstep(.93,.97,dot(n,SafeNormalize(v+sun.direction)));
                return half4(baseColor*lerp(half3(.52,.49,.70),half3(1.10,1.04,.97),band)+.23*rim+.25*gloss,1);
            }
            ENDHLSL
        }
        UsePass "Chu2u/PixelToonLit/ShadowCaster"
        UsePass "Chu2u/PixelToonLit/DepthOnly"
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
