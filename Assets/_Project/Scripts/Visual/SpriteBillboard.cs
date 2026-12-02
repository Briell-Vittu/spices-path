using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Faz um sprite 2D (a arte do grupo) ficar sempre de frente para a câmera no mundo 3D.
    ///
    /// Hierarquia esperada:
    ///   Vasco / Enemy / Rock (lógica)
    ///     └ Model   ← a lógica mexe aqui (inclinar na curva, girar ao afundar)
    ///         └ Sprite   ← ESTE script (gira para a câmera; o HitFeedback "achata" aqui)
    ///             └ Quad ← a imagem
    ///
    /// Três ajustes:
    ///   1) Pivô: o ponto da imagem que fica EXATAMENTE sobre a posição lógica (centro do casco na água).
    ///   2) Alinhar à pista: gira a imagem para a quilha seguir a direção da pista na tela
    ///      (a arte foi desenhada com a quilha num ângulo fixo; a pista na tela tem outro).
    ///   3) Copia a inclinação do Model: o barco continua "deitando" na curva e ao afundar.
    /// </summary>
    [DefaultExecutionOrder(100)] // depois da CameraFollow: usa a posição final da câmera no frame
    public class SpriteBillboard : MonoBehaviour
    {
        [Tooltip("Objeto que a lógica do jogo inclina/afunda. Vazio = o pai (Model).")]
        [SerializeField] private Transform follow;

        [Tooltip("A imagem (Quad), filha deste objeto.")]
        [SerializeField] private Transform quad;

        [Tooltip("Tamanho da imagem em unidades do mundo (o builder preenche).")]
        [SerializeField] private Vector2 spriteSize = new Vector2(2f, 2f);

        [Tooltip("Ponto da imagem (0 a 1) que fica sobre a posição lógica: o centro do casco na linha d'água. " +
                 "X: 0 = borda esquerda, 1 = direita. Y: 0 = base, 1 = topo.")]
        [SerializeField] private Vector2 pivot = new Vector2(0.5f, 0.15f);

        [Header("Alinhar à pista")]
        [Tooltip("Gira a imagem para a quilha acompanhar a direção da pista na tela.")]
        [SerializeField] private bool alignToLane = true;

        [Tooltip("Ângulo da quilha desenhada na imagem, em graus (linha de pixel art 2:1 = 26.57).")]
        [SerializeField, Range(-89f, 89f)] private float artKeelAngle = 26.57f;

        private const float WaterMargin = 0.02f; // folga para a base da imagem não "entrar" na água

        private Camera cam;

        private Transform Anchor => follow != null ? follow : transform.parent;

        private void LateUpdate()
        {
            if (cam == null)
            {
                cam = Camera.main;
                if (cam == null) return;
            }
            if (Anchor == null) return;

            Transform camTransform = cam.transform;
            Vector3 forward = camTransform.forward;
            Vector3 anchorPosition = Anchor.position;
            bool flipped = quad != null && quad.localScale.x < 0f;

            // --- 1) Pivô: a imagem é deslocada para o ponto "pivot" ficar na origem deste objeto.
            if (quad != null)
                quad.localPosition = new Vector3((0.5f - pivot.x) * spriteSize.x, (0.5f - pivot.y) * spriteSize.y, 0f);

            // --- 2) Rotação: de frente para a câmera + giro na tela (roll).
            float roll = 0f;

            // 2a) Inclinação do Model (curva / naufrágio) vista pela câmera.
            Vector3 modelUp = Vector3.ProjectOnPlane(Anchor.up, forward);
            if (modelUp.sqrMagnitude > 0.0001f) roll += Vector3.SignedAngle(camTransform.up, modelUp, forward);

            // 2b) Quilha da arte → direção da pista na tela.
            //     A direção da pista na tela muda um pouco de pista para pista (perspectiva),
            //     por isso é calculada a cada frame no ponto onde o barco está.
            if (alignToLane)
            {
                Vector3 a = cam.WorldToScreenPoint(anchorPosition);
                Vector3 b = cam.WorldToScreenPoint(anchorPosition + Vector3.forward);
                Vector2 laneOnScreen = new Vector2(b.x - a.x, b.y - a.y);
                if (laneOnScreen.sqrMagnitude > 0.01f)
                {
                    Vector3 laneDirection = (camTransform.right * laneOnScreen.x + camTransform.up * laneOnScreen.y).normalized;
                    float keel = (flipped ? 180f - artKeelAngle : artKeelAngle) * Mathf.Deg2Rad;
                    Vector3 keelDirection = camTransform.right * Mathf.Cos(keel) + camTransform.up * Mathf.Sin(keel);
                    if (Vector3.Dot(keelDirection, laneDirection) < 0f) laneDirection = -laneDirection; // reta: tanto faz o sentido
                    roll += Vector3.SignedAngle(keelDirection, laneDirection, forward);
                }
            }

            transform.rotation = Quaternion.AngleAxis(roll, forward) * camTransform.rotation;

            // --- 3) Posição: o pivô vai para cima da posição lógica, mas "puxado" na direção da câmera
            //     (no mesmo raio de visão, então na tela fica no mesmo ponto) até a parte de baixo
            //     da imagem sair de dentro da água. Sem isso, o oceano cortaria a base do casco.
            float rollRad = roll * Mathf.Deg2Rad;
            float extentBelow = pivot.y * spriteSize.y * Mathf.Abs(Mathf.Cos(rollRad))
                              + Mathf.Max(pivot.x, 1f - pivot.x) * spriteSize.x * Mathf.Abs(Mathf.Sin(rollRad));
            float drop = extentBelow * Mathf.Max(camTransform.up.y, 0f); // quanto a base desce no mundo

            Vector3 rayToAnchor = (anchorPosition - camTransform.position).normalized;
            float pullBack = (drop + WaterMargin) / Mathf.Max(-rayToAnchor.y, 0.1f);
            transform.position = anchorPosition - rayToAnchor * pullBack;
        }
    }
}
