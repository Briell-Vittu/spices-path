using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace VascoRunner
{
    /// <summary>
    /// Cria fileiras de pedregulhos à frente do navio e recicla as que ficaram para trás.
    ///
    /// Usa Object Pooling (ObjectPool da própria Unity): em vez de Instantiate/Destroy
    /// toda hora (o que gera lixo de memória e engasgos), as pedras são desativadas
    /// e reaproveitadas.
    ///
    /// Também "abre caminho" para os inimigos: o EnemySpawner pode consultar, limpar
    /// e reservar uma pista, para que um barco inimigo nunca atravesse uma pedra.
    /// </summary>
    public class ObstacleSpawner : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] private ShipController ship;
        [SerializeField] private Obstacle rockPrefab;
        [Tooltip("Câmera usada para saber se uma pedra está visível. Vazio = Camera.main.")]
        [SerializeField] private Camera cam;

        [Header("Distâncias (em unidades, a partir do navio)")]
        [Tooltip("Quão à frente as pedras nascem. Deve ficar fora da tela ou dentro da neblina. " +
                 "Precisa ser MAIOR que o Spawn Ahead do EnemySpawner.")]
        [SerializeField] private float spawnAhead = 60f;
        [Tooltip("Quão atrás as pedras são recicladas. Deve ficar fora da tela.")]
        [SerializeField] private float despawnBehind = 15f;
        [Tooltip("Trecho livre no começo da fase, para o jogador se situar.")]
        [SerializeField] private float safeStartDistance = 25f;

        [Header("Densidade")]
        [Tooltip("Distância mínima e máxima entre uma fileira e a próxima.")]
        [SerializeField] private Vector2 rowGap = new Vector2(10f, 18f);
        [Tooltip("Máximo de pedras por fileira. Sempre sobra pelo menos uma pista livre.")]
        [SerializeField, Min(1)] private int maxRocksPerRow = 2;

        private ObjectPool<Obstacle> pool;
        private readonly List<Obstacle> active = new List<Obstacle>();
        private readonly List<int> laneBag = new List<int>();
        private float[] reservedUntilZ;   // por pista: até que Z não pode nascer pedra
        private float nextRowZ;

        private void Awake()
        {
            if (cam == null) cam = Camera.main;

            reservedUntilZ = new float[ship.LaneCount];
            for (int i = 0; i < reservedUntilZ.Length; i++) reservedUntilZ[i] = float.MinValue;

            pool = new ObjectPool<Obstacle>(
                createFunc: () => Instantiate(rockPrefab, transform),
                actionOnGet: rock => rock.gameObject.SetActive(true),
                actionOnRelease: rock => rock.gameObject.SetActive(false),
                // "if (rock != null)": ao sair do Play, a Unity limpa os pools DEPOIS de destruir a cena.
                actionOnDestroy: rock => { if (rock != null) Destroy(rock.gameObject); },
                collectionCheck: false,
                defaultCapacity: 16);
        }

        private void Start()
        {
            nextRowZ = ship.transform.position.z + safeStartDistance;
        }

        /// <summary>
        /// Desligado = não cria fileiras novas (luta com o boss). As pedras que já existem
        /// continuam e são recicladas normalmente.
        /// </summary>
        public bool SpawningEnabled { get; set; } = true;

        private void Update()
        {
            float shipZ = ship.transform.position.z;

            // Cria fileiras até preencher o trecho à frente do navio.
            if (SpawningEnabled)
            {
                while (nextRowZ < shipZ + spawnAhead)
                {
                    SpawnRow(nextRowZ);
                    nextRowZ += Random.Range(rowGap.x, rowGap.y);
                }
            }
            else
            {
                nextRowZ = Mathf.Max(nextRowZ, shipZ + spawnAhead); // sem "fila" acumulada se religar
            }

            // Recicla as que ficaram para trás (de trás para frente, para remover da lista com segurança).
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (active[i].transform.position.z < shipZ - despawnBehind) ReleaseAt(i);
            }
        }

        // ------------------------------------------------------------ API para a dificuldade

        /// <summary>Quão à frente do navio as pedras nascem.</summary>
        public float SpawnAhead => spawnAhead;

        /// <summary>Ajusta a densidade (chamado pelo DifficultyDirector). Vale para as próximas fileiras.</summary>
        public void SetDensity(Vector2 rowGapUnits, int rocksPerRow)
        {
            rowGap = new Vector2(Mathf.Max(1f, rowGapUnits.x), Mathf.Max(rowGapUnits.x, rowGapUnits.y));
            maxRocksPerRow = Mathf.Max(1, rocksPerRow);
        }

        // ------------------------------------------------------------ API para os inimigos

        /// <summary>Existe alguma pedra VISÍVEL nesta pista, entre minZ e maxZ?</summary>
        public bool HasVisibleRock(int lane, float minZ, float maxZ)
        {
            foreach (Obstacle rock in active)
            {
                if (IsInRange(rock, lane, minZ, maxZ) && IsOnScreen(rock.transform.position)) return true;
            }
            return false;
        }

        /// <summary>
        /// Remove as pedras desta pista entre minZ e maxZ que estão FORA da tela.
        /// Como ninguém está vendo, elas somem sem o jogador perceber.
        /// </summary>
        public void ClearHiddenRocks(int lane, float minZ, float maxZ)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Obstacle rock = active[i];
                if (IsInRange(rock, lane, minZ, maxZ) && !IsOnScreen(rock.transform.position)) ReleaseAt(i);
            }
        }

        /// <summary>
        /// Z da pedra mais distante nesta pista (visível ou não). Sem pedras = menos infinito.
        /// O boss usa para não atravessar pedras: ele se mantém sempre à frente delas.
        /// </summary>
        public float FarthestRockZ(int lane)
        {
            float farthest = float.NegativeInfinity;
            foreach (Obstacle rock in active)
            {
                if (rock.Lane == lane) farthest = Mathf.Max(farthest, rock.transform.position.z);
            }
            return farthest;
        }

        /// <summary>Remove TODAS as pedras fora da tela, em todas as pistas (início da luta com o boss).</summary>
        public void ClearAllHiddenRocks()
        {
            for (int lane = 0; lane < ship.LaneCount; lane++)
                ClearHiddenRocks(lane, float.MinValue, float.MaxValue);
        }

        /// <summary>Impede que nasçam pedras nesta pista até o Z informado.</summary>
        public void ReserveLane(int lane, float untilZ)
        {
            reservedUntilZ[lane] = Mathf.Max(reservedUntilZ[lane], untilZ);
        }

        // ------------------------------------------------------------ Interno

        private void SpawnRow(float z)
        {
            // Pistas disponíveis nesta fileira (as reservadas para inimigos ficam de fora).
            laneBag.Clear();
            for (int i = 0; i < ship.LaneCount; i++)
            {
                if (z > reservedUntilZ[i]) laneBag.Add(i);
            }

            // Sorteia quantas pedras, deixando sempre pelo menos uma pista disponível livre.
            int count = Mathf.Min(Random.Range(1, maxRocksPerRow + 1), laneBag.Count - 1);

            for (int n = 0; n < count; n++)
            {
                // "Saco" de pistas: sorteia sem repetir.
                int pick = Random.Range(0, laneBag.Count);
                int lane = laneBag[pick];
                laneBag.RemoveAt(pick);

                Obstacle rock = pool.Get();
                rock.Lane = lane;
                rock.transform.position = new Vector3(ship.GetLaneX(lane), 0f, z);
                active.Add(rock);
            }
        }

        private static bool IsInRange(Obstacle rock, int lane, float minZ, float maxZ)
        {
            float z = rock.transform.position.z;
            return rock.Lane == lane && z >= minZ && z <= maxZ;
        }

        // Visível = dentro da tela (com 10% de folga para pedras "meio na borda") e fora da neblina.
        private bool IsOnScreen(Vector3 position)
        {
            return CameraVisibility.IsClearlyVisible(cam, position, 0.1f);
        }

        private void ReleaseAt(int index)
        {
            pool.Release(active[index]);
            active.RemoveAt(index);
        }
    }
}
