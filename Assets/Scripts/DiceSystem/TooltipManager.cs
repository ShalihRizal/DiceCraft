using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class TooltipManager : MonoBehaviour
{
    public static TooltipManager Instance;

    public GameObject tooltipPrefab;
    private DiceTooltip tooltipInstance;
    private object currentTooltipOwner;

    /// <summary>
    /// Centralized registry checking if any full-screen or modal overlay
    /// (Skill Tree, Map, Reward/Perk selection, Victory/Defeat summary, Shop) is active.
    /// Used across the engine to suppress gameplay board tooltips and raycast bleed.
    /// </summary>
    public static bool IsAnyModalOverlayActive()
    {
        // 1. Skill Tree Modal
        if (SkillTreeUI.Instance != null && SkillTreeUI.Instance.IsOpen)
            return true;

        // 2. Map Screen / Peek
        if (MapUI.Instance != null && MapUI.Instance.IsOpen)
            return true;
        if (GameManager.Instance != null && GameManager.Instance.IsMapActive)
            return true;

        // 3. Reward / Perk Selection
        if (RewardUI.Instance != null && RewardUI.Instance.IsOpen)
            return true;
        if (GameManager.Instance != null && GameManager.Instance.IsRewardPhaseActive)
            return true;

        // 4. Run Summary (Victory / Defeat)
        if (RunSummaryManager.IsSummaryActive)
            return true;

        // 5. Shop UI
        if (ShopManager.Instance != null && ShopManager.Instance.IsShopActive)
            return true;

        return false;
    }

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void Update()
    {
        if (tooltipInstance != null && tooltipInstance.gameObject.activeSelf)
        {
            // If a modal overlay opened, immediately dismiss any gameplay/world tooltips
            if (IsAnyModalOverlayActive() && (currentTooltipOwner is Dice || currentTooltipOwner is Enemy || currentTooltipOwner is LootDrop))
            {
                HideTooltip();
                return;
            }

            SetTooltipPosition(Vector3.zero); // Argument is ignored now
        }
    }

    public void ShowTooltip(Dice dice, Vector3 worldPosition)
    {
        if (IsAnyModalOverlayActive()) return;
        currentTooltipOwner = dice;

        EnsureTooltipInstance();
        if (tooltipInstance == null) return;

        tooltipInstance.SetInfo(dice);
        ActivateAndPositionTooltip(worldPosition);
    }

    public void ShowTooltip(RuntimeDiceData runtimeData, Vector3 worldPosition)
    {
        currentTooltipOwner = runtimeData;
        EnsureTooltipInstance();
        if (tooltipInstance == null) return;

        tooltipInstance.SetInfo(runtimeData);
        ActivateAndPositionTooltip(worldPosition);
    }

    public void ShowTooltip(DiceData data, Vector3 worldPosition)
    {
        currentTooltipOwner = data;
        EnsureTooltipInstance();
        if (tooltipInstance == null) return;

        tooltipInstance.SetInfo(data);
        ActivateAndPositionTooltip(worldPosition);
    }

    public void ShowUpgradePreview(DiceData data, int currentLevel, RuntimeDiceData currentRuntime, Dice targetDice, Vector3 worldPosition)
    {
        if (IsAnyModalOverlayActive()) return;
        currentTooltipOwner = targetDice;

        EnsureTooltipInstance();
        if (tooltipInstance == null) return;

        tooltipInstance.SetUpgradePreview(data, currentLevel, currentRuntime, targetDice);
        ActivateAndPositionTooltip(worldPosition);
    }

    public void ShowJokerSwapPreview(Dice targetDice, Vector3 worldPosition)
    {
        if (IsAnyModalOverlayActive()) return;
        currentTooltipOwner = targetDice;

        EnsureTooltipInstance();
        if (tooltipInstance == null) return;

        tooltipInstance.SetJokerSwapPreview(targetDice);
        ActivateAndPositionTooltip(worldPosition);
    }

    public void ShowTooltip(RelicData relic, Vector3 worldPosition)
    {
        currentTooltipOwner = relic;
        EnsureTooltipInstance();
        if (tooltipInstance == null) return;

        tooltipInstance.SetInfo(relic);
        
        // Ensure the tooltip text is updated with the dynamic description
        if (tooltipInstance.passiveDescText != null)
        {
            tooltipInstance.passiveDescText.text = relic.GetDescription();
            tooltipInstance.passiveDescText.gameObject.SetActive(true);
        }
        
        ActivateAndPositionTooltip(worldPosition);
    }

    public void ShowTooltip(Enemy enemy, Vector3 worldPosition)
    {
        if (IsAnyModalOverlayActive()) return;
        if (enemy == null || enemy.enemyData == null) return;
        currentTooltipOwner = enemy;

        EnsureTooltipInstance();
        if (tooltipInstance == null) return;
        
        EnemyData data = enemy.enemyData;
        Color typeCol = GetEnemyTypeColor(data.enemyType);
        tooltipInstance.SetBorderColor(typeCol);

        // Show enemy name with type color and level
        if (tooltipInstance.nameText != null)
        {
            string typeBadge = data.enemyType switch
            {
                EnemyType.Elite => " <color=#FFD700>[ELITE]</color>",
                EnemyType.Boss => " <color=#FF4D4D>[BOSS]</color>",
                _ => ""
            };
            
            string levelText = "";
            if (DifficultyManager.Instance != null)
            {
                levelText = $" <size=13><color=#AACCEE>({DifficultyManager.Instance.GetLevelDisplay()})</color></size>";
            }
            
            tooltipInstance.nameText.text = $"{data.enemyName}{typeBadge}{levelText}";
            tooltipInstance.nameText.color = typeCol;
        }

        // Show HP & Shield (current and scaled max, formatted with NumberFormatter)
        if (tooltipInstance.fireRateText != null)
        {
            float maxHP = enemy.MaxHealth > 0f ? enemy.MaxHealth : enemy.enemyData.maxHealth;
            if (enemy.MaxHealth <= 0f && DifficultyManager.Instance != null)
            {
                maxHP = DifficultyManager.Instance.GetScaledHP(maxHP, data.enemyType);
            }

            string hpLine = $"HP: <b>{NumberFormatter.FormatHP(enemy.health, maxHP)}</b>";
            if (enemy.currentShield > 0f)
            {
                hpLine += $"   <color=#55CCFF>Shield: <b>{NumberFormatter.FormatNumber(enemy.currentShield)}</b></color>";
            }
            if (enemy.IsCurrentlyImmune())
            {
                hpLine += "   <color=#FFD700><b>[IMMUNE]</b></color>";
            }
            
            tooltipInstance.fireRateText.text = hpLine;
            tooltipInstance.fireRateText.color = Color.white;
            tooltipInstance.fireRateText.gameObject.SetActive(true);
        }

        // Show Damage (actual scaled value, formatted with NumberFormatter)
        if (tooltipInstance.damageText != null)
        {
            float damage = enemy.projectileDamage;
            
            tooltipInstance.damageText.text = $"Attack Damage: <b>{NumberFormatter.FormatNumber(damage)}</b>";
            tooltipInstance.damageText.color = new Color(1f, 0.45f, 0.45f);
            tooltipInstance.damageText.gameObject.SetActive(true);
        }

        // Show Attack Speed
        if (tooltipInstance.sidesText != null)
        {
            float interval = enemy.fireInterval > 0f ? enemy.fireInterval : data.attackInterval;
            
            tooltipInstance.sidesText.text = $"Attack Interval: <b>{interval:F2}s</b>";
            tooltipInstance.sidesText.color = new Color(0.82f, 0.88f, 0.96f);
            tooltipInstance.sidesText.gameObject.SetActive(true);
        }

        // Show Traits
        if (tooltipInstance.passiveNameText != null && tooltipInstance.passiveDescText != null)
        {
            if (data.traits != null && data.traits.Count > 0)
            {
                tooltipInstance.passiveNameText.text = "Active Enemy Traits:";
                tooltipInstance.passiveNameText.color = new Color(1f, 0.85f, 0.3f);
                tooltipInstance.passiveNameText.gameObject.SetActive(true);

                string traitList = "";
                foreach (var trait in data.traits)
                {
                    if (trait != null)
                    {
                        traitList += $"- <color=#FFE066><b>{trait.traitName}</b></color>: {trait.GetDescription()}\n";
                    }
                }
                
                tooltipInstance.passiveDescText.text = traitList.TrimEnd('\n');
                tooltipInstance.passiveDescText.gameObject.SetActive(true);
            }
            else
            {
                tooltipInstance.passiveNameText.gameObject.SetActive(false);
                tooltipInstance.passiveDescText.gameObject.SetActive(false);
            }
        }

        ActivateAndPositionTooltip(worldPosition);
    }
    
    public void ShowTooltip(EnemyTrait trait, Vector3 worldPosition)
    {
        EnsureTooltipInstance();
        if (tooltipInstance == null) return;

        SetTooltipPosition(worldPosition);
        
        // Clear previous info
        if (tooltipInstance.nameText != null) 
        {
            tooltipInstance.nameText.text = trait.traitName;
            tooltipInstance.nameText.color = Color.white;
        }
        
        // Hide stats
        if (tooltipInstance.fireRateText != null) tooltipInstance.fireRateText.gameObject.SetActive(false);
        if (tooltipInstance.damageText != null) tooltipInstance.damageText.gameObject.SetActive(false);
        if (tooltipInstance.sidesText != null) tooltipInstance.sidesText.gameObject.SetActive(false);
        if (tooltipInstance.passiveNameText != null) tooltipInstance.passiveNameText.gameObject.SetActive(false);
        
        if (tooltipInstance.passiveDescText != null)
        {
            tooltipInstance.passiveDescText.text = trait.GetDescription();
            tooltipInstance.passiveDescText.gameObject.SetActive(true);
        }
        
        tooltipInstance.gameObject.SetActive(true);
    }

    public void ShowTooltip(LootDrop loot, Vector3 worldPosition)
    {
        if (IsAnyModalOverlayActive()) return;
        currentTooltipOwner = loot;

        EnsureTooltipInstance();
        if (tooltipInstance == null) return;

        SetTooltipPosition(worldPosition);

        // Reset text
        if (tooltipInstance.nameText != null)
        {
            tooltipInstance.nameText.text = $"{loot.type}";
            tooltipInstance.nameText.color = Color.yellow; // Default loot color
        }

        // Hide stats
        if (tooltipInstance.fireRateText != null) tooltipInstance.fireRateText.gameObject.SetActive(false);
        if (tooltipInstance.damageText != null) tooltipInstance.damageText.gameObject.SetActive(false);
        if (tooltipInstance.sidesText != null) tooltipInstance.sidesText.gameObject.SetActive(false);
        if (tooltipInstance.passiveNameText != null) tooltipInstance.passiveNameText.gameObject.SetActive(false);

        // Description: Show Amount
        if (tooltipInstance.passiveDescText != null)
        {
            tooltipInstance.passiveDescText.text = $"Amount: {loot.amount}";
            if (loot.type == LootType.Relic)
                tooltipInstance.passiveDescText.text = $"Rarity: {loot.relicRarity}";
            
            tooltipInstance.passiveDescText.gameObject.SetActive(true);
        }

        if (tooltipInstance.GetComponent<CanvasGroup>() != null)
            tooltipInstance.GetComponent<CanvasGroup>().blocksRaycasts = false;

        tooltipInstance.gameObject.SetActive(true);
    }

    Color GetEnemyTypeColor(EnemyType type)
    {
        return type switch
        {
            EnemyType.Normal => Color.white,
            EnemyType.Elite => new Color(1f, 0.84f, 0f), // Gold
            EnemyType.Boss => new Color(1f, 0.2f, 0.2f), // Red
            _ => Color.white
        };
    }

    public void ShowTooltip(MapNode node, Vector3 worldPosition)
    {
        // For map nodes, show node type and description
        EnsureTooltipInstance();
        if (tooltipInstance == null) return;

        SetTooltipPosition(worldPosition);
        
        // Show basic info using dice tooltip
        if (tooltipInstance.nameText != null)
        {
            tooltipInstance.nameText.text = GetNodeTypeName(node.nodeType);
        }
        
        if (tooltipInstance.passiveDescText != null)
        {
            tooltipInstance.passiveDescText.text = GetNodeDescription(node.nodeType);
            tooltipInstance.passiveDescText.gameObject.SetActive(true);
        }
        
        if (tooltipInstance.passiveNameText != null)
        {
            tooltipInstance.passiveNameText.gameObject.SetActive(false);
        }
        
        // Hide dice-specific stats
        if (tooltipInstance.fireRateText != null) tooltipInstance.fireRateText.gameObject.SetActive(false);
        if (tooltipInstance.damageText != null) tooltipInstance.damageText.gameObject.SetActive(false);
        if (tooltipInstance.sidesText != null) tooltipInstance.sidesText.gameObject.SetActive(false);
        
        tooltipInstance.gameObject.SetActive(true);
    }

    string GetNodeTypeName(NodeType type)
    {
        return type switch
        {
            NodeType.Combat => "Combat",
            NodeType.Elite => "Elite Enemy",
            NodeType.Shop => "Shop",
            NodeType.Campfire => "Campfire",
            NodeType.Event => "Random Event",
            NodeType.Boss => "BOSS",
            NodeType.Reward => "Reward",
            _ => "Unknown"
        };
    }

    string GetNodeDescription(NodeType type)
    {
        return type switch
        {
            NodeType.Combat => "Fight normal enemies.\nReward: Dice or Perk",
            NodeType.Elite => "Fight a powerful elite enemy.\nReward: Relic",
            NodeType.Shop => "Purchase items, dice, and upgrades.\nCost: Gold",
            NodeType.Campfire => "Rest and heal.\nRestore HP or upgrade dice.",
            NodeType.Event => "Encounter a random event.\nRisk and reward!",
            NodeType.Boss => "Face a mighty boss!\nReward: Skill Point",
            NodeType.Reward => "Claim your rewards!",
            _ => "A mysterious node..."
        };
    }

    private void EnsureTooltipInstance()
    {
        if (tooltipInstance == null)
        {
            GameObject canvas = GameObject.Find("Canvas");
            if (canvas == null)
            {
                canvas = FindAnyObjectByType<Canvas>()?.gameObject;
            }

            if (canvas == null)
            {
                Debug.LogWarning("⚠ Canvas not found for tooltip!");
                return;
            }

            if (tooltipPrefab != null)
            {
                GameObject tooltipGO = Instantiate(tooltipPrefab, canvas.transform);
                tooltipInstance = tooltipGO.GetComponent<DiceTooltip>();
                
                // ✅ Ensure Tooltip doesn't block raycasts (prevents flickering)
                CanvasGroup cg = tooltipGO.GetComponent<CanvasGroup>();
                if (cg == null) cg = tooltipGO.AddComponent<CanvasGroup>();
                cg.blocksRaycasts = false;
                cg.interactable = false;
            }
            else
            {
                Debug.LogError("❌ Tooltip Prefab is missing in TooltipManager!");
            }
        }
    }

    public Vector2 tooltipOffset = new Vector2(28, 28);

    private void ActivateAndPositionTooltip(Vector3 worldPosition)
    {
        if (tooltipInstance == null) return;
        bool wasActive = tooltipInstance.gameObject.activeSelf;
        tooltipInstance.gameObject.SetActive(true);

        if (tooltipInstance.rectTransform != null)
        {
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(tooltipInstance.rectTransform);
        }

        SetTooltipPosition(worldPosition);

        if (!wasActive)
        {
            DG.Tweening.DOTween.Kill(tooltipInstance.transform);
            tooltipInstance.transform.localScale = Vector3.one * 0.92f;
            tooltipInstance.transform.DOScale(Vector3.one, 0.12f).SetEase(DG.Tweening.Ease.OutBack).SetUpdate(true).SetLink(tooltipInstance.gameObject);
        }
    }

    private void SetTooltipPosition(Vector3 worldPosition)
    {
        Canvas canvas = tooltipInstance.GetComponentInParent<Canvas>();
        if (canvas == null) return;

        Vector3 mousePos = Input.mousePosition;
        
        RectTransform rect = tooltipInstance.rectTransform;
        
        float pivotX = (mousePos.x > Screen.width / 2) ? 1 : 0;
        float pivotY = (mousePos.y < Screen.height / 2) ? 0 : 1;
        
        rect.pivot = new Vector2(pivotX, pivotY);
        
        float offsetX = (pivotX == 1) ? -tooltipOffset.x : tooltipOffset.x;
        float offsetY = (pivotY == 0) ? tooltipOffset.y : -tooltipOffset.y;
        
        Vector3 finalPos = mousePos + new Vector3(offsetX, offsetY, 0);

        // Convert to Local
        RectTransform parentRect = rect.parent as RectTransform;
        Camera uiCamera = (canvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : canvas.worldCamera;
        if (uiCamera == null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) uiCamera = Camera.main;

        Vector2 localPoint;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, finalPos, uiCamera, out localPoint))
        {
            tooltipInstance.transform.localPosition = localPoint;
            tooltipInstance.transform.SetAsLastSibling();
            
            ClampToParent(rect, parentRect);
        }
    }

    private void ClampToParent(RectTransform tooltip, RectTransform parent)
    {
        Vector3 pos = tooltip.localPosition;

        Vector3 minPosition = parent.rect.min - tooltip.rect.min;
        Vector3 maxPosition = parent.rect.max - tooltip.rect.max;

        pos.x = Mathf.Clamp(pos.x, minPosition.x, maxPosition.x);
        pos.y = Mathf.Clamp(pos.y, minPosition.y, maxPosition.y);
        
        tooltip.localPosition = pos;
    }

    public void HideTooltip()
    {
        currentTooltipOwner = null;
        if (tooltipInstance != null)
            tooltipInstance.gameObject.SetActive(false);
    }
}
