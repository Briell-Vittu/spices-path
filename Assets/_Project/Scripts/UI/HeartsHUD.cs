using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VascoRunner
{
    /// <summary>
    /// Corações no canto superior esquerdo. Cria um coração por vida máxima
    /// (copiando o "heartTemplate") e escuta o evento onLivesChanged do PlayerHealth.
    ///
    /// Para a arte: basta trocar o Sprite do heartTemplate. As cores abaixo tingem o sprite.
    /// </summary>
    public class HeartsHUD : MonoBehaviour
    {
        [SerializeField] private PlayerHealth health;
        [Tooltip("Imagem modelo (fica escondida). Cada coração é uma cópia dela.")]
        [SerializeField] private Image heartTemplate;
        [Tooltip("Distância horizontal entre corações, em pixels de referência (1920x1080).")]
        [SerializeField] private float spacing = 72f;

        [SerializeField] private Color fullColor = new Color(0.9f, 0.1f, 0.15f);
        [SerializeField] private Color emptyColor = new Color(0.15f, 0.15f, 0.15f, 0.6f);

        private readonly List<Image> hearts = new List<Image>();

        private void Awake()
        {
            heartTemplate.gameObject.SetActive(false);
        }

        // Inscrição no evento por código (AddListener): não precisa ligar nada no Inspector.
        private void OnEnable() => health.onLivesChanged.AddListener(Refresh);
        private void OnDisable() => health.onLivesChanged.RemoveListener(Refresh);

        private void Start()
        {
            RectTransform templateRect = heartTemplate.rectTransform;
            for (int i = 0; i < health.MaxLives; i++)
            {
                Image heart = Instantiate(heartTemplate, templateRect.parent);
                heart.name = $"Heart_{i}";
                heart.gameObject.SetActive(true);
                heart.rectTransform.anchoredPosition = templateRect.anchoredPosition + new Vector2(i * spacing, 0f);
                hearts.Add(heart);
            }
            Refresh(health.CurrentLives);
        }

        private void Refresh(int lives)
        {
            for (int i = 0; i < hearts.Count; i++)
            {
                hearts[i].color = i < lives ? fullColor : emptyColor;
            }
        }
    }
}
