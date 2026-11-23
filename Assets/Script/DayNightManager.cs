using UnityEngine;

/// <summary>
/// Manages the day-night cycle with independent Sun and Moon GameObjects.
/// Attach this script to an empty manager object (e.g., "DayNightManager").
/// </summary>
public class DayNightManager : MonoBehaviour
{
    [Header("Time Configuration")]
    [Tooltip("Duration of a full day in seconds.")]
    [SerializeField] private float dayDuration = 120f;

    [Tooltip("Rotation axis for the sun.")]
    [SerializeField] private Vector3 rotationAxis = Vector3.right;

    [Header("Cycle Control")]
    [Tooltip("Enable the day/night cycle. Disable to lock at daytime.")]
    [SerializeField] private bool enableCycle = false;

    [Header("Light References")]
    [Tooltip("Drag the Sun GameObject here.")]
    [SerializeField] private Light sunLight;

    [Tooltip("Drag the Moon GameObject here.")]
    [SerializeField] private Light moonLight;

    private Transform sunTransform;
    private Transform moonTransform;
    private float rotationSpeed;

    private void Start()
    {
        // Cache transforms to avoid Interop overhead
        sunTransform = sunLight.transform;
        moonTransform = moonLight.transform;

        if (dayDuration <= 0f) dayDuration = 1f;
        rotationSpeed = 360f / dayDuration;
    }

    private void Update()
    {
        if (!enableCycle)
        {
            // Cycle disabled — keep sun on, moon off (permanent daytime)
            if (!sunLight.gameObject.activeSelf)  sunLight.gameObject.SetActive(true);
            if (moonLight.gameObject.activeSelf)  moonLight.gameObject.SetActive(false);
            ThermalEnvironment.SunIntensity = 1f;
            return;
        }

        // 1. Rotate the sun over time
        sunTransform.Rotate(rotationAxis, rotationSpeed * Time.deltaTime, Space.World);

        // 2. Sync the moon's rotation to face exactly the opposite direction
        moonTransform.rotation = sunTransform.rotation * Quaternion.Euler(180f, 0f, 0f);

        // 3. Check horizon using dot product
        float dotProduct = Vector3.Dot(sunTransform.forward, Vector3.down);
        bool isDaytime = dotProduct > 0;

        // ─────────────────────────────────────────────────────────────────
        // THERMAL SYSTEM BRIDGE (Cầu nối hệ thống nhiệt nhiệt độ)
        // Nếu là ban ngày, SunIntensity sẽ tăng tiến từ 0 (bình minh) lên 1 (giữa trưa). Ban đêm trả về 0.
        ThermalEnvironment.SunIntensity = isDaytime ? dotProduct : 0f;
        // ─────────────────────────────────────────────────────────────────

        // 4. Toggle entire GameObjects to completely remove rendering overhead
        if (sunLight.gameObject.activeSelf != isDaytime)
        {
            sunLight.gameObject.SetActive(isDaytime);
        }

        if (moonLight.gameObject.activeSelf == isDaytime)
        {
            moonLight.gameObject.SetActive(!isDaytime);
        }
    }
}