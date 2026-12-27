#ifndef IRON_CARAVAN_TOON
#define IRON_CARAVAN_TOON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// The shade is a colour, not just darker: lilac over a warm world keeps shadows clean
static const half3 Shade = half3(0.397, 0.352, 0.578);

/// Two flat bands: in the sun or not. Nothing in between, that is what makes it a drawing.
half3 ToonLight(half3 color, float3 normal, float3 world)
{
    Light sun = GetMainLight(TransformWorldToShadowCoord(world));
    half facing = dot(normalize(normal), sun.direction);
    half edge = max(fwidth(facing), 0.001);
    half lit = smoothstep(0.2 - edge, 0.2 + edge, facing) * smoothstep(0.35, 0.65, sun.shadowAttenuation);
    return color * lerp(Shade, 1, lit);
}

/// URP's ComputeFogFactor reads the depth from clip space, which is wrong for an orthographic camera.
/// So the depth comes from view space, and the salt storm shows.
float ViewFog(float3 world) { return ComputeFogFactorZ0ToFar(max(-TransformWorldToView(world).z - _ProjectionParams.y, 0)); }

float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}
#endif
