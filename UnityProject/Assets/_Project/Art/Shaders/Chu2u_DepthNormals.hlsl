#ifndef CHU2U_DEPTH_NORMALS_INCLUDED
#define CHU2U_DEPTH_NORMALS_INCLUDED

struct PixelNormalsOutput
{
    half4 normal : SV_Target0;
#if defined(_WRITE_RENDERING_LAYERS)
    uint layers : SV_Target1;
#endif
};

// Encodes world-space normal + Material Outline Profile ID into _CameraNormalsTexture (R8G8B8A8_SNorm / SFloat, >=7-bit alpha precision):
//   outlineProfile = 0.00 : Scene / Environment  (deep outer ink, internal normal/depth lines OFF, floor halo protected)
//   outlineProfile = 0.25 : Soft Chromatic Actor (soft chromatic outer ink w/o black anchor, internal lines OFF)
//   outlineProfile = 0.50 : Luminous White Actor (crisp luminous white jelly/glow outer ink, internal lines OFF — e.g. CosmicCat)
//   outlineProfile = 1.00 : Articulated Character(deep outer ink, character-only internal normal/depth lines ON — e.g. Komatsu/Sumire/Chu2u)
PixelNormalsOutput EncodePixelNormals(float3 normalWS, half outlineProfile = 0.0h)
{
    PixelNormalsOutput output;
    float3 n = normalize(normalWS);
#if defined(_GBUFFER_NORMALS_OCT)
    output.normal = half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n) * .5 + .5)), outlineProfile);
#else
    output.normal = half4(n, outlineProfile);
#endif
#if defined(_WRITE_RENDERING_LAYERS)
    output.layers = EncodeMeshRenderingLayer();
#endif
    return output;
}
#endif
