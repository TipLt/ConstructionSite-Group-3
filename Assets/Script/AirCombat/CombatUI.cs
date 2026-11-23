using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds and updates the air-combat HUD at runtime on the scene's existing Canvas:
/// • center crosshair
/// • missile LOCK indicator
/// • player health bar
/// • GAME OVER overlay (shown after a short delay on player death)
/// Place this component on the existing "Canvas" GameObject.
/// </summary>
public class CombatUI : MonoBehaviour
{
    [Header("Refs (auto-found if null)")]
    [SerializeField] private PlayerAircraftInput player;

    private Text           lockText;
    private Image          healthBarFill;
    private GameObject     gameOverPanel;
    private TargetDetector lockDetector;
    private Health          playerHealth;
    private bool            gameOverShown;

    // Enemy indicator
    private RectTransform arrowRect;
    private Text          arrowText;
    private Transform     enemyTransform;
    private Image         arrowImage;

    // ── Setup ────────────────────────────────────────────

    private void Awake()
    {
        if (player == null)
            player = Object.FindFirstObjectByType<PlayerAircraftInput>();

        if (player != null)
        {
            lockDetector = player.GetComponent<TargetDetector>();
            playerHealth = player.GetComponent<Health>();
        }

        BuildUI();
    }

    private void Update()
    {
        // Keep the lock indicator in sync — show when target is in attack range
        if (lockDetector != null && lockText != null)
            lockText.enabled = lockDetector.HasTarget && lockDetector.TargetInAttackRange;

        // Keep the health bar in sync
        if (playerHealth != null && healthBarFill != null)
            SetHealthBar(playerHealth.CurrentHealth / playerHealth.MaxHealth);

        // Update enemy direction arrow
        UpdateEnemyArrow();
    }

    private void UpdateEnemyArrow()
    {
        if (arrowRect == null || player == null) return;

        // Find enemy if not cached
        if (enemyTransform == null)
        {
            var enemy = Object.FindFirstObjectByType<EnemyAIController>();
            if (enemy != null) enemyTransform = enemy.transform;
        }

        if (enemyTransform == null || !enemyTransform.gameObject.activeInHierarchy)
        {
            arrowImage.enabled = false;
            return;
        }

        arrowImage.enabled = true;

        // Direction from player to enemy in world space
        Vector3 toEnemy = enemyTransform.position - player.transform.position;
        float distance = toEnemy.magnitude;

        // Project onto the player's local XZ plane (forward/right)
        Vector3 localDir = player.transform.InverseTransformDirection(toEnemy);
        localDir.y = 0; // Flatten to screen plane

        if (localDir.sqrMagnitude < 0.001f)
        {
            // Enemy is directly above/below — hide arrow or show center
            arrowRect.anchoredPosition = Vector2.zero;
            return;
        }

        // Angle in screen space (atan2 gives angle from forward)
        float angle = Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg;

        // Position arrow at edge of screen in that direction
        float screenRadius = 160f; // pixels from center
        Vector2 arrowPos = new Vector2(
            Mathf.Sin(angle * Mathf.Deg2Rad),
            Mathf.Cos(angle * Mathf.Deg2Rad)
        ) * screenRadius;

        arrowRect.anchoredPosition = arrowPos;
        arrowRect.localRotation = Quaternion.Euler(0, 0, -angle);

        // Color by distance: green=far, yellow=medium, red=close
        float distNorm = Mathf.InverseLerp(50f, 400f, distance);
        arrowImage.color = Color.Lerp(Color.red, Color.green, distNorm);

        // Update distance text
        if (arrowText != null)
            arrowText.text = $"{distance:F0}m";
    }

    // ── Health bar ───────────────────────────────────────

    private void SetHealthBar(float pct)
    {
        if (healthBarFill == null) return;
        pct = Mathf.Clamp01(pct);
        healthBarFill.rectTransform.localScale = new Vector3(pct, 1f, 1f);
        healthBarFill.color = Color.Lerp(Color.red, Color.green, pct);
    }

    // ── Game Over ────────────────────────────────────────

    private void ShowGameOver()
    {
        if (gameOverShown) return;
        gameOverShown = true;
        StartCoroutine(GameOverSequence());
    }

    private IEnumerator GameOverSequence()
    {
        // Let the explosion play out in scaled time first
        yield return new WaitForSecondsRealtime(1.6f);
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    // ── Runtime UI build ─────────────────────────────────

    private void BuildUI()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        Transform root = canvas != null ? canvas.transform : transform;

        // Crosshair "+"
        var cross = MakeText(root, "+", 46, Color.white);
        cross.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        cross.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        cross.rectTransform.anchoredPosition = Vector2.zero;

        // Lock indicator
        lockText = MakeText(root, "LOCKED", 34, Color.red);
        lockText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        lockText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        lockText.rectTransform.anchoredPosition = new Vector2(0f, 65f);
        lockText.enabled = false;

        // Health bar — black background + colored fill
        var bgGo = new GameObject("HealthBarBG");
        bgGo.transform.SetParent(root, false);
        var bg = bgGo.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.65f);
        var bgRt = bg.rectTransform;
        bgRt.anchorMin = new Vector2(0.5f, 0f);
        bgRt.anchorMax = new Vector2(0.5f, 0f);
        bgRt.pivot     = new Vector2(0.5f, 0f);
        bgRt.sizeDelta = new Vector2(360f, 22f);
        bgRt.anchoredPosition = new Vector2(0f, 22f);

        var fillGo = new GameObject("HealthBarFill");
        fillGo.transform.SetParent(root, false);
        healthBarFill = fillGo.AddComponent<Image>();
        healthBarFill.color = Color.green;
        var fRt = healthBarFill.rectTransform;
        fRt.anchorMin = new Vector2(0.5f, 0f);
        fRt.anchorMax = new Vector2(0.5f, 0f);
        fRt.pivot     = new Vector2(0.5f, 0f);
        fRt.sizeDelta = new Vector2(360f, 22f);
        fRt.anchoredPosition = new Vector2(0f, 22f);

        // ── Enemy direction arrow ─────────────────────────
        BuildEnemyIndicator(root);

        // ── Controls panel (bottom-left) ──────────────────
        BuildControlsPanel(root);

        // Game-over panel (initially hidden)
        gameOverPanel = new GameObject("GameOverPanel");
        gameOverPanel.transform.SetParent(root, false);
        var panelRt = gameOverPanel.AddComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = Vector2.zero;
        panelRt.offsetMax = Vector2.zero;
        var bgImg = gameOverPanel.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.75f);

        var goTitle = MakeText(gameOverPanel.transform, "GAME OVER", 76, Color.red);
        goTitle.rectTransform.anchorMin = new Vector2(0.5f, 0.55f);
        goTitle.rectTransform.anchorMax = new Vector2(0.5f, 0.55f);
        goTitle.rectTransform.anchoredPosition = Vector2.zero;

        var goSub = MakeText(gameOverPanel.transform, "Your aircraft was destroyed", 28, Color.white);
        goSub.rectTransform.anchorMin = new Vector2(0.5f, 0.42f);
        goSub.rectTransform.anchorMax = new Vector2(0.5f, 0.42f);
        goSub.rectTransform.anchoredPosition = Vector2.zero;

        gameOverPanel.SetActive(false);

        // Subscribe to death
        if (playerHealth != null)
            playerHealth.Died += _ => ShowGameOver();
    }

    // ── Enemy direction arrow ────────────────────────────
    private void BuildEnemyIndicator(Transform root)
    {
        // Arrow container (centered on screen)
        var arrowGo = new GameObject("EnemyArrow");
        arrowGo.transform.SetParent(root, false);
        arrowRect = arrowGo.AddComponent<RectTransform>();
        arrowRect.anchorMin = new Vector2(0.5f, 0.5f);
        arrowRect.anchorMax = new Vector2(0.5f, 0.5f);
        arrowRect.pivot = new Vector2(0.5f, 0.5f);
        arrowRect.sizeDelta = new Vector2(40f, 40f);

        // Arrow body (triangle-ish shape using a stretched diamond)
        var body = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.Destroy(body.GetComponent<Collider>());
        body.name = "ArrowBody";
        body.transform.SetParent(arrowGo.transform, false);
        body.transform.localScale = new Vector3(0.4f, 1f, 1f);
        body.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        var bodyImg = body.AddComponent<Image>();
        bodyImg.color = Color.red;
        arrowImage = bodyImg;

        // Arrow tip (small triangle)
        var tip = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.Destroy(tip.GetComponent<Collider>());
        tip.name = "ArrowTip";
        tip.transform.SetParent(arrowGo.transform, false);
        tip.transform.localScale = new Vector3(0.8f, 0.5f, 1f);
        tip.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        var tipImg = tip.AddComponent<Image>();
        tipImg.color = Color.red;

        // Distance text
        arrowText = MakeText(arrowGo.transform, "", 14, Color.white);
        arrowText.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        arrowText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        arrowText.rectTransform.pivot = new Vector2(0.5f, 0f);
        arrowText.rectTransform.sizeDelta = new Vector2(80f, 20f);
        arrowText.rectTransform.anchoredPosition = new Vector2(0f, -25f);

        arrowGo.SetActive(true);
    }

    // ── Controls panel ───────────────────────────────────
    private void BuildControlsPanel(Transform root)
    {
        // Background panel
        var panel = new GameObject("ControlsPanel");
        panel.transform.SetParent(root, false);
        var panelRt = panel.AddComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0f, 0.5f);
        panelRt.anchorMax = new Vector2(0f, 0.5f);
        panelRt.pivot     = new Vector2(0f, 0.5f);
        panelRt.sizeDelta = new Vector2(260f, 280f);
        panelRt.anchoredPosition = new Vector2(10f, 0f);
        var panelBg = panel.AddComponent<Image>();
        panelBg.color = new Color(0f, 0f, 0f, 0.55f);

        // Title
        var title = MakeText(panel.transform, "CONTROLS", 18, Color.yellow);
        title.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        title.rectTransform.pivot     = new Vector2(0.5f, 1f);
        title.rectTransform.sizeDelta = new Vector2(240f, 28f);
        title.rectTransform.anchoredPosition = new Vector2(0f, -4f);

        // Control entries
        string[] entries = {
            "W / S       Pitch Up / Down",
            "A / D       Yaw Left / Right",
            "Q / E       Roll Left / Right",
            "Space       Throttle Up",
            "LCtrl       Throttle Down",
            "",
            "LMB / X     Gatling Fire",
            "RMB / C     Missile Fire",
        };

        float y = -34f;
        foreach (var line in entries)
        {
            var entry = MakeText(panel.transform, line, 13, Color.white);
            entry.rectTransform.anchorMin = new Vector2(0f, 1f);
            entry.rectTransform.anchorMax = new Vector2(1f, 1f);
            entry.rectTransform.pivot     = new Vector2(0.5f, 1f);
            entry.rectTransform.sizeDelta = new Vector2(0f, 24f);
            entry.rectTransform.anchoredPosition = new Vector2(0f, y);
            entry.alignment = TextAnchor.MiddleLeft;
            // Add left padding
            var entryRt = entry.rectTransform;
            entryRt.offsetMin = new Vector2(12f, entryRt.offsetMin.y);
            entryRt.offsetMax = new Vector2(-8f, entryRt.offsetMax.y);
            y -= 28f;
        }
    }

    // ── Helper ───────────────────────────────────────────
    private static Text MakeText(Transform parent, string content, int size, Color color)
    {
        var go = new GameObject(content);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>(); // needed under Canvas
        var t     = go.AddComponent<Text>();
        t.text    = content;
        t.font    = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter;
        t.color   = color;

        // Outline for readability (optional)
        var outline = go.AddComponent<Outline>();
        outline.effectDistance = new Vector2(1f, -1f);
        outline.effectColor    = new Color(0f, 0f, 0f, 0.6f);

        return t;
    }
}
