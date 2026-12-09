#ifndef CHU2U_SHADOW_GRID_INCLUDED
#define CHU2U_SHADOW_GRID_INCLUDED
float4 _Chu2uShadowGrid;
float3 _Chu2uShadowOrigin;

float4 SnapCasterClip(float4 clipPos)
{
    if (_Chu2uShadowGrid.w > .5)
    {
        float2 halfTile = .5 * _Chu2uShadowGrid.xx;
        float4 anchor = TransformWorldToHClip(_Chu2uShadowOrigin);
        float2 p = anchor.xy / anchor.w * halfTile;
        clipPos.xy += (round(p)-p) / halfTile * clipPos.w;
    }
    return clipPos;
}

#if defined(UNIVERSAL_LIGHTING_INCLUDED)
float4 SnapShadowCoord(float3 worldPos)
{
    float4 coord = TransformWorldToShadowCoord(worldPos);
    #if defined(MAIN_LIGHT_CALCULATE_SHADOWS) && !defined(_MAIN_LIGHT_SHADOWS_SCREEN)
    if (_Chu2uShadowGrid.w > .5)
    {
        uint cascade = 0;
        #if defined(_MAIN_LIGHT_SHADOWS_CASCADE)
            cascade = ComputeCascadeIndex(worldPos);
        #endif
        float2 p = mul(_MainLightWorldToShadow[cascade],float4(_Chu2uShadowOrigin,1)).xy * _Chu2uShadowGrid.yz;
        coord.xy += (round(p)-p) / _Chu2uShadowGrid.yz;
    }
    #endif
    return coord;
}
#endif
#endif
