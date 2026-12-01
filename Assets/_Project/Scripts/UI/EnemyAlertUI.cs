using System.Collections.Generic;
using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Alerta "!" de inimigo chegando. Enquanto o inimigo está FORA da tela,
    /// um ícone fica preso na borda, no ponto por onde ele vai entrar, pulsando.
    /// Quando o inimigo aparece na tela, o alerta some (já cumpriu o papel).
    ///
    /// Como funciona: Camera.WorldToScreenPoint converte a posição 3D do inimigo
    /// em pixels da tela. Se o ponto cai fora da tela, "prendemos" ele na borda com Clamp.
    /// </summary>
    public class EnemyAlertUI : MonoBehaviour
    {
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private Camera cam;
        [Tooltip("Ícone modelo (fica escondido). Cada alerta é uma cópia dele.")]
        [SerializeField] private RectTransform alertTemplate;

        [Tooltip("Distância da borda da tela, em pixels.")]
        [SerializeField] private float edgeMargin = 60f;
        [SerializeField] private float pulseSpeed = 12f;
        [SerializeField] private float pulseAmount = 0.15f;

        private class Alert
        {
            public EnemyShip enemy;
            public RectTransform icon;
        }

        private readonly List<Alert> alerts = new List<Alert>();

        private void Awake()
        {
            alertTemplate.gameObject.SetActive(false);
            if (cam == null) cam = Camera.main;
        }

        private void OnEnable() => spawner.onEnemySpawned.AddListener(Track);
        private void OnDisable() => spawner.onEnemySpawned.RemoveListener(Track);

        private void Track(EnemyShip enemy)
        {
            RectTransform icon = Instantiate(alertTemplate, transform);
            icon.gameObject.SetActive(true);
            alerts.Add(new Alert { enemy = enemy, icon = icon });
        }

        // LateUpdate: o inimigo e a câmera já se moveram neste frame.
        private void LateUpdate()
        {
            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;

            for (int i = alerts.Count - 1; i >= 0; i--)
            {
                Alert alert = alerts[i];

                // Inimigo afundou/sumiu antes de entrar na tela.
                if (alert.enemy == null)
                {
                    Remove(i);
                    continue;
                }

                // Inimigo já dá para ver (na tela e fora da neblina): o alerta cumpriu o papel.
                Vector3 enemyPosition = alert.enemy.transform.position;
                if (CameraVisibility.IsClearlyVisible(cam, enemyPosition))
                {
                    Remove(i);
                    continue;
                }

                // Fora da tela: o ícone fica preso na borda mais próxima.
                // Dentro da tela mas na neblina: o ícone fica bem onde ele vai surgir.
                Vector3 screen = cam.WorldToScreenPoint(enemyPosition);
                screen.x = Mathf.Clamp(screen.x, edgeMargin, Screen.width - edgeMargin);
                screen.y = Mathf.Clamp(screen.y, edgeMargin, Screen.height - edgeMargin);

                // Num Canvas "Screen Space - Overlay", position É a posição em pixels da tela.
                alert.icon.position = new Vector3(screen.x, screen.y, 0f);
                alert.icon.localScale = Vector3.one * pulse;
            }
        }

        private void Remove(int index)
        {
            Destroy(alerts[index].icon.gameObject);
            alerts.RemoveAt(index);
        }
    }
}
