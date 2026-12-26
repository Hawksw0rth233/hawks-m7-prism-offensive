// Keep studio and icon lighting separate from the world-space shell.
inline half PrismShellLight(half third, half studio)
{
    if (third>1.5h || studio>.5h || unity_OrthoParams.w>.5h) return 1.h;
    half sky=max(0,dot(ShadeSH9(half4(0,1,0,1)),half3(.2126,.7152,.0722)));
    #ifdef UNITY_COLORSPACE_GAMMA
    sky=GammaToLinearSpaceExact(sky);
    #endif
    return smoothstep(.0005h,.012h,sky);
}
