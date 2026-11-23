using UnityEngine;

[RequireComponent(typeof(WeaponSystem))]
public class PlayerWeaponInput : MonoBehaviour
{
    [SerializeField] private TargetDetector lockOnDetector; // optional, để bắn tên lửa có khoá mục tiêu

    private WeaponSystem weaponSystem;

    private void Awake()
    {
        weaponSystem = GetComponent<WeaponSystem>();

        // Auto-find lockOnDetector if not assigned
        if (lockOnDetector == null)
            lockOnDetector = GetComponent<TargetDetector>();
    }

    private void Update()
    {
        if (Input.GetButton("Fire1"))
            weaponSystem.TryFireGun();

        if (Input.GetButtonDown("Fire2") && lockOnDetector != null && lockOnDetector.HasTarget)
            weaponSystem.TryFireMissile(lockOnDetector.CurrentTarget);
    }
}
