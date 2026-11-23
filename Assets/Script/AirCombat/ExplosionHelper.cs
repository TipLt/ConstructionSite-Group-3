using UnityEngine;

/// <summary>
/// Static helper that spawns a code-built explosion: a sphere that grows then
/// shrinks plus a point light that fades, both self-destroying after ~1 s.
/// </summary>
public static class ExplosionHelper
{
    public static void Spawn(Vector3 position, float scale = 1f)
    {
        var go = new GameObject("Explosion");
        go.transform.position = position;

        // Blast sphere
        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(sphere.GetComponent<Collider>());
        sphere.transform.SetParent(go.transform, false);
        sphere.name = "Blast";
        sphere.GetComponent<Renderer>().sharedMaterial =
            new Material(Shader.Find("HDRP/Unlit")) { color = new Color(2f, 1.1f, 0.3f) };

        // Point light
        var light = go.AddComponent<Light>();
        light.type    = LightType.Point;
        light.color   = new Color(1f, 0.5f, 0.15f);
        light.range   = 18f * Mathf.Max(0.3f, scale);
        light.shadows = LightShadows.None;

        // Animator
        var anim   = go.AddComponent<ExplosionAnimator>();
        anim.scale = scale;
        anim.lightRef     = light;
        anim.sphereRenderer = sphere.GetComponent<Renderer>();
        anim.maxRange     = light.range;
    }
}

/// <summary>
/// Animates an explosion: the sphere grows then collapses while the light fades.
/// </summary>
public class ExplosionAnimator : MonoBehaviour
{
    [HideInInspector] public float   scale;
    [HideInInspector] public Light   lightRef;
    [HideInInspector] public Renderer sphereRenderer;
    [HideInInspector] public float   maxRange;

    private float elapsed;
    private const float Duration = 1.1f;

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t  = Mathf.Clamp01(elapsed / Duration);

        // Sphere: grow to peak at t=0.4, shrink to 0
        float size;
        if (t < 0.4f)
            size = Mathf.Lerp(0.4f, 1f, t / 0.4f);
        else
            size = Mathf.Lerp(1f, 0f, (t - 0.4f) / 0.6f);

        transform.localScale = Vector3.one * (size * 7f * scale);

        // Light fade
        if (lightRef != null)
            lightRef.intensity = Mathf.Lerp(2000f * scale, 0f, t);

        if (t >= 1f)
            Destroy(gameObject);
    }
}
