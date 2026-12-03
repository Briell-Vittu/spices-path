using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace VascoRunner
{
    /// <summary>
    /// "Juiz" da fase: lê a LevelDefinition (fase 1, fase 2...), mede o progresso,
    /// decide vitória ou derrota, pausa o jogo e cuida das saídas.
    ///
    /// Fluxo da fase:
    ///   1) Navega até a bandeira (Progress 0 → 1).
    ///   2) Fase SEM boss: chegou na bandeira = vitória.
    ///      Fase COM boss: os spawns param, o boss aparece; vitória = afundar o boss.
    ///   3) Fim: desliga os componentes de jogo, dispara onLevelWon/onLevelLost na hora
    ///      e, depois de endScreenDelay, congela o tempo e pede a tela final.
    ///
    /// Entre fases (botão AVANÇAR): as vidas atuais + o bônus da próxima fase vão
    /// para o GameSession, e a MESMA cena é recarregada com a próxima LevelDefinition.
    /// </summary>
    [DefaultExecutionOrder(-100)] // configura as vidas antes do HUD e dos outros scripts lerem
    public class LevelManager : MonoBehaviour
    {
        private enum State { Playing, Boss, Won, Lost }

        private static readonly int WorldTintId = Shader.PropertyToID("_VR_WorldTint");

        [Header("Referências")]
        [SerializeField] private ShipController ship;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private ObstacleSpawner obstacles;
        [SerializeField] private EnemySpawner enemies;
        [Tooltip("Câmera (o fundo recebe a cor do céu da fase).")]
        [SerializeField] private Camera cam;
        [Tooltip("Luz do sol (recebe a cor do sol da fase).")]
        [SerializeField] private Light sun;

        [Header("Fase")]
        [Tooltip("Fase usada ao dar Play direto nesta cena, sem vir do menu (normalmente Level_1).")]
        [SerializeField] private LevelDefinition defaultLevel;

        [Tooltip("Duração usada só se não houver LevelDefinition.")]
        [SerializeField, Min(5f)] private float levelDuration = 120f;

        [Tooltip("Componentes desligados na pausa e no fim da fase (movimento, tiro, spawners).")]
        [SerializeField] private Behaviour[] disableOnEnd;

        [Tooltip("Segundos entre o fim da fase e a tela de vitória/derrota.")]
        [SerializeField, Min(0f)] private float endScreenDelay = 1f;

        [Header("Boss")]
        [SerializeField] private BossShip bossPrefab;
        [Tooltip("Quão à frente do Vasco o boss nasce (fora da tela; ele chega navegando).")]
        [SerializeField] private float bossSpawnAhead = 42f;
        [Tooltip("Segundos extras antes da tela de vitória, para ver o boss afundar.")]
        [SerializeField, Min(0f)] private float bossSinkDelay = 1.5f;
        [Tooltip("Segundos extras antes da tela de derrota, para ver o Vasco afundar.")]
        [SerializeField, Min(0f)] private float playerSinkDelay = 1.5f;
        [Tooltip("Câmera que se afasta na luta com o boss (para ele caber inteiro na tela).")]
        [SerializeField] private CameraFollow cameraFollow;
        [Tooltip("Quanto a câmera se afasta na luta com o boss.")]
        [SerializeField] private float bossCameraExtraDistance = 6f;
        [Tooltip("Quanto a câmera mira mais à frente na luta com o boss.")]
        [SerializeField] private float bossCameraExtraLookAhead = 3f;

        [Header("Eventos")]
        public UnityEvent onLevelWon;
        public UnityEvent onLevelLost;
        [Tooltip("Hora de mostrar a tela final. Recebe true = vitória, false = derrota.")]
        public UnityEvent<bool> onShowEndScreen;
        [Tooltip("Pausou (true) ou voltou ao jogo (false).")]
        public UnityEvent<bool> onPauseChanged;
        [Tooltip("O boss apareceu. Bom para trocar a música.")]
        public UnityEvent onBossStarted;

        /// <summary>Fase atual (pode ser null se a cena não tiver nenhuma configurada).</summary>
        public LevelDefinition Level { get; private set; }

        /// <summary>Boss da luta atual (null fora da luta ou depois de afundar).</summary>
        public BossShip Boss { get; private set; }

        /// <summary>Progresso da fase, de 0 (início) a 1 (bandeira).</summary>
        public float Progress { get; private set; }
        public bool IsPlaying => state == State.Playing || state == State.Boss;
        public bool IsBossFight => state == State.Boss;
        public bool IsPaused { get; private set; }
        public bool IsFinalLevel => Level == null || Level.nextLevel == null;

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
            // Qual fase? A que o menu/fase anterior pediu, ou a padrão da cena.
            Level = GameSession.CurrentLevel != null ? GameSession.CurrentLevel : defaultLevel;
            if (Level != null)
            {
                levelDuration = Level.duration;
                int startLives = GameSession.LevelStartLives > 0 ? GameSession.LevelStartLives : Level.startLives;
                health.Configure(Level.maxLives, startLives);
            }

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
            // A cor do mundo é global: volta ao normal para não "vazar" para o editor ou outra cena.
            Shader.SetGlobalColor(WorldTintId, Color.white);
        }

        private void Start()
        {
            Time.timeScale = 1f; // garante tempo normal ao (re)começar
            startZ = ship.transform.position.z;
            levelLength = Mathf.Max(1f, ship.ForwardSpeed * levelDuration);
            ApplyAtmosphere();

#if UNITY_EDITOR
            // Teste: veio do menu "Vasco > Teste > Ir direto para o boss".
            if (GameSession.DebugStartAtBoss && Level != null && Level.hasBoss && bossPrefab != null)
            {
                GameSession.DebugStartAtBoss = false; // vale uma vez: "Tentar de novo" volta ao normal
                StartCoroutine(StartBossAfter(0.5f));
            }
#endif
        }

#if UNITY_EDITOR
        private IEnumerator StartBossAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds); // deixa a cena "assentar" antes do boss chegar
            if (state == State.Playing)
            {
                Debug.Log("[Vasco] Teste: boss chamado direto.");
                StartBossFight();
            }
        }
#endif

        private void Update()
        {
            if (IsPlaying)
            {
                if (pause.WasPressedThisFrame()) TogglePause();
                if (IsPaused || state != State.Playing) return;

#if UNITY_EDITOR
                // Atalho de teste (só no editor, não existe na build): F3 chama o boss na hora,
                // sem navegar até a bandeira. Do menu: F2 (vai para a fase 2) e depois F3.
                var keyboard = Keyboard.current;
                if (keyboard != null && keyboard.f3Key.wasPressedThisFrame && Level != null && Level.hasBoss && bossPrefab != null)
                {
                    Debug.Log("[Vasco] F3: boss chamado pelo atalho de teste.");
                    StartBossFight();
                    return;
                }
#endif

                Progress = Mathf.Clamp01((ship.transform.position.z - startZ) / levelLength);
                if (Progress >= 1f)
                {
                    if (Level != null && Level.hasBoss && bossPrefab != null) StartBossFight();
                    else EndLevel(won: true);
                }
            }
            else if (canRestart && restart.WasPressedThisFrame())
            {
                Restart();
            }
        }

        // ------------------------------------------------------------ Clima

        private void ApplyAtmosphere()
        {
            if (Level == null) return;

            RenderSettings.fogColor = Level.fogColor;
            if (cam != null) cam.backgroundColor = Level.fogColor;

            // Os shaders do oceano e dos sprites multiplicam por esta cor global.
            Color tint = Level.worldTint;
            tint.a = 1f; // alfa 1 = "tint ligado" (sem ninguém definir, os shaders usam branco)
            Shader.SetGlobalColor(WorldTintId, tint);

            if (sun != null)
            {
                sun.color = Level.sunColor;
                sun.intensity = Level.sunIntensity;
            }
        }

        // ------------------------------------------------------------ Boss

        private void StartBossFight()
        {
            state = State.Boss;

            // Para de criar pedras e piratas. As pedras ainda escondidas somem;
            // as visíveis continuam e passam normalmente.
            if (obstacles != null)
            {
                obstacles.SpawningEnabled = false;
                obstacles.ClearAllHiddenRocks();
            }
            if (enemies != null) enemies.AutoSpawn = false;

            int lane = ClearestLane();
            Vector3 position = new Vector3(ship.GetLaneX(lane), 0f, ship.transform.position.z + bossSpawnAhead);
            Boss = Instantiate(bossPrefab, position, Quaternion.identity);
            Boss.Init(ship, enemies, obstacles, lane, bossSpawnAhead);
            Boss.onSunk.AddListener(OnBossSunk);

            // A câmera se afasta enquanto o boss chega: ele e o Vasco cabem inteiros na tela.
            if (cameraFollow != null) cameraFollow.SetExtraFraming(bossCameraExtraDistance, bossCameraExtraLookAhead);
            onBossStarted?.Invoke();
        }

        // Pista onde a última pedra está mais perto do Vasco: o boss chega mais rápido
        // (ele espera à frente das pedras da própria pista). Empate = sorteio.
        private int ClearestLane()
        {
            int best = Random.Range(0, ship.LaneCount);
            if (obstacles == null) return best;

            float bestZ = obstacles.FarthestRockZ(best);
            for (int lane = 0; lane < ship.LaneCount; lane++)
            {
                float z = obstacles.FarthestRockZ(lane);
                if (z < bestZ) { best = lane; bestZ = z; }
            }
            return best;
        }

        private void OnBossSunk()
        {
            if (state == State.Boss) EndLevel(won: true, extraDelay: bossSinkDelay);
        }

        // ------------------------------------------------------------ Pausa

        public void TogglePause()
        {
            if (IsPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            if (!IsPlaying || IsPaused) return;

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

        /// <summary>Recomeça a fase ATUAL, com as mesmas vidas com que ela começou.</summary>
        public void Restart()
        {
            Time.timeScale = 1f;
            // A cena precisa estar em File > Build Profiles (o GreyboxBuilder já adiciona).
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>
        /// Botão AVANÇAR: vai para a próxima fase levando as vidas atuais + o bônus dela.
        /// Na última fase, volta ao menu.
        /// </summary>
        public void AdvanceToNextLevel()
        {
            if (IsFinalLevel)
            {
                GoToMainMenu();
                return;
            }

            LevelDefinition next = Level.nextLevel;
            GameSession.LevelStartLives = Mathf.Min(health.CurrentLives + next.extraLivesOnEnter, next.maxLives);
            GameSession.CurrentLevel = next;

            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            GameSession.ResetRun(); // a próxima partida começa da fase 1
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
            // Espera um pouco mais antes da tela de derrota: o Vasco está afundando
            // (a tela final congela o tempo, e o naufrágio pararia no meio).
            if (IsPlaying) EndLevel(won: false, extraDelay: playerSinkDelay);
        }

        private void EndLevel(bool won, float extraDelay = 0f)
        {
            state = won ? State.Won : State.Lost;

            // Na vitória, nada mais pode machucar o Vasco (ex.: bordada de um inimigo que sobrou).
            if (won) health.Invincible = true;

            SetGameplayEnabled(false);

            if (won) onLevelWon?.Invoke();
            else onLevelLost?.Invoke();

            StartCoroutine(ShowEndScreenAfterDelay(won, endScreenDelay + extraDelay));
        }

        private IEnumerator ShowEndScreenAfterDelay(bool won, float delay)
        {
            // "Realtime": conta o tempo real, mesmo se alguém mexer no Time.timeScale.
            yield return new WaitForSecondsRealtime(delay);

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
