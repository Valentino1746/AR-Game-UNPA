Shader "SolAR/Plasma"
{
    Properties
    {
        _Gain ("Intensidad del plasma", Range(0, 4)) = 1.16
        _Speed ("Velocidad del flujo", Range(0, 3)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+12" }
        Pass
        {
            Name "Plasma"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SolVert
            #pragma fragment Frag
            #include "SolComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Gain, _Speed;
            CBUFFER_END

            half4 Frag(SolPixel i) : SV_Target
            {
                float s = i.uv.x;
                float seed = i.uv.y * 49.0;
                float t = _Time.y * _Speed;
                float stride = 0.5 + 0.5 * sin(44.0 * s + seed - t * 4.8);
                float thread = 0.5 + 0.5 * sin(91.0 * s + seed * 1.7 + t * 3.1);
                float pulse = 0.57 + 0.43 * sin(17.0 * s - seed + t * 1.5);
                float burst = stride * stride * (0.61 + 0.39 * thread);
                float mu = saturate(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.posWS)));
                float envelope = smoothstep(0.01, 0.15, s) * (1.0 - smoothstep(0.83, 0.99, s));
                float3 orange = float3(0.71, 0.084, 0.0045);
                float3 hot = float3(1.52, 0.47, 0.052);
                float3 output = lerp(orange, hot, burst) * envelope
                    * (0.16 + 0.84 * sqrt(mu)) * (0.25 + pulse * 0.75) * _Gain;
                return half4(output, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
