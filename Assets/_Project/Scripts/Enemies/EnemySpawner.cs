using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace VascoRunner
{
    /// <summary>
    /// Coloca barcos inimigos à frente do Vasco, fora da tela, de tempos em tempos.
    /// Aqui usamos Instantiate/Destroy (sem pool): são poucos inimigos por minuto,
    /// então o custo é desprezível. Pooling vale a pena para coisas frequentes (balas, pedras).
    ///
    /// Regra de "caminho livre": o inimigo só nasce numa pista onde ele NÃO vai atravessar
    /// nenhuma pedra visível. As pedras do caminho que ainda estão fora da tela são removidas,
    /// e a pista fica reservada para não nascerem pedras novas na frente dele.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] private ShipController ship;
        [SerializeField] private EnemyShip enemyPrefab;
        [Tooltip("Spawner de pedras, para abrir caminho para o inimigo.")]
        [SerializeField] private ObstacleSpawner obstacles;

        [Header("Ritmo")]
        [Tooltip("Segundos até o primeiro inimigo.")]
        [SerializeField, Min(0f)] private float firstSpawnDelay = 5f;
        [Tooltip("Intervalo mínimo e máximo entre inimigos (segundos).")]
        [SerializeField] private Vector2 spawnInterval = new Vector2(7f, 11f);
        [Tooltip("Máximo de inimigos vivos ao mesmo tempo.")]
        [SerializeField, Min(1)] private int maxAlive = 1;
        [Tooltip("Inimigos por onda. Cada um vem numa pista diferente e numa distância diferente.")]
        [SerializeField, Min(1)] private int enemiesPerWave = 1;
        [Tooltip("Distância extra (mínimo e máximo) entre um inimigo da onda e o próximo, em Z.")]
        [SerializeField] private Vector2 waveSpacing = new Vector2(6f, 9f);
        [Tooltip("Se nenhuma pista estiver livre, tenta de novo depois deste tempo (segundos).")]
        [SerializeField, Min(0.05f)] private float retryDelay = 0.25f;

        [Header("Posição")]
        [Tooltip("Quão à frente do Vasco o inimigo nasce. Deve ficar fora da tela ou dentro da neblina, " +
                 "e MENOR que o Spawn Ahead do ObstacleSpawner (para as pedras do caminho já existirem).\n" +
                 "Menor = o '!' avisa a pista mais em cima da hora (mais difícil). " +
                 "Se o inimigo começar a 'brotar' visível na tela, aumente.")]
        [SerializeField] private float spawnAhead = 42f; // era 55: com a câmera mais perto, o aviso durava demais
        [Tooltip("Folga em Z ao checar pedras no caminho (meio casco + raio da pedra).")]
        [SerializeField] private float pathMargin = 2f;

        [Header("Eventos")]
        [Tooltip("Inimigo criado. Usado pelo alerta '!' na borda da tela.")]
        public UnityEvent<EnemyShip> onEnemySpawned;

        private readonly List<EnemyShip> alive = new List<EnemyShip>();
        private readonly List<int> laneBag = new List<int>();
        private PlayerHealth playerHealth;
        private float timer;

        private void Start()
        {
            playerHealth = ship.GetComponent<PlayerHealth>();
            timer = firstSpawnDelay;
        }

        /// <summary>
        /// Desligado = não cria inimigos sozinho (luta com o boss).
        /// SpawnExtra continua funcionando: é como o boss chama reforços.
        /// </summary>
        public bool AutoSpawn { get; set; } = true;

        private void Update()
        {
            if (playerHealth != null && playerHealth.IsDead) return;

            // Inimigos destruídos viram "null" na lista: limpamos antes de contar.
            alive.RemoveAll(enemy => enemy == null);
            if (!AutoSpawn) return;

            timer -= Time.deltaTime;
            if (timer > 0f || alive.Count >= maxAlive) return;

            timer = TrySpawn() ? Random.Range(spawnInterval.x, spawnInterval.y) : retryDelay;
        }

        /// <summary>Ajusta o ritmo (chamado pelo DifficultyDirector). Vale a partir da próxima onda.</summary>
        public void SetPacing(Vector2 intervalSeconds, int maxAliveEnemies, int perWave)
        {
            spawnInterval = new Vector2(Mathf.Max(0.5f, intervalSeconds.x), Mathf.Max(intervalSeconds.x, intervalSeconds.y));
            maxAlive = Mathf.Max(1, maxAliveEnemies);
            enemiesPerWave = Mathf.Clamp(perWave, 1, Mathf.Max(1, ship.LaneCount - 1)); // sempre sobra uma pista
        }

        /// <summary>
        /// Cria até "count" inimigos agora, em pistas diferentes de "avoidLane"
        /// (a pista do boss). Respeita as mesmas regras de caminho livre. Retorna quantos criou.
        /// </summary>
        public int SpawnExtra(int count, int avoidLane)
        {
            alive.RemoveAll(enemy => enemy == null);

            float ahead = spawnAhead;
            int spawned = 0;
            for (int n = 0; n < count; n++)
            {
                if (!TrySpawnOne(ahead, avoidLane)) break;
                spawned++;
                ahead += Random.Range(waveSpacing.x, waveSpacing.y); // reforços também escalonados
            }
            return spawned;
        }

        /// <summary>
        /// Uma ONDA: até "enemiesPerWave" inimigos, cada um numa pista diferente e um pouco mais
        /// longe que o anterior. Escalonados assim, desviar de um costuma colocar você ao lado
        /// de outro (bordada): é preciso afundar pelo menos um.
        /// Retorna true se criou pelo menos um.
        /// </summary>
        private bool TrySpawn()
        {
            int count = Mathf.Min(enemiesPerWave, maxAlive - alive.Count);
            float ahead = spawnAhead;
            int spawned = 0;

            for (int n = 0; n < count; n++)
            {
                if (!TrySpawnOne(ahead, avoidLane: -1)) break; // sem pista livre: a onda fica menor
                spawned++;
                ahead += Random.Range(waveSpacing.x, waveSpacing.y);
            }
            return spawned > 0; // nenhuma pista livre agora: tenta de novo daqui a pouco
        }

        // Testa as pistas em ordem aleatória e cria o inimigo na primeira de caminho livre.
        private bool TrySpawnOne(float ahead, int avoidLane)
        {
            float spawnZ = ship.transform.position.z + ahead;
            float pathMinZ = spawnZ - PathLength(ahead);

            laneBag.Clear();
            for (int i = 0; i < ship.LaneCount; i++)
            {
                if (i != avoidLane) laneBag.Add(i);
            }

            while (laneBag.Count > 0)
            {
                int pick = Random.Range(0, laneBag.Count);
                int lane = laneBag[pick];
                laneBag.RemoveAt(pick);

                if (IsLaneTakenByEnemy(lane)) continue;
                if (obstacles != null && obstacles.HasVisibleRock(lane, pathMinZ - pathMargin, spawnZ + pathMargin)) continue;

                Spawn(lane, spawnZ, pathMinZ);
                return true;
            }
            return false;
        }

        private void Spawn(int lane, float spawnZ, float pathMinZ)
        {
            if (obstacles != null)
            {
                obstacles.ClearHiddenRocks(lane, pathMinZ - pathMargin, spawnZ + pathMargin);
                obstacles.ReserveLane(lane, spawnZ + pathMargin);
            }

            Vector3 position = new Vector3(ship.GetLaneX(lane), 0f, spawnZ);
            EnemyShip enemy = Instantiate(enemyPrefab, position, Quaternion.identity, transform);
            enemy.Init(ship, lane);
            alive.Add(enemy);
            onEnemySpawned?.Invoke(enemy);
        }

        /// <summary>
        /// Quantas unidades (em Z do mundo) o inimigo percorre desde que nasce até sumir.
        /// Ele precisa "fechar" a distância spawnAhead + despawnBehind em relação ao Vasco,
        /// à velocidade relativa (dele + do Vasco). Nesse tempo, anda approachSpeed * tempo.
        /// </summary>
        private float PathLength(float ahead)
        {
            float approach = enemyPrefab.ApproachSpeed;
            float closingSpeed = approach + ship.ForwardSpeed;
            if (closingSpeed <= 0.01f) return ahead + enemyPrefab.DespawnBehind;

            float travelTime = (ahead + enemyPrefab.DespawnBehind) / closingSpeed;
            return approach * travelTime;
        }

        /// <summary>Já existe um inimigo vivo nesta pista?</summary>
        public bool IsLaneTakenByEnemy(int lane)
        {
            foreach (EnemyShip enemy in alive)
            {
                if (enemy != null && enemy.Lane == lane) return true;
            }
            return false;
        }
    }
}
