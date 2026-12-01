using System;
using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Bala de canhão: anda em linha reta e machuca o primeiro IDamageable do time oposto.
    /// Passa por cima das pedras (a bala vai em arco), para que pedras não "protejam" inimigos.
    ///
    /// Precisa de: Collider com Is Trigger + Rigidbody kinematic no mesmo objeto.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private float speed = 35f;
        [Tooltip("Segundos até sumir se não acertar nada.")]
        [SerializeField] private float lifetime = 1.5f;
        [SerializeField, Min(1)] private int damage = 1;

        private Vector3 direction;
        private Team team;
        private float timer;
        private bool inFlight;
        private Action<Projectile> onFinished;

        /// <summary>
        /// Dispara a bala. "finished" diz o que fazer quando ela termina
        /// (devolver para o pool). Se for null, a bala é destruída.
        /// </summary>
        public void Launch(Vector3 position, Vector3 dir, Team shooterTeam, Action<Projectile> finished)
        {
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(dir));
            direction = dir.normalized;
            team = shooterTeam;
            timer = lifetime;
            onFinished = finished;
            inFlight = true;
        }

        private void Update()
        {
            if (!inFlight) return;

            transform.position += direction * (speed * Time.deltaTime);
            timer -= Time.deltaTime;
            if (timer <= 0f) Finish();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!inFlight) return;

            var target = other.GetComponentInParent<IDamageable>();
            if (target == null || target.Team == team) return; // pedra, água ou aliado: ignora

            target.TakeHit(damage);
            Finish();
        }

        private void Finish()
        {
            // A flag evita devolver a mesma bala duas vezes ao pool no mesmo frame.
            if (!inFlight) return;
            inFlight = false;

            if (onFinished != null) onFinished(this);
            else Destroy(gameObject);
        }
    }
}
