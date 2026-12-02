using UnityEngine;
using UnityEngine.UI;

namespace VascoRunner
{
    /// <summary>
    /// Barra de vida do boss, no topo da tela. Fica escondida até o boss aparecer
    /// e some quando ele afunda. Só LÊ o boss pelo LevelManager.
    /// A barra desce suave (fica mais fácil perceber cada acerto).
    /// </summary>
    public class BossHealthHUD : MonoBehaviour
    {
        [SerializeField] private LevelManager level;
        [Tooltip("Grupo com nome + barra (começa escondido).")]
        [SerializeField] private GameObject panel;
        [Tooltip("Imagem do tipo Filled (Horizontal) que mostra a vida.")]
        [SerializeField] private Image fill;
        [Tooltip("Velocidade com que a barra desce até o valor real (vida por segundo, 0 a 1).")]
        [SerializeField, Min(0.1f)] private float drainSpeed = 1.5f;

        private float shown = 1f;

        private void Awake() => panel.SetActive(false);

        private void Update()
        {
            BossShip boss = level.Boss; // vira null quando o boss é destruído
            bool visible = boss != null && !boss.IsSunk;
            if (panel.activeSelf != visible) panel.SetActive(visible);
            if (!visible) return;

            shown = Mathf.MoveTowards(shown, boss.HealthNormalized, drainSpeed * Time.unscaledDeltaTime);
            fill.fillAmount = shown;
        }
    }
}
