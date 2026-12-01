using UnityEngine;
using UnityEngine.UI;

namespace VascoRunner
{
    /// <summary>
    /// Vida com arte pronta: uma imagem para cada quantidade de vidas
    /// (ex.: 3 escudos inteiros, 2, 1, nenhum). Em vez de criar ícones soltos,
    /// só troca o sprite da Image quando a vida muda.
    /// </summary>
    public class LivesSpriteHUD : MonoBehaviour
    {
        [SerializeField] private PlayerHealth health;
        [SerializeField] private Image image;

        [Tooltip("Índice = vidas restantes. [0] = sem vidas, [1] = uma vida ... último = vida cheia.")]
        [SerializeField] private Sprite[] spritesByLives;

        private void OnEnable() => health.onLivesChanged.AddListener(Refresh);
        private void OnDisable() => health.onLivesChanged.RemoveListener(Refresh);

        private void Start() => Refresh(health.CurrentLives);

        private void Refresh(int lives)
        {
            if (spritesByLives == null || spritesByLives.Length == 0) return;

            // Se o navio tiver mais vidas que imagens, mostra a última (cheia).
            int index = Mathf.Clamp(lives, 0, spritesByLives.Length - 1);
            image.sprite = spritesByLives[index];
        }
    }
}
