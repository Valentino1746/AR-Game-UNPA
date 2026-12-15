Shader "Juego/MarcaSuelo"
{
    // Dibujos transparentes sobre el piso detectado por AR, sin texturas:
    //   Forma 0 = puntos (planos detectados; las UV vienen en metros)
    //   Forma 1 = anillo (indicador de dónde se va a colocar)
    //   Forma 2 = sombra suave (debajo del personaje)
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 0.5)
        [Enum(Puntos,0,Anillo,1,Sombra,2)] _Forma ("Forma", Float) = 0
        _Separacion ("Separación de los puntos (m)", Float) = 0.08
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Name "MarcaSuelo"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Forma;
                float _Separacion;
            CBUFFER_END

            // Global (la cambia ColocadorPiso): 1 = se ven los planos, 0 = ocultos
            float _VisibilidadPlanos;

            struct Entrada
            {
                float4 pos : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Salida
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Salida Vert(Entrada i)
            {
                Salida o;
                o.clip = TransformObjectToHClip(i.pos.xyz);
                o.uv = i.uv;
                return o;
            }

            half4 Frag(Salida i) : SV_Target
            {
                float alfa;
                if (_Forma < 0.5)
                {
                    // Cuadrícula de puntos redondos
                    float2 celda = frac(i.uv / _Separacion) - 0.5;
                    float d = length(celda);
                    alfa = (1.0 - smoothstep(0.10, 0.16, d)) * _VisibilidadPlanos;
                }
                else if (_Forma < 1.5)
                {
                    // Anillo con un punto al centro
                    float d = length(i.uv - 0.5) * 2.0;
                    float anillo = smoothstep(0.70, 0.76, d) * (1.0 - smoothstep(0.90, 0.96, d));
                    float centro = 1.0 - smoothstep(0.08, 0.13, d);
                    alfa = max(anillo, centro);
                }
                else
                {
                    // Sombra redonda que se desvanece hacia afuera
                    float d = length(i.uv - 0.5) * 2.0;
                    alfa = 1.0 - smoothstep(0.0, 1.0, d);
                    alfa *= alfa;
                }
                return half4(_BaseColor.rgb, _BaseColor.a * alfa);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
