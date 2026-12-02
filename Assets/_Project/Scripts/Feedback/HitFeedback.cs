using System.Collections;
using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// "Suco" do impacto: tudo que faz um acerto parecer forte, num componente só.
    ///   1) Flash:          o modelo fica de uma cor sólida por alguns centésimos de segundo.
    ///   2) Squash & stretch: o modelo achata e volta, como se absorvesse o golpe.
    ///   3) Hit-stop:       o jogo congela por um instante.
    ///   4) Tremor de câmera.
    ///
    /// Não sabe nada de vida ou dano: só expõe Play() e PlayHeavy().
    /// Quem chama são os eventos (PlayerHealth.onDamaged, EnemyShip.onHit...), ligados no Inspector.
    /// Funciona com qualquer arte: pega todos os Renderers dentro do "model".
    ///   - Modelo 3D: troca o material pelo flashMaterial (cor sólida).
    ///   - Sprite (shader VascoRunner/PixelSprite): liga o "_Flash" do próprio material,
    ///     assim só o desenho fica branco, com o contorno do sprite.
    /// </summary>
    public class HitFeedback : MonoBehaviour
    {
        [Header("Alvo visual")]
        [Tooltip("O 'Model' (visual). Os renderers dentro dele piscam e ele achata.")]
        [SerializeField] private Transform model;

        [Header("1) Flash")]
        [Tooltip("Material de cor sólida (Unlit) usado no flash.")]
        [SerializeField] private Material flashMaterial;
        [SerializeField, Min(0f)] private float flashDuration = 0.08f;

        [Header("2) Squash & stretch")]
        [Tooltip("Escala no instante do impacto (multiplica a escala normal). X/Z largos e Y baixo = achatado.")]
        [SerializeField] private Vector3 squashScale = new Vector3(1.35f, 0.7f, 1.35f);
        [SerializeField, Min(0.01f)] private float squashDuration = 0.18f;

        [Header("3) Hit-stop")]
        [Tooltip("Segundos de congelamento. 0.03 a 0.08 = leve; 0.1+ = pesado.")]
        [SerializeField, Min(0f)] private float hitStop = 0.05f;

        [Header("4) Tremor de câmera")]
        [SerializeField, Min(0f)] private float shakeStrength = 0.12f;
        [SerializeField, Min(0f)] private float shakeDuration = 0.15f;

        [Header("Golpe forte (afundar / morrer)")]
        [Tooltip("PlayHeavy multiplica hit-stop, tremor e squash por este valor.")]
        [SerializeField, Min(1f)] private float heavyMultiplier = 2.5f;

        private static readonly int FlashId = Shader.PropertyToID("_Flash");

        private Renderer[] renderers;
        private Material[][] originalMaterials;
        private Material[][] flashMaterials;
        private bool[] usesFlashProperty; // true = sprite: pinta via _Flash em vez de trocar o material
        private bool hasFlashProperty;
        private MaterialPropertyBlock flashBlock;
        private Vector3 baseScale;
        private Coroutine flashRoutine;
        private Coroutine squashRoutine;

        private Transform Visual => model != null ? model : transform;

        private void Awake()
        {
            baseScale = Visual.localScale;

            // Guarda os materiais originais e prepara as listas de "flash" uma vez só
            // (evita criar arrays durante o jogo).
            renderers = Visual.GetComponentsInChildren<Renderer>(true);
            originalMaterials = new Material[renderers.Length][];
            flashMaterials = new Material[renderers.Length][];
            usesFlashProperty = new bool[renderers.Length];
            flashBlock = new MaterialPropertyBlock();
            for (int i = 0; i < renderers.Length; i++)
            {
                originalMaterials[i] = renderers[i].sharedMaterials;
                Material first = originalMaterials[i].Length > 0 ? originalMaterials[i][0] : null;
                usesFlashProperty[i] = first != null && first.HasProperty(FlashId);
                hasFlashProperty |= usesFlashProperty[i];
                flashMaterials[i] = new Material[originalMaterials[i].Length];
                for (int m = 0; m < flashMaterials[i].Length; m++) flashMaterials[i][m] = flashMaterial;
            }
        }

        /// <summary>Acerto normal.</summary>
        public void Play() => Run(1f);

        /// <summary>Acerto final (inimigo afundando, jogador perdendo a última vida).</summary>
        public void PlayHeavy() => Run(heavyMultiplier);

        private void Run(float intensity)
        {
            if (!isActiveAndEnabled) return;

            if ((flashMaterial != null || hasFlashProperty) && flashDuration > 0f)
            {
                if (flashRoutine != null) StopCoroutine(flashRoutine);
                flashRoutine = StartCoroutine(FlashRoutine());
            }

            if (squashRoutine != null) StopCoroutine(squashRoutine);
            squashRoutine = StartCoroutine(SquashRoutine(intensity));

            HitStop.Freeze(hitStop * intensity);
            CameraFollow.Shake(shakeStrength * intensity, shakeDuration * intensity);
        }

        // Os efeitos usam tempo REAL (unscaled): assim continuam visíveis durante o hit-stop.
        private IEnumerator FlashRoutine()
        {
            SetFlash(true);
            yield return new WaitForSecondsRealtime(flashDuration);
            SetFlash(false);
            flashRoutine = null;
        }

        private IEnumerator SquashRoutine(float intensity)
        {
            // No impacto: achatado. Depois volta suave ao normal.
            Vector3 squashed = Vector3.Scale(baseScale, Vector3.LerpUnclamped(Vector3.one, squashScale, Mathf.Min(intensity, 1.5f)));
            float t = 0f;
            while (t < squashDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = 1f - Mathf.Clamp01(t / squashDuration); // 1 → 0
                Visual.localScale = Vector3.LerpUnclamped(baseScale, squashed, k * k); // "ease out"
                yield return null;
            }
            Visual.localScale = baseScale;
            squashRoutine = null;
        }

        private void SetFlash(bool on)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;

                if (usesFlashProperty[i])
                {
                    r.GetPropertyBlock(flashBlock);
                    flashBlock.SetFloat(FlashId, on ? 1f : 0f);
                    r.SetPropertyBlock(flashBlock);
                }
                else if (flashMaterial != null)
                {
                    r.sharedMaterials = on ? flashMaterials[i] : originalMaterials[i];
                }
            }
        }

        private void OnDisable()
        {
            // Se o objeto sumir no meio do efeito, não deixa ele "travado" branco ou achatado.
            SetFlash(false);
            Visual.localScale = baseScale;
        }
    }
}
