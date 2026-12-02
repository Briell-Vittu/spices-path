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

        private void Update()
        {
            if (playerHealth != null && playerHealth.IsDead) return;

            // Inimigos destruídos viram "null" na lista: limpamos antes de contar.
            alive.RemoveAll(enemy => enemy == null);

            timer -= Time.deltaTime;
            if (timer > 0f || alive.Count >= maxAlive) return;

            timer = TrySpawn() ? Random.Range(spawnInterval.x, spawnInterval.y) : retryDelay;
        }

        /// <summary>Ajusta o ritmo (chamado pelo DifficultyDirector). Vale a partir do próximo inimigo.</summary>
        public void SetPacing(Vector2 intervalSeconds, int maxAliveEnemies)
        {
            spawnInterval = new Vector2(Mathf.Max(0.5f, intervalSeconds.x), Mathf.Max(intervalSeconds.x, intervalSeconds.y));
            maxAlive = Mathf.Max(1, maxAliveEnemies);
        }

        private bool TrySpawn()
        {
            float spawnZ = ship.transform.position.z + spawnAhead;
            float pathMinZ = spawnZ - PathLength();

            // Testa as pistas em ordem aleatória e fica com a primeira de caminho livre.
            laneBag.Clear();
            for (int i = 0; i < ship.LaneCount; i++) laneBag.Add(i);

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
            return false; // nenhuma pista livre agora: tenta de novo daqui a pouco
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
        private float PathLength()
        {
            float approach = enemyPrefab.ApproachSpeed;
            float closingSpeed = approach + ship.ForwardSpeed;
            if (closingSpeed <= 0.01f) return spawnAhead + enemyPrefab.DespawnBehind;

            float travelTime = (spawnAhead + enemyPrefab.DespawnBehind) / closingSpeed;
            return approach * travelTime;
        }

        private bool IsLaneTakenByEnemy(int lane)
        {
            foreach (EnemyShip enemy in alive)
            {
                if (enemy != null && enemy.Lane == lane) return true;
            }
            return false;
        }
    }
}
