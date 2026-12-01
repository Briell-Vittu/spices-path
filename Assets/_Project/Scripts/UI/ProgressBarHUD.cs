using UnityEngine;
using UnityEngine.UI;

namespace VascoRunner
{
    /// <summary>
    /// Barra de progresso do canto inferior direito (como no rascunho):
    /// o ícone do navio anda da esquerda até a bandeira.
    /// Só LÊ o progresso do LevelManager: quem decide o fim da fase é ele.
    /// </summary>
    public class ProgressBarHUD : MonoBehaviour
    {
        [SerializeField] private LevelManager level;

        [Tooltip("A barra (ou a arte da 'estrada'). A largura dela define o caminho do ícone.")]
        [SerializeField] private RectTransform bar;

        [Tooltip("Opcional: imagem do tipo Filled que enche atrás do navio.")]
        [SerializeField] private Image fill;

        [Tooltip("Ícone do navio. Precisa estar ancorado na ponta ESQUERDA da barra.")]
        [SerializeField] private RectTransform shipIcon;

        [Tooltip("Margens (em pixels de referência) onde o ícone começa e termina, " +
                 "para ele sair da ilha e parar na bandeira da arte.")]
        [SerializeField] private float startMargin = 0f;
        [SerializeField] private float endMargin = 0f;

        private void Update()
        {
            float progress = level.Progress;
            if (fill != null) fill.fillAmount = progress;

            float width = bar.rect.width - startMargin - endMargin;
            Vector2 position = shipIcon.anchoredPosition;
            position.x = startMargin + progress * width;
            shipIcon.anchoredPosition = position;
        }
    }
}
