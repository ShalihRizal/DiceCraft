using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MapUI : MonoBehaviour
{
    public GameObject nodePrefab;
    public Transform contentContainer;
    public ScrollRect scrollRect;
    
    // For drawing lines
    public GameObject linePrefab; // Simple UI Image stretched
    public Transform lineContainer;
    public Vector2 lineOffset; // Manual offset adjustment
    public Vector2 contentOffset; // Manual content position adjustment
    
    [Header("Highlighting")]
    public Color pathHighlightColor = new Color(1f, 0.85f, 0.2f, 1f);
    public Color defaultLineColor = new Color(0.85f, 0.9f, 1f, 0.7f);
    public Color dimmedLineColor = new Color(0.7f, 0.78f, 0.9f, 0.25f);

    private List<MapNodeUI> nodeUIs = new List<MapNodeUI>();
    private Dictionary<(MapNode, MapNode), Image> lineImages = new Dictionary<(MapNode, MapNode), Image>();
    
    public static MapUI Instance { get; private set; }
    public bool IsOpen => gameObject.activeInHierarchy && canvasGroup != null && canvasGroup.alpha > 0.05f;

    private CanvasGroup canvasGroup;
    private bool isPeeking = false;
    private TextMeshProUGUI headerText;

    private float lastSpacingX;
    private float lastSpacingY;
    private const float HorizontalPadding = 220f;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        ApplyBackgroundStyle();
    }

    private void Start()
    {
        if (MapManager.Instance != null && MapManager.Instance.currentMap != null && nodeUIs.Count == 0)
        {
            ValidateContainers();
            ConfigureContentLayout();
            DrawMap();
        }
    }

    private void Update()
    {
#if UNITY_EDITOR
        // Runtime Config Update Check (Editor tuning only)
        if (MapManager.Instance != null && MapManager.Instance.mapConfig != null)
        {
            var config = MapManager.Instance.mapConfig;
            if (Mathf.Abs(config.nodeSpacingX - lastSpacingX) > 0.01f || Mathf.Abs(config.nodeSpacingY - lastSpacingY) > 0.01f)
            {
                lastSpacingX = config.nodeSpacingX;
                lastSpacingY = config.nodeSpacingY;
                RefreshGridPositions();
            }
        }
#endif

        if (GameManager.Instance == null) return;

        if (GameManager.Instance.IsMapActive)
        {
            // Toggle with RMB only if we already selected a node
            if (MapManager.Instance != null && MapManager.Instance.currentNode != null && Input.GetMouseButtonDown(1))
            {
                if (canvasGroup.alpha > 0.5f) Hide();
                else Show();
            }
        }
        else
        {
            // Priority: Clean up peeking if it was active
            if (isPeeking)
            {
                if (Input.GetMouseButtonUp(1))
                {
                    isPeeking = false;
                    Hide();
                }
                return; // Consume input while peeking
            }

            // Blockers:
            if (GameManager.Instance.IsRewardPhaseActive) return;
            if (RewardManager.Instance != null && RewardManager.Instance.rewardUI != null && RewardManager.Instance.rewardUI.HasPendingRewards) return;

            // Peek with RMB
            if (Input.GetMouseButtonDown(1))
            {
                isPeeking = true;
                Show();
                SetInteractive(false);
            }
        }
    }
    
    public void SetInteractive(bool interactive)
    {
        if (canvasGroup != null)
        {
            canvasGroup.interactable = interactive;
            canvasGroup.blocksRaycasts = interactive;
        }
    }

    private void OnEnable()
    {
        GameEvents.OnMapGenerated += OnMapGenerated;
    }

    private void OnDisable()
    {
        GameEvents.OnMapGenerated -= OnMapGenerated;
    }

    private void OnMapGenerated()
    {
        ValidateContainers();
        ConfigureContentLayout();
        ClearMap();
        DrawMap();
    }

    private void ApplyBackgroundStyle()
    {
        Image bg = GetComponent<Image>();
        if (bg == null)
        {
            bg = gameObject.AddComponent<Image>();
        }
        bg.sprite = null;
        bg.color = new Color(0.04f, 0.07f, 0.12f, 0.98f); // Rich dark slate background
        bg.raycastTarget = true;

        if (scrollRect == null)
        {
            scrollRect = GetComponentInChildren<ScrollRect>(true);
        }

        if (scrollRect != null)
        {
            Image scrollBg = scrollRect.GetComponent<Image>();
            if (scrollBg != null)
            {
                scrollBg.color = Color.clear;
            }

            if (scrollRect.viewport != null)
            {
                Image vpImg = scrollRect.viewport.GetComponent<Image>();
                if (vpImg != null)
                {
                    vpImg.color = Color.clear;
                }
                Mask oldMask = scrollRect.viewport.GetComponent<Mask>();
                if (oldMask != null)
                {
                    oldMask.enabled = false;
                    Destroy(oldMask);
                    if (scrollRect.viewport.GetComponent<RectMask2D>() == null)
                    {
                        scrollRect.viewport.gameObject.AddComponent<RectMask2D>();
                    }
                }
            }
        }
    }

    private void EnsureHeader()
    {
        if (headerText != null)
        {
            UpdateHeaderText();
            return;
        }

        Transform existing = transform.Find("MapHeaderText");
        if (existing != null)
        {
            headerText = existing.GetComponent<TextMeshProUGUI>();
        }
        else
        {
            GameObject headerObj = new GameObject("MapHeaderText");
            headerObj.transform.SetParent(transform, false);
            RectTransform rt = headerObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -25f);
            rt.sizeDelta = new Vector2(0f, 60f);

            headerText = headerObj.AddComponent<TextMeshProUGUI>();
            headerText.alignment = TextAlignmentOptions.Center;
            headerText.fontSize = 32f;
            headerText.fontStyle = FontStyles.Bold;
            headerText.color = new Color(0.95f, 0.9f, 0.7f, 1f);
            headerText.raycastTarget = false;
        }

        UpdateHeaderText();
    }

    private void UpdateHeaderText()
    {
        if (headerText == null) return;
        int plane = MapManager.Instance != null ? MapManager.Instance.currentPlane : 1;
        string subtitle = isPeeking ? " (Peeking - Release Right-Click to Close)" : " - Select an Available Highlighted Node";
        headerText.text = $"PLANE {plane} MAP{subtitle}";
        headerText.transform.SetAsLastSibling();
    }

    private void ValidateContainers()
    {
        if (contentContainer == null)
        {
            GameObject content = new GameObject("Content");
            content.transform.SetParent(transform, false);
            content.AddComponent<RectTransform>();
            contentContainer = content.transform;
        }
        
        lineContainer = contentContainer;
    }

    private void ConfigureContentLayout()
    {
        RectTransform rect = GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        if (contentContainer == null || MapManager.Instance == null) return;

        RectTransform contentRect = contentContainer.GetComponent<RectTransform>();
        if (contentRect != null)
        {
            contentRect.anchorMin = new Vector2(0f, 0.5f); // Middle Left
            contentRect.anchorMax = new Vector2(0f, 0.5f);
            contentRect.pivot = new Vector2(0f, 0.5f);
            contentRect.anchoredPosition = contentOffset;
            
            float width = 1200f;
            float height = 800f;
            var currentMap = MapManager.Instance.currentMap;
            var config = MapManager.Instance.mapConfig;
            if (currentMap != null && currentMap.Count > 0 && config != null)
            {
                float spacingX = Mathf.Max(config.nodeSpacingX, 160f);
                float spacingY = Mathf.Max(config.nodeSpacingY, 130f);
                width = ((currentMap.Count - 1) * spacingX) + (HorizontalPadding * 2f);
                int maxNodes = 0;
                foreach (var layer in currentMap) maxNodes = Mathf.Max(maxNodes, layer.Count);
                height = Mathf.Max(600f, (maxNodes + 1) * spacingY + 200f);
            }
            contentRect.sizeDelta = new Vector2(width, height);
        }

        if (scrollRect != null && contentRect != null)
        {
            scrollRect.horizontal = true;
            scrollRect.vertical = false;
            scrollRect.content = contentRect;
        }
    }

    private Vector2 GetNodeAnchoredPosition(MapNode node)
    {
        return new Vector2(node.position.x + HorizontalPadding, node.position.y);
    }

    private void ClearMap()
    {
        if (contentContainer != null)
        {
            for (int i = contentContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(contentContainer.GetChild(i).gameObject);
            }
        }
        nodeUIs.Clear();
        lineImages.Clear();
    }

    private void DrawMap()
    {
        if (MapManager.Instance == null || MapManager.Instance.currentMap == null) return;
        var map = MapManager.Instance.currentMap;
        var config = MapManager.Instance.mapConfig;
        if (config == null) return;
        
        lineImages.Clear();
        
        // Load Hex Sprite
        Sprite hexSprite = Resources.Load<Sprite>("HexNode"); 
        float spacingY = Mathf.Max(config.nodeSpacingY, 130f);
        float nodeSize = Mathf.Clamp(spacingY * 0.68f, 80f, 120f);

        // 1. Spawn Nodes
        foreach (var layer in map)
        {
            foreach (var node in layer)
            {
                if (nodePrefab != null)
                {
                    GameObject obj = Instantiate(nodePrefab, contentContainer);
                    
                    RectTransform rect = obj.GetComponent<RectTransform>();
                    if (rect != null)
                    {
                        rect.anchorMin = new Vector2(0f, 0.5f);
                        rect.anchorMax = new Vector2(0f, 0.5f);
                        rect.pivot = new Vector2(0.5f, 0.5f);
                        rect.localScale = Vector3.one;
                        rect.sizeDelta = new Vector2(nodeSize, nodeSize);
                        rect.anchoredPosition = GetNodeAnchoredPosition(node);
                    }
                    
                    MapNodeUI ui = obj.GetComponent<MapNodeUI>();
                    if (ui != null)
                    {
                        ui.Setup(node, this);
                        nodeUIs.Add(ui);
                        
                        // Set Hex Background
                        if (hexSprite != null && ui.hexImage != null)
                        {
                            ui.hexImage.sprite = hexSprite;
                        }
                        
                        // Set Type Icon
                        Sprite iconSprite = null;
                        if (config.nodeIcons != null)
                        {
                            var iconData = config.nodeIcons.Find(x => x.type == node.nodeType);
                            iconSprite = iconData.icon;
                        }
                        ui.SetIcon(iconSprite);
                    }
                }
            }
        }

        // 2. Draw Connection Lines for the entire map
        RedrawLines();
        
        // Scroll to start (Left)
        if (scrollRect != null) scrollRect.horizontalNormalizedPosition = 0f;
    }

    public void RedrawLines()
    {
        // Clear existing lines
        foreach (var img in lineImages.Values)
        {
            if (img != null) Destroy(img.gameObject);
        }
        lineImages.Clear();

        if (MapManager.Instance == null || MapManager.Instance.currentMap == null) return;
        var map = MapManager.Instance.currentMap;
        if (linePrefab == null) return;

        foreach (var layer in map)
        {
            foreach (var node in layer)
            {
                if (node.outgoingConnections == null) continue;

                foreach (var connection in node.outgoingConnections)
                {
                    if (connection.targetLayer >= 0 && connection.targetLayer < map.Count)
                    {
                        var targetLayer = map[connection.targetLayer];
                        if (connection.targetIndex >= 0 && connection.targetIndex < targetLayer.Count)
                        {
                            MapNode target = targetLayer[connection.targetIndex];
                            
                            bool isCompletedPath = node.isCompleted && (target.isCompleted || target == MapManager.Instance.currentNode);
                            bool isAvailableNextStep = (node == MapManager.Instance.currentNode) && target.isAvailable && !target.isLocked;

                            DrawLine(node, target, isCompletedPath, isAvailableNextStep);
                        }
                    }
                }
            }
        }
    }

    private void DrawLine(MapNode startNode, MapNode endNode, bool isCompletedPath, bool isAvailableNextStep)
    {
        Vector2 start = GetNodeAnchoredPosition(startNode);
        Vector2 end = GetNodeAnchoredPosition(endNode);

        GameObject lineObj = Instantiate(linePrefab, contentContainer);
        lineObj.transform.SetAsFirstSibling(); // Send behind nodes
        
        RectTransform rect = lineObj.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localScale = Vector3.one;
            
            Vector2 dir = (end - start).normalized;
            float distance = Vector2.Distance(start, end);
            
            rect.anchoredPosition = (start + lineOffset) + dir * (distance * 0.5f);
            float thickness = isCompletedPath ? 6f : (isAvailableNextStep ? 5f : 3.5f);
            rect.sizeDelta = new Vector2(distance, thickness);
            
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            rect.localRotation = Quaternion.Euler(0, 0, angle);
        }
        
        Image img = lineObj.GetComponent<Image>();
        if (img != null)
        {
            img.raycastTarget = false;
            if (isCompletedPath)
                img.color = pathHighlightColor;
            else if (isAvailableNextStep)
                img.color = defaultLineColor;
            else
                img.color = dimmedLineColor;
            
            lineImages[(startNode, endNode)] = img;
        }
    }
    
    public void OnNodeClicked(MapNode node)
    {
        if (MapManager.Instance != null)
        {
            MapManager.Instance.SelectNode(node);
        }
    }

    public void HighlightPath(MapNode startNode) { }
    public void ResetHighlight() { }

    public void Show()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        TooltipManager.Instance?.HideTooltip();
        
        ApplyBackgroundStyle();
        ValidateContainers();
        ConfigureContentLayout();

        if (nodeUIs.Count == 0 && MapManager.Instance != null && MapManager.Instance.currentMap != null)
        {
            DrawMap();
        }
        else
        {
            RefreshGridPositions();
        }

        EnsureHeader();

        canvasGroup.alpha = 1f;
        SetInteractive(!isPeeking);
        
        foreach (var ui in nodeUIs)
        {
            if (ui != null) ui.UpdateVisuals();
        }
        
        if (scrollRect != null && MapManager.Instance != null && MapManager.Instance.currentNode == null) 
        {
            scrollRect.horizontalNormalizedPosition = 0f;
        }
    }
    
    public void Hide()
    {
        isPeeking = false;
        TooltipManager.Instance?.HideTooltip();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            SetInteractive(false);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private void RefreshGridPositions()
    {
        if (MapManager.Instance == null || MapManager.Instance.currentMap == null || MapManager.Instance.mapConfig == null) return;
        
        if (MapManager.Instance.mapGenerator != null)
        {
            MapManager.Instance.mapGenerator.RecalculatePositions(MapManager.Instance.currentMap);
        }

        ConfigureContentLayout();

        float spacingY = Mathf.Max(MapManager.Instance.mapConfig.nodeSpacingY, 130f);
        float nodeSize = Mathf.Clamp(spacingY * 0.68f, 80f, 120f);
        
        foreach (var ui in nodeUIs)
        {
            if (ui != null && ui.node != null)
            {
                RectTransform rect = ui.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(0f, 0.5f);
                    rect.anchorMax = new Vector2(0f, 0.5f);
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.sizeDelta = new Vector2(nodeSize, nodeSize);
                    rect.anchoredPosition = GetNodeAnchoredPosition(ui.node);
                }
            }
        }
        
        RedrawLines();
    }
}
