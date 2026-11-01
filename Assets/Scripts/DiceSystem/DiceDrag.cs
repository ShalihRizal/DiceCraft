using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class DiceDrag : MonoBehaviour
{
    private static readonly Collider2D[] s_DragHits = new Collider2D[16];

    private Vector3 offset;
    private Vector3 originalPosition;
    private bool isDragging = false;
    private bool isOverTrashZone = false;
    public Transform parentCell; // Made public for InventorySlot access
    public SpriteRenderer spriteRenderer;
    private Color originalColor;
    private DiceDrag currentHighlightedDice;
    private int originalSortingOrder;
    public Vector3 originalScale;

    public Dice diceScript; // Made public for InventorySlot access

    public GameObject dropEffectPrefab;
    public GameObject mergeEffectPrefab;

    private GameObject activeDragAura;
    private Vector3 lastSparkPos;
    private Vector3 lastFramePos;

    void Start()
    {
        originalPosition = transform.position;
        spriteRenderer = GetComponent<SpriteRenderer>();
        diceScript = GetComponent<Dice>();
        originalScale = transform.localScale;

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
            originalSortingOrder = spriteRenderer.sortingOrder;
        }
    }

    public void SetParentCell(Transform cell)
    {
        parentCell = cell;
    }

    void OnMouseDown()
    {
        if (GameManager.Instance != null && (GameManager.Instance.IsCombatActive || GameManager.Instance.IsRewardPhaseActive || GameManager.Instance.IsMapActive)) return;

        DOTween.Kill(transform);
        offset = transform.position - GetMouseWorldPosition();
        isDragging = true;
        lastSparkPos = transform.position;
        lastFramePos = transform.position;

        if (spriteRenderer != null) spriteRenderer.sortingOrder = 25;
        transform.DOScale(originalScale * 1.12f, 0.14f).SetEase(Ease.OutBack).SetLink(gameObject);

        if (diceScript != null)
        {
            AudioManager.Play(SFXType.DiceDrag, 0.04f);
            diceScript.PlayVFX(VFXType.Drag);
            if (DiceVFXManager.Instance != null)
            {
                if (activeDragAura != null) Destroy(activeDragAura);
                activeDragAura = DiceVFXManager.Instance.CreateDragAura(diceScript);
            }
        }
    }

    void OnMouseDrag()
    {
        if (!isDragging) return;

        Vector3 targetPos = GetMouseWorldPosition() + offset;
        transform.position = Vector3.Lerp(transform.position, targetPos, Mathf.Clamp01(Time.deltaTime * 28f));

        // Smooth velocity-based tilt while dragging
        float vx = (transform.position.x - lastFramePos.x) / Mathf.Max(0.001f, Time.deltaTime);
        float targetTilt = Mathf.Clamp(-vx * 2.2f, -16f, 16f);
        transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.Euler(0f, 0f, targetTilt), Time.deltaTime * 16f);
        lastFramePos = transform.position;

        // Emit drag trail sparkles along path
        if (DiceVFXManager.Instance != null && diceScript != null && Vector3.Distance(transform.position, lastSparkPos) > 0.28f)
        {
            lastSparkPos = transform.position;
            DiceVFXManager.Instance.EmitDragTrailSpark(transform.position, diceScript.diceData);
        }

        // Check if hovering over an InventorySlot with a matching mergeable dice
        if (CheckInventoryHoverMergePreview())
        {
            ClearHighlight(false);
            return;
        }

        // Highlight nearby swappable / mergeable board dice
        int hitCount = Physics2D.OverlapCircle(transform.position, 0.45f, ContactFilter2D.noFilter, s_DragHits);
        DiceDrag nearestDice = null;
        float bestDist = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hit = s_DragHits[i];
            if (hit == null) continue;
            if (hit.CompareTag("Dice") && hit.gameObject != this.gameObject)
            {
                DiceDrag dd = hit.GetComponent<DiceDrag>();
                if (dd != null)
                {
                    float d = Vector3.Distance(transform.position, dd.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        nearestDice = dd;
                    }
                }
            }
        }

        if (nearestDice != null)
        {
            if (nearestDice != currentHighlightedDice)
            {
                ClearHighlight(false);
                HighlightDice(nearestDice);
            }
            UpdateDragHoverTooltip(nearestDice);
        }
        else if (currentHighlightedDice != null)
        {
            ClearHighlight(true);
        }
    }

    private bool CheckInventoryHoverMergePreview()
    {
        if (UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            return false;

        UnityEngine.EventSystems.PointerEventData pointerData = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
        {
            position = Input.mousePosition
        };
        List<UnityEngine.EventSystems.RaycastResult> results = new List<UnityEngine.EventSystems.RaycastResult>();
        UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointerData, results);

        foreach (var r in results)
        {
            if (r.gameObject == null) continue;
            InventorySlot slot = r.gameObject.GetComponentInParent<InventorySlot>();
            if (slot != null && slot.currentDice != null && slot.currentDice.baseData != null &&
                diceScript != null && diceScript.runtimeStats != null)
            {
                if (slot.currentDice.baseData == diceScript.diceData &&
                    slot.currentDice.upgradeLevel == diceScript.runtimeStats.upgradeLevel &&
                    slot.currentDice.upgradeLevel < slot.currentDice.baseData.maxUpgradeLevel)
                {
                    if (TooltipManager.Instance != null)
                    {
                        TooltipManager.Instance.ShowUpgradePreview(
                            slot.currentDice.baseData,
                            slot.currentDice.upgradeLevel,
                            slot.currentDice,
                            null,
                            slot.transform.position
                        );
                    }
                    return true;
                }
            }
        }
        return false;
    }

    private void UpdateDragHoverTooltip(DiceDrag targetDrag)
    {
        if (targetDrag == null || targetDrag.diceScript == null || diceScript == null || TooltipManager.Instance == null)
            return;

        Dice myDice = diceScript;
        Dice otherDice = targetDrag.diceScript;
        int myLevel = myDice.runtimeStats?.upgradeLevel ?? 0;
        int otherLevel = otherDice.runtimeStats?.upgradeLevel ?? 0;
        int otherMax = otherDice.diceData?.maxUpgradeLevel ?? int.MaxValue;

        // 1. Same dice & same level -> Show Upgrade Comparison Preview!
        if (myDice.diceData != null && myDice.diceData == otherDice.diceData &&
            myLevel == otherLevel && otherLevel < otherMax)
        {
            TooltipManager.Instance.ShowUpgradePreview(
                otherDice.diceData,
                otherLevel,
                otherDice.runtimeStats,
                otherDice,
                otherDice.transform.position
            );
            return;
        }

        // 2. Joker swap preview
        bool myIsJoker = myDice.diceData?.passive is JokerPassive;
        bool otherIsJoker = otherDice.diceData?.passive is JokerPassive;
        if (myIsJoker && !otherIsJoker)
        {
            TooltipManager.Instance.ShowJokerSwapPreview(otherDice, otherDice.transform.position);
        }
        else if (otherIsJoker && !myIsJoker)
        {
            TooltipManager.Instance.ShowJokerSwapPreview(myDice, otherDice.transform.position);
        }
        else
        {
            TooltipManager.Instance.HideTooltip();
        }
    }

    void HighlightDice(DiceDrag dice)
    {
        currentHighlightedDice = dice;
        bool canMerge = diceScript != null && dice.diceScript != null &&
                        diceScript.diceData == dice.diceScript.diceData &&
                        (diceScript.runtimeStats?.upgradeLevel ?? 0) == (dice.diceScript.runtimeStats?.upgradeLevel ?? 0) &&
                        (dice.diceScript.runtimeStats?.upgradeLevel ?? 0) < (dice.diceScript.diceData?.maxUpgradeLevel ?? 6);

        float scaleFactor = canMerge ? 1.22f : 1.14f;
        dice.transform.DOScale(dice.originalScale * scaleFactor, 0.15f).SetEase(Ease.OutBack).SetLink(dice.gameObject);
        if (canMerge && dice.spriteRenderer != null)
        {
            dice.spriteRenderer.DOColor(new Color(1f, 0.95f, 0.65f, 1f), 0.15f).SetLink(dice.gameObject);
        }
    }

    void ClearHighlight(bool hideTooltip = true)
    {
        if (currentHighlightedDice != null)
        {
            currentHighlightedDice.transform.DOScale(currentHighlightedDice.originalScale, 0.15f).SetEase(Ease.OutBack).SetLink(currentHighlightedDice.gameObject);
            if (currentHighlightedDice.spriteRenderer != null)
            {
                currentHighlightedDice.spriteRenderer.DOColor(currentHighlightedDice.originalColor, 0.15f).SetLink(currentHighlightedDice.gameObject);
            }
        }
        currentHighlightedDice = null;

        if (hideTooltip && TooltipManager.Instance != null)
        {
            TooltipManager.Instance.HideTooltip();
        }
    }

    void OnMouseUp()
    {
        if (!isDragging) return;

        if (activeDragAura != null)
        {
            Destroy(activeDragAura);
            activeDragAura = null;
        }

        ClearHighlight(true);
        isDragging = false;
        transform.localRotation = Quaternion.identity;
        if (spriteRenderer != null) spriteRenderer.sortingOrder = originalSortingOrder;

        DiceSpawner spawner = FindAnyObjectByType<DiceSpawner>();

        if (isOverTrashZone)
        {
            SellDice(spawner);
            return;
        }

        // Handle dropping into Inventory or Trash UI
        if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
        {
            UnityEngine.EventSystems.PointerEventData pointerData = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
            {
                position = Input.mousePosition
            };
            List<UnityEngine.EventSystems.RaycastResult> results = new List<UnityEngine.EventSystems.RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointerData, results);

            InventorySlot hoveredSlot = null;
            bool isOverInventoryUI = false;

            foreach (var result in results)
            {
                if (result.gameObject == null) continue;

                if (result.gameObject.GetComponentInParent<TrashUI>() != null)
                {
                    SellDice(spawner);
                    return;
                }

                InventorySlot slot = result.gameObject.GetComponentInParent<InventorySlot>();
                if (slot != null && hoveredSlot == null)
                {
                    hoveredSlot = slot;
                }

                if (slot != null || result.gameObject.GetComponentInParent<InventoryUI>() != null || result.gameObject.name.Contains("Inventory"))
                {
                    isOverInventoryUI = true;
                }
            }

            // 1. Check if dropped directly on an InventorySlot with a matching dice to MERGE (Board -> Inventory Merge)
            if (hoveredSlot != null && hoveredSlot.currentDice != null && hoveredSlot.currentDice.baseData != null &&
                diceScript != null && diceScript.runtimeStats != null)
            {
                if (hoveredSlot.currentDice.baseData == diceScript.diceData &&
                    hoveredSlot.currentDice.upgradeLevel == diceScript.runtimeStats.upgradeLevel &&
                    hoveredSlot.currentDice.upgradeLevel < hoveredSlot.currentDice.baseData.maxUpgradeLevel)
                {
                    hoveredSlot.currentDice.upgradeLevel++;
                    hoveredSlot.SetDice(hoveredSlot.currentDice);

                    if (DiceVFXManager.Instance != null)
                    {
                        DiceVFXManager.Instance.PlayUpgradeVFX(transform.position, hoveredSlot.currentDice.baseData, hoveredSlot.currentDice.upgradeLevel);
                    }

                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.ProcessDuplicatorOnMerge(hoveredSlot.currentDice.baseData, hoveredSlot.currentDice.upgradeLevel);
                    }
                    else if (RelicManager.Instance != null)
                    {
                        RelicManager.Instance.IncrementDuplicatorCounter();
                    }

                    if (spawner != null && parentCell != null)
                        spawner.ReleaseCell(parentCell);

                    diceScript.NotifyRemoval(originalPosition);
                    DOTween.Kill(transform);
                    Destroy(gameObject);
                    return;
                }
            }

            // 2. Check if dropped directly onto an empty inventory slot
            if (hoveredSlot != null && hoveredSlot.currentDice == null && InventoryManager.Instance != null && diceScript != null)
            {
                if (InventoryManager.Instance.SetDiceAt(hoveredSlot.slotIndex, diceScript.runtimeStats))
                {
                    if (spawner != null && parentCell != null)
                        spawner.ReleaseCell(parentCell);

                    diceScript.NotifyRemoval(originalPosition);
                    DOTween.Kill(transform);
                    Destroy(gameObject);
                    return;
                }
            }

            // 3. Otherwise, if dropped generally over Inventory UI, store in the first available slot
            if (isOverInventoryUI && InventoryManager.Instance != null && diceScript != null)
            {
                if (InventoryManager.Instance.AddDice(diceScript.runtimeStats))
                {
                    if (spawner != null && parentCell != null)
                        spawner.ReleaseCell(parentCell);
                    
                    diceScript.NotifyRemoval(originalPosition);
                    DOTween.Kill(transform);
                    Destroy(gameObject);
                    return;
                }
            }
        }

        float dragDistance = Vector3.Distance(originalPosition, transform.position);
        bool wasActuallyDragged = dragDistance > 0.2f;

        if (wasActuallyDragged)
        {
            int dropHitCount = Physics2D.OverlapCircle(transform.position, 0.45f, ContactFilter2D.noFilter, s_DragHits);
            bool mergeOrSwapOccurred = false;

            for (int i = 0; i < dropHitCount; i++)
            {
                Collider2D hit = s_DragHits[i];
                if (hit == null) continue;
                if (hit.CompareTag("Dice") && hit.gameObject != this.gameObject)
                {
                    DiceDrag otherDice = hit.GetComponent<DiceDrag>();
                    if (otherDice != null && otherDice != this)
                    {
                        int myLevel = diceScript?.runtimeStats?.upgradeLevel ?? 0;
                        int otherLevel = otherDice.diceScript?.runtimeStats?.upgradeLevel ?? 0;
                        int otherMax = otherDice.diceScript?.diceData?.maxUpgradeLevel ?? int.MaxValue;

                        // ✅ Merge if same type & level, and not maxed
                        if (diceScript != null && otherDice.diceScript != null &&
                            diceScript.diceData == otherDice.diceScript.diceData &&
                            myLevel == otherLevel &&
                            otherLevel < otherMax)
                        {
                            otherDice.diceScript.runtimeStats.upgradeLevel++;
                            otherDice.diceScript.UpdateVisuals();
                            otherDice.diceScript.PlayUpgradeCelebration();

                            foreach (var neighbor in otherDice.diceScript.GetNeighbors())
                            {
                                neighbor.diceData?.passive?.OnNeighborSpawn(neighbor, otherDice.diceScript);
                            }

                            GameEvents.RaiseDiceMerged(diceScript, otherDice.diceScript);

                            if (spawner != null && parentCell != null)
                                spawner.ReleaseCell(parentCell);

                            diceScript.NotifyRemoval(originalPosition);
                            DOTween.Kill(transform);
                            Destroy(gameObject);
                            mergeOrSwapOccurred = true;
                            break;
                        }
                        else if (diceScript != null && otherDice.diceScript != null)
                        {
                            // Smoothly Swap positions
                            Transform otherCell = otherDice.parentCell;
                            Transform thisCell = this.parentCell;

                            Vector3 tempPos = otherDice.originalPosition;
                            Vector3 myOldPos = originalPosition;
                            Vector3 otherOldPos = otherDice.originalPosition;

                            otherDice.SetOriginalPosition(myOldPos);
                            this.SetOriginalPosition(tempPos);

                            otherDice.SetParentCell(thisCell);
                            this.SetParentCell(otherCell);

                            if (spawner != null)
                            {
                                spawner.ReleaseCell(thisCell);
                                spawner.ReleaseCell(otherCell);
                                spawner.OccupyCell(otherCell);
                                spawner.OccupyCell(thisCell);
                            }

                            DOTween.Kill(this.transform);
                            DOTween.Kill(otherDice.transform);

                            // Update positions immediately for adjacency checks, then animate visually
                            this.transform.position = tempPos;
                            otherDice.transform.position = myOldPos;
                            diceScript.OnMove(myOldPos);
                            otherDice.diceScript.OnMove(otherOldPos);

                            otherDice.transform.position = tempPos;
                            this.transform.DOMove(tempPos, 0.16f).SetEase(Ease.OutCubic).SetLink(gameObject);
                            otherDice.transform.DOMove(myOldPos, 0.18f).SetEase(Ease.OutCubic).SetLink(otherDice.gameObject);
                            this.transform.DOScale(originalScale, 0.15f).SetEase(Ease.OutBack).SetLink(gameObject);
                            otherDice.transform.DOScale(otherDice.originalScale, 0.15f).SetEase(Ease.OutBack).SetLink(otherDice.gameObject);

                            AudioManager.Play(SFXType.DiceSwap, 0.03f);
                            diceScript.PlayVFX(VFXType.Drop);

                            DicePassive myPassive = diceScript.diceData?.passive;
                            DicePassive otherPassive = otherDice.diceScript.diceData?.passive;
                            myPassive?.OnSwap(diceScript, otherDice.diceScript);
                            otherPassive?.OnSwap(otherDice.diceScript, diceScript);

                            mergeOrSwapOccurred = true;
                            break;
                        }
                    }
                }
            }

            if (mergeOrSwapOccurred) return;

            // Drop into nearest free cell
            if (spawner != null)
            {
                Transform nearestCell = spawner.GetNearestFreeCell(transform.position);
                if (nearestCell != null && !spawner.IsCellOccupied(nearestCell))
                {
                    spawner.ReleaseCell(parentCell);
                    spawner.OccupyCell(nearestCell);

                    Vector3 oldPos = originalPosition;
                    Vector3 targetCellPos = nearestCell.position;
                    SetOriginalPosition(targetCellPos);
                    SetParentCell(nearestCell);

                    DOTween.Kill(transform);
                    transform.position = targetCellPos;
                    transform.DOScale(originalScale, 0.15f).SetEase(Ease.OutBack).SetLink(gameObject);

                    if (diceScript != null) 
                    {
                        AudioManager.Play(SFXType.DiceDrop, 0.04f);
                        diceScript.PlayVFX(VFXType.Drop);
                        diceScript.OnMove(oldPos);
                    }
                    return;
                }
            }
        }

        // Smoothly snap back if nothing valid happened
        DOTween.Kill(transform);
        transform.DOMove(originalPosition, 0.16f).SetEase(Ease.OutCubic).SetLink(gameObject);
        transform.DOScale(originalScale, 0.15f).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    void OnDestroy()
    {
        if (activeDragAura != null)
        {
            Destroy(activeDragAura);
            activeDragAura = null;
        }
    }

    Vector3 GetMouseWorldPosition()
    {
        if (Camera.main == null) return transform.position;
        Vector3 screenPos = Input.mousePosition;
        screenPos.z = 10f;
        return Camera.main.ScreenToWorldPoint(screenPos);
    }

    public void SetTrashZoneStatus(bool isInside) => isOverTrashZone = isInside;
    public void SetOriginalPosition(Vector3 pos) => originalPosition = pos;

    private void SellDice(DiceSpawner spawner)
    {
        if (spawner != null && parentCell != null)
            spawner.ReleaseCell(parentCell);

        if (diceScript != null && diceScript.diceData != null)
        {
            int refund = diceScript.diceData.cost;
            if (PlayerCurrency.Instance != null)
                PlayerCurrency.Instance.AddGold(refund);

            if (DiceVFXManager.Instance != null)
            {
                DiceVFXManager.Instance.SpawnFloatingTextAt(
                    transform.position + Vector3.up * 0.35f,
                    $"+{refund}g",
                    new Color(1f, 0.85f, 0.2f),
                    30,
                    false
                );
            }

            diceScript.PlayVFX(VFXType.Sold);
        }

        if (diceScript != null) 
        {
            diceScript.NotifyRemoval(originalPosition);
        }
        DOTween.Kill(transform);
        Destroy(gameObject);
    }
}
