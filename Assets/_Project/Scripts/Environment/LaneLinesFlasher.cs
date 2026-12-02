using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Linhas das pistas: no começo da fase piscam com opacidade total por alguns segundos
    /// (mostra ao jogador onde estão as divisões) e depois ficam bem fraquinhas (10%),
    /// para não quebrar a imersão.
    ///
    /// Muda a opacidade por MaterialPropertyBlock: não altera o arquivo do material
    /// (mudar o material direto no Play deixaria a mudança salva no projeto).
    /// Precisa do shader VascoRunner/LaneLine (transparente).
    /// </summary>
    public class LaneLinesFlasher : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Tooltip("As linhas das pistas.")]
        [SerializeField] private Renderer[] lines;

        [SerializeField] private Color color = Color.white;

        [Tooltip("Segundos piscando no começo da fase.")]
        [SerializeField, Min(0f)] private float flashDuration = 3f;

        [Tooltip("Segundos acesa (e apagada) em cada piscada.")]
        [SerializeField, Min(0.05f)] private float blinkInterval = 0.25f;

        [Tooltip("Opacidade depois das piscadas (0 a 1). 0.1 = 10%.")]
        [SerializeField, Range(0f, 1f)] private float restingOpacity = 0.1f;

        [Tooltip("Segundos para ir da opacidade total até a final, depois de piscar.")]
        [SerializeField, Min(0f)] private float fadeDuration = 0.5f;

        private MaterialPropertyBlock block;
        private float timer;
        private float lastOpacity = -1f;

        private void Awake() => block = new MaterialPropertyBlock();

        private void Update()
        {
            timer += Time.deltaTime; // tempo do jogo: na pausa, a piscada também pausa
            SetOpacity(OpacityAt(timer));
        }

        private float OpacityAt(float t)
        {
            // 1) Piscando: acesa (100%) / apagada (opacidade final), alternando.
            if (t < flashDuration)
            {
                bool on = Mathf.Repeat(t, blinkInterval * 2f) < blinkInterval;
                return on ? 1f : restingOpacity;
            }

            // 2) Termina acesa e vai apagando suave até a opacidade final.
            if (fadeDuration > 0f && t < flashDuration + fadeDuration)
                return Mathf.Lerp(1f, restingOpacity, (t - flashDuration) / fadeDuration);

            return restingOpacity;
        }

        private void SetOpacity(float opacity)
        {
            if (Mathf.Approximately(opacity, lastOpacity)) return; // nada mudou: não mexe nos renderers
            lastOpacity = opacity;

            Color c = color;
            c.a = opacity;
            block.SetColor(ColorId, c);
            foreach (Renderer line in lines)
            {
                if (line != null) line.SetPropertyBlock(block);
            }
        }
    }
}
