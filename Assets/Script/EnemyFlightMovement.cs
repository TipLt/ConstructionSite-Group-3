using UnityEngine;

public enum FlightSpeedMode { Cruise, Attack, Evade }

public class EnemyFlightMovement : MonoBehaviour
{
    [Header("Speed Settings")]
    [SerializeField] private float cruiseSpeed = 20f;
    [SerializeField] private float attackSpeed = 28f;
    [SerializeField] private float evadeSpeed = 35f;
    [SerializeField] private float speedLerpRate = 2f;

    [Header("Turn Rate (degrees/sec)")]
    [SerializeField] private float maxTurnRate = 45f;

    [Header("Banking (tuỳ chọn)")]
    [SerializeField] private Transform visualModel;
    [SerializeField] private float maxBankAngle = 60f;
    [SerializeField] private float bankLerpSpeed = 4f;

    private float currentSpeed;
    private float targetSpeed;
    private Vector3 targetPoint;
    private bool hasTargetPoint;

    public float CurrentSpeed => currentSpeed;

    private void Start()
    {
        currentSpeed = cruiseSpeed;
        targetSpeed = cruiseSpeed;
        targetPoint = transform.position + transform.forward * 50f;

        // Auto-find visualModel if not assigned
        if (visualModel == null)
        {
            // Try common names for the model child
            string[] names = { "root", "F4_Phantom", "mq-9_reaper", "Model" };
            foreach (var n in names)
            {
                var t = transform.Find(n);
                if (t != null) { visualModel = t; break; }
            }
        }
    }

    public void SetTargetPoint(Vector3 point)
    {
        targetPoint = point;
        hasTargetPoint = true;
    }

    public void SetSpeedMode(FlightSpeedMode mode)
    {
        targetSpeed = mode switch
        {
            FlightSpeedMode.Cruise => cruiseSpeed,
            FlightSpeedMode.Attack => attackSpeed,
            FlightSpeedMode.Evade => evadeSpeed,
            _ => cruiseSpeed
        };
    }

    private void Update()
    {
        if (!hasTargetPoint) return;

        RotateTowardsTarget();
        MoveForward();
        UpdateSpeed();
        UpdateBanking();
    }

    private void RotateTowardsTarget()
    {
        Vector3 direction = (targetPoint - transform.position).normalized;
        if (direction.sqrMagnitude < 0.0001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
        float maxDelta = maxTurnRate * Time.deltaTime;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, maxDelta);
    }

    private void MoveForward()
    {
        transform.position += transform.forward * (currentSpeed * Time.deltaTime);
    }

    private void UpdateSpeed()
    {
        currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, speedLerpRate * Time.deltaTime);
    }

    private void UpdateBanking()
    {
        if (visualModel == null) return;

        Vector3 localTarget = transform.InverseTransformPoint(targetPoint);
        float yawAngle = Mathf.Atan2(localTarget.x, localTarget.z) * Mathf.Rad2Deg;
        float targetBank = Mathf.Clamp(-yawAngle, -maxBankAngle, maxBankAngle);

        Vector3 currentEuler = visualModel.localEulerAngles;
        float currentZ = currentEuler.z > 180f ? currentEuler.z - 360f : currentEuler.z;
        float newZ = Mathf.LerpAngle(currentZ, targetBank, bankLerpSpeed * Time.deltaTime);

        visualModel.localRotation = Quaternion.Euler(currentEuler.x, currentEuler.y, newZ);
    }
}
