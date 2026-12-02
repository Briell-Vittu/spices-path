// Sprite de pixel art no mundo 3D (navio, inimigo, pedra).
//   - Sem luz: as cores ficam exatamente como a equipe de arte desenhou.
//   - Recorte (cutout): pixel transparente some, sem problema de ordem de desenho.
//   - Recebe a neblina da cena: o sprite some no horizonte igual ao resto.
//   - _Flash (0 a 1): pinta o sprite de branco mantendo o contorno (usado pelo HitFeedback).
//   - _Color: cor multiplicada só neste material (ex.: boss provisório mais escuro).
//   - _VR_WorldTint (global, definida pelo LevelManager): cor do clima da fase (pôr do sol).
Shader "VascoRunner/PixelSprite"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Cor (multiplica)", Color) = (1, 1, 1, 1)
        _Cutoff ("Recorte do alfa", Range(0, 1)) = 0.5
        _FlashColor ("Cor do flash", Color) = (1, 1, 1, 1)
        _Flash ("Flash", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
            "IgnoreProjector" = "True"
        }
        Cull Off

        Pass
        {
            Name "PixelSprite"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Cutoff;
                half4 _FlashColor;
                half _Flash;
            CBUFFER_END

            // Global (fora do material). Alfa 0 = ninguém definiu ainda (editor): usa branco.
            half4 _VR_WorldTint;
            half3 WorldTint() { return _VR_WorldTint.a > 0.5 ? _VR_WorldTint.rgb : half3(1, 1, 1); }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fogFactor : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                clip(color.a - _Cutoff);
                color.rgb *= _Color.rgb * WorldTint();
                color.rgb = lerp(color.rgb, _FlashColor.rgb, _Flash); // flash depois do tint: sempre branco
                color.rgb = MixFog(color.rgb, input.fogFactor);
                return half4(color.rgb, 1);
            }
            ENDHLSL
        }
    }
}
