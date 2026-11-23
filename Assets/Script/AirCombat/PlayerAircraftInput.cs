using UnityEngine;

/// <summary>
/// Player flight input only (WASD/QE/Space/LCtrl).
/// Weapons are handled by PlayerWeaponInput + WeaponSystem.
/// </summary>
public class PlayerAircraftInput : MonoBehaviour
{
    private AircraftController controller;
    private Health             health;

    public bool IsDead { get; private set; }

    private void Awake()
    {
        controller = GetComponent<AircraftController>();
        health     = GetComponent<Health>();
    }

    private void Start()
    {
        if (health != null) health.Died += OnPlayerDied;
    }

    private void Update()
    {
        if (IsDead || controller == null) return;

        controller.PitchInput = Input.GetAxis("Vertical");
        controller.YawInput   = Input.GetAxis("Horizontal");

        float roll = 0f;
        if (Input.GetKey(KeyCode.E))       roll =  1f;
        else if (Input.GetKey(KeyCode.Q))  roll = -1f;
        controller.RollInput = roll;

        float thrust = 0f;
        if (Input.GetKey(KeyCode.Space))           thrust =  1f;
        else if (Input.GetKey(KeyCode.LeftControl)) thrust = -1f;
        controller.ThrustInput = thrust;
    }

    private void OnPlayerDied(GameObject source)
    {
        IsDead = true;
        if (controller != null)
        {
            controller.PitchInput  = 0f;
            controller.YawInput    = 0f;
            controller.RollInput   = 0f;
            controller.ThrustInput = 0f;
        }
    }
}
