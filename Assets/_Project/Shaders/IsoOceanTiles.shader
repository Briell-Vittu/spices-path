// Oceano montado com os tiles isométricos da equipe de arte (losangos 96x48, faixas de 24 quadros).
//
// Para cada ponto do mar (em coordenadas do MUNDO), o shader:
//   1) descobre em qual "coluna" de tile ele está: pista, borda de cima, borda de baixo ou fora;
//   2) descobre a posição dentro do tile (u, v de 0 a 1) e converte para o pixel do LOSANGO
//      (o tile foi desenhado em isométrico; no mundo 3D ele é um quadrado no chão);
//   3) escolhe o quadro da animação pelo tempo.
// Assim os PNGs da arte entram do jeito que foram entregues, sem converter nada.
//
// Orientação (medida na arte): a aresta "esquerda→topo" do losango segue a pista (+Z);
// a aresta "esquerda→baixo" vai para o lado (+X). Borda de cima = lado -X; borda de baixo = lado +X.
Shader "VascoRunner/IsoOceanTiles"
{
    Properties
    {
        _LaneTex ("Pista (faixa de quadros)", 2D) = "white" {}
        _UpperTex ("Borda de cima (-X)", 2D) = "white" {}
        _LowerTex ("Borda de baixo (+X)", 2D) = "white" {}
        _DarkColor ("Cor de fora", Color) = (0.133, 0.125, 0.204, 1)

        _MinX ("X da borda esquerda da primeira pista", Float) = -5
        _LaneCount ("Número de pistas", Float) = 4
        _TileSize ("Tamanho do tile no mundo", Float) = 2.5
        _DiamondSize ("Tamanho do losango (px)", Vector) = (96, 48, 0, 0)
        _FramesPerSecond ("Quadros por segundo", Float) = 8
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "IsoOceanTiles"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_LaneTex);
            TEXTURE2D(_UpperTex);
            TEXTURE2D(_LowerTex);
            SamplerState vr_point_clamp_sampler; // "point" + "clamp" no nome = pixel art sem borrão

            CBUFFER_START(UnityPerMaterial)
                float4 _LaneTex_ST;
                float4 _UpperTex_ST;
                float4 _LowerTex_ST;
                float4 _LaneTex_TexelSize;
                half4 _DarkColor;
                float _MinX;
                float _LaneCount;
                float _TileSize;
                float4 _DiamondSize;
                float _FramesPerSecond;
            CBUFFER_END

            // Cor do clima da fase (global, definida pelo LevelManager). Alfa 0 = não definida: branco.
            half4 _VR_WorldTint;
            half3 WorldTint() { return _VR_WorldTint.a > 0.5 ? _VR_WorldTint.rgb : half3(1, 1, 1); }

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fogFactor : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // 1) Coluna do tile: -1 = borda de cima, 0..N-1 = pistas, N = borda de baixo.
                float lanesX = (input.positionWS.x - _MinX) / _TileSize;
                float column = floor(lanesX);

                // 2) Posição dentro do tile (0 a 1) → pixel do losango.
                //    O 0.96 mantém a leitura 1 pixel para dentro (as pontas do losango são transparentes).
                float2 uv = float2(frac(lanesX), frac(input.positionWS.z / _TileSize));
                uv = 0.5 + (uv - 0.5) * 0.96;

                float w = _DiamondSize.x;
                float h = _DiamondSize.y;
                float px = clamp(floor((uv.x + uv.y) * w * 0.5), 0, w - 1);
                float py = clamp(floor(h * 0.5 + (uv.x - uv.y) * h * 0.5), 0, h - 1);

                // 3) Quadro da animação (a faixa tem vários losangos lado a lado).
                float frames = max(1, floor(_LaneTex_TexelSize.z / w));
                float frame = fmod(floor(_Time.y * _FramesPerSecond), frames);
                float2 texUV = float2((frame * w + px + 0.5) * _LaneTex_TexelSize.x,
                                      1 - (py + 0.5) * _LaneTex_TexelSize.y);

                half4 color = _DarkColor;
                if (column == -1)
                    color = SAMPLE_TEXTURE2D_LOD(_UpperTex, vr_point_clamp_sampler, texUV, 0);
                else if (column == _LaneCount)
                    color = SAMPLE_TEXTURE2D_LOD(_LowerTex, vr_point_clamp_sampler, texUV, 0);
                else if (column >= 0 && column < _LaneCount)
                    color = SAMPLE_TEXTURE2D_LOD(_LaneTex, vr_point_clamp_sampler, texUV, 0);

                if (color.a < 0.5) color = _DarkColor; // segurança: nunca mostrar "buraco"

                color.rgb *= WorldTint();
                color.rgb = MixFog(color.rgb, input.fogFactor);
                return half4(color.rgb, 1);
            }
            ENDHLSL
        }
    }
}
