Shader "Persona2AR/ColorPlano"
{
    // Color sólido con una luz fija incluida en el shader.
    // Así el modelo se ve igual aunque la escena de AR no tenga luces.
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _Luz ("Fuerza de la luz", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ColorPlano"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Luz;
            CBUFFER_END

            struct Entrada
            {
                float4 pos : POSITION;
                float3 normal : NORMAL;
            };

            struct Salida
            {
                float4 clip : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Salida Vert(Entrada i)
            {
                Salida o;
                o.clip = TransformObjectToHClip(i.pos.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normal);
                return o;
            }

            half4 Frag(Salida i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                // Luz principal desde arriba y un poco de frente
                float3 dirLuz = normalize(float3(0.4, 0.85, -0.35));
                float difusa = saturate(dot(n, dirLuz));
                // Un poco de luz desde abajo para que las sombras no queden negras
                float relleno = saturate(-n.y) * 0.12;
                float brillo = (1.0 - _Luz) + _Luz * difusa + relleno;
                return half4(_BaseColor.rgb * brillo, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
