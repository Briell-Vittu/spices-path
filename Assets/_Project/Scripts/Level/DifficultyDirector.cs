using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// "Diretor" de dificuldade: lê o progresso da fase e ajusta os spawners em tempo real.
    ///
    /// A fase (LevelDefinition) diz de qual perfil começa e para qual vai:
    ///   Fase 1: valores de INÍCIO do Fácil  →  valores de FIM do Normal.
    ///   Fase 2: valores de INÍCIO do Normal →  valores de FIM do Difícil.
    /// A curva da fase decide como a dificuldade sobe entre os dois.
    ///
    /// Os spawners não sabem nada de dificuldade: só recebem números (SetDensity / SetPacing).
    /// </summary>
    [DefaultExecutionOrder(-50)] // roda antes dos spawners, para eles já usarem os valores do frame
    public class DifficultyDirector : MonoBehaviour
    {
        [Tooltip("Usado só se a fase não tiver perfis de início/fim (ex.: cena sem LevelDefinition).")]
        [SerializeField] private DifficultyProfile profile;

        [Header("Referências")]
        [SerializeField] private LevelManager level;
        [SerializeField] private ShipController ship;
        [SerializeField] private ObstacleSpawner obstacles;
        [SerializeField] private EnemySpawner enemies;

        [Tooltip("Mostra os valores atuais no canto superior direito. Útil durante os testes.")]
        [SerializeField] private bool showDebug = true;

        /// <summary>Intensidade atual, de 0 (início da fase) a 1 (bandeira).</summary>
        public float Intensity { get; private set; }

        private DifficultyProfile from;
        private DifficultyProfile to;
        private AnimationCurve ramp;
        private Vector2 rockGapSeconds;
        private int maxRocks;
        private Vector2 enemyInterval;
        private int maxEnemies;
        private int enemiesPerWave;

        private void Start()
        {
            // Start: o LevelManager já escolheu a fase (no Awake dele).
            LevelDefinition definition = level.Level;
            bool levelHasProfiles = definition != null && definition.startDifficulty != null && definition.endDifficulty != null;

            from = levelHasProfiles ? definition.startDifficulty : profile;
            to = levelHasProfiles ? definition.endDifficulty : profile;
            ramp = levelHasProfiles ? definition.difficultyRamp : profile != null ? profile.ramp : null;
        }

        private void Update()
        {
            if (from == null || to == null || ramp == null) return;

            // Pedras: usam o progresso no ponto onde NASCEM (bem à frente do navio),
            // senão as pedras do fim da fase seriam criadas com a dificuldade "atrasada".
            float rockIntensity = Evaluate(level.ProgressAt(ship.transform.position.z + obstacles.SpawnAhead));
            rockGapSeconds = Vector2.Lerp(from.rockRowGapStart, to.rockRowGapEnd, rockIntensity);
            maxRocks = LerpInt(from.maxRocksPerRowStart, to.maxRocksPerRowEnd, rockIntensity);

            // O spawner trabalha em distância: segundos × velocidade do navio = unidades.
            float speed = Mathf.Max(ship.ForwardSpeed, 0.1f);
            obstacles.SetDensity(rockGapSeconds * speed, maxRocks);

            // Inimigos: usam o progresso atual (eles são agendados por tempo).
            Intensity = Evaluate(level.Progress);
            enemyInterval = Vector2.Lerp(from.enemyIntervalStart, to.enemyIntervalEnd, Intensity);
            maxEnemies = LerpInt(from.maxEnemiesStart, to.maxEnemiesEnd, Intensity);
            enemiesPerWave = LerpInt(from.enemiesPerWaveStart, to.enemiesPerWaveEnd, Intensity);
            enemies.SetPacing(enemyInterval, maxEnemies, enemiesPerWave);
        }

        private float Evaluate(float progress) => Mathf.Clamp01(ramp.Evaluate(progress));
        private static int LerpInt(int a, int b, float t) => Mathf.RoundToInt(Mathf.Lerp(a, b, t));

        // Painel de teste: só existe no editor (e em "Development Build"). Na build final, some.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnGUI()
        {
            if (!showDebug || from == null || to == null) return;

            string levelName = level.Level != null ? level.Level.displayName + "  |  " : "";
            string text =
                $"{levelName}{from.name} → {to.name}  |  {Intensity:P0}\n" +
                $"Pedras: a cada {rockGapSeconds.x:0.0}–{rockGapSeconds.y:0.0}s (máx {maxRocks}/fileira)\n" +
                $"Inimigos: ondas a cada {enemyInterval.x:0.0}–{enemyInterval.y:0.0}s, {enemiesPerWave} por onda (máx {maxEnemies} vivos)";
            GUI.Label(new Rect(Screen.width - 460f, 10f, 450f, 70f), text);
        }
#endif
    }
}
