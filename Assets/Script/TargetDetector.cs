using UnityEngine;

public class TargetDetector : MonoBehaviour
{
    [Header("Detection Settings")]
    [SerializeField] private float detectionRadius = 150f;
    [SerializeField] private float fieldOfViewAngle = 100f;
    [SerializeField] private LayerMask targetLayer;

    [Header("Attack Range")]
    [SerializeField] private float attackRange = 60f;

    private Transform currentTarget;
    private readonly Collider[] overlapBuffer = new Collider[16];

    public Transform CurrentTarget => currentTarget;
    public bool HasTarget => currentTarget != null;
    public float DistanceToTarget => currentTarget != null
        ? Vector3.Distance(transform.position, currentTarget.position)
        : Mathf.Infinity;
    public bool TargetInAttackRange => DistanceToTarget <= attackRange;

    private float scanTimer;
    private const float ScanInterval = 0.2f;

    private void Update()
    {
        scanTimer -= Time.deltaTime;
        if (scanTimer <= 0f)
        {
            scanTimer = ScanInterval;
            ScanForTarget();
        }
    }

    private void ScanForTarget()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, detectionRadius, overlapBuffer, targetLayer);

        Transform bestTarget = null;
        float bestDistance = Mathf.Infinity;

        for (int i = 0; i < count; i++)
        {
            Transform candidate = overlapBuffer[i].transform;
            Vector3 toCandidate = candidate.position - transform.position;

            float angle = Vector3.Angle(transform.forward, toCandidate);
            if (angle > fieldOfViewAngle * 0.5f) continue;

            float distance = toCandidate.magnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestTarget = candidate;
            }
        }

        currentTarget = bestTarget;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
