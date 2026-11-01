using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Bazaar-style radial cooldown sweep indicator.
/// Renders a circular fill around/beneath the dice indicating attack timer progress during combat.
/// </summary>
[RequireComponent(typeof(Dice))]
public class DiceCooldownGauge : MonoBehaviour
{
    private Dice ownerDice;
    private GameObject canvasGO;
    private Image fillImage;
    private Image bgRingImage;
    private Canvas worldCanvas;

    private static Sprite s_CircleSprite;

    private void Awake()
    {
        ownerDice = GetComponent<Dice>();
        EnsureCircleSprite();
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

        float progress = ownerDice.CooldownProgress;
        fillImage.fillAmount = progress;

        // Visual ramp from cyan/blue to warm gold as attack approaches
        Color rampColor = Color.Lerp(
            new Color(0.25f, 0.75f, 1f, 0.65f),
            new Color(1f, 0.88f, 0.35f, 0.95f),
            progress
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

        canvasGO = new GameObject("CooldownGaugeCanvas", typeof(RectTransform), typeof(Canvas));
        canvasGO.transform.SetParent(transform, false);
        canvasGO.transform.localPosition = new Vector3(0f, 0f, 0.05f); // Slightly in front/behind dice

        worldCanvas = canvasGO.GetComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.sortingLayerName = "Default";
        worldCanvas.sortingOrder = 3;

        RectTransform crt = canvasGO.GetComponent<RectTransform>();
        crt.sizeDelta = new Vector2(1.25f, 1.25f);
        crt.localScale = Vector3.one;

        // 1. Background Track Ring
        GameObject bgGO = new GameObject("BgRing", typeof(RectTransform), typeof(Image));
        bgGO.transform.SetParent(canvasGO.transform, false);
        RectTransform brt = bgGO.GetComponent<RectTransform>();
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = Vector2.one;
        brt.offsetMin = Vector2.zero;
        brt.offsetMax = Vector2.zero;

        bgRingImage = bgGO.GetComponent<Image>();
        bgRingImage.sprite = s_CircleSprite;
        bgRingImage.type = Image.Type.Simple;
        bgRingImage.color = new Color(0.06f, 0.10f, 0.16f, 0.45f);
        bgRingImage.raycastTarget = false;

        // 2. Radial Sweep Fill
        GameObject fillGO = new GameObject("SweepFill", typeof(RectTransform), typeof(Image));
        fillGO.transform.SetParent(canvasGO.transform, false);
        RectTransform frt = fillGO.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;

        fillImage = fillGO.GetComponent<Image>();
        fillImage.sprite = s_CircleSprite;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Radial360;
        fillImage.fillOrigin = (int)Image.Origin360.Top;
        fillImage.fillClockwise = true;
        fillImage.fillAmount = 0f;
        fillImage.color = new Color(0.25f, 0.75f, 1f, 0.85f);
        fillImage.raycastTarget = false;

        canvasGO.SetActive(false);
    }

    private static void EnsureCircleSprite()
    {
        if (s_CircleSprite != null) return;

        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float center = size * 0.5f;
        float outerR = size * 0.48f;
        float innerR = size * 0.38f; // Ring thickness ~10px

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(center, center));
                if (d <= outerR && d >= innerR)
                {
                    float edgeA = Mathf.Clamp01((outerR - d) / 1.2f);
                    float edgeB = Mathf.Clamp01((d - innerR) / 1.2f);
                    float alpha = Mathf.Min(edgeA, edgeB);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
                else
                {
                    tex.SetPixel(x, y, Color.clear);
                }
            }
        }
        tex.Apply();
        s_CircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
    }
}
