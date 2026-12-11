Shader "SolAR/Corona"
{
    Properties
    {
        _Gain ("Intensidad de la corona", Range(0, 2)) = 0.72
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+6" }
        Pass
        {
            Name "Corona"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            Blend One One
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SolVert
            #pragma fragment Frag
            #include "SolComun.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Gain;
            CBUFFER_END

            half4 Frag(SolPixel i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(i.posWS);
                float mu = dot(n,v);
                // Impact parameter for a spherical shell at 1.30 solar radii.
                float b = 1.30 * sqrt(saturate(1.0 - mu * mu));
                float d = max(0.0, b - 1.0);
                float3 normalVS = mul((float3x3)UNITY_MATRIX_V, n);
                float a = atan2(normalVS.y, normalVS.x + 0.000001);
                float t = _Time.y;
                float stream = (0.5 + 0.5 * sin(11.0 * a + 0.65 * sin(5.0 * a) + t * 0.17));
                stream *= stream;
                float ripples = 0.74 + 0.26 * sin(43.0 * a - d * 16.0 + 0.24 * t);
                float profile = (0.71 * exp(-30.0 * d) + stream * ripples * 0.38 * exp(-15.0 * d));
                profile *= smoothstep(0.993, 1.013, b) * (1.0 - smoothstep(1.16, 1.295, b));
                return half4(float3(0.46, 0.061, 0.0035) * profile * _Gain, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
