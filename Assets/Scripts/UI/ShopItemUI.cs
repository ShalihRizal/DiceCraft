using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class ShopItemUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public TextMeshProUGUI descriptionText;
    public Button buyButton;
    private Image iconImage;
    private Button lockButton;
    private TextMeshProUGUI lockButtonText;
    private Image lockButtonBg;
    private Outline cardOutline;

    private ShopItem item;
    private ShopManager shop;

    public void Setup(ShopItem item, ShopManager manager)
    {
        this.item = item;
        this.shop = manager;

        ConfigureCardLayout();

        if (descriptionText != null)
        {
            descriptionText.text = item.description;
        }

        if (iconImage != null)
        {
            Sprite resolved = null;
            if (item.itemType == ShopItemType.Dice && item.diceData != null)
            {
                resolved = DiceVFXManager.GetDiceSprite(item.diceData, 0);
            }
            else if (item.itemType == ShopItemType.Relic && item.relicData != null)
            {
                resolved = DiceVFXManager.GetRelicSprite(item.relicData);
            }

            if (resolved == null) resolved = item.icon;

            if (resolved != null)
            {
                iconImage.sprite = resolved;
                iconImage.color = Color.white;
                iconImage.gameObject.SetActive(true);
            }
            else
            {
                iconImage.gameObject.SetActive(false);
            }
        }
        
        string costText = item.isOnSale
            ? $"<color=#FF9999><s>{item.originalCost}g</s></color> <color=#FFE566><b>{item.cost}g</b></color>"
            : $"{item.cost}g";
        
        if (buyButton != null)
        {
            TextMeshProUGUI tmpText = buyButton.GetComponentInChildren<TextMeshProUGUI>();
            if (tmpText != null)
            {
                tmpText.text = $"Buy ({costText})";
                tmpText.color = Color.white;
                tmpText.fontSize = 13.5f;
                tmpText.alignment = TextAlignmentOptions.Center;
            }
            else
            {
                Text btnText = buyButton.GetComponentInChildren<Text>();
                if (btnText != null)
                {
                    btnText.text = $"Buy ({item.cost}g)";
                    btnText.color = Color.white;
                }
            }
            
            buyButton.onClick.RemoveAllListeners();
            buyButton.onClick.AddListener(() => shop.AttemptPurchase(item));
        }

        RefreshLockVisuals();
    }

    private void ToggleLock()
    {
        if (item == null) return;
        item.isLocked = !item.isLocked;
        AudioManager.Play(SFXType.ButtonClick);
        RefreshLockVisuals();
    }

    private void RefreshLockVisuals()
    {
        bool locked = item != null && item.isLocked;
        if (lockButtonText != null)
        {
            lockButtonText.text = locked ? "LOCKED" : "LOCK";
            lockButtonText.color = locked ? new Color(0.10f, 0.12f, 0.18f, 1f) : new Color(0.86f, 0.92f, 1f, 0.95f);
        }
        if (lockButtonBg != null)
        {
            lockButtonBg.color = locked ? new Color(1f, 0.84f, 0.25f, 1f) : new Color(0.24f, 0.30f, 0.42f, 0.95f);
        }
        if (cardOutline != null)
        {
            cardOutline.effectColor = locked ? new Color(1f, 0.84f, 0.25f, 0.95f) : new Color(0.06f, 0.09f, 0.14f, 0.8f);
            cardOutline.effectDistance = locked ? new Vector2(2.5f, -2.5f) : new Vector2(1.5f, -1.5f);
        }
    }

    private void ConfigureCardLayout()
    {
        // Disable broken VerticalLayoutGroup on ShopItem prefab so explicit RectTransforms work cleanly
        VerticalLayoutGroup vlg = GetComponent<VerticalLayoutGroup>();
        if (vlg != null) vlg.enabled = false;

        RectTransform cardRect = GetComponent<RectTransform>();
        if (cardRect != null)
        {
            cardRect.sizeDelta = new Vector2(228f, 142f);
        }

        LayoutElement le = GetComponent<LayoutElement>();
        if (le == null) le = gameObject.AddComponent<LayoutElement>();
        le.minWidth = 228f;
        le.preferredWidth = 228f;
        le.minHeight = 142f;
        le.preferredHeight = 142f;

        Image cardBg = GetComponent<Image>();
        if (cardBg != null)
        {
            cardBg.color = new Color(0.16f, 0.21f, 0.30f, 0.98f);
        }

        cardOutline = GetComponent<Outline>();
        if (cardOutline == null) cardOutline = gameObject.AddComponent<Outline>();

        // Create or find IconImage at top-left of card
        Transform iconTr = transform.Find("ItemIcon");
        if (iconTr == null)
        {
            GameObject iconObj = new GameObject("ItemIcon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(transform, false);
            iconTr = iconObj.transform;
        }
        iconImage = iconTr.GetComponent<Image>();
        iconImage.preserveAspect = true;
        RectTransform iconRect = iconTr.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 1f);
        iconRect.anchorMax = new Vector2(0f, 1f);
        iconRect.pivot = new Vector2(0f, 1f);
        iconRect.anchoredPosition = new Vector2(10f, -10f);
        iconRect.sizeDelta = new Vector2(46f, 46f);

        // Create or find LockButton at top-right of card
        Transform lockTr = transform.Find("LockButton");
        if (lockTr == null)
        {
            GameObject lockObj = new GameObject("LockButton", typeof(RectTransform), typeof(Image), typeof(Button));
            lockObj.transform.SetParent(transform, false);
            lockTr = lockObj.transform;

            GameObject lockTxtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            lockTxtObj.transform.SetParent(lockTr, false);
            RectTransform ltRect = lockTxtObj.GetComponent<RectTransform>();
            ltRect.anchorMin = Vector2.zero;
            ltRect.anchorMax = Vector2.one;
            ltRect.offsetMin = Vector2.zero;
            ltRect.offsetMax = Vector2.zero;

            TextMeshProUGUI lt = lockTxtObj.GetComponent<TextMeshProUGUI>();
            lt.fontSize = 10.5f;
            lt.fontStyle = FontStyles.Bold;
            lt.alignment = TextAlignmentOptions.Center;
            lt.raycastTarget = false;
        }
        RectTransform lockRect = lockTr.GetComponent<RectTransform>();
        lockRect.anchorMin = new Vector2(1f, 1f);
        lockRect.anchorMax = new Vector2(1f, 1f);
        lockRect.pivot = new Vector2(1f, 1f);
        lockRect.anchoredPosition = new Vector2(-6f, -6f);
        lockRect.sizeDelta = new Vector2(54f, 20f);

        lockButtonBg = lockTr.GetComponent<Image>();
        lockButton = lockTr.GetComponent<Button>();
        lockButtonText = lockTr.GetComponentInChildren<TextMeshProUGUI>();
        lockButton.onClick.RemoveAllListeners();
        lockButton.onClick.AddListener(ToggleLock);

        // Configure Description text next to Icon (leaving room for LockButton at top-right)
        if (descriptionText != null)
        {
            RectTransform descRect = descriptionText.GetComponent<RectTransform>();
            descRect.anchorMin = new Vector2(0f, 0f);
            descRect.anchorMax = new Vector2(1f, 1f);
            descRect.pivot = new Vector2(0.5f, 0.5f);
            descRect.offsetMin = new Vector2(64f, 42f);
            descRect.offsetMax = new Vector2(-8f, -26f);

            descriptionText.enableAutoSizing = true;
            descriptionText.fontSizeMin = 10.5f;
            descriptionText.fontSizeMax = 14f;
            descriptionText.color = new Color(0.94f, 0.96f, 1f, 1f);
            descriptionText.alignment = TextAlignmentOptions.TopLeft;
        }

        // Configure BuyButton at bottom of card
        if (buyButton != null)
        {
            RectTransform btnRect = buyButton.GetComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0f, 0f);
            btnRect.anchorMax = new Vector2(1f, 0f);
            btnRect.pivot = new Vector2(0.5f, 0f);
            btnRect.offsetMin = new Vector2(10f, 8f);
            btnRect.offsetMax = new Vector2(-10f, 38f);

            Image btnImg = buyButton.GetComponent<Image>();
            if (btnImg != null)
            {
                btnImg.color = new Color(0.16f, 0.65f, 0.34f, 1f);
            }
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (item == null || TooltipManager.Instance == null) return;

        if (item.itemType == ShopItemType.Dice && item.diceData != null)
        {
            TooltipManager.Instance.ShowTooltip(item.diceData, transform.position);
        }
        else if (item.itemType == ShopItemType.Relic && item.relicData != null)
        {
            TooltipManager.Instance.ShowTooltip(item.relicData, transform.position);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (TooltipManager.Instance != null)
        {
            TooltipManager.Instance.HideTooltip();
        }
    }

    void OnDisable()
    {
        if (TooltipManager.Instance != null)
        {
            TooltipManager.Instance.HideTooltip();
        }
    }
}
