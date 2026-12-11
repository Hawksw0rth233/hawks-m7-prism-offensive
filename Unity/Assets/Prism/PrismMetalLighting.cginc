#include "UnityPBSLighting.cginc"

// Preserve Unity's direct lights and diffuse GI; Prism supplies its own mirror image.
inline void LightingPrismMetal_GI(SurfaceOutputStandardSpecular s, UnityGIInput data, inout UnityGI gi)
{
    gi = UnityGlobalIllumination(data, s.Occlusion, s.Normal);
    gi.indirect.specular = 0;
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
    g0.a = 0;
    return emission;
}
