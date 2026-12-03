using UnityEngine;
using UnityEngine.Events;

namespace VascoRunner
{
    /// <summary>
    /// Boss final: um galeão que fica SEMPRE à frente do Vasco e troca de pista.
    ///
    /// Estados:
    ///   1) Entering: nasce longe (fora da tela) e se aproxima até "holdDistance".
    ///   2) Fighting: acompanha a velocidade do Vasco e alterna entre:
    ///        - trocar de pista (às vezes vai para a SUA pista, para pressionar);
    ///        - BALA RETA: a faixa vermelha da pista dele pisca (aviso) e depois sai
    ///          uma bala pela pista, na sua direção. Para acertar o boss você precisa
    ///          estar na pista dele... e sair dela na hora do tiro.
    ///      Ao chegar em 50% e 25% de vida, CHAMA PIRATAS nas outras pistas.
    ///      Abaixo de "angryBelow", atira e troca de pista mais rápido.
    ///   3) Sunk: afundou (vitória da fase).
    ///
    /// O visual (flash, achatado, tremor) fica no HitFeedback, ligado a onHit / onSunk.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BossShip : MonoBehaviour, IDamageable
    {
        private enum State { Entering, Fighting, Sunk }

        [Header("Vida")]
        [Tooltip("Tiros para afundar.")]
        [SerializeField, Min(1)] private int maxHealth = 20;

        [Header("Posição")]
        [Tooltip("Distância à frente do Vasco onde o boss fica durante a luta.")]
        [SerializeField, Min(4f)] private float holdDistance = 14f;
        [Tooltip("Velocidade (relativa ao Vasco) com que ele chega até a distância de luta.")]
        [SerializeField, Min(0.5f)] private float entrySpeed = 6f;
        [Tooltip("Folga mínima (em Z) entre o boss e qualquer pedra da pista dele. " +
                 "Meio casco do boss + raio da pedra + uma margem.")]
        [SerializeField, Min(0f)] private float rockClearance = 3.5f;

        [Header("Troca de pista")]
        [Tooltip("Segundos entre trocas de pista (mínimo e máximo).")]
        [SerializeField] private Vector2 laneChangeInterval = new Vector2(3f, 5f);
        [Tooltip("O mesmo, quando está furioso (pouca vida).")]
        [SerializeField] private Vector2 laneChangeIntervalAngry = new Vector2(2f, 3.5f);
        [Tooltip("Tempo aproximado para chegar na nova pista.")]
        [SerializeField, Min(0.1f)] private float laneChangeTime = 0.6f;
        [Tooltip("Chance (0 a 1) de escolher a pista ONDE O JOGADOR ESTÁ.")]
        [SerializeField, Range(0f, 1f)] private float chasePlayerChance = 0.5f;
        [SerializeField] private float maxRoll = 10f;

        [Header("Bala reta")]
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private Transform muzzle;
        [Tooltip("Segundos entre tiros.")]
        [SerializeField, Min(0.3f)] private float fireInterval = 2.4f;
        [SerializeField, Min(0.3f)] private float fireIntervalAngry = 1.5f;
        [Tooltip("Segundos de aviso (faixa piscando na pista dele) antes de cada tiro.")]
        [SerializeField, Min(0.1f)] private float telegraphTime = 0.8f;
        [Tooltip("Faixa vermelha na pista do boss (filha do objeto raiz).")]
        [SerializeField] private GameObject telegraph;
        [SerializeField, Min(0.02f)] private float blinkInterval = 0.1f;

        [Header("Chamar piratas")]
        [Tooltip("Vida (0 a 1) em que ele chama reforços. Padrão: 50% e 25%.")]
        [SerializeField] private float[] summonAtHealth = { 0.5f, 0.25f };
        [SerializeField, Min(1)] private int piratesPerSummon = 2;

        [Header("Fúria")]
        [Tooltip("Abaixo desta vida (0 a 1), atira e troca de pista mais rápido.")]
        [SerializeField, Range(0f, 1f)] private float angryBelow = 0.5f;

        [Header("Visual")]
        [Tooltip("O 'Model' (visual). Inclina ao trocar de pista e ao afundar.")]
        [SerializeField] private Transform model;

        [Header("Eventos (arte, som)")]
        public UnityEvent onHit;
        public UnityEvent onSunk;
        [Tooltip("Começou o aviso do tiro. Bom para um som de canhão sendo carregado.")]
        public UnityEvent onTelegraph;
        public UnityEvent onFire;
        public UnityEvent onSummon;

        public Team Team => Team.Enemy;
        public int Lane { get; private set; }
        public float HealthNormalized => Mathf.Clamp01((float)health / maxHealth);
        public bool IsSunk => state == State.Sunk;

        private ShipController target;
        private PlayerHealth targetHealth;
        private EnemySpawner spawner;
        private ObstacleSpawner obstacles;
        private State state = State.Entering;
        private int health;
        private float distance;       // quanto à frente do Vasco ele está
        private float xVelocity;
        private float laneTimer;
        private float fireTimer;
        private float telegraphTimer = -1f; // < 0 = sem aviso em andamento
        private float[] summonThresholds;
        private int nextSummon;

        /// <summary>Chamado pelo LevelManager logo depois de criar o boss.</summary>
        public void Init(ShipController player, EnemySpawner pirateSpawner, ObstacleSpawner rocks, int lane, float startDistance)
        {
            target = player;
            targetHealth = player.GetComponent<PlayerHealth>();
            spawner = pirateSpawner;
            obstacles = rocks;
            Lane = lane;
            distance = startDistance;
            health = maxHealth;
            state = State.Entering;

            // Limites de reforço em ordem decrescente (50%, depois 25%).
            summonThresholds = (float[])summonAtHealth.Clone();
            System.Array.Sort(summonThresholds);
            System.Array.Reverse(summonThresholds);

            laneTimer = Random.Range(laneChangeInterval.x, laneChangeInterval.y);
            fireTimer = fireInterval;
            SetTelegraph(false);
        }

        private void Update()
        {
            if (target == null) return;

            if (state == State.Sunk)
            {
                // Afundando: fica parado no mundo (o Vasco passa por ele), desce e inclina.
                transform.position += Vector3.down * (1f * Time.deltaTime);
                if (model != null) model.Rotate(0f, 0f, 25f * Time.deltaTime, Space.Self);
                return;
            }

            float dt = Time.deltaTime;

            // --- Z: chega até a distância de luta e depois acompanha o Vasco.
            //     As pedras ficam paradas no mundo e o boss anda junto com o Vasco: se ele
            //     simplesmente viesse até a distância de luta, atravessaria as pedras da pista.
            //     Então ele para logo à frente da última pedra da pista e vai "descendo"
            //     conforme o Vasco passa por elas.
            if (state == State.Entering)
            {
                float targetDistance = Mathf.Max(holdDistance, MinDistanceAheadOfRocks(Lane));
                distance = Mathf.MoveTowards(distance, targetDistance, entrySpeed * dt);
                if (distance <= holdDistance + 0.01f) state = State.Fighting;
            }

            // --- X: desliza suave até o centro da pista escolhida.
            Vector3 position = transform.position;
            float laneX = target.GetLaneX(Lane);
            position.x = Mathf.SmoothDamp(position.x, laneX, ref xVelocity, laneChangeTime);
            position.z = target.transform.position.z + distance;
            transform.position = position;

            // Inclina na curva (o SpriteBillboard copia essa inclinação para a imagem).
            if (model != null) model.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(-xVelocity * 3f, -maxRoll, maxRoll));

            if (state != State.Fighting || targetHealth == null || targetHealth.IsDead)
            {
                CancelTelegraph();
                return;
            }

            bool angry = HealthNormalized <= angryBelow;
            bool moving = Mathf.Abs(position.x - laneX) > 0.05f;

            // --- Aviso em andamento: pisca e, no fim, atira. Não troca de pista no meio
            //     (se mudasse, o aviso "mentiria" para o jogador).
            if (telegraphTimer >= 0f)
            {
                telegraphTimer -= dt;
                SetTelegraph(Mathf.Repeat(Time.time, blinkInterval * 2f) < blinkInterval);
                if (telegraphTimer < 0f) Fire(angry);
                return;
            }

            fireTimer -= dt;
            laneTimer -= dt;
            if (moving) return; // termina a troca de pista antes de decidir outra coisa

            if (laneTimer <= 0f)
            {
                ChangeLane();
                Vector2 interval = angry ? laneChangeIntervalAngry : laneChangeInterval;
                laneTimer = Random.Range(interval.x, interval.y);
            }
            else if (fireTimer <= 0f)
            {
                telegraphTimer = telegraphTime;
                onTelegraph?.Invoke();
            }
        }

        private void ChangeLane()
        {
            int laneCount = target.LaneCount;
            if (laneCount < 2) return;

            // Às vezes tenta primeiro a pista do jogador (pressão); depois, as outras em ordem aleatória.
            bool chase = target.CurrentLane != Lane && Random.value < chasePlayerChance;
            int first = chase ? target.CurrentLane : -1;
            int offset = Random.Range(0, laneCount);

            for (int i = -1; i < laneCount; i++)
            {
                int candidate = i < 0 ? first : (offset + i) % laneCount;
                if (candidate < 0 || candidate == Lane) continue;
                if (!CanMoveTo(candidate)) continue;

                Lane = candidate;
                return;
            }
            // Nenhuma pista livre agora: fica onde está e tenta de novo na próxima troca.
        }

        /// <summary>
        /// Pode ir para esta pista? Não pode haver pirata nela (ficariam um em cima do outro)
        /// e nenhuma pista no caminho (incluindo o destino) pode ter pedra que ainda vá cruzar com o boss.
        /// </summary>
        private bool CanMoveTo(int lane)
        {
            if (spawner != null && spawner.IsLaneTakenByEnemy(lane)) return false;

            int from = Mathf.Min(Lane, lane), to = Mathf.Max(Lane, lane);
            for (int l = from; l <= to; l++)
            {
                if (l == Lane) continue; // a pista atual já está livre (o boss não atravessa pedras)
                if (MinDistanceAheadOfRocks(l) > distance) return false;
            }
            return true;
        }

        /// <summary>
        /// Distância mínima (à frente do Vasco) em que o boss fica livre de TODAS as pedras desta pista.
        /// As pedras não andam, então a pedra mais distante é a última que pode encostar no boss.
        /// </summary>
        private float MinDistanceAheadOfRocks(int lane)
        {
            if (obstacles == null) return 0f;
            float farthest = obstacles.FarthestRockZ(lane);
            if (float.IsNegativeInfinity(farthest)) return 0f;
            return farthest - target.transform.position.z + rockClearance;
        }

        private void Fire(bool angry)
        {
            SetTelegraph(false);
            telegraphTimer = -1f;
            fireTimer = angry ? fireIntervalAngry : fireInterval;

            if (projectilePrefab != null)
            {
                Vector3 from = muzzle != null ? muzzle.position : transform.position;
                Projectile shot = Instantiate(projectilePrefab);
                shot.Launch(from, Vector3.back, Team.Enemy, null); // null = a bala se destrói sozinha
            }
            onFire?.Invoke();
        }

        public bool TakeHit(int amount)
        {
            if (state == State.Sunk) return false;

            health -= amount;
            onHit?.Invoke();

            // Reforços ao passar de cada limite (50%, 25%...).
            while (summonThresholds != null && nextSummon < summonThresholds.Length &&
                   HealthNormalized <= summonThresholds[nextSummon])
            {
                nextSummon++;
                Summon();
            }

            if (health <= 0) Sink();
            return true;
        }

        private void Summon()
        {
            if (spawner != null) spawner.SpawnExtra(piratesPerSummon, Lane);
            onSummon?.Invoke();
        }

        private void Sink()
        {
            state = State.Sunk;
            CancelTelegraph();
            GetComponent<Collider>().enabled = false;
            onSunk?.Invoke();
            Destroy(gameObject, 4f);
        }

        private void CancelTelegraph()
        {
            telegraphTimer = -1f;
            SetTelegraph(false);
        }

        private void SetTelegraph(bool visible)
        {
            if (telegraph != null && telegraph.activeSelf != visible) telegraph.SetActive(visible);
        }
    }
}
