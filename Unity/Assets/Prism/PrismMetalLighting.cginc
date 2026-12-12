#include "UnityPBSLighting.cginc"

// Share the built-in probe path with Standard Specular. Retain the authored facet layer.
half _EnvironmentReflection;
inline void LightingPrismMetal_GI(SurfaceOutputStandardSpecular s, UnityGIInput data, inout UnityGI gi)
{
    LightingStandardSpecular_GI(s, data, gi);
    gi.indirect.specular *= _EnvironmentReflection;
}

inline half4 LightingPrismMetal(SurfaceOutputStandardSpecular s, half3 viewDir, UnityGI gi)
{
    half inverseReflectivity = 1 - SpecularStrength(s.Specular);
    return UNITY_BRDF_PBS(s.Albedo, s.Specular, inverseReflectivity, s.Smoothness,
                          normalize(s.Normal), viewDir, gi.light, gi.indirect);
}

inline half4 LightingPrismMetal_Deferred(SurfaceOutputStandardSpecular s, float3 viewDir,
    UnityGI gi, out half4 g0, out half4 g1, out half4 g2)
{
    UnityStandardData surface;
    surface.diffuseColor = s.Albedo;
    surface.specularColor = s.Specular;
    surface.normalWorld = s.Normal;
    surface.smoothness = s.Smoothness;
    surface.occlusion = s.Occlusion;
    UnityStandardDataToGbuffer(surface,g0,g1,g2);
    half4 emission = half4(s.Emission + LightingPrismMetal(s,viewDir,gi).rgb,1);
    // Retain complete opaque geometry and direct-light specular. Unity's
    // deferred reflection pass multiplies its probe contribution by this channel.
    g0.a *= _EnvironmentReflection;
    return emission;
}
