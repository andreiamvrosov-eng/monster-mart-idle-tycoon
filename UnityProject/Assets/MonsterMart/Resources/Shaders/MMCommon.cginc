// Общее освещение мира Monster Mart: полусферическая подсветка, основной свет,
// шесть точечных источников (лампы и неон), контурный свет и туман к тёмному фону.
#ifndef MM_COMMON_INCLUDED
#define MM_COMMON_INCLUDED
#include "UnityCG.cginc"

float4 _MMLightPos[6];
float4 _MMLightCol[6];
float4 _MMKeyDir;
float4 _MMKeyCol;
float4 _MMSky;
float4 _MMGround;
float4 _MMViewDir;
float4 _MMRim;
float4 _MMFogCol;
float4 _MMFogArea;

float MMFog(float3 wpos)
{
    float d = length(wpos.xz - _MMFogArea.xy);
    float f = saturate((d - _MMFogArea.z) * _MMFogArea.w);
    return f * f * (3.0 - 2.0 * f);
}

float3 MMPointLight(int index, float3 wpos, float3 n, float3 v, float gloss, float shininess)
{
    float3 d = _MMLightPos[index].xyz - wpos;
    float dist2 = dot(d, d);
    float att = saturate(1.0 - dist2 * _MMLightPos[index].w);
    att = att * att;
    float3 l = d * rsqrt(max(dist2, 0.0001));
    float diffuse = saturate(dot(n, l) * 0.65 + 0.35);
    float3 result = _MMLightCol[index].rgb * (att * diffuse);
#ifndef MM_LOW
    float3 h = normalize(l + v);
    float s = pow(saturate(dot(n, h)), shininess) * gloss * gloss;
    result += _MMLightCol[index].rgb * (s * att * 2.2);
#endif
    return result;
}

float3 MMShade(float3 albedo, float ao, float gloss, float3 n, float3 wpos)
{
    float3 v = _MMViewDir.xyz;
    float wrap = saturate(dot(n, _MMKeyDir.xyz) * 0.62 + 0.38);
    float3 light = lerp(_MMGround.rgb, _MMSky.rgb, n.y * 0.5 + 0.5) * ao;
    light += _MMKeyCol.rgb * (wrap * wrap * lerp(ao, 1.0, 0.45));
    float shininess = lerp(10.0, 90.0, gloss);
    float3 points = MMPointLight(0, wpos, n, v, gloss, shininess) + MMPointLight(1, wpos, n, v, gloss, shininess);
#ifndef MM_LOW
    points += MMPointLight(2, wpos, n, v, gloss, shininess) + MMPointLight(3, wpos, n, v, gloss, shininess);
    points += MMPointLight(4, wpos, n, v, gloss, shininess) + MMPointLight(5, wpos, n, v, gloss, shininess);
#endif
    light += points * lerp(ao, 1.0, 0.3);
    float3 color = albedo * light;
    float3 h = normalize(_MMKeyDir.xyz + v);
    float spec = pow(saturate(dot(n, h)), shininess) * gloss * gloss;
    color += _MMKeyCol.rgb * (spec * 0.75 * ao);
    float fresnel = 1.0 - saturate(dot(n, v));
    fresnel = fresnel * fresnel * fresnel;
    color += _MMRim.rgb * (fresnel * ao * (0.35 + gloss * 0.9));
    return color;
}
#endif
