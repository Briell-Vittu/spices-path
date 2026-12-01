using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Obstáculo indestrutível (pedregulho). Se o navio encostar, perde vida.
    /// Precisa de um Collider marcado como "Is Trigger" no mesmo objeto.
    /// O navio tem um Rigidbody kinematic, que é o que faz o trigger funcionar.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Obstacle : MonoBehaviour
    {
        [Tooltip("Quantas vidas tira ao bater.")]
        [SerializeField, Min(1)] private int damage = 1;

        /// <summary>Pista em que a pedra está. Preenchido pelo ObstacleSpawner.</summary>
        public int Lane { get; set; }

        private void Reset()
        {
            // Ao adicionar o componente, já marca o collider como trigger.
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            // GetComponentInParent: funciona mesmo se o collider estiver num filho do navio.
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health != null) health.TakeHit(damage);
        }
    }
}
