using UnityEngine;

public class Missile : MonoBehaviour
{
    [Header("Flight")]
    [SerializeField] private float speed = 45f;
    [SerializeField] private float turnRate = 120f; // độ/giây, tên lửa rẽ nhanh hơn máy bay
    [SerializeField] private float lifetime = 8f;

    [Header("Damage")]
    [SerializeField] private float damage = 40f;
    [SerializeField] private float explosionRadius = 5f;
    [SerializeField] private LayerMask damageableLayer;

    [Header("VFX (tuỳ chọn)")]
    [SerializeField] private GameObject explosionEffectPrefab;

    private Transform target;
    private GameObject owner;
    private float lifeTimer;

    public void Initialize(Transform homingTarget, GameObject firedBy)
    {
        target = homingTarget;
        owner = firedBy;
        lifeTimer = lifetime;
    }

    private void OnEnable()
    {
        // Reset trạng thái mỗi lần lấy ra từ pool, tránh mang giá trị cũ từ lần bắn trước
        lifeTimer = lifetime;
    }

    private void Update()
    {
        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            Explode();
            return;
        }

        HomeTowardsTarget();
        transform.position += transform.forward * (speed * Time.deltaTime);
    }

    private void HomeTowardsTarget()
    {
        if (target == null) return;

        Vector3 direction = (target.position - transform.position).normalized;
        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnRate * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (owner != null && other.transform.root.gameObject == owner) return; // không tự trúng chủ
        if (((1 << other.gameObject.layer) & damageableLayer) == 0) return;

        Explode();
    }

    private void Explode()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, explosionRadius, damageableLayer);
        foreach (Collider hit in hits)
        {
            IDamageable damageable = hit.GetComponentInParent<IDamageable>();
            damageable?.TakeDamage(damage);
        }

        if (explosionEffectPrefab != null)
            Instantiate(explosionEffectPrefab, transform.position, Quaternion.identity);

        target = null;
        owner = null;
        PoolManager.Instance.Release(gameObject);
    }
}
