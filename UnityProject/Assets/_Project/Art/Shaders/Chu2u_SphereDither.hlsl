#ifndef CHU2U_SPHERE_DITHER_INCLUDED
#define CHU2U_SPHERE_DITHER_INCLUDED

#define CHU2U_MAX_CUTAWAY_TARGETS 16

float4 _Chu2uPlayerPos;
float4 _Chu2uCamForward;
float4 _Chu2uDitherParams;
float4 _Chu2uCutawayTargets[CHU2U_MAX_CUTAWAY_TARGETS];
float _Chu2uCutawayCount;

half EvaluateSingleCutawayTarget(float3 posWS, float3 targetPos, float radiusScale, float3 camFwd, float2 camHoriz)
{
    float3 rel = posWS - targetPos;
    float aheadXZ = -dot(rel.xz, camHoriz);
    float alongCam = -dot(rel, camFwd);
    half frontMask = smoothstep(0.32, 0.72, aheadXZ) * smoothstep(0.22, 0.58, alongCam);
    if (frontMask <= 0.001h) return 1.0h;

    float safeScale = max(radiusScale, 0.25);
    float dist = length(rel + camFwd * alongCam) / safeScale;
    half radialFade = smoothstep(_Chu2uDitherParams.x, _Chu2uDitherParams.y, dist);
    return lerp(1.0h, max((half)_Chu2uDitherParams.z, radialFade), frontMask);
}

half ComputeSphericalBayerFade(float3 posWS)
{
    if (_Chu2uDitherParams.w < 0.5) return 1.0h;

    float3 camFwd = normalize(_Chu2uCamForward.xyz + float3(0.0, 0.0, 0.00001));
    float2 camHoriz = normalize(camFwd.xz + float2(0.00001, 0.0));

    int count = (int)_Chu2uCutawayCount;
    if (count <= 0)
    {
        return EvaluateSingleCutawayTarget(posWS, _Chu2uPlayerPos.xyz, 1.0, camFwd, camHoriz);
    }

    half minFade = 1.0h;
    for (int i = 0; i < CHU2U_MAX_CUTAWAY_TARGETS; i++)
    {
        if (i >= count) break;
        float4 target = _Chu2uCutawayTargets[i];
        half f = EvaluateSingleCutawayTarget(posWS, target.xyz, target.w, camFwd, camHoriz);
        minFade = min(minFade, f);
    }
    return minFade;
}

float _Chu2uPixelScreenOutlineActive;

void ApplyBayerDither4x4(float2 screenPosPx, half fade)
{
    if (fade >= 0.999h) return;
    if (fade <= 0.001h) clip(-1.0h);

    // Screen-aligned Bayer 4x4 ordered dither (100% pure SM3.0 / WebGL2 safe!)
    float2 p = floor(screenPosPx * (_Chu2uPixelScreenOutlineActive > 0.5 ? 1.0 : 0.5));
    float2 q = floor(frac(p * 0.25 + 0.001) * 4.0);
    float2 b0 = step(1.5, q);
    float2 b1 = step(0.5, frac(q * 0.5 + 0.001) * 2.0);
    float xor1 = abs(b1.x - b1.y);
    float xor0 = abs(b0.x - b0.y);
    half bayer = (xor1 * 8.0h + b1.y * 4.0h + xor0 * 2.0h + b0.y) / 16.0h;
    clip(fade - (bayer + 0.03125h));
}

#endif
