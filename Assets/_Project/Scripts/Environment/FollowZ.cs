using UnityEngine;

namespace VascoRunner
{
    /// <summary>
    /// Faz este objeto acompanhar o alvo só no eixo Z (avanço).
    /// Usado no oceano e nas linhas das pistas: como a água é igual em todo lugar,
    /// basta ela "andar junto" com o navio para parecer infinita.
    /// A sensação de velocidade vem das pedras e inimigos passando.
    /// </summary>
    public class FollowZ : MonoBehaviour
    {
        [SerializeField] private Transform target;

        private float offsetZ;

        private void Start()
        {
            if (target == null)
            {
                Debug.LogWarning($"{name}: FollowZ sem alvo (target). Desativando.", this);
                enabled = false;
                return;
            }
            offsetZ = transform.position.z - target.position.z;
        }

        private void LateUpdate()
        {
            Vector3 p = transform.position;
            p.z = target.position.z + offsetZ;
            transform.position = p;
        }
    }
}
