// Adjacent triangles share vertex heights, forming one continuous relief.
float PrismFacetHeight(float2 vertex)
{
    float3 q = frac(vertex.xyx * float3(.1031, .1030, .0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float3 PrismDiamondNormal(float3 baseNormal, float2 uv, half weight)
{
    float2 cell = float2(uv.x * 31 + uv.y * 9, uv.y * 34 - uv.x * 6);
    float fade = 1 - smoothstep(.12, .55, max(length(ddx(cell)), length(ddy(cell))));
    if (weight <= 0 || fade <= 0) return baseNormal;
    float2 origin = floor(cell);
    float2 f = frac(cell);
    float h10 = PrismFacetHeight(origin + float2(1,0));
    float h01 = PrismFacetHeight(origin + float2(0,1));
    float2 slope;
    if (f.x + f.y < 1) {
        float h00 = PrismFacetHeight(origin);
        slope = float2(h10-h00,h01-h00);
    } else {
        float h11 = PrismFacetHeight(origin+1);
        slope = float2(h11-h01,h11-h10);
    }
    float2 tangentSlope = float2(slope.x - .19*slope.y, .29*slope.x + 1.10*slope.y);
    return normalize(float3(baseNormal.xy - tangentSlope * (.90 * weight * fade) * baseNormal.z, baseNormal.z));
}
