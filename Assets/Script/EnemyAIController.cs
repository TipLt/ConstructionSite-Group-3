using UnityEngine;

public enum EnemyState { Patrol, Chase, Attack, Evade, Dead }

[RequireComponent(typeof(TargetDetector))]
[RequireComponent(typeof(EnemyFlightMovement))]
public class EnemyAIController : MonoBehaviour, IDamageable
{
    [Header("Patrol")]
    [SerializeField] private Transform[] patrolWaypoints;
    [SerializeField] private float waypointReachDistance = 15f;

    [Header("State Thresholds")]
    [SerializeField] private float evadeHealthPercent = 0.3f;
    [SerializeField] private float evadeDuration = 3f;

    [Header("Health tạm thời (sẽ thay bằng Health.cs riêng sau)")]
    [SerializeField] private float maxHealth = 100f;
    private float currentHealth;

    [Header("Weapon")]
    [SerializeField] private WeaponSystem weaponSystem;
    [SerializeField] private float missileFireChance = 0.3f;

    private TargetDetector detector;
    private EnemyFlightMovement flightMovement;

    private EnemyState currentState = EnemyState.Patrol;
    private int currentWaypointIndex;
    private float evadeTimer;
    private Vector3 evadeDirection;

    public EnemyState CurrentState => currentState;

    private void Awake()
    {
        detector = GetComponent<TargetDetector>();
        flightMovement = GetComponent<EnemyFlightMovement>();
        currentHealth = maxHealth;

        // Auto-find weaponSystem if not assigned
        if (weaponSystem == null)
            weaponSystem = GetComponent<WeaponSystem>();
    }

    private void Update()
    {
        if (currentState == EnemyState.Dead) return;

        EvaluateStateTransition();
        RunCurrentState();
    }

    private void EvaluateStateTransition()
    {
        if (currentState == EnemyState.Evade)
        {
            evadeTimer -= Time.deltaTime;
            if (evadeTimer <= 0f)
                currentState = detector.HasTarget ? EnemyState.Chase : EnemyState.Patrol;
            return;
        }

        if (currentHealth / maxHealth <= evadeHealthPercent)
        {
            EnterEvade();
            return;
        }

        if (!detector.HasTarget)
        {
            currentState = EnemyState.Patrol;
            return;
        }

        currentState = detector.TargetInAttackRange ? EnemyState.Attack : EnemyState.Chase;
    }

    private void RunCurrentState()
    {
        switch (currentState)
        {
            case EnemyState.Patrol: RunPatrol(); break;
            case EnemyState.Chase: RunChase(); break;
            case EnemyState.Attack: RunAttack(); break;
            case EnemyState.Evade: RunEvade(); break;
        }
    }

    private void RunPatrol()
    {
        flightMovement.SetSpeedMode(FlightSpeedMode.Cruise);
        if (patrolWaypoints == null || patrolWaypoints.Length == 0) return;

        Transform waypoint = patrolWaypoints[currentWaypointIndex];
        flightMovement.SetTargetPoint(waypoint.position);

        if (Vector3.Distance(transform.position, waypoint.position) <= waypointReachDistance)
            currentWaypointIndex = (currentWaypointIndex + 1) % patrolWaypoints.Length;
    }

    private void RunChase()
    {
        flightMovement.SetSpeedMode(FlightSpeedMode.Attack);
        if (detector.HasTarget) flightMovement.SetTargetPoint(PredictTargetPosition());
    }

    private void RunAttack()
    {
        flightMovement.SetSpeedMode(FlightSpeedMode.Attack);
        if (!detector.HasTarget) return;
        flightMovement.SetTargetPoint(PredictTargetPosition());

        if (weaponSystem == null) return;

        weaponSystem.TryFireGun();

        if (weaponSystem.HasMissileAmmo && Random.value < missileFireChance * Time.deltaTime)
            weaponSystem.TryFireMissile(detector.CurrentTarget);
    }

    private void EnterEvade()
    {
        currentState = EnemyState.Evade;
        evadeTimer = evadeDuration;

        Vector3 randomOffset = new Vector3(Random.Range(-1f, 1f), Random.Range(-0.5f, 0.5f), 0f);
        evadeDirection = transform.TransformDirection(randomOffset.normalized);
    }

    private void RunEvade()
    {
        flightMovement.SetSpeedMode(FlightSpeedMode.Evade);
        Vector3 evadePoint = transform.position + evadeDirection * 60f + transform.forward * 30f;
        flightMovement.SetTargetPoint(evadePoint);
    }

    private Vector3 PredictTargetPosition()
    {
        Transform target = detector.CurrentTarget;
        Rigidbody targetRb = target.GetComponent<Rigidbody>();
        if (targetRb == null) return target.position;

        float distance = Vector3.Distance(transform.position, target.position);
        float timeToReach = distance / Mathf.Max(flightMovement.CurrentSpeed, 1f);
        return target.position + targetRb.linearVelocity * timeToReach;
    }

    // Gọi từ WeaponSystem/Missile khi enemy trúng đạn
    public void TakeDamage(float amount)
    {
        if (currentState == EnemyState.Dead) return;

        currentHealth -= amount;
        if (currentHealth <= 0f)
        {
            currentState = EnemyState.Dead;
            flightMovement.enabled = false;
            // Disable collider
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            // Explosion VFX
            ExplosionHelper.Spawn(transform.position, 2f);
            // Destroy after a short delay
            Destroy(gameObject, 2f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (patrolWaypoints == null) return;
        Gizmos.color = Color.cyan;
        for (int i = 0; i < patrolWaypoints.Length; i++)
        {
            if (patrolWaypoints[i] == null) continue;
            Gizmos.DrawSphere(patrolWaypoints[i].position, 3f);
            Transform next = patrolWaypoints[(i + 1) % patrolWaypoints.Length];
            if (next != null) Gizmos.DrawLine(patrolWaypoints[i].position, next.position);
        }
    }
}
