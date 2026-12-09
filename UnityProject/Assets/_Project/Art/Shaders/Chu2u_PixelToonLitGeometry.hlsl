#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);
TEXTURE2D(_MacroMap);
SAMPLER(sampler_MacroMap);

#include "Chu2u_SphereDither.hlsl"
float _Chu2uBattleLighting; // 0=Exploration, 1=Uniform bright battle arena lighting

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half4 _ShadowTint;
    half _ShadowThreshold;
    half _ShadowFeather;
    half _AmbientStrength;
    half4 _RimColor;
    half _RimPower;
    half4 _EmissionColor;
    half _PatternType;
    half _PatternScale;
    half _PatternStrength;
    half _UseWorldPixelUV;
    half _WorldTileScale;
    float4 _WorldUVOffset;
    float4 _ScrollSpeed;
    half _MacroTileScale;
    half _MacroStrength;
    half4 _MacroTint;
    half _OutlineWidth;
    half4 _OutlineColor;
    half _Visibility;
    half _UnseenBrightness;
    half _UnseenDesaturate;
    half4 _UnseenTint;
    half _DitherFade;
    half _EnableSphereDither;
    half _InternalOutlineMask;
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
    float4 positionCS  : SV_POSITION;
    float2 uv          : TEXCOORD0;
    float3 positionWS  : TEXCOORD1;
    float3 normalWS    : TEXCOORD2;
    half   fogFactor   : TEXCOORD3;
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
    OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
    OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
    return OUT;
}
