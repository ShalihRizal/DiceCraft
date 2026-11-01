using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class RelicIconUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Image iconImage;
    public Image backgroundImage;
    public Image borderImage;
    public TextMeshProUGUI counterText; // For progress display (e.g., "3/6")
    
    [System.Serializable]
    public struct RarityTheme
    {
        public RelicRarity rarity;
        public Sprite background;
        public Sprite border;
    }

    public System.Collections.Generic.List<RarityTheme> rarityThemes;

    private RelicData relicData;

    public void Setup(RelicData data)
    {
        relicData = data;
        if (data == null) return;

        // Enforce child rects so they scale cleanly with GridLayoutGroup
        if (backgroundImage != null)
        {
            var brt = backgroundImage.rectTransform;
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
        }

        if (borderImage != null)
        {
            var brt = borderImage.rectTransform;
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
        }

        if (iconImage != null)
        {
            var irt = iconImage.rectTransform;
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(4f, 4f);
            irt.offsetMax = new Vector2(-4f, -4f);

            Sprite resolved = DiceVFXManager.GetRelicSprite(data);
            if (resolved == null) resolved = data.icon;
            iconImage.sprite = resolved;
            iconImage.type = Image.Type.Simple;
            iconImage.preserveAspect = true;
            if (resolved != null)
            {
                iconImage.color = Color.white;
                data.icon = resolved;
            }
            else
            {
                // Fallback colored badge instead of blank white square
                iconImage.color = GetRarityFallbackColor(data.rarity);
            }
        }

        // Apply Rarity Visuals
        Color rarityCol = GetRarityFallbackColor(data.rarity);
        bool hasThemeBg = false;
        bool hasThemeBorder = false;

        if (rarityThemes != null && rarityThemes.Count > 0)
        {
            var theme = rarityThemes.Find(t => t.rarity == data.rarity);
            if (theme.background != null && backgroundImage != null)
            {
                backgroundImage.sprite = theme.background;
                backgroundImage.color = Color.white;
                hasThemeBg = true;
            }
            if (theme.border != null && borderImage != null)
            {
                borderImage.sprite = theme.border;
                borderImage.color = Color.white;
                hasThemeBorder = true;
            }
        }

        if (!hasThemeBg && backgroundImage != null)
        {
            // Sleek dark frame instead of raw white square
            backgroundImage.color = new Color(0.10f, 0.13f, 0.20f, 0.92f);
        }

        if (!hasThemeBorder && borderImage != null)
        {
            borderImage.color = rarityCol;
        }

        UpdateCounterText();
    }

    private Color GetRarityFallbackColor(RelicRarity rarity)
    {
        return rarity switch
        {
            RelicRarity.Common => new Color(0.28f, 0.36f, 0.45f, 1f),
            RelicRarity.Rare => new Color(0.20f, 0.45f, 0.78f, 1f),
            RelicRarity.Epic => new Color(0.55f, 0.25f, 0.75f, 1f),
            RelicRarity.Legendary => new Color(0.85f, 0.62f, 0.15f, 1f),
            RelicRarity.Mythic => new Color(0.82f, 0.22f, 0.28f, 1f),
            _ => new Color(0.3f, 0.35f, 0.4f, 1f)
        };
    }

    public void UpdateCounterText()
    {
        if (counterText == null || relicData == null) return;

        // Check if this is the Duplicator relic
        if (relicData.relicName != null && relicData.relicName.Contains("Duplicator") && RelicManager.Instance != null)
        {
            counterText.text = RelicManager.Instance.GetDuplicatorProgress();
            counterText.gameObject.SetActive(true);
        }
        else if (relicData.icon == null && !string.IsNullOrEmpty(relicData.relicName))
        {
            // Show 2-letter monogram if icon sprite is missing
            string[] parts = relicData.relicName.Split(' ');
            string label = parts.Length >= 2 && parts[0].Length > 0 && parts[1].Length > 0
                ? $"{parts[0][0]}{parts[1][0]}".ToUpperInvariant()
                : relicData.relicName.Substring(0, Mathf.Min(2, relicData.relicName.Length)).ToUpperInvariant();
            counterText.text = label;
            counterText.gameObject.SetActive(true);
        }
        else
        {
            // Hide counter for relics that don't use it
            counterText.gameObject.SetActive(false);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (relicData != null && TooltipManager.Instance != null)
        {
            TooltipManager.Instance.ShowTooltip(relicData, transform.position);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (TooltipManager.Instance != null)
        {
            TooltipManager.Instance.HideTooltip();
        }
    }
}
