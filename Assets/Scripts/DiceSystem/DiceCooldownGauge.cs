using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Random Dice-style attack recharge indicator.
/// Renders a sleek, compact horizontal bar directly at the bottom edge of the die
/// showing real-time attack cooldown progress during combat.
/// </summary>
[RequireComponent(typeof(Dice))]
public class DiceCooldownGauge : MonoBehaviour
{
    private Dice ownerDice;
    private GameObject canvasGO;
    private Image fillImage;
    private Image bgBarImage;
    private Canvas worldCanvas;

    private static Sprite s_WhiteSprite;

    private void Awake()
    {
        ownerDice = GetComponent<Dice>();
        EnsureWhiteSprite();
        CreateGaugeUI();
    }

    private void OnEnable()
    {
        GameEvents.OnCombatStarted += HandleCombatStarted;
        GameEvents.OnCombatEnded += HandleCombatEnded;

        SetGaugeVisible(GameManager.Instance != null && GameManager.Instance.IsCombatActive);
    }

    private void OnDisable()
    {
        GameEvents.OnCombatStarted -= HandleCombatStarted;
        GameEvents.OnCombatEnded -= HandleCombatEnded;
        SetGaugeVisible(false);
    }

    private void Update()
    {
        if (ownerDice == null || fillImage == null) return;

        bool isCombat = GameManager.Instance != null && GameManager.Instance.IsCombatActive;
        if (!isCombat || EnemySpawner.activeEnemies.Count == 0)
        {
            if (canvasGO != null && canvasGO.activeSelf) canvasGO.SetActive(false);
            return;
        }

        if (canvasGO != null && !canvasGO.activeSelf) canvasGO.SetActive(true);

        float progress = Mathf.Clamp01(ownerDice.CooldownProgress);
        fillImage.fillAmount = progress;

        // Smooth energy transition: cyan electric recharge -> crisp glowing gold/white when ready
        Color rampColor = Color.Lerp(
            new Color(0.20f, 0.82f, 1f, 0.90f),
            new Color(1f, 0.94f, 0.40f, 1f),
            progress * progress // Quadratic ease towards full charge
        );
        fillImage.color = rampColor;
    }

    private void HandleCombatStarted()
    {
        SetGaugeVisible(true);
    }

    private void HandleCombatEnded()
    {
        SetGaugeVisible(false);
    }

    private void SetGaugeVisible(bool visible)
    {
        if (canvasGO != null)
        {
            canvasGO.SetActive(visible);
        }
        if (!visible && fillImage != null)
        {
            fillImage.fillAmount = 0f;
        }
    }

    private void CreateGaugeUI()
    {
        if (canvasGO != null) return;

        canvasGO = new GameObject("RandomDiceRechargeGauge", typeof(RectTransform), typeof(Canvas));
        canvasGO.transform.SetParent(transform, false);
        // Position at bottom foot of die, slightly forward in Z to render over die art
        canvasGO.transform.localPosition = new Vector3(0f, -0.46f, -0.05f);

        worldCanvas = canvasGO.GetComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.sortingLayerName = "Default";
        worldCanvas.sortingOrder = 8; // In front of dice base sprite

        RectTransform crt = canvasGO.GetComponent<RectTransform>();
        crt.sizeDelta = new Vector2(0.85f, 0.10f);
        crt.localScale = Vector3.one;

        // 1. Dark background bar with subtle outline
        GameObject bgGO = new GameObject("BgBar", typeof(RectTransform), typeof(Image), typeof(Outline));
        bgGO.transform.SetParent(canvasGO.transform, false);
        RectTransform brt = bgGO.GetComponent<RectTransform>();
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = Vector2.one;
        brt.offsetMin = Vector2.zero;
        brt.offsetMax = Vector2.zero;

        bgBarImage = bgGO.GetComponent<Image>();
        bgBarImage.sprite = s_WhiteSprite;
        bgBarImage.type = Image.Type.Simple;
        bgBarImage.color = new Color(0.04f, 0.06f, 0.10f, 0.85f);
        bgBarImage.raycastTarget = false;

        Outline bgOutline = bgGO.GetComponent<Outline>();
        bgOutline.effectColor = new Color(0.18f, 0.28f, 0.42f, 0.75f);
        bgOutline.effectDistance = new Vector2(0.015f, -0.015f);

        // 2. Horizontal recharge fill
        GameObject fillGO = new GameObject("RechargeFill", typeof(RectTransform), typeof(Image));
        fillGO.transform.SetParent(canvasGO.transform, false);
        RectTransform frt = fillGO.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(0.015f, 0.015f); // 1.5% inset from border
        frt.offsetMax = new Vector2(-0.015f, -0.015f);

        fillImage = fillGO.GetComponent<Image>();
        fillImage.sprite = s_WhiteSprite;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = 0f;
        fillImage.color = new Color(0.20f, 0.82f, 1f, 0.90f);
        fillImage.raycastTarget = false;

        canvasGO.SetActive(false);
    }

    private static void EnsureWhiteSprite()
    {
        if (s_WhiteSprite != null) return;

        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color[] colors = new Color[16 * 16];
        for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
        tex.SetPixels(colors);
        tex.Apply();

        s_WhiteSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }
}
