// ============================================================
//  ThermalCustomPass.cs
//  Đặt vào: Assets/Scripts/ThermalCustomPass.cs
//
//  Cách dùng:
//  1. Tạo GameObject → Add Component → CustomPassVolume
//  2. Mode: Camera  →  Camera: [UAV Camera của bạn]
//  3. Add Pass → chọn "ThermalCustomPass"
//  4. Gán thermalMaterial (Material dùng shader Hidden/ThermalVision)
//  5. Chỉnh Intensity / Contrast / Brightness theo ý
// ============================================================
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Experimental.Rendering;

[System.Serializable]
public class ThermalCustomPass : CustomPass
{
    // ── Inspector Fields ──────────────────────────────────────
    [Header("Material")]
    public Material thermalMaterial;

    [Header("Thermal Parameters")]
    [Range(0f, 1f)]
    [Tooltip("0 = hình gốc, 1 = full thermal")]
    public float intensity = 1f;

    [Range(0.5f, 4f)]
    [Tooltip("Tăng để tách biệt vật lạnh/nóng rõ hơn (default 1.5)")]
    public float contrast = 1.5f;

    [Range(-0.3f, 0.3f)]
    [Tooltip("Dịch histogram: âm = tối hơn, dương = sáng hơn (default 0)")]
    public float brightness = 0f;

    // ── Private ───────────────────────────────────────────────
    RTHandle m_TempColorRT;

    // Cached property IDs (tránh string lookup mỗi frame)
    static readonly int s_InputTex   = Shader.PropertyToID("_ThermalInputTex");
    static readonly int s_Intensity  = Shader.PropertyToID("_ThermalIntensity");
    static readonly int s_Contrast   = Shader.PropertyToID("_ThermalContrast");
    static readonly int s_Brightness = Shader.PropertyToID("_ThermalBrightness");

    // ── Lifecycle ─────────────────────────────────────────────

    // Gọi một lần khi pass được khởi tạo
    protected override void Setup(ScriptableRenderContext renderContext, CommandBuffer cmd)
    {
        // Cấp phát temp RT cùng resolution với camera (dynamic scale)
        m_TempColorRT = RTHandles.Alloc(
            scaleFactor:     Vector2.one,
            slices:          TextureXR.slices,
            dimension:       TextureXR.dimension,
            colorFormat:     GraphicsFormat.R16G16B16A16_SFloat,  // HDR float
            useDynamicScale: true,
            name:            "ThermalTempRT"
        );
    }

    // Gọi mỗi frame khi camera render
    protected override void Execute(CustomPassContext ctx)
    {
        // Guard: không có material thì bỏ qua
        if (thermalMaterial == null)
        {
            Debug.LogWarning("[ThermalCustomPass] thermalMaterial chưa được gán!");
            return;
        }

        // ── Bước 1: Copy camera color → temp RT ──────────────
        // Cần thiết để tránh đọc và ghi cùng một buffer (undefined behavior)
        HDUtils.BlitCameraTexture(ctx.cmd, ctx.cameraColorBuffer, m_TempColorRT);

        // ── Bước 2: Truyền parameters vào shader ─────────────
        thermalMaterial.SetTexture(s_InputTex,   m_TempColorRT);
        thermalMaterial.SetFloat(s_Intensity,    intensity);
        thermalMaterial.SetFloat(s_Contrast,     contrast);
        thermalMaterial.SetFloat(s_Brightness,   brightness);

        // ── Bước 3: Full-screen pass → ghi lên cameraColorBuffer
        HDUtils.DrawFullScreen(
            ctx.cmd,
            thermalMaterial,
            ctx.cameraColorBuffer,
            shaderPassId: 0
        );
    }

    // Gọi khi pass bị destroy — dọn dẹp RTHandle
    protected override void Cleanup()
    {
        m_TempColorRT?.Release();
    }
}