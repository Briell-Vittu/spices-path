using UnityEngine;
using UnityEngine.Events;

namespace VascoRunner
{
    /// <summary>
    /// Vidas (corações) do navio. Qualquer coisa que machuque o jogador
    /// (pedra, tiro inimigo...) chama TakeHit(). Depois de levar dano, o navio
    /// fica invulnerável por um tempo e pisca, para não perder várias vidas no mesmo choque.
    /// </summary>
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        public Team Team => Team.Player;

        [Header("Vidas")]
        [SerializeField, Min(1)] private int maxLives = 3;

        [Tooltip("Segundos de invulnerabilidade depois de levar dano (i-frames).")]
        [SerializeField, Min(0f)] private float invulnerableTime = 1.5f;

        [Header("Feedback visual")]
        [Tooltip("Visual que pisca durante a invulnerabilidade. Normalmente o 'Model'.")]
        [SerializeField] private Transform model;
        [SerializeField, Min(0.02f)] private float blinkInterval = 0.1f;

        [Tooltip("Mostra 'Vidas: X' no canto da tela. Temporário, até o HUD de corações ficar pronto.")]
        [SerializeField] private bool showDebugLives = true;

        [Header("Eventos (HUD, arte, som)")]
        [Tooltip("Sempre que as vidas mudam. Recebe as vidas restantes. Ligue aqui o HUD de corações.")]
        public UnityEvent<int> onLivesChanged;
        [Tooltip("Levou dano mas continua vivo. Bom para som de impacto e tremor de câmera.")]
        public UnityEvent onDamaged;
        [Tooltip("Perdeu a última vida.")]
        public UnityEvent onDeath;

        public int CurrentLives { get; private set; }
        public int MaxLives => maxLives;
        public bool IsDead => CurrentLives <= 0;
        public bool IsInvulnerable => invulnerableTimer > 0f;

        /// <summary>Imune a qualquer dano (ex.: depois de vencer a fase). Controlado por outros scripts.</summary>
        public bool Invincible { get; set; }

        private Renderer[] renderers;
        private float invulnerableTimer;
        private float blinkTimer;
        private bool isVisible = true;
        private bool configured;

        /// <summary>
        /// Define máximo e vidas iniciais (chamado pelo LevelManager conforme a fase).
        /// Ex.: fase 2 = máximo 5, começando com as vidas trazidas da fase 1 + 2.
        /// </summary>
        public void Configure(int newMaxLives, int startingLives)
        {
            maxLives = Mathf.Max(1, newMaxLives);
            CurrentLives = Mathf.Clamp(startingLives, 1, maxLives);
            configured = true;
        }

        private void Awake()
        {
            if (!configured) CurrentLives = maxLives;
            Transform visualRoot = model != null ? model : transform;
            renderers = visualRoot.GetComponentsInChildren<Renderer>();
        }

        private void Start()
        {
            // Avisa o HUD do valor inicial.
            onLivesChanged?.Invoke(CurrentLives);
        }

        /// <summary>
        /// Tenta causar dano. Retorna true se o dano foi aplicado
        /// (false se o navio estava invulnerável ou já morto).
        /// </summary>
        public bool TakeHit(int amount = 1)
        {
            if (IsDead || IsInvulnerable || Invincible) return false;

            CurrentLives = Mathf.Max(0, CurrentLives - amount);
            onLivesChanged?.Invoke(CurrentLives);

            if (IsDead)
            {
                Die();
            }
            else
            {
                invulnerableTimer = invulnerableTime;
                // Espera um pouco antes de começar a piscar: se sumisse no primeiro frame,
                // esconderia o flash branco do HitFeedback, que é o feedback mais importante.
                blinkTimer = Mathf.Max(blinkInterval, 0.15f);
                onDamaged?.Invoke();
            }
            return true;
        }

        private void Update()
        {
            if (!IsInvulnerable) return;

            invulnerableTimer -= Time.deltaTime;
            blinkTimer -= Time.deltaTime;

            if (invulnerableTimer <= 0f)
            {
                SetVisible(true); // garante que termina visível
            }
            else if (blinkTimer <= 0f)
            {
                SetVisible(!isVisible);
                blinkTimer = blinkInterval;
            }
        }

        private void Die()
        {
            invulnerableTimer = 0f;
            SetVisible(true);

            // Para o navio. A tela de game over entra na Etapa 4.
            var controller = GetComponent<ShipController>();
            if (controller != null) controller.enabled = false;

            Debug.Log("[Vasco] GAME OVER");
            onDeath?.Invoke();
        }

        private void SetVisible(bool visible)
        {
            isVisible = visible;
            foreach (Renderer r in renderers) r.enabled = visible;
        }

        private void OnGUI()
        {
            if (!showDebugLives) return;
            GUI.Label(new Rect(10, 10, 300, 30), IsDead ? "GAME OVER" : $"Vidas: {CurrentLives}/{maxLives}");
        }
    }
}
