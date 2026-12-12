#ifndef RALLY_CLUB_TONE
#define RALLY_CLUB_TONE
#include "UnityCG.cginc"

// x = sRGB exposure multiplier, y = stroke weight, z = modelling, w = print texture.
float4 _RallyLook;
// xz field half extents, isolated court flag, sport index.
float4 _RallyCourt;

float speckle(float2 pixel)
{
    return frac(52.982 * frac(dot(pixel, float2(.06711056, .00583715))));
}
float4 clubColour(float3 pigment)
{
    // Negative EVs attenuate the whole print. Positive EVs roll off near paper
    // white, retaining the difference between ivory, court paint and highlights.
    float k = _RallyLook.x;
    float3 c = saturate(pigment) * k;
    c /= 1.0 + max(0.0, k - 1.0) * saturate(pigment);
    #ifndef UNITY_COLORSPACE_GAMMA
        c = GammaToLinearSpace(c);
    #endif
    return float4(c,1);
}
#endif
