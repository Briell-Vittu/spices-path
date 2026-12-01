using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Responde "o jogador consegue VER este ponto?".
    /// Leva em conta duas coisas:
    ///   1) se o ponto está dentro da tela (viewport de 0 a 1);
    ///   2) se a neblina já não escondeu o ponto (câmera em perspectiva enxerga longe,
    ///      e a neblina é o que esconde os objetos nascendo no horizonte).
    /// Usado pelo spawner de pedras (pode sumir com pedras que ninguém vê)
    /// e pelo alerta "!" (some quando o inimigo fica realmente visível).
    /// </summary>
    public static class CameraVisibility
    {
        /// <summary>Fração da faixa de neblina a partir da qual o objeto conta como escondido.</summary>
        private const float FogHiddenFraction = 0.7f;

        /// <param name="viewportMargin">Folga além da borda (0.1 = 10% da tela). Conta objetos "meio na borda".</param>
        public static bool IsClearlyVisible(Camera cam, Vector3 worldPosition, float viewportMargin = 0f)
        {
            Vector3 vp = cam.WorldToViewportPoint(worldPosition); // z = distância até a câmera
            if (vp.z <= 0f) return false; // atrás da câmera

            bool insideScreen = vp.x >= -viewportMargin && vp.x <= 1f + viewportMargin
                             && vp.y >= -viewportMargin && vp.y <= 1f + viewportMargin;

            return insideScreen && !IsHiddenByFog(vp.z);
        }

        /// <summary>A esta distância da câmera, a neblina já esconde o objeto?</summary>
        public static bool IsHiddenByFog(float distance)
        {
            if (!RenderSettings.fog || RenderSettings.fogMode != FogMode.Linear) return false;

            float limit = Mathf.Lerp(RenderSettings.fogStartDistance, RenderSettings.fogEndDistance, FogHiddenFraction);
            return distance > limit;
        }
    }
}
