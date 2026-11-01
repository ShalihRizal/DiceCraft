using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the visual layout and slot components of the 4x4 inventory grid.
/// Enforces proper cell sizing and prevents UI clipping.
/// </summary>
public class InventoryUI : MonoBehaviour
{
    public Transform slotsParent;
    public GameObject slotPrefab;

    public List<InventorySlot> slots = new List<InventorySlot>();

    private void Awake()
    {
        ConfigureGridDimensions();
    }

    public void ConfigureGridDimensions()
    {
        // Enforce 340x340 on InventoryPanel to perfectly frame the 4x4 grid
        RectTransform panelRect = GetComponent<RectTransform>();
        if (panelRect != null)
        {
            panelRect.sizeDelta = new Vector2(340f, 340f);
        }

        if (slotsParent != null)
        {
            RectTransform spRect = slotsParent.GetComponent<RectTransform>();
            if (spRect != null)
            {
                spRect.anchorMin = Vector2.zero;
                spRect.anchorMax = Vector2.one;
                spRect.offsetMin = new Vector2(10f, 10f);
                spRect.offsetMax = new Vector2(-10f, -10f);
            }

            GridLayoutGroup grid = slotsParent.GetComponent<GridLayoutGroup>();
            if (grid != null)
            {
                grid.cellSize = new Vector2(68f, 68f);
                grid.spacing = new Vector2(8f, 8f);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 4;
                grid.childAlignment = TextAnchor.MiddleCenter;
            }
        }
    }

    public void UpdateUI()
    {
        InventoryManager manager = InventoryManager.Instance;
        if (manager == null)
        {
            manager = FindAnyObjectByType<InventoryManager>();
        }

        if (manager == null || slotsParent == null || slotPrefab == null) return;
        manager.EnsureCapacity();

        ConfigureGridDimensions();

        // If slot count doesn't match, rebuild children
        if (slots.Count != manager.maxSlots || slotsParent.childCount != manager.maxSlots)
        {
            int childCount = slotsParent.childCount;
            for (int i = childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying)
                {
                    Destroy(slotsParent.GetChild(i).gameObject);
                }
#if UNITY_EDITOR
                else
                {
                    DestroyImmediate(slotsParent.GetChild(i).gameObject);
                }
#endif
            }
            slots.Clear();

            for (int i = 0; i < manager.maxSlots; i++)
            {
                GameObject slotObj = null;
                if (Application.isPlaying)
                {
                    slotObj = Instantiate(slotPrefab, slotsParent);
                }
#if UNITY_EDITOR
                else
                {
                    slotObj = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(slotPrefab, slotsParent);
                }
#endif
                if (slotObj == null) continue;

                InventorySlot slot = slotObj.GetComponent<InventorySlot>();
                if (slot == null) continue;

                slot.slotIndex = i;
                slots.Add(slot);
            }
        }

        // Update each slot state
        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot == null) continue;

            slot.slotIndex = i;
            var dice = manager.GetDiceAt(i);
            if (dice != null)
            {
                slot.SetDice(dice);
            }
            else
            {
                slot.ClearSlot();
            }
        }
    }
}
