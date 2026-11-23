using UnityEngine;

/// <summary>
/// Shared kinematic flight controller for both player and AI aircraft.
/// Public input floats are driven each frame by <see cref="PlayerAircraftInput"/>
/// or <see cref="EnemyAIController"/>. Movement: rotate by input, then translate
/// along local +Z at the current speed.
/// </summary>
public class AircraftController : MonoBehaviour
{
    [Header("Speed")]
    [SerializeField] private float minSpeed = 20f;
    [SerializeField] private float maxSpeed = 45f;
    [SerializeField] private float acceleration = 8f;

    [Header("Maneuver Rates (deg/s)")]
    [Tooltip("Positive pitch input = nose up")]
    [SerializeField] private float pitchRate = 60f;
    [Tooltip("Positive yaw input = turn right")]
    [SerializeField] private float yawRate = 40f;
    [Tooltip("Positive roll input = bank right")]
    [SerializeField] private float rollRate = 60f;

    [Header("Auto-bank")]
    [Tooltip("Extra roll applied when yawing, so turns look like a banked turn")]
    [SerializeField] private float bankRollFactor = 0.6f;

    [Header("Altitude Limits")]
    [Tooltip("Aircraft cannot fly below this altitude (world Y). Set per-instance: higher for player, AI respects its own floor.")]
    [SerializeField] private float minAltitude = 8f;
    [Tooltip("Aircraft cannot fly above this altitude (world Y). 0 = no ceiling.")]
    [SerializeField] private float maxAltitude = 200f;
    [Tooltip("How strongly the controller pushes the aircraft back into the allowed altitude band (deg/s pitch correction).")]
    [SerializeField] private float altitudeRecoveryPitch = 90f;

    // ── Control inputs (set every frame) ──────────────────
    [HideInInspector] public float PitchInput;
    [HideInInspector] public float YawInput;
    [HideInInspector] public float RollInput;
    [HideInInspector] public float ThrustInput;

    public float CurrentSpeed { get; private set; }
    public float MinSpeed     => minSpeed;
    public float MaxSpeed     => maxSpeed;
    /// <summary>World-space velocity this frame.</summary>
    public Vector3 Velocity   => transform.forward * CurrentSpeed;

    private void Start()
    {
        CurrentSpeed = minSpeed;
    }

    private void Update()
    {
        // Thrust
        CurrentSpeed = Mathf.Clamp(
            CurrentSpeed + ThrustInput * acceleration * Time.deltaTime,
            minSpeed, maxSpeed);

        // Rotation — matches the original UAVController convention:
        //   Pitch: Vector3.right +θ = nose up   (matches GetAxis("Vertical"))
        //   Yaw:   Vector3.up    +θ = turn right (matches GetAxis("Horizontal"))
        //   Roll:  Vector3.back   +θ = bank right (matches E key)
        float bank = YawInput * bankRollFactor;
        float roll = RollInput + bank;

        transform.Rotate(Vector3.right * PitchInput * pitchRate * Time.deltaTime, Space.Self);
        transform.Rotate(Vector3.up    * YawInput   * yawRate   * Time.deltaTime, Space.Self);
        transform.Rotate(Vector3.back  * roll       * rollRate  * Time.deltaTime, Space.Self);

        // Move
        transform.Translate(Vector3.forward * CurrentSpeed * Time.deltaTime, Space.Self);

        // ── Altitude enforcement ───────────────────────────
        EnforceAltitudeLimits();
    }

    /// <summary>
    /// Keeps the aircraft within the [minAltitude, maxAltitude] band by adjusting
    /// position and applying corrective pitch. Feels natural because the correction
    /// is blended into the rotation rather than snapping the position.
    /// </summary>
    private void EnforceAltitudeLimits()
    {
        float y = transform.position.y;

        // Floor — push up and pitch nose up
        if (y < minAltitude)
        {
            Vector3 pos = transform.position;
            pos.y = minAltitude;
            transform.position = pos;

            // Apply upward pitch correction (nose up) proportional to how far below the floor we were
            float deficit = minAltitude - y;
            float pitchBoost = Mathf.Clamp01(deficit / 10f) * 1f;   // 0..1 strength
            PitchInput = Mathf.Max(PitchInput, pitchBoost);
        }

        // Ceiling — push down and pitch nose down
        if (maxAltitude > 0f && y > maxAltitude)
        {
            Vector3 pos = transform.position;
            pos.y = maxAltitude;
            transform.position = pos;

            float excess = y - maxAltitude;
            float pitchDrop = Mathf.Clamp01(excess / 10f) * 1f;
            PitchInput = Mathf.Min(PitchInput, -pitchDrop);
        }
    }
}
