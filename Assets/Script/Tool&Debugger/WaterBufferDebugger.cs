using System.Collections.Generic;
using System.Text;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Debugger: tìm object/material/shader nào yêu cầu _WaterCameraHeightBuffer
/// Gắn vào bất kỳ GameObject nào trong scene, rồi Right-Click > Run Diagnostics
/// hoặc nhấn nút trong Inspector (Edit Mode & Play Mode đều dùng được)
/// </summary>
public class WaterBufferDebugger : MonoBehaviour
{
    [Header("Filter Settings")]
    [Tooltip("Chỉ log những object đang ACTIVE trong scene")]
    public bool activeObjectsOnly = true;

    [Tooltip("Log cả những material không có property này (verbose)")]
    public bool verboseMode = false;

    // ────────────────────────────────────────────────────────────
    //  CONTEXT MENU – chạy từ Editor (không cần Play)
    // ────────────────────────────────────────────────────────────

    [ContextMenu("▶ Run Water Buffer Diagnostics")]
    public void RunDiagnostics()
    {
        var sb = new StringBuilder();
        sb.AppendLine("════════════════════════════════════════════════");
        sb.AppendLine("  _WaterCameraHeightBuffer  –  DIAGNOSTICS REPORT");
        sb.AppendLine("════════════════════════════════════════════════");

        // ── 1. Kiểm tra WaterSurface có tồn tại không ──────────
        CheckWaterSurfaces(sb);

        // ── 2. Quét tất cả Renderer trong scene ────────────────
        ScanRenderers(sb);

        // ── 3. Quét Particle Systems ────────────────────────────
        ScanParticleSystems(sb);

        // ── 4. Quét Camera backgrounds ─────────────────────────
        ScanCameras(sb);

        sb.AppendLine("════════════════════════════════════════════════");
        sb.AppendLine("  END OF REPORT");
        sb.AppendLine("════════════════════════════════════════════════");

        Debug.Log(sb.ToString());
    }

    // ────────────────────────────────────────────────────────────
    //  SECTION 1 – WaterSurface
    // ────────────────────────────────────────────────────────────

    private void CheckWaterSurfaces(StringBuilder sb)
    {
        sb.AppendLine("\n[1] WATER SURFACE COMPONENTS");
        sb.AppendLine("──────────────────────────────");

#if UNITY_HDRP || UNITY_PIPELINE_HDRP
        // Tìm bằng type name để tránh hard-reference khi package chưa import
        var waterObjects = FindObjectsByType(
            System.Type.GetType("UnityEngine.Rendering.HighDefinition.WaterSurface, Unity.RenderPipelines.HighDefinition.Runtime"),
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        if (waterObjects == null || waterObjects.Length == 0)
        {
            sb.AppendLine("  ⚠️  KHÔNG TÌM THẤY WaterSurface nào trong scene!");
            sb.AppendLine("      → Đây là nguyên nhân lỗi _WaterCameraHeightBuffer.");
            sb.AppendLine("      → FIX: Thêm một GameObject với HDRP WaterSurface component,");
            sb.AppendLine("             đặt ở Y = -9999 để ẩn khỏi camera.");
        }
        else
        {
            sb.AppendLine($"  ✅  Tìm thấy {waterObjects.Length} WaterSurface(s):");
            foreach (var w in waterObjects)
            {
                var comp = w as Component;
                if (comp == null) continue;
                bool isActive = comp.gameObject.activeInHierarchy;
                sb.AppendLine($"     • [{(isActive ? "ACTIVE" : "INACTIVE")}] {GetFullPath(comp.gameObject)}" +
                              $"  |  position Y = {comp.transform.position.y:F1}");
            }
        }
#else
        sb.AppendLine("  ℹ️  Không phải HDRP project – WaterSurface không áp dụng.");
#endif
    }

    // ────────────────────────────────────────────────────────────
    //  SECTION 2 – Renderers / Materials / Shaders
    // ────────────────────────────────────────────────────────────

    private void ScanRenderers(StringBuilder sb)
    {
        sb.AppendLine("\n[2] RENDERER SCAN  (tìm shader dùng _WaterCameraHeightBuffer)");
        sb.AppendLine("──────────────────────────────────────────────────────────────");

        var renderers = FindObjectsByType<Renderer>(
            activeObjectsOnly ? FindObjectsInactive.Exclude : FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        sb.AppendLine($"  Tổng số Renderer quét: {renderers.Length}");

        var suspects   = new List<string>();   // shader tên có "water" hoặc "gltf"
        var hasWaterProp = new List<string>(); // material có _WaterCameraHeightBuffer property

        var waterKeywords = new[] { "water", "ocean", "gltfast", "gltf" };

        foreach (var r in renderers)
        {
            if (r.sharedMaterials == null) continue;

            foreach (var mat in r.sharedMaterials)
            {
                if (mat == null || mat.shader == null) continue;

                string shaderName = mat.shader.name.ToLower();
                string matName    = mat.name;
                string objPath    = GetFullPath(r.gameObject);

                // Kiểm tra tên shader chứa keyword water/gltf
                foreach (var kw in waterKeywords)
                {
                    if (shaderName.Contains(kw))
                    {
                        suspects.Add($"  🔶 SUSPECT SHADER  |  Object: {objPath}\n" +
                                     $"       Shader : {mat.shader.name}\n" +
                                     $"       Material: {matName}");
                        break;
                    }
                }

                // Kiểm tra property _WaterCameraHeightBuffer trực tiếp
                if (mat.HasProperty("_WaterCameraHeightBuffer"))
                {
                    hasWaterProp.Add($"  🔴 HAS _WaterCameraHeightBuffer  |  Object: {objPath}\n" +
                                     $"       Shader  : {mat.shader.name}\n" +
                                     $"       Material: {matName}");
                }
                else if (verboseMode)
                {
                    sb.AppendLine($"     [OK] {matName} ({mat.shader.name})  →  {objPath}");
                }
            }
        }

        if (hasWaterProp.Count > 0)
        {
            sb.AppendLine($"\n  🔴 {hasWaterProp.Count} material(s) CÓ property _WaterCameraHeightBuffer:");
            foreach (var s in hasWaterProp) sb.AppendLine(s);
        }
        else
        {
            sb.AppendLine("\n  ✅  Không có material nào khai báo property _WaterCameraHeightBuffer.");
        }

        if (suspects.Count > 0)
        {
            sb.AppendLine($"\n  🔶 {suspects.Count} shader(s) có tên nghi ngờ (water/gltf):");
            foreach (var s in suspects) sb.AppendLine(s);
        }
        else
        {
            sb.AppendLine("  ✅  Không tìm thấy shader nào tên chứa 'water' hoặc 'gltf'.");
        }
    }

    // ────────────────────────────────────────────────────────────
    //  SECTION 3 – Particle Systems
    // ────────────────────────────────────────────────────────────

    private void ScanParticleSystems(StringBuilder sb)
    {
        sb.AppendLine("\n[3] PARTICLE SYSTEM SCAN");
        sb.AppendLine("──────────────────────────");

        var particles = FindObjectsByType<ParticleSystem>(
            activeObjectsOnly ? FindObjectsInactive.Exclude : FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        var found = new List<string>();
        foreach (var ps in particles)
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (r == null || r.sharedMaterial == null) continue;

            string shaderName = r.sharedMaterial.shader.name.ToLower();
            if (shaderName.Contains("water") || shaderName.Contains("gltf"))
            {
                found.Add($"  🔶 {GetFullPath(ps.gameObject)}  |  Shader: {r.sharedMaterial.shader.name}");
            }
        }

        sb.AppendLine(found.Count > 0
            ? $"  🔶 {found.Count} ParticleSystem(s) nghi ngờ:"
            : "  ✅  Không có ParticleSystem nào dùng shader water/gltf.");

        foreach (var s in found) sb.AppendLine(s);
    }

    // ────────────────────────────────────────────────────────────
    //  SECTION 4 – Cameras
    // ────────────────────────────────────────────────────────────

    private void ScanCameras(StringBuilder sb)
    {
        sb.AppendLine("\n[4] CAMERA SCAN  (HDRP Background Type)");
        sb.AppendLine("──────────────────────────────────────────");

        var cameras = FindObjectsByType<Camera>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        foreach (var cam in cameras)
        {
            // Lấy HDAdditionalCameraData qua reflection (tránh hard-reference)
            var hdCamType = System.Type.GetType(
                "UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData, Unity.RenderPipelines.HighDefinition.Runtime");

            if (hdCamType == null)
            {
                sb.AppendLine("  ℹ️  Không tìm thấy HDAdditionalCameraData – không phải HDRP.");
                break;
            }

            var hdCam = cam.GetComponent(hdCamType);
            string bgInfo = hdCam != null ? "(HD cam data found)" : "(no HDAdditionalCameraData)";

            sb.AppendLine($"  Camera: {GetFullPath(cam.gameObject)}  {bgInfo}" +
                          $"  |  Active={cam.gameObject.activeInHierarchy}");
        }
    }

    // ────────────────────────────────────────────────────────────
    //  HELPER
    // ────────────────────────────────────────────────────────────

    private static string GetFullPath(GameObject obj)
    {
        var path = obj.name;
        var parent = obj.transform.parent;
        while (parent != null)
        {
            path   = parent.name + "/" + path;
            parent = parent.parent;
        }
        return path;
    }

    // ────────────────────────────────────────────────────────────
    //  RUNTIME SHORTCUT  (F8 trong Play Mode)
    // ────────────────────────────────────────────────────────────

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F8))
        {
            RunDiagnostics();
        }
    }
}