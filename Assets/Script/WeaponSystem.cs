using UnityEngine;

public class WeaponSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform gunMuzzle;
    [SerializeField] private Transform missileMuzzle;

    [Header("Gun (Hitscan)")]
    [SerializeField] private float gunDamage = 10f;
    [SerializeField] private float gunRange = 300f;
    [SerializeField] private float gunFireRate = 6f;
    [SerializeField] private LayerMask damageableLayer;
    [SerializeField] private LineRenderer tracerPrefab;

    [Header("Missile (Homing)")]
    [SerializeField] private Missile missilePrefab;
    [SerializeField] private float missileFireCooldown = 3f;
    [SerializeField] private int missileAmmo = 4;

    [Header("Pool Prewarm")]
    [SerializeField] private int missilePrewarmCount = 5;
    [SerializeField] private int tracerPrewarmCount = 20;

    private float gunCooldownTimer;
    private float missileCooldownTimer;
    private bool refsResolved;

    public bool HasMissileAmmo => missileAmmo > 0;

    private void Start()
    {
        ResolveRefs();
        if (missilePrefab != null)
            PoolManager.Instance.Prewarm(missilePrefab.gameObject, missilePrewarmCount);
        if (tracerPrefab != null)
            PoolManager.Instance.Prewarm(tracerPrefab.gameObject, tracerPrewarmCount);
    }

    /// <summary>
    /// Auto-find muzzle transforms by name. Called lazily if Start() hasn't run yet.
    /// </summary>
    private void ResolveRefs()
    {
        if (refsResolved) return;
        refsResolved = true;

        if (gunMuzzle == null)
        {
            // Try multiple search paths
            gunMuzzle = transform.Find("WeaponMounts/GunMuzzleL")
                     ?? transform.Find("GunMuzzleL")
                     ?? transform.Find("GunMuzzle")
                     ?? FindInChildren("GunMuzzle");
        }

        if (missileMuzzle == null)
        {
            missileMuzzle = transform.Find("WeaponMounts/MissileSpawnL")
                         ?? transform.Find("MissileSpawnL")
                         ?? transform.Find("MissileMuzzle")
                         ?? FindInChildren("MissileSpawn");
        }

        // Auto-set damageableLayer if not set
        if (damageableLayer.value == 0)
            damageableLayer = 1 << 8; // Layer 8 = Aircraft
    }

    private Transform FindInChildren(string nameStartsWith)
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child != transform && child.name.StartsWith(nameStartsWith))
                return child;
        }
        return null;
    }

    private void Update()
    {
        if (gunCooldownTimer > 0f) gunCooldownTimer -= Time.deltaTime;
        if (missileCooldownTimer > 0f) missileCooldownTimer -= Time.deltaTime;
    }

    public bool TryFireGun()
    {
        ResolveRefs(); // Ensure refs are set even if Start() was skipped

        if (gunMuzzle == null)
        {
            Debug.LogWarning($"[WeaponSystem] gunMuzzle is null on {gameObject.name}!");
            return false;
        }

        if (gunCooldownTimer > 0f) return false;
        gunCooldownTimer = 1f / gunFireRate;

        Vector3 origin = gunMuzzle.position;
        Vector3 direction = gunMuzzle.forward;

        if (Physics.Raycast(origin, direction, out RaycastHit hit, gunRange, damageableLayer))
        {
            if (hit.collider.transform.root == transform.root) return false;

            IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
            damageable?.TakeDamage(gunDamage);
            SpawnTracer(origin, hit.point);
        }
        else
        {
            SpawnTracer(origin, origin + direction * gunRange);
        }

        return true;
    }

    public bool TryFireMissile(Transform target)
    {
        ResolveRefs();

        if (missileCooldownTimer > 0f || missileAmmo <= 0 || missilePrefab == null) return false;
        if (target == null) return false;
        if (missileMuzzle == null)
        {
            Debug.LogWarning($"[WeaponSystem] missileMuzzle is null on {gameObject.name}!");
            return false;
        }

        missileCooldownTimer = missileFireCooldown;
        missileAmmo--;

        GameObject instanceObj = PoolManager.Instance.Get(missilePrefab.gameObject, missileMuzzle.position, missileMuzzle.rotation);
        Missile missileInstance = instanceObj.GetComponent<Missile>();
        missileInstance.Initialize(target, gameObject);

        return true;
    }

    private void SpawnTracer(Vector3 start, Vector3 end)
    {
        if (tracerPrefab == null) return;

        GameObject tracerObj = PoolManager.Instance.Get(tracerPrefab.gameObject, Vector3.zero, Quaternion.identity);
        LineRenderer tracer = tracerObj.GetComponent<LineRenderer>();
        tracer.SetPosition(0, start);
        tracer.SetPosition(1, end);
    }
}
