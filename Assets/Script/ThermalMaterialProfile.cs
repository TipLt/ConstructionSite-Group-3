using UnityEngine;

/// <summary>
/// Defines thermal absorption properties for different environmental materials.
/// </summary>
[CreateAssetMenu(fileName = "NewThermalProfile", menuName = "Thermal System/Material Profile")]
public class ThermalMaterialProfile : ScriptableObject
{
    [Tooltip("Base thermal value when there is no sun (e.g., night time).")]
    [Range(0f, 1f)] public float baseHeat = 0.1f;

    [Tooltip("How strongly this material reacts to SunIntensity.")]
    [Range(0f, 1f)] public float solarMultiplier = 0.6f;
}

/// <summary>
/// Global state to bridge the existing Day/Night cycle with the Thermal System.
/// </summary>
public static class ThermalEnvironment
{
    // Range: 0.0 (Night) to 1.0 (High Noon). Update this from your Day/Night manager.
    public static float SunIntensity { get; set; } = 0f;
}