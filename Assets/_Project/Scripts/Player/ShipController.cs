using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace VascoRunner
{
    /// <summary>
    /// Controla o navio "Vasco": avanço constante em +Z e troca de pistas com inércia.
    ///
    /// Fica no objeto RAIZ "Vasco" (lógica: posição e pista atual).
    /// A inclinação (roll/yaw) é aplicada só no filho "Model" (visual),
    /// assim a arte pode ser trocada e a inclinação nunca desalinha colliders ou a mira.
    /// </summary>
    public class ShipController : MonoBehaviour
    {
        [Header("Pistas")]
        [Tooltip("Quantidade de pistas.")]
        [SerializeField, Min(1)] private int laneCount = 4;

        [Tooltip("Distância (em unidades) entre o centro de uma pista e o da vizinha.")]
        [SerializeField, Min(0.1f)] private float laneWidth = 2.5f;

        [Tooltip("Pista inicial (0 = esquerda). Com 4 pistas não há centro: 1 ou 2 são as do meio.")]
        [SerializeField, Min(0)] private int startLane = 1;

        [Header("Movimento")]
        [Tooltip("Velocidade de avanço, em unidades por segundo.")]
        [SerializeField] private float forwardSpeed = 2f;

        [Tooltip("Tempo aproximado para chegar na pista nova. Maior = navio mais 'pesado' (mais inércia).")]
        [SerializeField, Range(0.50f, 5f)] private float laneChangeTime = 1.0f;

        [Header("Visual (inclinação)")]
        [Tooltip("Filho visual que vai inclinar. Normalmente o objeto 'Model'.")]
        [SerializeField] private Transform model;

        [Tooltip("Graus de roll (inclinação lateral) por unidade/s de velocidade lateral.")]
        [SerializeField] private float rollPerSpeed = 2.5f;
        [SerializeField] private float maxRoll = 20f;

        [Tooltip("Graus de yaw (proa virando para o lado) por unidade/s de velocidade lateral.")]
        [SerializeField] private float yawPerSpeed = 2f;
        [SerializeField] private float maxYaw = 12f;

        [Header("Eventos (ganchos para arte/som)")]
        [Tooltip("Disparado quando o navio escolhe uma pista nova. Recebe o índice da pista.")]
        public UnityEvent<int> onLaneChanged;

        /// <summary>Quantidade de pistas. Spawners usam isso para não duplicar a configuração.</summary>
        public int LaneCount => laneCount;

        /// <summary>Largura de cada pista.</summary>
        public float LaneWidth => laneWidth;

        /// <summary>Velocidade de avanço. Inimigos usam para calcular o tempo de aproximação.</summary>
        public float ForwardSpeed => forwardSpeed;

        /// <summary>Pista para onde o navio está indo (ou já está).</summary>
        public int CurrentLane { get; private set; }

        /// <summary>Velocidade lateral atual. Útil para efeitos (espuma, som de curva).</summary>
        public float LateralVelocity => xVelocity;

        private float xVelocity;          // "memória" de velocidade que o SmoothDamp usa entre frames
        private InputAction laneLeft;
        private InputAction laneRight;

        private void Awake()
        {
            // Começa exatamente no centro da pista inicial.
            CurrentLane = Mathf.Clamp(startLane, 0, laneCount - 1);
            Vector3 p = transform.position;
            p.x = GetLaneX(CurrentLane);
            transform.position = p;

            // Ações de input criadas por código: não dependem de nenhum asset
            // e funcionam com teclado (A/D e setas) e gamepad (d-pad e analógico).
            laneLeft = new InputAction("LaneLeft", InputActionType.Button);
            laneLeft.AddBinding("<Keyboard>/a");
            laneLeft.AddBinding("<Keyboard>/leftArrow");
            laneLeft.AddBinding("<Gamepad>/dpad/left");
            laneLeft.AddBinding("<Gamepad>/leftStick/left");

            laneRight = new InputAction("LaneRight", InputActionType.Button);
            laneRight.AddBinding("<Keyboard>/d");
            laneRight.AddBinding("<Keyboard>/rightArrow");
            laneRight.AddBinding("<Gamepad>/dpad/right");
            laneRight.AddBinding("<Gamepad>/leftStick/right");
        }

        private void OnEnable()
        {
            laneLeft.Enable();
            laneRight.Enable();
        }

        private void OnDisable()
        {
            laneLeft.Disable();
            laneRight.Disable();
        }

        private void OnDestroy()
        {
            laneLeft?.Dispose();
            laneRight?.Dispose();
        }

        private void Update()
        {
            // 1) Input: cada toque escolhe a pista vizinha. Funciona até no meio de uma
            //    troca, então o jogador pode "corrigir" a rota (isso é a antecipação).
            if (laneLeft.WasPressedThisFrame()) ChangeLane(-1);
            if (laneRight.WasPressedThisFrame()) ChangeLane(+1);

            // 2) Movimento e 3) visual.
            Move();
            ApplyTilt();
        }

        /// <summary>Muda a pista-alvo em uma direção (-1 esquerda, +1 direita).</summary>
        public void ChangeLane(int direction)
        {
            int target = Mathf.Clamp(CurrentLane + direction, 0, laneCount - 1);
            if (target == CurrentLane) return; // já está na borda

            CurrentLane = target;
            onLaneChanged?.Invoke(CurrentLane);
        }

        /// <summary>
        /// Posição X (mundo) do centro de uma pista. O conjunto de pistas fica centrado em X = 0.
        /// Com 4 pistas de 2.5: -3.75 | -1.25 | 1.25 | 3.75.
        /// </summary>
        public float GetLaneX(int lane)
        {
            return (lane - (laneCount - 1) * 0.5f) * laneWidth;
        }

        private void Move()
        {
            Vector3 p = transform.position;

            // SmoothDamp = "mola amortecida": acelera, desacelera e chega suave no alvo.
            // É isso que dá a sensação de inércia, sem precisar de física.
            p.x = Mathf.SmoothDamp(p.x, GetLaneX(CurrentLane), ref xVelocity, laneChangeTime);

            // Avanço constante. Time.deltaTime deixa a velocidade igual em qualquer FPS.
            p.z += forwardSpeed * Time.deltaTime;

            transform.position = p;
        }

        private void ApplyTilt()
        {
            if (model == null) return;

            // A inclinação acompanha a velocidade lateral: forte no meio da curva,
            // some sozinha quando o navio chega na pista.
            // Roll negativo no eixo Z = inclina para a direita (para onde está indo).
            float roll = Mathf.Clamp(-xVelocity * rollPerSpeed, -maxRoll, maxRoll);
            float yaw = Mathf.Clamp(xVelocity * yawPerSpeed, -maxYaw, maxYaw);

            model.localRotation = Quaternion.Euler(0f, yaw, roll);
        }

        // Desenha o centro de cada pista na aba Scene (só no editor), para debug.
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            float z = transform.position.z;
            for (int i = 0; i < laneCount; i++)
            {
                float x = GetLaneX(i);
                Gizmos.DrawLine(new Vector3(x, 0.05f, z - 5f), new Vector3(x, 0.05f, z + 30f));
            }
        }
    }
}
