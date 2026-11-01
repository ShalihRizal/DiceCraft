using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class InventorySlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IDropHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int slotIndex;
    public Image icon;
    public RuntimeDiceData currentDice;

    private GameObject dragIcon;
    private Canvas canvas;

    private void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
    }

    private void OnDestroy()
    {
        if (dragIcon != null)
        {
            Destroy(dragIcon);
        }
    }

    private TMPro.TextMeshProUGUI stackText;

    private void EnsureStackBadge()
    {
        if (stackText != null) return;
        GameObject badgeGO = new GameObject("StackBadge", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        badgeGO.transform.SetParent(transform, false);
        RectTransform rt = badgeGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-4f, 4f);
        rt.sizeDelta = new Vector2(40f, 22f);

        stackText = badgeGO.GetComponent<TMPro.TextMeshProUGUI>();
        stackText.fontSize = 13f;
        stackText.fontStyle = TMPro.FontStyles.Bold;
        stackText.color = new Color(1f, 0.9f, 0.2f);
        stackText.alignment = TMPro.TextAlignmentOptions.Right;
        stackText.raycastTarget = false;
    }

    public void SetDice(RuntimeDiceData dice)
    {
        currentDice = dice;
        EnsureStackBadge();

        if (dice != null && dice.isSkillDice)
        {
            icon.sprite = DiceVFXManager.LoadSprite("Sprites/Dice/Gold Dice/6");
            icon.preserveAspect = true;
            if (stackText != null)
            {
                stackText.text = dice.stackCount > 1 ? $"x{dice.stackCount}" : "";
                stackText.gameObject.SetActive(dice.stackCount > 1);
            }
        }
        else if (dice != null && dice.baseData != null)
        {
            icon.sprite = DiceVFXManager.GetDiceSprite(dice.baseData, dice.upgradeLevel);
            icon.preserveAspect = true;
            if (stackText != null) stackText.gameObject.SetActive(false);
        }
        else
        {
            icon.sprite = null;
            if (stackText != null) stackText.gameObject.SetActive(false);
        }
        
        icon.enabled = icon.sprite != null;
        icon.raycastTarget = true;
    }

    public void ClearSlot()
    {
        currentDice = null;
        icon.sprite = null;
        icon.enabled = false;
        if (stackText != null) stackText.gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (currentDice != null && dragIcon == null) // Don't show tooltip if dragging
        {
            if (TooltipManager.Instance != null)
                TooltipManager.Instance.ShowTooltip(currentDice, transform.position);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (TooltipManager.Instance != null)
            TooltipManager.Instance.HideTooltip();
    }

    void OnDisable()
    {
        if (TooltipManager.Instance != null)
            TooltipManager.Instance.HideTooltip();
    }

    public void OnDrop(PointerEventData eventData)
    {
        // Handle dropping dice from board to inventory OR inventory to inventory
        GameObject droppedObj = eventData.pointerDrag;
        if (droppedObj == null) return;

        // Case 1: Dropped from another Inventory Slot
        InventorySlot sourceSlot = droppedObj.GetComponentInParent<InventorySlot>();
        if (sourceSlot != null && sourceSlot != this)
        {
            // Stack SkillDice
            if (currentDice != null && sourceSlot.currentDice != null && currentDice.isSkillDice && sourceSlot.currentDice.isSkillDice)
            {
                currentDice.stackCount += sourceSlot.currentDice.stackCount;
                SetDice(currentDice);
                if (InventoryManager.Instance != null)
                {
                    InventoryManager.Instance.RemoveDiceAt(sourceSlot.slotIndex);
                }
                return;
            }

            // Move to empty slot
            if (currentDice == null && sourceSlot.currentDice != null)
            {
                var movedData = sourceSlot.currentDice;
                if (InventoryManager.Instance != null)
                {
                    InventoryManager.Instance.RemoveDiceAt(sourceSlot.slotIndex);
                    InventoryManager.Instance.inventoryDice.Insert(Mathf.Min(slotIndex, InventoryManager.Instance.inventoryDice.Count), movedData);
                    InventoryManager.Instance.inventoryUI?.UpdateUI();
                }
                return;
            }

            // Merge Logic
            if (currentDice != null && sourceSlot.currentDice != null && currentDice.baseData != null)
            {
                if (currentDice.baseData == sourceSlot.currentDice.baseData && 
                    currentDice.upgradeLevel == sourceSlot.currentDice.upgradeLevel &&
                    currentDice.upgradeLevel < currentDice.baseData.maxUpgradeLevel)
                {
                    // Upgrade THIS slot
                    currentDice.upgradeLevel++;
                    SetDice(currentDice); // Refresh UI
                    
                    // 🪞 Process Duplicator counter and spawning for inventory-to-inventory merge
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.ProcessDuplicatorOnMerge(currentDice.baseData, currentDice.upgradeLevel);
                    }
                    else if (RelicManager.Instance != null)
                    {
                        RelicManager.Instance.IncrementDuplicatorCounter();
                    }
                    
                    // Remove source
                    if (InventoryManager.Instance != null)
                    {
                        InventoryManager.Instance.RemoveDiceAt(sourceSlot.slotIndex);
                    }

                    return;
                }
            }
            return;
        }

        // Case 2: Dropped from Board (DiceDrag)
        DiceDrag diceDrag = droppedObj.GetComponent<DiceDrag>();
        if (diceDrag != null && diceDrag.diceScript != null && diceDrag.diceScript.runtimeStats != null)
        {
            // Check if we can merge with current dice in this slot
            if (currentDice != null && currentDice.baseData != null &&
                diceDrag.diceScript.diceData == currentDice.baseData && 
                diceDrag.diceScript.runtimeStats.upgradeLevel == currentDice.upgradeLevel &&
                currentDice.upgradeLevel < currentDice.baseData.maxUpgradeLevel)
            {
                // Merge: Upgrade this inventory slot
                currentDice.upgradeLevel++;
                SetDice(currentDice); // Refresh UI
                
                // 🪞 Process Duplicator counter and spawning for board-to-inventory merge
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ProcessDuplicatorOnMerge(currentDice.baseData, currentDice.upgradeLevel);
                }
                else if (RelicManager.Instance != null)
                {
                    RelicManager.Instance.IncrementDuplicatorCounter();
                }
                
                // Remove dice from board
                DiceSpawner spawner = FindAnyObjectByType<DiceSpawner>();
                if (spawner != null && diceDrag.parentCell != null)
                {
                    spawner.ReleaseCell(diceDrag.parentCell);
                }
                
                // Destroy the board dice
                if (diceDrag.diceScript != null)
                {
                    diceDrag.diceScript.NotifyRemoval(diceDrag.transform.position);
                }
                Destroy(diceDrag.gameObject);
                
                Debug.Log("✅ Merged board dice into inventory!");
                return;
            }
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (currentDice == null) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsCombatActive || GameManager.Instance.IsRewardPhaseActive)) return;

        if (TooltipManager.Instance != null)
            TooltipManager.Instance.HideTooltip();

        if (canvas == null) canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        // Create drag icon
        dragIcon = new GameObject("DragIcon");
        dragIcon.transform.SetParent(canvas.transform, false);
        dragIcon.transform.SetAsLastSibling();
        
        Image img = dragIcon.AddComponent<Image>();
        img.sprite = icon.sprite;
        img.raycastTarget = false;
        
        RectTransform rect = dragIcon.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(100, 100); // Fixed size for now

        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas.transform as RectTransform, Input.mousePosition, canvas.worldCamera, out localPoint);
        dragIcon.transform.localPosition = localPoint;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (dragIcon != null && canvas != null)
        {
            Vector2 localPoint;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas.transform as RectTransform, Input.mousePosition, canvas.worldCamera, out localPoint);
            dragIcon.transform.localPosition = localPoint;
        }

        if (currentDice == null || currentDice.baseData == null || TooltipManager.Instance == null) return;

        // 1. Check if hovering another InventorySlot with matching dice
        foreach (var go in eventData.hovered)
        {
            if (go == null) continue;
            InventorySlot otherSlot = go.GetComponentInParent<InventorySlot>();
            if (otherSlot != null && otherSlot != this && otherSlot.currentDice != null)
            {
                if (otherSlot.currentDice.baseData == currentDice.baseData &&
                    otherSlot.currentDice.upgradeLevel == currentDice.upgradeLevel &&
                    otherSlot.currentDice.upgradeLevel < currentDice.baseData.maxUpgradeLevel)
                {
                    TooltipManager.Instance.ShowUpgradePreview(
                        otherSlot.currentDice.baseData,
                        otherSlot.currentDice.upgradeLevel,
                        otherSlot.currentDice,
                        null,
                        otherSlot.transform.position
                    );
                    return;
                }
            }
        }

        // 2. Check if hovering a matching Dice on the board
        if (Camera.main != null)
        {
            Vector3 worldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            worldPos.z = 0f;
            Collider2D hit = Physics2D.OverlapPoint(worldPos);
            if (hit != null && hit.CompareTag("Dice"))
            {
                Dice boardDice = hit.GetComponent<Dice>();
                if (boardDice != null && boardDice.diceData == currentDice.baseData &&
                    boardDice.runtimeStats != null &&
                    boardDice.runtimeStats.upgradeLevel == currentDice.upgradeLevel &&
                    boardDice.runtimeStats.upgradeLevel < currentDice.baseData.maxUpgradeLevel)
                {
                    TooltipManager.Instance.ShowUpgradePreview(
                        boardDice.diceData,
                        boardDice.runtimeStats.upgradeLevel,
                        boardDice.runtimeStats,
                        boardDice,
                        boardDice.transform.position
                    );
                    return;
                }
            }
        }

        TooltipManager.Instance.HideTooltip();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (dragIcon != null)
        {
            Destroy(dragIcon);
            dragIcon = null;
        }

        if (TooltipManager.Instance != null)
            TooltipManager.Instance.HideTooltip();

        if (currentDice == null) return;

        // 🛑 Restrict placement during combat or reward phase
        if (GameManager.Instance != null && (GameManager.Instance.IsCombatActive || GameManager.Instance.IsRewardPhaseActive))
        {
            return;
        }

        // 🗑️ Check if dropped on Trash Zone
        if (eventData.hovered.Exists(g => g != null && g.GetComponentInParent<TrashUI>() != null))
        {
            // Sell the dice for its actual cost
            if (PlayerCurrency.Instance != null && currentDice != null && currentDice.baseData != null)
            {
                int sellValue = currentDice.baseData.cost;
                PlayerCurrency.Instance.AddGold(sellValue);
                Debug.Log($"💰 Sold {currentDice.baseData.diceName} for {sellValue} gold!");
            }
            
            if (InventoryManager.Instance != null)
                InventoryManager.Instance.RemoveDiceAt(slotIndex);
            return;
        }

        // Check if dropped on SkillTreeNodeUI
        var nodeTarget = eventData.hovered.Find(g => g != null && g.GetComponentInParent<SkillTreeNodeUI>() != null)?.GetComponentInParent<SkillTreeNodeUI>();
        if (nodeTarget != null && currentDice.isSkillDice)
        {
            nodeTarget.OnDrop(eventData);
            return;
        }

        // SkillDice cannot be placed on the combat board or sold to trash
        if (currentDice.isSkillDice)
        {
            return;
        }

        // Check if dropped on world (not hovering over another InventorySlot)
        if (!eventData.hovered.Exists(g => g != null && g.GetComponentInParent<InventorySlot>() != null))
        {
            if (Camera.main == null) return;
            Vector3 worldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            worldPos.z = 0;

            DiceSpawner spawner = FindAnyObjectByType<DiceSpawner>();
            if (spawner != null)
            {
                Transform targetCell = null;

                // Use Physics2D to find the cell or dice at the drop position
                Collider2D hit = Physics2D.OverlapPoint(worldPos);
                if (hit != null)
                {
                    if (hit.CompareTag("Dice"))
                    {
                        DiceDrag dd = hit.GetComponent<DiceDrag>();
                        targetCell = dd != null && dd.parentCell != null ? dd.parentCell : hit.transform.parent;
                    }
                    else
                    {
                        targetCell = spawner.GetNearestCell(worldPos, 1.0f);
                    }
                }

                if (targetCell == null)
                {
                    targetCell = spawner.GetNearestCell(worldPos, 1.0f);
                }

                if (targetCell != null)
                {
                    if (!spawner.IsCellOccupied(targetCell))
                    {
                        Dice newDice = spawner.SpawnDiceAt(currentDice.baseData, targetCell);
                        if (newDice != null)
                        {
                            newDice.runtimeStats = currentDice; // Transfer stats (level, etc.)
                            newDice.UpdateVisuals();

                            // Notify neighbors so adjacency buffs (like Anemo) apply to the transferred runtimeStats
                            foreach (var neighbor in newDice.GetNeighbors())
                            {
                                neighbor.diceData?.passive?.OnNeighborSpawn(neighbor, newDice);
                                newDice.diceData?.passive?.OnNeighborSpawn(newDice, neighbor);
                            }
                        }
                        
                        if (InventoryManager.Instance != null)
                            InventoryManager.Instance.RemoveDiceAt(slotIndex);
                    }
                    else
                    {
                        // 🧬 Merge Logic (Inventory onto Board)
                        Dice diceOnBoard = targetCell.GetComponentInChildren<Dice>();
                        if (diceOnBoard == null && hit != null && hit.CompareTag("Dice"))
                        {
                            diceOnBoard = hit.GetComponent<Dice>();
                        }

                        if (diceOnBoard != null && diceOnBoard.diceData != null && diceOnBoard.runtimeStats != null)
                        {
                            // Check if mergeable: Same Data, Same Level, and below Max Level
                            if (diceOnBoard.diceData == currentDice.baseData &&
                                diceOnBoard.runtimeStats.upgradeLevel == currentDice.upgradeLevel &&
                                diceOnBoard.runtimeStats.upgradeLevel < diceOnBoard.diceData.maxUpgradeLevel)
                            {
                                // Perform Merge
                                diceOnBoard.runtimeStats.upgradeLevel++;
                                diceOnBoard.UpdateVisuals();
                                diceOnBoard.PlayUpgradeCelebration();

                                // Re-apply any neighbor buffs (e.g. Anemo) to the newly scaled level stats
                                foreach (var neighbor in diceOnBoard.GetNeighbors())
                                {
                                    neighbor.diceData?.passive?.OnNeighborSpawn(neighbor, diceOnBoard);
                                }

                                // RaiseDiceMerged handles VFX, passive triggers, and Duplicator counter + spawning
                                GameEvents.RaiseDiceMerged(null, diceOnBoard);

                                // Remove from Inventory
                                if (InventoryManager.Instance != null)
                                    InventoryManager.Instance.RemoveDiceAt(slotIndex);

                                Debug.Log("✅ Merged from Inventory onto Board!");
                            }
                        }
                    }
                }
            }
        }
    }
}
