using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class RelicListUI : MonoBehaviour
{
    public GameObject relicIconPrefab;
    public Transform container;
    private TextMeshProUGUI relicCounterText;

    private void Start()
    {
        ConfigureLayout();

        // Subscribe to events
        RelicManager.OnRelicAdded += AddRelicIcon;
        RelicManager.OnRelicsReset += ClearRelicIcons;

        ClearRelicIcons();

        // Populate existing relics
        if (RelicManager.Instance != null)
        {
            foreach (var relic in RelicManager.Instance.collectedRelics)
            {
                AddRelicIcon(relic);
            }
        }

        UpdateRelicCounter();
    }

    private void OnDestroy()
    {
        RelicManager.OnRelicAdded -= AddRelicIcon;
        RelicManager.OnRelicsReset -= ClearRelicIcons;
    }

    private void ConfigureLayout()
    {
        RectTransform rootRect = GetComponent<RectTransform>();
        if (rootRect != null)
        {
            rootRect.anchorMin = new Vector2(1f, 1f);
            rootRect.anchorMax = new Vector2(1f, 1f);
            rootRect.pivot = new Vector2(1f, 1f);
            rootRect.anchoredPosition = new Vector2(-24f, -56f);
            rootRect.sizeDelta = new Vector2(220f, 300f);
        }

        Transform counterTr = transform.Find("RelicCounterText");
        if (counterTr != null)
        {
            relicCounterText = counterTr.GetComponent<TextMeshProUGUI>();
            RectTransform counterRect = counterTr.GetComponent<RectTransform>();
            if (counterRect != null)
            {
                counterRect.anchorMin = new Vector2(0f, 1f);
                counterRect.anchorMax = new Vector2(1f, 1f);
                counterRect.pivot = new Vector2(1f, 1f);
                counterRect.anchoredPosition = new Vector2(0f, 0f);
                counterRect.sizeDelta = new Vector2(0f, 28f);
            }
            if (relicCounterText != null)
            {
                relicCounterText.fontSize = 18f;
                relicCounterText.alignment = TextAlignmentOptions.MidlineRight;
                relicCounterText.color = new Color(0.85f, 0.9f, 1f, 0.9f);
            }
        }

        if (container != null)
        {
            RectTransform containerRect = container.GetComponent<RectTransform>();
            if (containerRect != null)
            {
                containerRect.anchorMin = new Vector2(1f, 1f);
                containerRect.anchorMax = new Vector2(1f, 1f);
                containerRect.pivot = new Vector2(1f, 1f);
                containerRect.anchoredPosition = new Vector2(0f, -32f);
                containerRect.sizeDelta = new Vector2(220f, 260f);
            }

            GridLayoutGroup grid = container.GetComponent<GridLayoutGroup>();
            if (grid != null)
            {
                grid.cellSize = new Vector2(64f, 64f);
                grid.spacing = new Vector2(10f, 10f);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 3;
                grid.startCorner = GridLayoutGroup.Corner.UpperRight;
                grid.childAlignment = TextAnchor.UpperRight;
            }
        }
    }

    private void ClearRelicIcons()
    {
        if (container != null)
        {
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Destroy(container.GetChild(i).gameObject);
            }
        }
        UpdateRelicCounter();
    }

    private void AddRelicIcon(RelicData relic)
    {
        if (relic == null || relicIconPrefab == null || container == null) return;

        GameObject iconObj = Instantiate(relicIconPrefab, container);
        RelicIconUI iconUI = iconObj.GetComponent<RelicIconUI>();
        if (iconUI != null)
        {
            iconUI.Setup(relic);
        }
        UpdateRelicCounter();
    }

    private void UpdateRelicCounter()
    {
        if (relicCounterText == null) return;
        int count = RelicManager.Instance != null ? RelicManager.Instance.collectedRelics.Count : 0;
        relicCounterText.text = count > 0 ? $"Relics ({count})" : "";
    }
}
