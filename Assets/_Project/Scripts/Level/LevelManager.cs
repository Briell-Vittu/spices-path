using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace VascoRunner
{
    /// <summary>
    /// "Juiz" da fase: mede o progresso (quanto o Vasco já navegou), decide vitória
    /// (chegou na bandeira) ou derrota (perdeu todas as vidas), pausa o jogo
    /// e cuida das saídas (reiniciar, menu principal, fechar o jogo).
    ///
    /// Fluxo do fim de fase:
    ///   1) Desliga os componentes de jogo (movimento, tiro, spawners).
    ///   2) Dispara onLevelWon / onLevelLost NA HORA (bom para som e efeitos).
    ///   3) Depois de endScreenDelay, congela o tempo e pede a tela final (onShowEndScreen).
    ///
    /// Pausa (Esc, P ou Start do controle): congela o tempo e desliga os mesmos componentes,
    /// para que nenhum botão de jogo funcione por trás do menu.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        private enum State { Playing, Won, Lost }

        [Header("Referências")]
        [SerializeField] private ShipController ship;
        [SerializeField] private PlayerHealth health;

        [Header("Fase")]
        [Tooltip("Duração da fase em segundos. A distância até a bandeira = velocidade do navio × duração.")]
        [SerializeField, Min(5f)] private float levelDuration = 120f;

        [Tooltip("Componentes desligados na pausa e no fim da fase (movimento, tiro, spawners).")]
        [SerializeField] private Behaviour[] disableOnEnd;

        [Tooltip("Segundos entre o fim da fase e a tela de vitória/derrota.")]
        [SerializeField, Min(0f)] private float endScreenDelay = 1f;

        [Header("Eventos")]
        public UnityEvent onLevelWon;
        public UnityEvent onLevelLost;
        [Tooltip("Hora de mostrar a tela final. Recebe true = vitória, false = derrota.")]
        public UnityEvent<bool> onShowEndScreen;
        [Tooltip("Pausou (true) ou voltou ao jogo (false).")]
        public UnityEvent<bool> onPauseChanged;

        /// <summary>Progresso da fase, de 0 (início) a 1 (bandeira).</summary>
        public float Progress { get; private set; }
        public bool IsPlaying => state == State.Playing;
        public bool IsPaused { get; private set; }

        /// <summary>Progresso (0 a 1) que corresponde a uma posição Z do mundo.</summary>
        public float ProgressAt(float z)
        {
            if (levelLength <= 0f) return 0f; // antes do Start
            return Mathf.Clamp01((z - startZ) / levelLength);
        }

        private State state = State.Playing;
        private float startZ;
        private float levelLength;
        private bool canRestart;
        private InputAction restart;
        private InputAction pause;

        private void Awake()
        {
            pause = new InputAction("Pause", InputActionType.Button);
            pause.AddBinding("<Keyboard>/escape");
            pause.AddBinding("<Keyboard>/p");
            pause.AddBinding("<Gamepad>/start");

            // Atalho na tela final. (Enter e o botão A ficam para os botões da tela,
            // senão um Enter em "Menu principal" também reiniciaria a fase.)
            restart = new InputAction("Restart", InputActionType.Button);
            restart.AddBinding("<Keyboard>/r");
        }

        private void OnEnable()
        {
            restart.Enable();
            pause.Enable();
            health.onDeath.AddListener(OnPlayerDied);
        }

        private void OnDisable()
        {
            restart.Disable();
            pause.Disable();
            health.onDeath.RemoveListener(OnPlayerDied);
        }

        private void OnDestroy()
        {
            restart?.Dispose();
            pause?.Dispose();
        }

        private void Start()
        {
            Time.timeScale = 1f; // garante tempo normal ao (re)começar
            startZ = ship.transform.position.z;
            levelLength = Mathf.Max(1f, ship.ForwardSpeed * levelDuration);
        }

        private void Update()
        {
            if (state == State.Playing)
            {
                if (pause.WasPressedThisFrame()) TogglePause();
                if (IsPaused) return;

                Progress = Mathf.Clamp01((ship.transform.position.z - startZ) / levelLength);
                if (Progress >= 1f) EndLevel(won: true);
            }
            else if (canRestart && restart.WasPressedThisFrame())
            {
                Restart();
            }
        }

        // ------------------------------------------------------------ Pausa

        public void TogglePause()
        {
            if (IsPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            if (state != State.Playing || IsPaused) return;

            IsPaused = true;
            Time.timeScale = 0f;
            SetGameplayEnabled(false);
            onPauseChanged?.Invoke(true);
        }

        public void Resume()
        {
            if (!IsPaused) return;

            IsPaused = false;
            Time.timeScale = 1f;
            SetGameplayEnabled(true);
            onPauseChanged?.Invoke(false);
        }

        // ------------------------------------------------------------ Saídas (usadas pelos botões)

        public void Restart()
        {
            Time.timeScale = 1f;
            // A cena precisa estar em File > Build Profiles (o GreyboxBuilder já adiciona).
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(GameSession.MenuScene))
            {
                SceneManager.LoadScene(GameSession.MenuScene);
            }
            else
            {
                Debug.LogWarning("[Vasco] Cena do menu não encontrada. Rode Vasco > Construir Menu Inicial.");
                Restart();
            }
        }

        public void QuitGame()
        {
            Application.Quit(); // fecha a build de Windows (ignorado no WebGL)
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false; // no editor: sai do Play
#endif
        }

        // ------------------------------------------------------------ Fim de fase

        private void OnPlayerDied()
        {
            if (state == State.Playing) EndLevel(won: false);
        }

        private void EndLevel(bool won)
        {
            state = won ? State.Won : State.Lost;

            // Na vitória, nada mais pode machucar o Vasco (ex.: bordada de um inimigo que sobrou).
            if (won) health.Invincible = true;

            SetGameplayEnabled(false);

            if (won) onLevelWon?.Invoke();
            else onLevelLost?.Invoke();

            StartCoroutine(ShowEndScreenAfterDelay(won));
        }

        private IEnumerator ShowEndScreenAfterDelay(bool won)
        {
            // "Realtime": conta o tempo real, mesmo se alguém mexer no Time.timeScale.
            yield return new WaitForSecondsRealtime(endScreenDelay);

            Time.timeScale = 0f; // congela o jogo atrás da tela final
            canRestart = true;
            onShowEndScreen?.Invoke(won);
        }

        private void SetGameplayEnabled(bool enabledState)
        {
            foreach (Behaviour component in disableOnEnd)
            {
                if (component != null) component.enabled = enabledState;
            }
        }
    }
}
