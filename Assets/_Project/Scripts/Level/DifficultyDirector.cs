using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// "Diretor" de dificuldade: lê o progresso da fase, consulta o DifficultyProfile
    /// e ajusta os spawners em tempo real. A fase começa tranquila e aperta até a bandeira.
    ///
    /// Os spawners não sabem nada de dificuldade: só recebem números (SetDensity / SetPacing).
    /// Toda a "receita" fica no perfil.
    /// </summary>
    [DefaultExecutionOrder(-50)] // roda antes dos spawners, para eles já usarem os valores do frame
    public class DifficultyDirector : MonoBehaviour
    {
        [Tooltip("Arraste aqui Difficulty_Easy, Difficulty_Normal ou Difficulty_Hard (Assets/_Project/Data).")]
        [SerializeField] private DifficultyProfile profile;

        [Header("Referências")]
        [SerializeField] private LevelManager level;
        [SerializeField] private ShipController ship;
        [SerializeField] private ObstacleSpawner obstacles;
        [SerializeField] private EnemySpawner enemies;

        [Tooltip("Mostra os valores atuais no canto superior direito. Útil durante os testes.")]
        [SerializeField] private bool showDebug = true;

        /// <summary>Intensidade atual, de 0 (início) a 1 (fim).</summary>
        public float Intensity { get; private set; }

        private Vector2 rockGapSeconds;
        private int maxRocks;
        private Vector2 enemyInterval;
        private int maxEnemies;

        private void Awake()
        {
            // Veio do menu inicial? Usa a dificuldade escolhida lá.
            // (Dando Play direto nesta cena, fica o perfil arrastado no Inspector.)
            if (GameSession.SelectedDifficulty != null) profile = GameSession.SelectedDifficulty;
        }

        private void Update()
        {
            if (profile == null) return;

            // Pedras: usam o progresso no ponto onde NASCEM (bem à frente do navio),
            // senão as pedras do fim da fase seriam criadas com a dificuldade "atrasada".
            float rockProgress = level.ProgressAt(ship.transform.position.z + obstacles.SpawnAhead);
            float rockIntensity = Evaluate(rockProgress);

            rockGapSeconds = Vector2.Lerp(profile.rockRowGapStart, profile.rockRowGapEnd, rockIntensity);
            maxRocks = Mathf.RoundToInt(Mathf.Lerp(profile.maxRocksPerRowStart, profile.maxRocksPerRowEnd, rockIntensity));

            // O spawner trabalha em distância: segundos × velocidade do navio = unidades.
            float speed = Mathf.Max(ship.ForwardSpeed, 0.1f);
            obstacles.SetDensity(rockGapSeconds * speed, maxRocks);

            // Inimigos: usam o progresso atual (eles são agendados por tempo).
            Intensity = Evaluate(level.Progress);
            enemyInterval = Vector2.Lerp(profile.enemyIntervalStart, profile.enemyIntervalEnd, Intensity);
            maxEnemies = Mathf.RoundToInt(Mathf.Lerp(profile.maxEnemiesStart, profile.maxEnemiesEnd, Intensity));
            enemies.SetPacing(enemyInterval, maxEnemies);
        }

        private float Evaluate(float progress) => Mathf.Clamp01(profile.ramp.Evaluate(progress));

        // Painel de teste: só existe no editor (e em "Development Build"). Na build final, some.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnGUI()
        {
            if (!showDebug || profile == null) return;

            string text =
                $"{profile.name}  |  dificuldade {Intensity:P0}\n" +
                $"Pedras: a cada {rockGapSeconds.x:0.0}–{rockGapSeconds.y:0.0}s (máx {maxRocks}/fileira)\n" +
                $"Inimigos: a cada {enemyInterval.x:0.0}–{enemyInterval.y:0.0}s (máx {maxEnemies})";
            GUI.Label(new Rect(Screen.width - 360f, 10f, 350f, 70f), text);
        }
#endif
    }
}
