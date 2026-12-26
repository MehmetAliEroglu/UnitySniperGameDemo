#ifndef FRONTIER_COMMON_INCLUDED
#define FRONTIER_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

// Projenin URP ayarlarıyla aynı ışık hesabı: güneş, gölge, ek ışıklar, SSAO ve sis
half4 FrontierLit(float3 positionWS, float4 positionCS, half3 normalWS, half3 albedo, half occlusion, half smoothness, half translucency)
{
    InputData i = (InputData)0;
    i.positionWS = positionWS;
    i.positionCS = positionCS;
    i.normalWS = normalWS;
    i.viewDirectionWS = GetWorldSpaceNormalizeViewDir(positionWS);
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
    i.shadowCoord = ComputeScreenPos(TransformWorldToHClip(positionWS));
    #else
    i.shadowCoord = TransformWorldToShadowCoord(positionWS);
    #endif
    i.bakedGI = SampleSH(normalWS);
    i.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    i.shadowMask = half4(1, 1, 1, 1);

    SurfaceData s = (SurfaceData)0;
    s.albedo = albedo;
    s.occlusion = occlusion;
    s.smoothness = smoothness;
    s.alpha = 1;
    half4 color = UniversalFragmentPBR(i, s);

    // Yaprak ve ot: güneş arkadan vurunca içinden ışık geçer
    if (translucency > 0)
    {
        Light sun = GetMainLight(i.shadowCoord, positionWS, i.shadowMask);
        half back = saturate(dot(-i.viewDirectionWS, sun.direction));
        half wrap = saturate(0.45 - 0.55 * dot(normalWS, sun.direction));
        color.rgb += albedo * sun.color * (sun.shadowAttenuation * translucency * (wrap * 0.55 + back * back * back * 0.9));
    }

    color.rgb = MixFog(color.rgb, ComputeFogFactor(TransformWorldToHClip(positionWS).z));
    return half4(color.rgb, 1);
}

float3 _LightDirection;
float3 _LightPosition;

float4 FrontierShadowClip(float3 positionWS, float3 normalWS)
{
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 dir = normalize(_LightPosition - positionWS);
    #else
    float3 dir = _LightDirection;
    #endif
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, dir)));
}
#endif
