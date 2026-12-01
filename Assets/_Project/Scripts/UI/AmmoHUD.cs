using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VascoRunner
{
    /// <summary>
    /// Munição no canto inferior esquerdo:
    ///   - Ícone de recarga (arte do grupo): a versão escura fica embaixo e a versão
    ///     acesa vai "enchendo" em círculo durante a recarga. Aceso = pronto para atirar.
    ///   - Bolinhas: uma por bala na carga.
    ///   - Barra de recarga (opcional, usada só quando não há o ícone).
    ///
    /// Aqui lemos o PlayerShooter todo frame (polling) em vez de usar eventos,
    /// porque a recarga muda continuamente.
    /// </summary>
    public class AmmoHUD : MonoBehaviour
    {
        [SerializeField] private PlayerShooter shooter;

        [Header("Ícone de recarga (opcional)")]
        [Tooltip("Imagem 'acesa' do tipo Filled (Radial 360), por cima da versão escura.")]
        [SerializeField] private Image cooldownFill;

        [Header("Balas")]
        [Tooltip("Imagem modelo (fica escondida). Cada bala é uma cópia dela.")]
        [SerializeField] private Image pipTemplate;
        [SerializeField] private float spacing = 40f;
        [SerializeField] private Color loadedColor = new Color(0.1f, 0.1f, 0.1f);
        [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0.25f);

        [Header("Barra de recarga (opcional)")]
        [Tooltip("Objeto da barra inteira (aparece só durante a recarga).")]
        [SerializeField] private GameObject reloadBar;
        [Tooltip("Imagem do tipo Filled que enche de 0 a 1.")]
        [SerializeField] private Image reloadFill;

        private readonly List<Image> pips = new List<Image>();

        private void Awake()
        {
            pipTemplate.gameObject.SetActive(false);
        }

        private void Start()
        {
            RectTransform templateRect = pipTemplate.rectTransform;
            for (int i = 0; i < shooter.MaxAmmo; i++)
            {
                Image pip = Instantiate(pipTemplate, templateRect.parent);
                pip.name = $"Ammo_{i}";
                pip.gameObject.SetActive(true);
                pip.rectTransform.anchoredPosition = templateRect.anchoredPosition + new Vector2(i * spacing, 0f);
                pips.Add(pip);
            }
        }

        private void Update()
        {
            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].color = i < shooter.CurrentAmmo ? loadedColor : emptyColor;
            }

            // Ícone: cheio (aceso) quando pronto; durante a recarga, enche em círculo.
            if (cooldownFill != null)
            {
                cooldownFill.fillAmount = shooter.IsReloading ? shooter.ReloadProgress : 1f;
            }

            if (reloadBar != null)
            {
                reloadBar.SetActive(shooter.IsReloading);
                if (shooter.IsReloading && reloadFill != null) reloadFill.fillAmount = shooter.ReloadProgress;
            }
        }
    }
}
