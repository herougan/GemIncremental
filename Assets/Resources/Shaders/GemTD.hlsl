#ifndef GEMTD_INCLUDED
#define GEMTD_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/AmbientProbe.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

// What Toy and Gem share. Each shader declares its own UnityPerMaterial block, the same in all its passes,
// or the SRP Batcher drops it.

// Blender writes vertex colours to FBX as sRGB and Unity hands them over untouched, so they're decoded here.
half3 VertexColour(half4 colour)
{
    return FastSRGBToLinear(saturate(colour.rgb));
}

// Hit flash and status tint for one renderer, set from ModelTint.cs through the renderer's shader user value:
// unlike a MaterialPropertyBlock that keeps the object in the SRP batch. Bits 0-4 flash, 5-9 tint strength,
// 10-21 tint colour (4 bits a channel, sRGB). Bit 30 is always set by the sender so the word is never a denormal
// float, which some GPUs flush to 0. The material's own _Flash and _Tint still work for anyone using a property block.
half4 UnpackTint(half4 materialTint)
{
    uint word = unity_RendererUserValue;
    half strength = half((word >> 5) & 31u) / 31.0h;
    half3 colour = half3((word >> 10) & 15u, (word >> 14) & 15u, (word >> 18) & 15u) / 15.0h;
    colour *= colour; // near enough to sRGB decoding for a 4-bit tint
    return strength > materialTint.a ? half4(colour, strength) : materialTint;
}

half UnpackFlash(half materialFlash)
{
    return max(half(unity_RendererUserValue & 31u) / 31.0h, materialFlash);
}

// Tint keeps the shading by recolouring its brightness; flash goes to flat warm white so the hit reads on any colour.
half3 ApplyTintAndFlash(half3 colour, half4 tint, half flash)
{
    half light = dot(colour, half3(0.3h, 0.59h, 0.11h));
    colour = lerp(colour, tint.rgb * (light * 1.6h + 0.12h), tint.a);
    return lerp(colour, half3(1.25h, 1.2h, 1.1h), flash);
}

// The few point lights a zone may have (candles, lava, the Core), per vertex: enough for chunky models and cheap.
half3 PointLights(float3 positionWS, half3 normalWS, half wrap)
{
    half3 sum = 0;
#if defined(_ADDITIONAL_LIGHTS_VERTEX) || defined(_ADDITIONAL_LIGHTS)
    uint count = GetAdditionalLightsCount();
    for (uint i = 0u; i < count; i++)
    {
        Light light = GetAdditionalLight(i, positionWS);
        half lit = saturate((dot(normalWS, light.direction) + wrap) / (1.0h + wrap));
        sum += light.color * (min(light.distanceAttenuation, 8.0) * lit);
    }
#endif
    return sum;
}

// Per-pixel only with cascades, where neighbouring vertices can land in different ones.
float4 ShadowCoord(float4 fromVertex, float3 positionWS)
{
#if defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    return TransformWorldToShadowCoord(positionWS);
#else
    return fromVertex;
#endif
}

// Wrapped diffuse for the soft, moulded-plastic look. Past the light's horizon the shadow map only repeats what the
// wrap already darkens, with a hard edge, so it fades out there.
half WrappedLight(half facing, half shadow, half wrap)
{
    half wrapped = saturate((facing + wrap) / (1.0h + wrap));
    return wrapped * lerp(1.0h, shadow, smoothstep(-0.15h, 0.2h, facing));
}

struct FlatAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
};

float3 _LightDirection;

float4 ShadowCasterVertex(FlatAttributes input) : SV_POSITION
{
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
    // Only the one directional light casts shadows here, so there's no punctual variant.
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection)));
}

float4 DepthVertex(FlatAttributes input) : SV_POSITION
{
    return TransformObjectToHClip(input.positionOS.xyz);
}

half4 NoColour() : SV_Target
{
    return 0;
}

#endif
