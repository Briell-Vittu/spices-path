using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Toca uma trilha em loop, entrando aos poucos (fade-in) para não "estourar" ao abrir a cena.
    /// Usado no menu inicial; serve igual para a música das fases ou do boss.
    ///
    /// O volume pode ser ajustado no Inspector durante o Play.
    /// Observação (WebGL/itch.io): o navegador só libera o som depois do primeiro clique
    /// do jogador na página. Isso é regra do navegador, não um erro do jogo.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class MusicPlayer : MonoBehaviour
    {
        [Tooltip("Volume da música (0 a 1).")]
        [SerializeField, Range(0f, 1f)] private float volume = 0.6f;

        [Tooltip("Segundos para a música subir do silêncio até o volume.")]
        [SerializeField, Min(0f)] private float fadeInTime = 1.5f;

        private AudioSource source;
        private float elapsed;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.volume = fadeInTime > 0f ? 0f : volume;
            source.Play();
        }

        private void Update()
        {
            // Tempo real: o fade funciona mesmo com o jogo pausado (Time.timeScale = 0).
            elapsed += Time.unscaledDeltaTime;
            float fade = fadeInTime > 0f ? Mathf.Clamp01(elapsed / fadeInTime) : 1f;
            source.volume = volume * fade;
        }
    }
}
