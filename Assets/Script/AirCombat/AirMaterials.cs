using UnityEngine;

/// <summary>
/// Utility to build HDRP-compatible materials at runtime.
/// </summary>
public static class AirMaterials
{
    private static Shader _litShader;
    public static Shader LitShader => _litShader ??= Shader.Find("HDRP/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Default-Material");

    private static Shader _unlitShader;
    public static Shader UnlitShader => _unlitShader ??= Shader.Find("HDRP/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");

    public static Material CreateLit(Color c)
    {
        var m = new Material(LitShader);
        Tint(m, c);
        return m;
    }

    public static Material CreateUnlit(Color c)
    {
        var m = new Material(UnlitShader);
        Tint(m, c);
        return m;
    }

    /// <summary>
    /// Best-effort tint across different HDRP/built-in shader variants.
    /// </summary>
    public static void Tint(Material m, Color c)
    {
        if (m == null) return;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color"))      m.SetColor("_Color", c);
        if (m.HasProperty("_UnlitColor"))  m.SetColor("_UnlitColor", c);
    }
}
