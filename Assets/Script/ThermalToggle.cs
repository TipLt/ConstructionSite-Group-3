// ThermalToggle.cs
// Đặt vào: Assets/Scripts/ThermalToggle.cs
// Gắn lên: Main Camera (cùng object với CustomPassVolume)

using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public class ThermalToggle : MonoBehaviour
{
    [Header("Toggle Key")]
    [SerializeField] private KeyCode toggleKey = KeyCode.T;

    private CustomPassVolume _thermalVolume;
    private bool _isThermalOn = false;

    private void Start()
    {
        _thermalVolume = GetComponent<CustomPassVolume>();

        if (_thermalVolume == null)
        {
            Debug.LogError("[ThermalToggle] Không tìm thấy CustomPassVolume trên " + gameObject.name);
            return;
        }

        // Tắt thermal lúc bắt đầu
        _thermalVolume.enabled = false;
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            _isThermalOn = !_isThermalOn;
            _thermalVolume.enabled = _isThermalOn;

            Debug.Log("[Thermal] " + (_isThermalOn ? "BẬT" : "TẮT"));
        }
    }
}