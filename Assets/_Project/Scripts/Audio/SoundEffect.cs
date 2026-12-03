using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Um efeito sonoro com Play(), para ligar em qualquer evento no Inspector
    /// (PlayerShooter.onShoot, EnemyShip.onSunk, PlayerHealth.onDamaged...).
    ///
    /// Cada Play() sorteia um tom (pitch) um pouco diferente: o mesmo tiro repetido
    /// 4 vezes por segundo soa natural, e não como uma gravação em loop.
    ///
    /// "Tocar solto": o som toca num objeto temporário. Use em eventos de quem vai ser
    /// destruído logo em seguida (ex.: explosão do navio que afunda), senão o som é cortado.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SoundEffect : MonoBehaviour
    {
        [SerializeField] private AudioClip clip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.8f;

        [Tooltip("Tom mínimo e máximo sorteado a cada Play. 1 = original; menor = mais grave.")]
        [SerializeField] private Vector2 pitchRange = new Vector2(0.95f, 1.05f);

        [Tooltip("Toca num objeto temporário, que sobrevive mesmo se este objeto for destruído.")]
        [SerializeField] private bool playDetached;

        private AudioSource source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // 2D: mesmo volume em qualquer ponto da tela
        }

        public void Play()
        {
            if (clip == null) return;

            float pitch = Random.Range(pitchRange.x, pitchRange.y);
            if (!playDetached)
            {
                source.pitch = pitch;
                source.PlayOneShot(clip, volume); // vários tiros podem se sobrepor
                return;
            }

            var temp = new GameObject($"Som_{clip.name}");
            var tempSource = temp.AddComponent<AudioSource>();
            tempSource.spatialBlend = 0f;
            tempSource.pitch = pitch;
            tempSource.PlayOneShot(clip, volume);
            Destroy(temp, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }
    }
}
