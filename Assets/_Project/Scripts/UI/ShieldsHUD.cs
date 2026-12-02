using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VascoRunner
{
    /// <summary>
    /// Vida em escudos soltos: um ícone por vida MÁXIMA da fase (3 na fase 1, até 5 na fase 2).
    /// Escudo cheio = vida que você tem; escudo escuro = vida perdida.
    /// Os dois sprites foram recortados da arte de HUD do grupo (HP_3 e HP_0).
    /// </summary>
    public class ShieldsHUD : MonoBehaviour
    {
        [SerializeField] private PlayerHealth health;

        [Tooltip("Primeiro escudo. Os outros são cópias dele, lado a lado.")]
        [SerializeField] private Image shieldTemplate;
        [SerializeField] private Sprite fullSprite;
        [SerializeField] private Sprite emptySprite;

        [Tooltip("Distância entre um escudo e o próximo (pixels de referência).")]
        [SerializeField] private float spacing = 84f;

        private readonly List<Image> icons = new List<Image>();

        private void OnEnable() => health.onLivesChanged.AddListener(Refresh);
        private void OnDisable() => health.onLivesChanged.RemoveListener(Refresh);

        // Start: o LevelManager já definiu o máximo da fase (no Awake dele).
        private void Start()
        {
            BuildIcons(health.MaxLives);
            Refresh(health.CurrentLives);
        }

        private void BuildIcons(int count)
        {
            icons.Clear();
            icons.Add(shieldTemplate);
            Vector2 start = shieldTemplate.rectTransform.anchoredPosition;

            for (int i = 1; i < count; i++)
            {
                Image icon = Instantiate(shieldTemplate, shieldTemplate.transform.parent);
                icon.name = $"Shield_{i + 1}";
                icon.rectTransform.anchoredPosition = start + new Vector2(spacing * i, 0f);
                icons.Add(icon);
            }
        }

        private void Refresh(int lives)
        {
            for (int i = 0; i < icons.Count; i++)
                icons[i].sprite = i < lives ? fullSprite : emptySprite;
        }
    }
}
