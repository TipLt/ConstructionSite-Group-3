using System.Collections;
using UnityEngine;

/// <summary>
/// Applies calculated thermal values to the renderer using MaterialPropertyBlock.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class ThermalEntity : MonoBehaviour
{
    [SerializeField] private ThermalMaterialProfile materialProfile;
    [SerializeField] private float updateInterval = 2.0f; 

    private Renderer targetRenderer;
    private MaterialPropertyBlock propertyBlock;
    private static readonly int ThermalValueId = Shader.PropertyToID("_ThermalValue");

    private void Start()
    {
        targetRenderer = GetComponent<Renderer>();
        propertyBlock = new MaterialPropertyBlock();
        
        if (materialProfile == null) return;
        StartCoroutine(UpdateThermalStateRoutine());
    }

    private IEnumerator UpdateThermalStateRoutine()
    {
        // Cache the WaitForSeconds instance to prevent memory allocation in the loop
        var wait = new WaitForSeconds(updateInterval);
        
        while (true)
        {
            float targetHeat = materialProfile.baseHeat + (ThermalEnvironment.SunIntensity * materialProfile.solarMultiplier);
            targetHeat = Mathf.Clamp01(targetHeat);

            targetRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(ThermalValueId, targetHeat);
            targetRenderer.SetPropertyBlock(propertyBlock);

            yield return wait;
        }
    }
}