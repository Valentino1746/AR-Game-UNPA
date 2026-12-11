Shader "SolAR/Fotosfera"
{
    Properties
    {
        [NoScaleOffset] _Surface ("Color de la fotosfera (sRGB)", 2D) = "white" {}
        [NoScaleOffset] _Activity ("Actividad solar (lineal)", 2D) = "gray" {}
        _Intensity ("Intensidad", Range(0.1, 3)) = 1.18
        _Flow ("Movimiento de superficie", Range(0, 3)) = 1
        _Limb ("Contraste en el borde", Range(0, 1)) = 0.53
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Fotosfera"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SolVert
            #pragma fragment Frag
            #include "SolComun.hlsl"

            TEXTURE2D(_Surface); SAMPLER(sampler_Surface);
            TEXTURE2D(_Activity); SAMPLER(sampler_Activity);
            CBUFFER_START(UnityPerMaterial)
                float _Intensity, _Flow, _Limb;
            CBUFFER_END

            half4 Frag(SolPixel i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _Time.y * _Flow;
                float3 field = SAMPLE_TEXTURE2D(_Activity, sampler_Activity, uv).rgb;
                float nearEquator = saturate(sin(uv.y * 3.14159265));
                float2 shift = (field.gb - 0.5) * float2(0.0038, 0.0027);
                shift *= nearEquator * sin(t * 0.41 + field.r * 5.0) * saturate(_Flow);
                float3 tex = SAMPLE_TEXTURE2D(_Surface, sampler_Surface, uv + shift).rgb;
                float mu = saturate(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.posWS)));
                float limb = lerp(1.0 - _Limb, 1.0, sqrt(mu));
                float pulse = 0.5 + 0.5 * sin(t * 1.19 + 17.0 * field.b);
                float fibers = smoothstep(0.28, 0.81, field.r);
                float3 hot = fibers * pulse * saturate(_Flow) * float3(0.24, 0.065, 0.008);
                float edge = pow(1.0 - mu, 26.0);
                float3 neon = edge * (0.25 + field.r) * float3(0.17, 0.016, 0.002);
                return half4((tex * limb + hot + neon) * _Intensity, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
