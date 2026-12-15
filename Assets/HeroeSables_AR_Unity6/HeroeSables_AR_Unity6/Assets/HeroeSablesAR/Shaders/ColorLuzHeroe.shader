Shader "HeroeSablesAR/ColorLuz"
{
    // Color (y textura opcional) con una luz fija incluida en el shader.
    // Así el héroe se ve igual aunque la escena de AR no tenga luces.
    // "Brillo propio" en 1 ignora la luz: se usa en la hoja de los sables.
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _BaseMap ("Textura", 2D) = "white" {}
        _Luz ("Fuerza de la luz", Range(0, 1)) = 0.55
        _BrilloPropio ("Brillo propio", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ColorLuz"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float _Luz;
                float _BrilloPropio;
            CBUFFER_END

            struct Entrada
            {
                float4 pos : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Salida
            {
                float4 clip : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Salida Vert(Entrada i)
            {
                Salida o;
                o.clip = TransformObjectToHClip(i.pos.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normal);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }

            half4 Frag(Salida i) : SV_Target
            {
                float3 color = _BaseColor.rgb * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                float3 n = normalize(i.normalWS);
                // Luz principal desde arriba y un poco de frente
                float3 dirLuz = normalize(float3(0.4, 0.85, -0.35));
                float difusa = saturate(dot(n, dirLuz));
                // Un poco de luz desde abajo para que las sombras no queden negras
                float relleno = saturate(-n.y) * 0.12;
                float brillo = (1.0 - _Luz) + _Luz * difusa + relleno;
                brillo = lerp(brillo, 1.0, _BrilloPropio);
                return half4(color * brillo, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
