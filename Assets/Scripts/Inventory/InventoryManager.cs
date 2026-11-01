using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages the player's 4x4 (16-slot) inventory container.
/// Supports addressable slot placement, arbitrary slot-to-slot drag and drop,
/// slot swapping, merge upgrading, and SkillDice stacking.
/// </summary>
public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance;

    public const int DEFAULT_MAX_SLOTS = 16;
    public int maxSlots = DEFAULT_MAX_SLOTS;

    // Fixed-capacity list where empty slots are represented as null
    public List<RuntimeDiceData> inventoryDice = new List<RuntimeDiceData>();

    public InventoryUI inventoryUI;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        EnsureCapacity();
    }

    private void Start()
    {
        EnsureCapacity();
        if (inventoryUI != null)
            inventoryUI.UpdateUI();
    }

    public void EnsureCapacity()
    {
        if (maxSlots < 1) maxSlots = DEFAULT_MAX_SLOTS;
        if (inventoryDice == null) inventoryDice = new List<RuntimeDiceData>(maxSlots);

        while (inventoryDice.Count < maxSlots)
        {
            inventoryDice.Add(null);
        }
        if (inventoryDice.Count > maxSlots)
        {
            inventoryDice.RemoveRange(maxSlots, inventoryDice.Count - maxSlots);
        }
    }

    public RuntimeDiceData GetDiceAt(int index)
    {
        EnsureCapacity();
        if (index >= 0 && index < maxSlots) return inventoryDice[index];
        return null;
    }

    public bool SetDiceAt(int index, RuntimeDiceData dice)
    {
        EnsureCapacity();
        if (index < 0 || index >= maxSlots) return false;

        inventoryDice[index] = dice;
        if (inventoryUI != null) inventoryUI.UpdateUI();
        return true;
    }

    /// <summary>
    /// Moves or swaps contents between two inventory slots.
    /// Supports stacking SkillDice, merging identical dice, placing into empty slots, or swapping occupied slots.
    /// </summary>
    public bool MoveOrSwapSlots(int fromIndex, int toIndex)
    {
        EnsureCapacity();
        if (fromIndex < 0 || fromIndex >= maxSlots || toIndex < 0 || toIndex >= maxSlots) return false;
        if (fromIndex == toIndex) return false;

        var source = inventoryDice[fromIndex];
        var target = inventoryDice[toIndex];
        if (source == null) return false;

        // 1. Stack SkillDice if both slots are SkillDice
        if (source.isSkillDice && target != null && target.isSkillDice)
        {
            target.stackCount += source.stackCount;
            inventoryDice[fromIndex] = null;
            if (inventoryUI != null) inventoryUI.UpdateUI();
            return true;
        }

        // 2. Merge identical dice if valid
        if (target != null && target.baseData != null && source.baseData != null &&
            target.baseData == source.baseData &&
            target.upgradeLevel == source.upgradeLevel &&
            target.upgradeLevel < target.baseData.maxUpgradeLevel)
        {
            target.upgradeLevel++;
            inventoryDice[fromIndex] = null;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ProcessDuplicatorOnMerge(target.baseData, target.upgradeLevel);
            }
            else if (RelicManager.Instance != null)
            {
                RelicManager.Instance.IncrementDuplicatorCounter();
            }

            if (inventoryUI != null) inventoryUI.UpdateUI();
            return true;
        }

        // 3. Move to empty slot or Swap occupied slots
        inventoryDice[toIndex] = source;
        inventoryDice[fromIndex] = target;
        if (inventoryUI != null) inventoryUI.UpdateUI();
        return true;
    }

    public bool AddDice(DiceData diceData)
    {
        if (diceData == null) return false;
        return AddDice(new RuntimeDiceData(diceData));
    }

    public bool AddDice(RuntimeDiceData dice)
    {
        EnsureCapacity();
        if (dice == null) return false;

        int emptyIndex = inventoryDice.FindIndex(d => d == null);
        if (emptyIndex == -1)
        {
            Debug.Log("Inventory Full! All 16 slots are occupied.");
            return false;
        }

        inventoryDice[emptyIndex] = dice;
        if (inventoryUI != null) inventoryUI.UpdateUI();
        return true;
    }

    public bool AddSkillDice(int count = 1)
    {
        if (count <= 0) return false;
        EnsureCapacity();

        // 1. Try to stack into an existing SkillDice slot
        for (int i = 0; i < maxSlots; i++)
        {
            var d = inventoryDice[i];
            if (d != null && d.isSkillDice)
            {
                d.stackCount += count;
                if (inventoryUI != null) inventoryUI.UpdateUI();
                return true;
            }
        }

        // 2. Store into the first empty slot
        int emptyIndex = inventoryDice.FindIndex(d => d == null);
        if (emptyIndex == -1)
        {
            Debug.Log("Inventory Full! Could not store SkillDice.");
            return false;
        }

        inventoryDice[emptyIndex] = RuntimeDiceData.CreateSkillDice(count);
        if (inventoryUI != null) inventoryUI.UpdateUI();
        return true;
    }

    public int GetTotalSkillDice()
    {
        EnsureCapacity();
        int total = 0;
        for (int i = 0; i < maxSlots; i++)
        {
            var d = inventoryDice[i];
            if (d != null && d.isSkillDice)
            {
                total += d.stackCount;
            }
        }
        return total;
    }

    public bool ConsumeSkillDice(int count = 1)
    {
        if (count <= 0) return true;
        EnsureCapacity();

        int needed = count;
        for (int i = maxSlots - 1; i >= 0; i--)
        {
            var d = inventoryDice[i];
            if (d != null && d.isSkillDice)
            {
                if (d.stackCount > needed)
                {
                    d.stackCount -= needed;
                    if (inventoryUI != null) inventoryUI.UpdateUI();
                    return true;
                }
                else
                {
                    needed -= d.stackCount;
                    inventoryDice[i] = null;
                    if (needed <= 0)
                    {
                        if (inventoryUI != null) inventoryUI.UpdateUI();
                        return true;
                    }
                }
            }
        }

        if (inventoryUI != null) inventoryUI.UpdateUI();
        return needed <= 0;
    }

    public void RemoveDice(RuntimeDiceData dice)
    {
        EnsureCapacity();
        int idx = inventoryDice.IndexOf(dice);
        if (idx != -1)
        {
            inventoryDice[idx] = null;
            if (inventoryUI != null) inventoryUI.UpdateUI();
        }
    }

    public void RemoveDiceAt(int index)
    {
        EnsureCapacity();
        if (index >= 0 && index < maxSlots)
        {
            inventoryDice[index] = null;
            if (inventoryUI != null) inventoryUI.UpdateUI();
        }
    }

    public void SetMaxSlots(int newSize)
    {
        if (newSize < 1) return;
        maxSlots = newSize;
        EnsureCapacity();

        if (inventoryUI != null)
            inventoryUI.UpdateUI();

        Debug.Log($"Inventory size updated to {maxSlots}");
    }

    private void OnValidate()
    {
        EnsureCapacity();
        if (inventoryUI != null)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null && inventoryUI != null)
                    inventoryUI.UpdateUI();
            };
#endif
        }
    }
}
