using UnityEngine;

public class ShadowDebugger : MonoBehaviour
{
    void Update()
    {
        // Tìm tất cả directional light đang cast shadow
        Light[] allLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        int shadowCount = 0;

        foreach (var l in allLights)
        {
            if (l.type == LightType.Directional && l.shadows != LightShadows.None)
            {
                shadowCount++;
                Debug.Log($"[ShadowLight #{shadowCount}] " +
                          $"Name: {l.gameObject.name} | " +
                          $"Parent: {l.transform.parent?.name ?? "ROOT"} | " +
                          $"Shadow: {l.shadows} | " +
                          $"Active: {l.gameObject.activeInHierarchy}",
                          l.gameObject);
            }
        }

        // Tìm tất cả camera đang active
        Camera[] allCameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        foreach (var cam in allCameras)
        {
            if (cam.isActiveAndEnabled)
            {
                Debug.Log($"[ActiveCamera] {cam.gameObject.name} | " +
                          $"Depth: {cam.depth}",
                          cam.gameObject);
            }
        }
    }
}