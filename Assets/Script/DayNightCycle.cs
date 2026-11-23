using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
 
public class DayNightCycle : MonoBehaviour
{
    public Light sun;
    public float cycleDuration = 120f;
 
    [Header("Sky - Day")]
    public Color dayTop    = new Color(0.53f, 0.81f, 0.98f);
    public Color dayMiddle = new Color(0.73f, 0.89f, 1.00f);
    public Color dayBottom = new Color(0.85f, 0.92f, 1.00f);
    public float dayIntensity = 1f;
 
    [Header("Sky - Night")]
    public Color nightTop    = new Color(0.05f, 0.05f, 0.20f);
    public Color nightMiddle = new Color(0.10f, 0.10f, 0.30f);
    public Color nightBottom = new Color(0.05f, 0.05f, 0.15f);
    public float nightIntensity = 0.2f;
 
    [Header("HDRP Sky Volume")]
    [SerializeField] private Volume skyVolume; // ← kéo Global Volume vào đây
 
    [Header("Shadow")]
    [SerializeField] private float shadowUpdateInterval = 0.1f;
 
    private float timer;
    private float shadowTimer;
    private HDAdditionalLightData hdLightData;
    private GradientSky gradientSky;
 
    void Start()
    {
        // Lấy GradientSky override từ Volume
        if (skyVolume != null && skyVolume.profile != null)
        {
            if (!skyVolume.profile.TryGet(out gradientSky))
                Debug.LogWarning("[DayNightCycle] Không tìm thấy GradientSky override trong Volume! " +
                                 "Hãy thêm Add Override → Sky → Gradient Sky vào Volume Profile.");
        }
        else
        {
            Debug.LogError("[DayNightCycle] Chưa gán Sky Volume vào Inspector!");
        }
 
        // Setup sun HDRP
        if (sun != null)
        {
            hdLightData = sun.GetComponent<HDAdditionalLightData>();
            if (hdLightData == null)
                hdLightData = sun.gameObject.AddComponent<HDAdditionalLightData>();
 
            hdLightData.shadowUpdateMode = ShadowUpdateMode.OnDemand;
        }
 
        // Tắt shadow của tất cả directional light phụ (tránh cascade atlas conflict)
        Light[] allLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (var l in allLights)
        {
            if (l.type == LightType.Directional && l != sun)
            {
                l.shadows = LightShadows.None;
                Debug.Log($"[DayNightCycle] Đã tắt shadow của: {l.gameObject.name}");
            }
        }
    }
 
    void Update()
    {
        timer = (timer + Time.deltaTime) % cycleDuration;
 
        float angle = (timer / cycleDuration) * 360f;
        float t = Mathf.PingPong(angle / 180f, 1f);
 
        // Xoay + điều chỉnh intensity của mặt trời
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(angle, 0f, 0f);
            sun.intensity = Mathf.Lerp(dayIntensity, nightIntensity, t);
 
            // forward.y < 0 → mặt trời chiếu xuống = trên đường chân trời
            bool sunAboveHorizon = sun.transform.forward.y < 0f;
            sun.shadows = sunAboveHorizon ? LightShadows.Soft : LightShadows.None;
        }
 
        // Cập nhật màu sky qua HDRP Gradient Sky (thay thế RenderSettings.skybox)
        if (gradientSky != null)
        {
            gradientSky.top.value    = Color.Lerp(dayTop,    nightTop,    t);
            gradientSky.middle.value = Color.Lerp(dayMiddle, nightMiddle, t);
            gradientSky.bottom.value = Color.Lerp(dayBottom, nightBottom, t);
        }
 
        // Shadow on-demand update
        shadowTimer += Time.deltaTime;
        if (shadowTimer >= shadowUpdateInterval)
        {
            shadowTimer = 0f;
 
            bool sunAboveHorizon = sun != null && sun.transform.forward.y < 0f;
            if (sunAboveHorizon && hdLightData != null)
                hdLightData.RequestShadowMapRendering();
 
            DynamicGI.UpdateEnvironment();
        }
    }
}