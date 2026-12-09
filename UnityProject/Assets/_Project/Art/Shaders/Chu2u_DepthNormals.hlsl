#ifndef CHU2U_DEPTH_NORMALS_INCLUDED
#define CHU2U_DEPTH_NORMALS_INCLUDED

struct PixelNormalsOutput
{
    half4 normal : SV_Target0;
#if defined(_WRITE_RENDERING_LAYERS)
    uint layers : SV_Target1;
#endif
};

PixelNormalsOutput EncodePixelNormals(float3 normalWS, half actorMask = 0.0h)
{
    PixelNormalsOutput output;
    float3 n = normalize(normalWS);
#if defined(_GBUFFER_NORMALS_OCT)
    output.normal = half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n) * .5 + .5)), actorMask);
#else
    output.normal = half4(n, actorMask);
#endif
#if defined(_WRITE_RENDERING_LAYERS)
    output.layers = EncodeMeshRenderingLayer();
#endif
    return output;
}
#endif
