#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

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

float4 _Chu2uPlayerPos;
float4 _Chu2uCamPos;
float4 _Chu2uDitherParams;
float _Chu2uBattleLighting;

float _Chu2uPixelScreenOutlineActive;

void ApplyBayerDither4x4(float2 screenPosPx, half fade)
{
    if (fade >= 0.999h) return;
    if (fade <= 0.001h) clip(-1.0h);

    float2 p = floor(screenPosPx * (_Chu2uPixelScreenOutlineActive > 0.5 ? 1.0 : 0.5));
    float2 q = floor(frac(p * 0.25 + 0.001) * 4.0);
    float2 b0 = step(1.5, q);
    float2 b1 = step(0.5, frac(q * 0.5 + 0.001) * 2.0);
    float xor1 = abs(b1.x - b1.y);
    float xor0 = abs(b0.x - b0.y);
    half bayer = (xor1 * 8.0h + b1.y * 4.0h + xor0 * 2.0h + b0.y) / 16.0h;
    clip(fade - (bayer + 0.03125h));
}

half ComputeSphericalBayerFade(float3 posWS)
{
    if (_EnableSphereDither < 0.5h || _Chu2uDitherParams.w < 0.5) return 1.0h;
    float3 a = _Chu2uCamPos.xyz;
    float3 b = _Chu2uPlayerPos.xyz;
    float3 ab = b - a;
    float abLen = max(length(ab), 0.001);
    float3 abDir = ab / abLen;
    float tRay = dot(posWS - a, abDir) / abLen;
    half frontMask = smoothstep(0.992, 0.935, tRay) * smoothstep(0.03, 0.16, tRay);
    if (frontMask <= 0.001h) return 1.0h;
    float3 sphereCenter = b - abDir * 1.75;
    float sphereDist = length(posWS - sphereCenter);
    float3 closestOnRay = a + ab * saturate(tRay);
    float rayDist = length(posWS - closestOnRay);
    float dist = min(sphereDist, rayDist * 1.18);
    half radialFade = smoothstep(_Chu2uDitherParams.x, _Chu2uDitherParams.y, dist);
    return lerp(1.0h, max((half)_Chu2uDitherParams.z, radialFade), frontMask);
}
