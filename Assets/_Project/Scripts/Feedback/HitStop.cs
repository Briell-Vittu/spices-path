using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Hit-stop (ou "freeze frame"): congela o jogo por uma fração de segundo no impacto.
    /// É o truque que faz um golpe "pesar": o cérebro registra o momento do acerto.
    ///
    /// Uso: HitStop.Freeze(0.05f) de qualquer lugar. O objeto que controla o tempo
    /// é criado sozinho na primeira vez.
    /// </summary>
    public class HitStop : MonoBehaviour
    {
        // Quase zero (e não zero) para sabermos que fomos NÓS que mexemos no tempo,
        // e não a tela final do LevelManager (que usa exatamente 0).
        private const float FrozenTimeScale = 0.02f;

        private static HitStop instance;
        private float remaining;
        private bool active;

        public static void Freeze(float seconds)
        {
            if (seconds <= 0f) return;

            // Se o tempo já está alterado por outro sistema (pausa, tela final), não interfere.
            bool alreadyOurs = instance != null && instance.active;
            if (!alreadyOurs && Time.timeScale < 0.99f) return;

            if (instance == null) instance = new GameObject("[HitStop]").AddComponent<HitStop>();

            instance.remaining = Mathf.Max(instance.remaining, seconds); // golpes seguidos não somam, usam o maior
            instance.active = true;
            Time.timeScale = FrozenTimeScale;
        }

        private void Update()
        {
            if (!active) return;

            // unscaledDeltaTime: conta o tempo REAL, já que o tempo do jogo está quase parado.
            remaining -= Time.unscaledDeltaTime;
            if (remaining > 0f) return;

            active = false;
            remaining = 0f;
            if (Mathf.Approximately(Time.timeScale, FrozenTimeScale)) Time.timeScale = 1f;
        }
    }
}
