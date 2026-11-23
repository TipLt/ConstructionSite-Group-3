// ============================================================
//  ThermalVision.shader
//  Đặt vào: Assets/Shaders/ThermalVision.shader
//
//  Palette: deep navy → blue → cyan → green → lime
//           → yellow → orange → hot red  (giống ảnh FLIR Rainbow)
//
//  Dùng với: ThermalCustomPass.cs + CustomPassVolume (Mode: Camera)
// ============================================================
Shader "Custom/ThermalVision"
{
    HLSLINCLUDE

    #pragma vertex   Vert
    #pragma fragment Frag
    #pragma target   4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch

    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

    // ── Inputs ───────────────────────────────────────────────
    TEXTURE2D_X(_ThermalInputTex);      // camera color copy (set từ C#)
    float _ThermalIntensity;            // 0 = bình thường, 1 = full thermal
    float _ThermalContrast;             // kéo dãn dải nhiệt (default 1.5)
    float _ThermalBrightness;           // dịch chuyển mức sáng (default 0)

    // ── FLIR Rainbow Palette ──────────────────────────────────
    // Khớp với ảnh mẫu:
    //   t=0.00  deep navy   (mặt đất lạnh, bóng tối)
    //   t=0.14  pure blue   (vật lạnh)
    //   t=0.29  cyan        (mát)
    //   t=0.43  cyan-green
    //   t=0.57  lime green  (nhiệt độ không khí ~ambient)
    //   t=0.71  yellow
    //   t=0.86  orange      (cơ thể sinh vật)
    //   t=1.00  hot red     (điểm nóng nhất)
    // ─────────────────────────────────────────────────────────
    float3 ThermalPalette(float t)
    {
        t = saturate(t);

        // Segment 0 → 1  (navy → blue)
        if (t < 0.143)
            return lerp(float3(0.05, 0.05, 0.20),
                        float3(0.00, 0.00, 1.00),
                        t / 0.143);

        // Segment 1 → 2  (blue → cyan)
        if (t < 0.286)
            return lerp(float3(0.00, 0.00, 1.00),
                        float3(0.00, 0.78, 1.00),
                        (t - 0.143) / 0.143);

        // Segment 2 → 3  (cyan → cyan-green)
        if (t < 0.429)
            return lerp(float3(0.00, 0.78, 1.00),
                        float3(0.00, 1.00, 0.45),
                        (t - 0.286) / 0.143);

        // Segment 3 → 4  (cyan-green → lime green)
        if (t < 0.571)
            return lerp(float3(0.00, 1.00, 0.45),
                        float3(0.38, 1.00, 0.00),
                        (t - 0.429) / 0.142);

        // Segment 4 → 5  (lime green → yellow)
        if (t < 0.714)
            return lerp(float3(0.38, 1.00, 0.00),
                        float3(1.00, 1.00, 0.00),
                        (t - 0.571) / 0.143);

        // Segment 5 → 6  (yellow → orange)
        if (t < 0.857)
            return lerp(float3(1.00, 1.00, 0.00),
                        float3(1.00, 0.42, 0.00),
                        (t - 0.714) / 0.143);

        // Segment 6 → 7  (orange → hot red)
        return lerp(float3(1.00, 0.42, 0.00),
                    float3(1.00, 0.05, 0.00),
                    (t - 0.857) / 0.143);
    }

    // ── Fragment ──────────────────────────────────────────────
    float4 Frag(Varyings varyings) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);

        // Đọc pixel từ camera color copy (pixel-perfect, không bị blur)
        float3 originalColor = LOAD_TEXTURE2D_X(
            _ThermalInputTex,
            int2(varyings.positionCS.xy)
        ).rgb;

        // ── Luminance (proxy "nhiệt độ" từ độ sáng của scene) ──
        // Perceptual weights (BT.709)
        float lum = dot(originalColor, float3(0.2126, 0.7152, 0.0722));

        // Tone-map ngược về linear nếu giá trị quá sáng (HDR safeguard)
        lum = lum / (1.0 + lum);

        // Áp Contrast + Brightness
        //   contrast > 1 → tách biệt lạnh/nóng rõ hơn
        //   brightness  → dịch toàn bộ histogram lên/xuống
        float adjusted = saturate(
            (lum - 0.5) * _ThermalContrast + 0.5 + _ThermalBrightness
        );

        // Map sang FLIR palette
        float3 thermalColor = ThermalPalette(adjusted);

        // Blend thermal / original (dùng để debug hoặc fade-in effect)
        float3 finalColor = lerp(originalColor, thermalColor, _ThermalIntensity);

        return float4(finalColor, 1.0);
    }

    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }

        Pass
        {
            Name    "ThermalVision"
            ZWrite  Off
            ZTest   Always
            Blend   Off
            Cull    Off

            HLSLPROGRAM
            ENDHLSL
        }
    }
    Fallback Off
}
