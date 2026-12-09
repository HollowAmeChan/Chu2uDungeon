#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

#include "Chu2u_SphereDither.hlsl"

TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half _Cutoff;
    half _AlphaCutoff;
    half4 _ShadowTint;
    half _ShadowThreshold;
    half _ShadowFeather;
    half _AmbientStrength;
    half4 _EmissionColor;
    half _WindSway;
    half _WindSpeed;
    half _Visibility;
    half _UnseenBrightness;
    half _UnseenDesaturate;
    half4 _UnseenTint;
    half _DitherFade;
    half _EnableSphereDither;
CBUFFER_END

half MaterialSphereFade(float3 posWS)
{
    return _EnableSphereDither > 0.5h ? ComputeSphericalBayerFade(posWS) : 1.0h;
}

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
    half   fogFactor  : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings vert(Attributes IN)
{
    Varyings OUT;
    UNITY_SETUP_INSTANCE_ID(IN);
    UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

    float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
    // Gentle Minecraft-style breeze sway weighted by UV.y so anchored roots stay planted!
    if (_WindSway > 0.0001h)
    {
        float phase = _Time.y * _WindSpeed + posWS.x * 1.3 + posWS.z * 0.9;
        float sway = sin(phase) * _WindSway * saturate(IN.uv.y);
        posWS.x += sway;
        posWS.z += sway * 0.6;
    }

    OUT.positionWS = posWS;
    OUT.positionCS = TransformWorldToHClip(posWS);
    // Bias cutout normals slightly upward so crossed foliage cards look softly unified under sun!
    float3 rawN = normalize(TransformObjectToWorldNormal(IN.normalOS));
    OUT.normalWS = normalize(lerp(rawN, float3(0, 1, 0), 0.55));
    OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
    OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
    return OUT;
}

float _Chu2uBattleLighting;
