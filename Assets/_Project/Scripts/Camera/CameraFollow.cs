using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Câmera que acompanha o navio no eixo de avanço (Z), mantendo o ângulo da cena.
    /// Por padrão NÃO acompanha a troca de pistas (X): assim o jogador vê o navio
    /// se deslocar na tela, o que deixa a troca de pista mais legível.
    ///
    /// Também faz o tremor de câmera: CameraFollow.Shake(força, duração) de qualquer script.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;

        [Tooltip("Se ligado, a câmera também acompanha a troca de pistas (eixo X).")]
        [SerializeField] private bool followX = false;

        private static CameraFollow main; // a câmera do jogo (para o Shake estático)

        private Vector3 offset;
        private float fixedX;
        private float shakeStrength;
        private float shakeDuration;
        private float shakeTimeLeft;

        /// <summary>Treme a câmera. Se já estiver tremendo mais forte, mantém o mais forte.</summary>
        public static void Shake(float strength, float duration)
        {
            if (main == null || strength <= 0f || duration <= 0f) return;

            float currentStrength = main.shakeDuration > 0f
                ? main.shakeStrength * (main.shakeTimeLeft / main.shakeDuration)
                : 0f;
            if (strength < currentStrength) return;

            main.shakeStrength = strength;
            main.shakeDuration = duration;
            main.shakeTimeLeft = duration;
        }

        private void Awake() => main = this;

        private void Start()
        {
            if (target == null)
            {
                Debug.LogWarning($"{name}: CameraFollow sem alvo (target). Desativando.", this);
                enabled = false;
                return;
            }

            // Guarda a distância inicial câmera-navio: é o enquadramento montado na cena.
            offset = transform.position - target.position;
            fixedX = transform.position.x;
        }

        // LateUpdate roda DEPOIS de todos os Update. Assim a câmera usa a posição
        // final do navio neste frame, sem tremedeira (jitter).
        private void LateUpdate()
        {
            Vector3 p = target.position + offset;
            if (!followX) p.x = fixedX; // X guardado no Start: o tremor não "acumula"

            if (shakeTimeLeft > 0f)
            {
                // Tempo real: o tremor continua durante o hit-stop.
                shakeTimeLeft -= Time.unscaledDeltaTime;
                float fade = Mathf.Clamp01(shakeTimeLeft / shakeDuration); // diminui até parar
                p += Random.insideUnitSphere * (shakeStrength * fade);
            }

            transform.position = p;
        }
    }
}
