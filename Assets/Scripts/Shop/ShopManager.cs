using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopManager : MonoBehaviour
{
    public static ShopManager Instance { get; private set; }

    public DicePool dicePool;
    public List<RelicData> relicPool; // Pool of relics to sell
    
    public Transform diceContainer;
    public Transform relicContainer;
    public Transform serviceContainer;
    
    public GameObject shopItemUIPrefab;

    public int rerollCost = 25;
    public int healCost = 30;
    public int gambleCost = 120;

    private List<ShopItem> diceOffers = new List<ShopItem>();
    private List<ShopItem> relicOffers = new List<ShopItem>();

    public Button closeButton;
    public GameObject shopRootUI; // The entire UI (Background, Title, etc.)
    public Transform shopContentContainer; // Where items are spawned
    public bool IsShopActive => (shopRootUI != null && shopRootUI.activeInHierarchy) || (shopContentContainer != null && shopContentContainer.gameObject.activeInHierarchy);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (Instance.shopRootUI == null && this.shopRootUI != null)
            {
                Destroy(Instance.gameObject);
                Instance = this;
                return;
            }
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        if (shopItemUIPrefab == null) return;

        // Ensure relicPool includes all Resources/Relics + ContentExpansionManager relics
        var resRelics = Resources.LoadAll<RelicData>("Relics");
        if (resRelics != null && resRelics.Length > 0)
        {
            if (relicPool == null) relicPool = new List<RelicData>();
            foreach (var r in resRelics)
            {
                if (r != null && !relicPool.Contains(r))
                    relicPool.Add(r);
            }
        }
        ContentExpansionManager.Instance?.EnsureAllContentRegistered();
        
        // Try to find close button if not assigned
        if (closeButton == null && shopRootUI != null)
        {
            Transform btnTr = shopRootUI.transform.Find("ShopCard/Header/CloseButton");
            if (btnTr == null) btnTr = shopRootUI.transform.Find("Header/CloseButton");
            if (btnTr != null) closeButton = btnTr.GetComponent<Button>();
        }
        
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseShop);
        }
        
        ConfigureShopContainerLayout();

        // Initial Generation
        GenerateDiceOffers();
        GenerateRelicOffers();
        
        HideShop();
    }

    private void ConfigureShopContainerLayout()
    {
        if (shopRootUI != null)
        {
            Transform cardTr = shopRootUI.transform.Find("ShopCard");
            if (cardTr != null)
            {
                RectTransform cardRect = cardTr.GetComponent<RectTransform>();
                if (cardRect != null)
                {
                    cardRect.sizeDelta = new Vector2(780f, 560f);
                }
            }
        }

        if (shopContentContainer != null)
        {
            RectTransform contentRect = shopContentContainer.GetComponent<RectTransform>();
            if (contentRect != null)
            {
                contentRect.anchorMin = new Vector2(0f, 0f);
                contentRect.anchorMax = new Vector2(1f, 1f);
                contentRect.offsetMin = new Vector2(20f, 16f);
                contentRect.offsetMax = new Vector2(-20f, -68f);
            }

            VerticalLayoutGroup vlg = shopContentContainer.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.spacing = 6f;
                vlg.padding = new RectOffset(8, 8, 4, 8);
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;
            }
        }
    }

    public void ClearLocks()
    {
        diceOffers.Clear();
        relicOffers.Clear();
    }

    public void ShowShop()
    {
        ContentExpansionManager.Instance?.EnsureAllContentRegistered();
        ConfigureShopContainerLayout();
        GenerateDiceOffers();
        GenerateRelicOffers();

        if (shopRootUI != null)
        {
            shopRootUI.SetActive(true);
            shopRootUI.transform.SetAsLastSibling();
        }
        else if (shopContentContainer != null) shopContentContainer.gameObject.SetActive(true);
        
        TooltipManager.Instance?.HideTooltip();
        DisplayShop();
    }

    public void GenerateDiceOffers()
    {
        List<ShopItem> lockedItems = new List<ShopItem>();
        HashSet<DiceData> picked = new HashSet<DiceData>();
        foreach (var existing in diceOffers)
        {
            if (existing != null && existing.isLocked && existing.diceData != null)
            {
                lockedItems.Add(existing);
                picked.Add(existing.diceData);
            }
        }

        diceOffers.Clear();
        diceOffers.AddRange(lockedItems);

        if (dicePool == null) return;

        for (int i = diceOffers.Count; i < 3; i++)
        {
            DiceData dice = null;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                var candidate = dicePool.GetRandomDice();
                if (candidate != null && (!picked.Contains(candidate) || attempt == 7))
                {
                    dice = candidate;
                    break;
                }
            }
            if (dice == null) continue;
            picked.Add(dice);
            ShopItem item = new ShopItem(dice);
            ApplySale(item);
            diceOffers.Add(item);
        }
    }

    public void GenerateRelicOffers()
    {
        List<ShopItem> lockedItems = new List<ShopItem>();
        foreach (var existing in relicOffers)
        {
            if (existing != null && existing.isLocked && existing.relicData != null &&
                (RelicManager.Instance == null || !RelicManager.Instance.collectedRelics.Contains(existing.relicData)))
            {
                lockedItems.Add(existing);
            }
        }

        relicOffers.Clear();
        relicOffers.AddRange(lockedItems);

        if (relicPool == null || relicPool.Count == 0) return;

        List<RelicData> available = new List<RelicData>(relicPool);
        available.RemoveAll(r => r == null
            || (RelicManager.Instance != null && RelicManager.Instance.collectedRelics.Contains(r))
            || lockedItems.Exists(li => li.relicData == r));

        if (available.Count == 0 && diceOffers != null)
        {
            available.AddRange(relicPool);
            available.RemoveAll(r => r == null || lockedItems.Exists(li => li.relicData == r));
        }

        for (int i = relicOffers.Count; i < 2 && available.Count > 0; i++)
        {
            int idx = Random.Range(0, available.Count);
            RelicData relic = available[idx];
            available.RemoveAt(idx);

            ShopItem item = new ShopItem(relic);
            ApplySale(item);
            relicOffers.Add(item);
        }
    }
    
    private void ApplySale(ShopItem item)
    {
        if (Random.value < 0.2f)
        {
            item.isOnSale = true;
            item.cost = Mathf.RoundToInt(item.cost * 0.75f);
            item.description += " <color=#55FF77><b>[SALE!]</b></color>";
        }
    }

    public void DisplayShop()
    {
        if (shopContentContainer == null || shopItemUIPrefab == null) return;
        
        for (int i = shopContentContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(shopContentContainer.GetChild(i).gameObject);
        }

        // 1. Dice Row
        CreateSectionHeader("Dice Offers");
        GameObject diceRow = CreateRow("DiceRow", 142f);
        foreach (var item in diceOffers)
        {
            GameObject go = Instantiate(shopItemUIPrefab, diceRow.transform);
            ShopItemUI ui = go.GetComponent<ShopItemUI>();
            if (ui != null) ui.Setup(item, this);
        }

        // 2. Relic Row
        CreateSectionHeader("Relic Artifacts");
        GameObject relicRow = CreateRow("RelicRow", 142f);
        foreach (var item in relicOffers)
        {
            GameObject go = Instantiate(shopItemUIPrefab, relicRow.transform);
            ShopItemUI ui = go.GetComponent<ShopItemUI>();
            if (ui != null) ui.Setup(item, this);
        }
        
        // 3. Services Row
        CreateSectionHeader("Merchant Services");
        GameObject serviceRow = CreateRow("ServiceRow", 50f);
        
        CreateServiceButton(serviceRow.transform, $"Heal +15 HP ({healCost}g)", healCost, HealPlayer);
        CreateServiceButton(serviceRow.transform, $"Gamble Dice ({gambleCost}g)", gambleCost, GambleDice);
        CreateServiceButton(serviceRow.transform, $"Reroll Dice ({rerollCost}g)", rerollCost, RerollDice);
        CreateServiceButton(serviceRow.transform, $"Reroll Relics ({rerollCost}g)", rerollCost, RerollRelics);
        
        LayoutRebuilder.ForceRebuildLayoutImmediate(shopContentContainer.GetComponent<RectTransform>());
    }
    
    private void CreateSectionHeader(string title)
    {
        GameObject textObj = new GameObject(title);
        textObj.transform.SetParent(shopContentContainer, false);
        TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
        text.text = title;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.color = new Color(1f, 0.84f, 0.25f, 1f);
        text.fontSize = 19;
        text.fontStyle = FontStyles.Bold;
        
        LayoutElement le = textObj.AddComponent<LayoutElement>();
        le.minHeight = 26;
        le.preferredHeight = 26;
        le.flexibleWidth = 1;
    }
    
    private GameObject CreateRow(string name, float rowHeight)
    {
        GameObject row = new GameObject(name);
        row.transform.SetParent(shopContentContainer, false);
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.spacing = 16;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        
        LayoutElement le = row.AddComponent<LayoutElement>();
        le.minHeight = rowHeight;
        le.preferredHeight = rowHeight;
        le.flexibleWidth = 1;
        
        return row;
    }
    
    private void CreateServiceButton(Transform parent, string label, int cost, UnityEngine.Events.UnityAction action)
    {
        GameObject btnObj = new GameObject(label);
        btnObj.transform.SetParent(parent, false);
        
        Image img = btnObj.AddComponent<Image>();
        img.color = new Color(0.18f, 0.52f, 0.88f, 1f);
        
        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(() => {
            if (PlayerCurrency.Instance != null && PlayerCurrency.Instance.SpendGold(cost))
            {
                action.Invoke();
            }
        });
        
        LayoutElement le = btnObj.AddComponent<LayoutElement>();
        le.minWidth = 168f;
        le.preferredWidth = 168f;
        le.minHeight = 42f;
        le.preferredHeight = 42f;

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(btnObj.transform, false);
        TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.fontSize = 14.5f;
        text.fontStyle = FontStyles.Bold;
        
        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(168, 42);
        
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(4, 2);
        textRect.offsetMax = new Vector2(-4, -2);
    }

    public void HealPlayer()
    {
        PlayerHealth health = PlayerHealth.Instance != null ? PlayerHealth.Instance : FindAnyObjectByType<PlayerHealth>();
        if (health != null)
        {
            health.Heal(15);
        }
    }
    
    public void GambleDice()
    {
        if (dicePool == null) return;
        DiceData dice = dicePool.GetRandomDice();
        if (dice == null) return;

        bool spawned = false;
        var diceSpawner = Object.FindAnyObjectByType<DiceSpawner>();
        if (diceSpawner != null)
        {
            Dice spawnedDice = diceSpawner.TrySpawnSpecificDice(dice);
            if (spawnedDice != null)
            {
                spawned = true;
            }
        }

        if (!spawned && InventoryManager.Instance != null)
        {
            if (InventoryManager.Instance.AddDice(new RuntimeDiceData(dice)))
            {
                spawned = true;
            }
        }

        if (!spawned)
        {
            if (PlayerCurrency.Instance != null)
                PlayerCurrency.Instance.AddGold(gambleCost);
        }
    }
    
    public void RerollDice()
    {
        GenerateDiceOffers();
        DisplayShop();
    }
    
    public void RerollRelics()
    {
        GenerateRelicOffers();
        DisplayShop();
    }

    public void AttemptPurchase(ShopItem item)
    {
        if (item == null || PlayerCurrency.Instance == null) return;

        if (PlayerCurrency.Instance.CurrentGold < item.cost)
        {
            return;
        }

        bool success = false;

        if (item.itemType == ShopItemType.Dice && item.diceData != null)
        {
            var diceSpawner = Object.FindAnyObjectByType<DiceSpawner>();
            Dice spawnedDice = diceSpawner != null ? diceSpawner.TrySpawnSpecificDice(item.diceData) : null;
            if (spawnedDice != null)
            {
                spawnedDice.PlayVFX(VFXType.Bought);
                success = true;
            }
            else if (InventoryManager.Instance != null && InventoryManager.Instance.AddDice(new RuntimeDiceData(item.diceData)))
            {
                success = true;
            }
        }
        else if (item.itemType == ShopItemType.Relic && item.relicData != null)
        {
            if (RelicManager.Instance != null)
            {
                RelicManager.Instance.AddRelic(item.relicData);
                success = true;
            }
        }

        if (success)
        {
            PlayerCurrency.Instance.SpendGold(item.cost);
            AudioManager.Play(SFXType.ShopBuy);
            if (item.itemType == ShopItemType.Dice) diceOffers.Remove(item);
            else if (item.itemType == ShopItemType.Relic) relicOffers.Remove(item);
            DisplayShop();
        }
    }

    public void HideShop()
    {
        TooltipManager.Instance?.HideTooltip();
        if (shopRootUI != null) shopRootUI.SetActive(false);
        else if (shopContentContainer != null) shopContentContainer.gameObject.SetActive(false);
    }

    public void CloseShop()
    {
        HideShop();
        if (MapManager.Instance != null)
        {
            MapManager.Instance.CompleteCurrentNode();
        }
    }
}
