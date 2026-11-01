using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Full-screen modal overlay for navigating and allocating nodes in the procedural run skill tree.
/// Renders node hierarchy, prerequisite connector lines, and dynamically tracks SkillDice in inventory.
/// </summary>
public class SkillTreeUI : MonoBehaviour
{
    private static SkillTreeUI _instance;
    public static SkillTreeUI Instance => _instance;

    private GameObject modalRoot;
    private RectTransform treeContainer;
    private TextMeshProUGUI diceCounterText;
    private TextMeshProUGUI hudButtonText;
    private Image hudButtonImage;

    private List<SkillTreeNodeUI> nodeViews = new List<SkillTreeNodeUI>();
    private List<GameObject> connectorLines = new List<GameObject>();

    public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        EnsureSkillTreeHUDButton();
        ProceduralSkillTreeManager.OnSkillTreeChanged += RefreshUI;
        GameEvents.OnPreparationPhaseStarted += EnsureSkillTreeHUDButton;
    }

    private void OnDestroy()
    {
        ProceduralSkillTreeManager.OnSkillTreeChanged -= RefreshUI;
        GameEvents.OnPreparationPhaseStarted -= EnsureSkillTreeHUDButton;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && IsOpen)
        {
            CloseSkillTree();
        }

        UpdateHUDButtonState();
    }

    /// <summary>
    /// Creates or locates the top HUD button to open the Skill Tree modal.
    /// </summary>
    public void EnsureSkillTreeHUDButton()
    {
        Canvas mainCanvas = FindMainCanvas();
        if (mainCanvas == null) return;

        Transform existing = mainCanvas.transform.Find("HUD_SkillTreeButton");
        if (existing != null)
        {
            hudButtonText = existing.GetComponentInChildren<TextMeshProUGUI>();
            hudButtonImage = existing.GetComponent<Image>();
            return;
        }

        // Place to the right of HUD_SpeedButton (approx x = 230f, y = -14f)
        GameObject btnGO = new GameObject("HUD_SkillTreeButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        btnGO.transform.SetParent(mainCanvas.transform, false);

        RectTransform rt = btnGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(228f, -14f);
        rt.sizeDelta = new Vector2(136f, 34f);

        hudButtonImage = btnGO.GetComponent<Image>();
        hudButtonImage.color = new Color(0.16f, 0.22f, 0.36f, 0.95f);

        Outline outline = btnGO.GetComponent<Outline>();
        outline.effectColor = new Color(0.35f, 0.65f, 0.95f, 0.9f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject tGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        tGO.transform.SetParent(btnGO.transform, false);
        RectTransform trt = tGO.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        hudButtonText = tGO.GetComponent<TextMeshProUGUI>();
        hudButtonText.fontSize = 13.5f;
        hudButtonText.fontStyle = FontStyles.Bold;
        hudButtonText.alignment = TextAlignmentOptions.Center;
        hudButtonText.text = "SKILL TREE";

        btnGO.GetComponent<Button>().onClick.AddListener(() =>
        {
            AudioManager.Play(SFXType.ButtonClick);
            ToggleSkillTree();
        });

        UpdateHUDButtonState();
    }

    private void UpdateHUDButtonState()
    {
        if (hudButtonText == null) return;

        int available = InventoryManager.Instance != null ? InventoryManager.Instance.GetTotalSkillDice() : 0;
        if (available > 0)
        {
            hudButtonText.text = $"SKILL TREE <color=#FFD700>[SD: {available}]</color>";
            if (hudButtonImage != null)
                hudButtonImage.color = new Color(0.20f, 0.30f, 0.48f, 0.98f);
        }
        else
        {
            hudButtonText.text = "SKILL TREE";
            if (hudButtonImage != null)
                hudButtonImage.color = new Color(0.14f, 0.18f, 0.28f, 0.92f);
        }
    }

    public void ToggleSkillTree()
    {
        if (IsOpen) CloseSkillTree();
        else OpenSkillTree();
    }

    public void OpenSkillTree()
    {
        Canvas canvas = FindMainCanvas();
        if (canvas == null) return;

        if (modalRoot == null)
        {
            BuildSkillTreeModal(canvas);
        }

        modalRoot.SetActive(true);
        RefreshUI();
    }

    public void CloseSkillTree()
    {
        if (modalRoot != null)
        {
            modalRoot.SetActive(false);
        }
        AudioManager.Play(SFXType.ButtonClick, 0f);
    }

    private void BuildSkillTreeModal(Canvas canvas)
    {
        // 1. Full-screen backdrop
        modalRoot = new GameObject("SkillTreeModal", typeof(RectTransform), typeof(Image));
        modalRoot.transform.SetParent(canvas.transform, false);
        modalRoot.transform.SetAsLastSibling();

        RectTransform rootRect = modalRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        modalRoot.GetComponent<Image>().color = new Color(0.03f, 0.05f, 0.08f, 0.94f);

        // 2. Main Window Panel
        GameObject panel = new GameObject("TreePanel", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(modalRoot.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(880f, 620f);

        panel.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.16f, 0.98f);
        Outline pOutline = panel.GetComponent<Outline>();
        pOutline.effectColor = new Color(0.35f, 0.65f, 0.95f, 0.95f);
        pOutline.effectDistance = new Vector2(3f, -3f);

        // 3. Header & Subtitle
        GameObject headerGO = new GameObject("Header", typeof(RectTransform), typeof(TextMeshProUGUI));
        headerGO.transform.SetParent(panel.transform, false);
        RectTransform hRect = headerGO.GetComponent<RectTransform>();
        hRect.anchorMin = new Vector2(0f, 1f);
        hRect.anchorMax = new Vector2(1f, 1f);
        hRect.pivot = new Vector2(0.5f, 1f);
        hRect.anchoredPosition = new Vector2(0f, -14f);
        hRect.sizeDelta = new Vector2(-60f, 32f);

        TextMeshProUGUI hTmp = headerGO.GetComponent<TextMeshProUGUI>();
        hTmp.text = "PROCEDURAL SKILL TREE";
        hTmp.fontSize = 24f;
        hTmp.fontStyle = FontStyles.Bold;
        hTmp.alignment = TextAlignmentOptions.Center;
        hTmp.color = new Color(0.95f, 0.85f, 0.40f);

        GameObject subGO = new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        subGO.transform.SetParent(panel.transform, false);
        RectTransform sRect = subGO.GetComponent<RectTransform>();
        sRect.anchorMin = new Vector2(0f, 1f);
        sRect.anchorMax = new Vector2(1f, 1f);
        sRect.pivot = new Vector2(0.5f, 1f);
        sRect.anchoredPosition = new Vector2(0f, -48f);
        sRect.sizeDelta = new Vector2(-60f, 22f);

        TextMeshProUGUI sTmp = subGO.GetComponent<TextMeshProUGUI>();
        sTmp.text = "Slot SkillDice into unlocked nodes. The die rolls 1-6, permanently amplifying its power for this run!";
        sTmp.fontSize = 12.5f;
        sTmp.alignment = TextAlignmentOptions.Center;
        sTmp.color = new Color(0.70f, 0.78f, 0.90f);

        // 4. Currency Badge
        GameObject diceBadgeGO = new GameObject("DiceBadge", typeof(RectTransform), typeof(Image), typeof(Outline));
        diceBadgeGO.transform.SetParent(panel.transform, false);
        RectTransform dRect = diceBadgeGO.GetComponent<RectTransform>();
        dRect.anchorMin = new Vector2(0.5f, 1f);
        dRect.anchorMax = new Vector2(0.5f, 1f);
        dRect.pivot = new Vector2(0.5f, 1f);
        dRect.anchoredPosition = new Vector2(0f, -76f);
        dRect.sizeDelta = new Vector2(260f, 30f);

        diceBadgeGO.GetComponent<Image>().color = new Color(0.12f, 0.16f, 0.25f, 0.95f);
        Outline dOutline = diceBadgeGO.GetComponent<Outline>();
        dOutline.effectColor = new Color(1f, 0.85f, 0.25f, 0.85f);
        dOutline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject dtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        dtGO.transform.SetParent(diceBadgeGO.transform, false);
        RectTransform dtRect = dtGO.GetComponent<RectTransform>();
        dtRect.anchorMin = Vector2.zero;
        dtRect.anchorMax = Vector2.one;
        dtRect.offsetMin = Vector2.zero;
        dtRect.offsetMax = Vector2.zero;

        diceCounterText = dtGO.GetComponent<TextMeshProUGUI>();
        diceCounterText.fontSize = 14f;
        diceCounterText.alignment = TextAlignmentOptions.Center;

        // 5. Node Canvas Area
        GameObject canvasArea = new GameObject("NodeCanvas", typeof(RectTransform));
        canvasArea.transform.SetParent(panel.transform, false);
        treeContainer = canvasArea.GetComponent<RectTransform>();
        treeContainer.anchorMin = new Vector2(0f, 0f);
        treeContainer.anchorMax = new Vector2(1f, 1f);
        treeContainer.offsetMin = new Vector2(30f, 50f);
        treeContainer.offsetMax = new Vector2(-30f, -115f);

        // 6. Close Button
        GameObject closeBtn = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        closeBtn.transform.SetParent(panel.transform, false);
        RectTransform cbRect = closeBtn.GetComponent<RectTransform>();
        cbRect.anchorMin = new Vector2(0.5f, 0f);
        cbRect.anchorMax = new Vector2(0.5f, 0f);
        cbRect.pivot = new Vector2(0.5f, 0f);
        cbRect.anchoredPosition = new Vector2(0f, 12f);
        cbRect.sizeDelta = new Vector2(180f, 34f);

        closeBtn.GetComponent<Image>().color = new Color(0.20f, 0.26f, 0.38f, 0.95f);
        Outline cOutline = closeBtn.GetComponent<Outline>();
        cOutline.effectColor = new Color(0.70f, 0.75f, 0.85f, 0.8f);
        cOutline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject cbtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        cbtGO.transform.SetParent(closeBtn.transform, false);
        RectTransform cbtRect = cbtGO.GetComponent<RectTransform>();
        cbtRect.anchorMin = Vector2.zero;
        cbtRect.anchorMax = Vector2.one;
        cbtRect.offsetMin = Vector2.zero;
        cbtRect.offsetMax = Vector2.zero;

        TextMeshProUGUI cbText = cbtGO.GetComponent<TextMeshProUGUI>();
        cbText.fontSize = 14f;
        cbText.fontStyle = FontStyles.Bold;
        cbText.alignment = TextAlignmentOptions.Center;
        cbText.text = "RETURN (ESC)";

        closeBtn.GetComponent<Button>().onClick.AddListener(CloseSkillTree);
    }

    public void RefreshUI()
    {
        if (modalRoot == null || !modalRoot.activeSelf) return;

        int available = InventoryManager.Instance != null ? InventoryManager.Instance.GetTotalSkillDice() : 0;
        if (diceCounterText != null)
        {
            diceCounterText.text = $"SkillDice Available: <color=#FFD700><b>[{available}]</b></color>";
        }

        UpdateHUDButtonState();

        if (ProceduralSkillTreeManager.Instance == null) return;
        ProceduralSkillTreeManager.Instance.InitializeTreeIfEmpty();

        var nodes = ProceduralSkillTreeManager.Instance.treeNodes;
        if (nodes == null || nodes.Count == 0) return;

        // Clear previous lines
        foreach (var line in connectorLines)
        {
            if (line != null) Destroy(line);
        }
        connectorLines.Clear();

        // 1. Spawn/Update Node Views
        while (nodeViews.Count < nodes.Count)
        {
            GameObject nGO = new GameObject("SkillNodeView", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            nGO.transform.SetParent(treeContainer, false);
            SkillTreeNodeUI view = nGO.AddComponent<SkillTreeNodeUI>();
            nodeViews.Add(view);
        }

        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            var view = nodeViews[i];
            view.gameObject.SetActive(true);

            RectTransform nrt = view.GetComponent<RectTransform>();
            nrt.anchoredPosition = node.uiPosition;

            view.Initialize(node, this);
        }

        for (int i = nodes.Count; i < nodeViews.Count; i++)
        {
            nodeViews[i].gameObject.SetActive(false);
        }

        // 2. Draw Connector Lines between Prerequisites and Nodes
        Dictionary<string, SkillTreeNode> nodeMap = new Dictionary<string, SkillTreeNode>();
        foreach (var n in nodes) nodeMap[n.id] = n;

        foreach (var node in nodes)
        {
            if (node.prerequisiteIds == null) continue;

            foreach (var reqId in node.prerequisiteIds)
            {
                if (nodeMap.TryGetValue(reqId, out var reqNode))
                {
                    DrawConnectorLine(reqNode, node);
                }
            }
        }
    }

    private void DrawConnectorLine(SkillTreeNode from, SkillTreeNode to)
    {
        if (treeContainer == null) return;

        GameObject lineGO = new GameObject($"Line_{from.id}_to_{to.id}", typeof(RectTransform), typeof(Image));
        lineGO.transform.SetParent(treeContainer, false);
        lineGO.transform.SetAsFirstSibling(); // Render beneath node boxes

        RectTransform lrt = lineGO.GetComponent<RectTransform>();
        Vector2 start = from.uiPosition;
        Vector2 end = to.uiPosition;
        Vector2 dir = end - start;
        float dist = dir.magnitude;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        lrt.anchorMin = new Vector2(0.5f, 0.5f);
        lrt.anchorMax = new Vector2(0.5f, 0.5f);
        lrt.pivot = new Vector2(0.5f, 0.5f);
        lrt.sizeDelta = new Vector2(dist, 3f);
        lrt.anchoredPosition = start + dir * 0.5f;
        lrt.localRotation = Quaternion.Euler(0f, 0f, angle);

        Image img = lineGO.GetComponent<Image>();
        if (from.isUnlocked && to.isUnlocked)
        {
            img.color = new Color(1f, 0.85f, 0.30f, 0.95f); // Bright Gold Active Connection
        }
        else if (from.isUnlocked)
        {
            img.color = new Color(0.35f, 0.70f, 0.95f, 0.85f); // Cyan Accessible Connection
        }
        else
        {
            img.color = new Color(0.20f, 0.25f, 0.35f, 0.45f); // Subdued Inaccessible Line
        }

        connectorLines.Add(lineGO);
    }

    private static Canvas FindMainCanvas()
    {
        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
        if (canvases == null || canvases.Length == 0) return null;

        foreach (var c in canvases)
        {
            if (c.isRootCanvas && c.renderMode != RenderMode.WorldSpace)
                return c;
        }
        return canvases[0];
    }
}
