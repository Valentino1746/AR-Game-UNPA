#ifndef SOL_AR_COMUN
#define SOL_AR_COMUN
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct SolVertex
{
    float4 pos : POSITION;
    float3 normal : NORMAL;
    float2 uv : TEXCOORD0;
};
struct SolPixel
{
    float4 clip : SV_POSITION;
    float2 uv : TEXCOORD0;
    float3 normalWS : TEXCOORD1;
    float3 posWS : TEXCOORD2;
};
SolPixel SolVert(SolVertex input)
{
    SolPixel o;
    o.posWS = TransformObjectToWorld(input.pos.xyz);
    o.clip = TransformWorldToHClip(o.posWS);
    o.normalWS = TransformObjectToWorldNormal(input.normal);
    o.uv = input.uv;
    return o;
}
float SolLum(float3 color)
{
    return dot(color, float3(0.2126, 0.7152, 0.0722));
}
#endif
