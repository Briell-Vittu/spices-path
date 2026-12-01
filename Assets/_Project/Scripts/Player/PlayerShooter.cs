using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Pool;

namespace VascoRunner
{
    /// <summary>
    /// Canhão de proa do Vasco: atira SÓ em linha reta para frente (+Z).
    /// Segurar o botão atira em sequência, respeitando a cadência.
    /// A munição é limitada: quando acaba, recarrega sozinho (ou antes, com R).
    /// Durante a recarga o navio fica sem atirar: é aí que mora a tensão.
    /// </summary>
    public class PlayerShooter : MonoBehaviour
    {
        [SerializeField] private Projectile projectilePrefab;

        [Tooltip("Ponto de onde a bala sai. Fica no objeto de lógica (não inclina com o Model).")]
        [SerializeField] private Transform muzzle;

        [Tooltip("Tiros por segundo segurando o botão.")]
        [SerializeField, Min(0.1f)] private float shotsPerSecond = 4f;

        [Header("Munição")]
        [Tooltip("Balas por carga.")]
        [SerializeField, Min(1)] private int maxAmmo = 6;

        [Tooltip("Segundos para recarregar a carga inteira.")]
        [SerializeField, Min(0.1f)] private float reloadTime = 2f;

        [Header("Eventos (arte/som)")]
        [Tooltip("A cada tiro. Ligue aqui o som do canhão e a fumaça da proa.")]
        public UnityEvent onShoot;
        public UnityEvent onReloadStarted;
        public UnityEvent onReloadFinished;

        public int CurrentAmmo { get; private set; }
        public int MaxAmmo => maxAmmo;
        public bool IsReloading { get; private set; }

        /// <summary>Progresso da recarga, de 0 a 1. O HUD usa para encher a barra.</summary>
        public float ReloadProgress => IsReloading ? Mathf.Clamp01(reloadTimer / reloadTime) : 1f;

        private InputAction fire;
        private InputAction reload;
        private ObjectPool<Projectile> pool;
        private PlayerHealth health;
        private float cooldown;
        private float reloadTimer;

        private void Awake()
        {
            health = GetComponent<PlayerHealth>();
            CurrentAmmo = maxAmmo;

            fire = new InputAction("Fire", InputActionType.Button);
            fire.AddBinding("<Keyboard>/space");
            fire.AddBinding("<Mouse>/leftButton"); // a arte do HUD mostra o mouse como botão de tiro
            fire.AddBinding("<Keyboard>/w");
            fire.AddBinding("<Keyboard>/upArrow");
            fire.AddBinding("<Gamepad>/buttonSouth");
            fire.AddBinding("<Gamepad>/rightTrigger");

            reload = new InputAction("Reload", InputActionType.Button);
            reload.AddBinding("<Keyboard>/r");
            reload.AddBinding("<Gamepad>/buttonWest");

            // Balas são criadas e destruídas o tempo todo: caso clássico de pooling.
            pool = new ObjectPool<Projectile>(
                createFunc: () => Instantiate(projectilePrefab),
                actionOnGet: p => p.gameObject.SetActive(true),
                actionOnRelease: p => p.gameObject.SetActive(false),
                // "if (p != null)": ao sair do Play, a Unity limpa os pools DEPOIS de destruir a cena.
                actionOnDestroy: p => { if (p != null) Destroy(p.gameObject); },
                collectionCheck: false,
                defaultCapacity: 16);
        }

        private void OnEnable()
        {
            fire.Enable();
            reload.Enable();
        }

        private void OnDisable()
        {
            fire.Disable();
            reload.Disable();
        }

        private void OnDestroy()
        {
            fire?.Dispose();
            reload?.Dispose();
        }

        private void Update()
        {
            cooldown -= Time.deltaTime;
            if (health != null && health.IsDead) return;

            if (IsReloading)
            {
                reloadTimer += Time.deltaTime;
                if (reloadTimer >= reloadTime) FinishReload();
                return; // recarregando: não atira
            }

            // Recarga manual: só faz sentido se a carga não estiver cheia.
            if (reload.WasPressedThisFrame() && CurrentAmmo < maxAmmo)
            {
                StartReload();
                return;
            }

            if (fire.IsPressed() && cooldown <= 0f)
            {
                Shoot();
                cooldown = 1f / shotsPerSecond;
            }
        }

        private void Shoot()
        {
            Projectile shot = pool.Get();
            shot.Launch(muzzle.position, Vector3.forward, Team.Player, pool.Release);
            CurrentAmmo--;
            onShoot?.Invoke();

            if (CurrentAmmo <= 0) StartReload(); // acabou: recarga automática
        }

        private void StartReload()
        {
            IsReloading = true;
            reloadTimer = 0f;
            onReloadStarted?.Invoke();
        }

        private void FinishReload()
        {
            IsReloading = false;
            CurrentAmmo = maxAmmo;
            onReloadFinished?.Invoke();
        }
    }
}
