// Linhas que dividem as pistas: cor sólida, SEM luz e com transparência.
// A opacidade (alfa de _Color) é controlada pelo LaneLinesFlasher:
// pisca forte no começo da fase e depois fica bem fraquinha, para não quebrar a imersão.
// Recebe a neblina e a cor do clima da fase (pôr do sol), como o resto do mundo.
Shader "VascoRunner/LaneLine"
{
    Properties
    {
        _Color ("Cor (alfa = opacidade)", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            Name "LaneLine"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            // Cor do clima da fase (global, definida pelo LevelManager). Alfa 0 = não definida: branco.
            half4 _VR_WorldTint;
            half3 WorldTint() { return _VR_WorldTint.a > 0.5 ? _VR_WorldTint.rgb : half3(1, 1, 1); }

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float fogFactor : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 color = MixFog(_Color.rgb * WorldTint(), input.fogFactor);
                return half4(color, _Color.a);
            }
            ENDHLSL
        }
    }
}
