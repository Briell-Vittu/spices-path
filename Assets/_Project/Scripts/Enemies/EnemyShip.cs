using UnityEngine;
using UnityEngine.Events;

namespace VascoRunner
{
    /// <summary>
    /// Barco inimigo. Ciclo de vida:
    ///   1) Approaching: desce pela pista dele, vindo na direção do Vasco.
    ///   2) Warning:     faltando "warningTime" segundos para ficar lado a lado,
    ///                   as pistas vizinhas piscam em vermelho (aviso da bordada).
    ///   3) Fired:       ao ficar lado a lado, dispara a bordada para os dois lados.
    ///                   Se o Vasco estiver numa pista vizinha, perde vida.
    ///   4) Sunk:        se levar tiros suficientes antes disso, afunda.
    ///
    /// Como escapar: afundar o inimigo a tempo (alinhando com a pista dele)
    /// ou estar a 2+ pistas de distância quando ele passar.
    /// Bater de frente nele também tira vida.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class EnemyShip : MonoBehaviour, IDamageable
    {
        private enum State { Approaching, Warning, Fired, Sunk }

        [Header("Vida")]
        [Tooltip("Tiros necessários para afundar.")]
        [SerializeField, Min(1)] private int hitsToSink = 3;

        [Header("Movimento")]
        [Tooltip("Velocidade com que vem na direção do jogador (unidades/s).")]
        [SerializeField, Min(0f)] private float approachSpeed = 4f;

        [Header("Bordada")]
        [Tooltip("Segundos de aviso antes da bordada. É o tempo que o jogador tem para sair da pista vizinha.")]
        [SerializeField, Min(0.1f)] private float warningTime = 1.5f;
        [SerializeField, Min(1)] private int damage = 1;
        [Tooltip("Distância atrás do jogador em que o inimigo é removido.")]
        [SerializeField] private float despawnBehind = 15f;

        [Header("Visual")]
        [SerializeField] private Transform model;
        [Tooltip("Faixas vermelhas nas pistas vizinhas (filhos do objeto raiz, não do Model).")]
        [SerializeField] private GameObject warningLeft;
        [SerializeField] private GameObject warningRight;
        [SerializeField, Min(0.02f)] private float blinkInterval = 0.12f;

        [Header("Eventos (alerta, arte, som)")]
        public UnityEvent onWarningStarted;
        [Tooltip("Momento do disparo. Ligue aqui fumaça e som de canhões.")]
        public UnityEvent onBroadside;
        public UnityEvent onHit;
        public UnityEvent onSunk;

        public Team Team => Team.Enemy;
        public int Lane { get; private set; }
        public float ApproachSpeed => approachSpeed;
        public float DespawnBehind => despawnBehind;

        private ShipController target;
        private PlayerHealth targetHealth;
        private State state = State.Approaching;
        private int hitsTaken;
        private bool hasLeftLane, hasRightLane;
        private float flashTimer;      // faixas acesas logo após a bordada
        // O efeito visual de dano (flash, squash, hit-stop, tremor) fica no HitFeedback,
        // ligado aos eventos onHit e onSunk.

        /// <summary>Chamado pelo spawner logo depois de criar o inimigo.</summary>
        public void Init(ShipController player, int lane)
        {
            target = player;
            targetHealth = player.GetComponent<PlayerHealth>();
            Lane = lane;

            // As faixas ficam no centro das pistas vizinhas. Na borda, só existe um lado.
            hasLeftLane = lane > 0;
            hasRightLane = lane < player.LaneCount - 1;
            warningLeft.transform.localPosition = new Vector3(-player.LaneWidth, 0.03f, 0f);
            warningRight.transform.localPosition = new Vector3(player.LaneWidth, 0.03f, 0f);
            SetWarning(false);
        }

        private void Update()
        {
            if (target == null) return;

            if (state == State.Sunk)
            {
                // Afundando: desce e inclina. Destroy (com atraso) foi chamado em Sink().
                transform.position += Vector3.down * (1.5f * Time.deltaTime);
                if (model != null) model.Rotate(0f, 0f, 60f * Time.deltaTime, Space.Self);
                return;
            }

            transform.position += Vector3.back * (approachSpeed * Time.deltaTime);

            // Distância à frente do jogador e velocidade com que ela diminui.
            float dz = transform.position.z - target.transform.position.z;
            float closingSpeed = approachSpeed + target.ForwardSpeed;

            switch (state)
            {
                case State.Approaching:
                    if (dz <= closingSpeed * warningTime)
                    {
                        state = State.Warning;
                        onWarningStarted?.Invoke();
                    }
                    break;

                case State.Warning:
                    // Pisca: liga/desliga a cada blinkInterval.
                    SetWarning(Mathf.Repeat(Time.time, blinkInterval * 2f) < blinkInterval);
                    if (dz <= 0f) FireBroadside();
                    break;

                case State.Fired:
                    flashTimer -= Time.deltaTime;
                    if (flashTimer <= 0f) SetWarning(false);
                    if (dz < -despawnBehind) Destroy(gameObject);
                    break;
            }
        }

        private void FireBroadside()
        {
            state = State.Fired;
            SetWarning(true);
            flashTimer = 0.2f;
            onBroadside?.Invoke();

            // A bordada acerta as pistas vizinhas. Usamos o X REAL do jogador
            // (não a pista-alvo), então quem está no meio da troca pode ser pego.
            float dx = Mathf.Abs(target.transform.position.x - transform.position.x);
            float laneWidth = target.LaneWidth;
            bool inNeighborLane = dx > laneWidth * 0.5f && dx < laneWidth * 1.5f;

            if (inNeighborLane && targetHealth != null) targetHealth.TakeHit(damage);
        }

        public bool TakeHit(int amount)
        {
            if (state == State.Sunk) return false;

            hitsTaken += amount;
            onHit?.Invoke();

            if (hitsTaken >= hitsToSink) Sink();
            return true;
        }

        private void Sink()
        {
            state = State.Sunk;
            SetWarning(false);
            GetComponent<Collider>().enabled = false;
            onSunk?.Invoke();
            Destroy(gameObject, 1.2f);
        }

        // Bater de frente no inimigo: o Vasco perde vida e o inimigo afunda.
        private void OnTriggerEnter(Collider other)
        {
            if (state == State.Sunk) return;

            var health = other.GetComponentInParent<PlayerHealth>();
            if (health == null) return;

            health.TakeHit(damage);
            Sink();
        }

        private void SetWarning(bool visible)
        {
            warningLeft.SetActive(visible && hasLeftLane);
            warningRight.SetActive(visible && hasRightLane);
        }
    }
}
