using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Modal user interface and controller for the run-based Procedural Skill Tree.
/// Provides a spacious, high-readability tiered visualization where players
/// drag SkillDice from their inventory or header tray to sockets to roll & amplify passive nodes.
/// </summary>
public class SkillTreeUI : MonoBehaviour
{
    private static SkillTreeUI _instance;
    public static SkillTreeUI Instance => _instance;

    private GameObject modalRoot;
    private RectTransform treeContainer;
    private RectTransform linesLayer;
    private RectTransform nodesLayer;
    private TextMeshProUGUI diceCounterText;
    private GameObject hudButtonObj;
    private TextMeshProUGUI hudButtonText;
    private Image hudButtonImage;

    private readonly List<SkillTreeNodeUI> nodeViews = new List<SkillTreeNodeUI>();
    private readonly List<GameObject> connectorLines = new List<GameObject>();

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
        CreateHUDButtonIfMissing();
    }

    private void OnEnable()
    {
        ProceduralSkillTreeManager.OnSkillTreeChanged += RefreshUI;
        GameEvents.OnCombatStarted += HandleCombatStarted;
        GameEvents.OnCombatEnded += HandleCombatEnded;
        GameEvents.OnPreparationPhaseStarted += HandlePrepStarted;
    }

    private void OnDisable()
    {
        ProceduralSkillTreeManager.OnSkillTreeChanged -= RefreshUI;
        GameEvents.OnCombatStarted -= HandleCombatStarted;
        GameEvents.OnCombatEnded -= HandleCombatEnded;
        GameEvents.OnPreparationPhaseStarted -= HandlePrepStarted;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            ToggleSkillTree();
        }
        else if (Input.GetKeyDown(KeyCode.Escape) && IsOpen)
        {
            CloseSkillTree();
        }

        // Periodically refresh available SkillDice count in HUD button
        if (Time.frameCount % 20 == 0)
        {
            UpdateHUDButtonState();
        }
    }

    private void HandleCombatStarted()
    {
        if (IsOpen) CloseSkillTree();
        SetHUDButtonInteractive(false);
    }

    private void HandleCombatEnded()
    {
        SetHUDButtonInteractive(true);
        UpdateHUDButtonState();
    }

    private void HandlePrepStarted()
    {
        SetHUDButtonInteractive(true);
        UpdateHUDButtonState();
    }

    private void SetHUDButtonInteractive(bool interactive)
    {
        if (hudButtonObj != null)
        {
            Button btn = hudButtonObj.GetComponent<Button>();
            if (btn != null) btn.interactable = interactive;
            CanvasGroup cg = hudButtonObj.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = interactive ? 1f : 0.45f;
        }
    }

    private void CreateHUDButtonIfMissing()
    {
        if (hudButtonObj != null) return;

        Canvas canvas = FindMainCanvas();
        if (canvas == null) return;

        Transform existing = canvas.transform.Find("SkillTreeHUDButton");
        if (existing != null)
        {
            hudButtonObj = existing.gameObject;
            hudButtonText = hudButtonObj.GetComponentInChildren<TextMeshProUGUI>();
            hudButtonImage = hudButtonObj.GetComponent<Image>();
            return;
        }

        hudButtonObj = new GameObject("SkillTreeHUDButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline), typeof(CanvasGroup));
        hudButtonObj.transform.SetParent(canvas.transform, false);

        RectTransform rt = hudButtonObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(175f, -14f);
        rt.sizeDelta = new Vector2(150f, 32f);

        hudButtonImage = hudButtonObj.GetComponent<Image>();
        hudButtonImage.color = new Color(0.14f, 0.20f, 0.32f, 0.95f);

        Outline outline = hudButtonObj.GetComponent<Outline>();
        outline.effectColor = new Color(0.35f, 0.65f, 0.95f, 0.9f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGO.transform.SetParent(hudButtonObj.transform, false);
        RectTransform trt = txtGO.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        hudButtonText = txtGO.GetComponent<TextMeshProUGUI>();
        hudButtonText.fontSize = 12f;
        hudButtonText.fontStyle = FontStyles.Bold;
        hudButtonText.alignment = TextAlignmentOptions.Center;
        hudButtonText.color = Color.white;

        hudButtonObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            AudioManager.Play(SFXType.ButtonClick);
            ToggleSkillTree();
        });

        UpdateHUDButtonState();
    }

    public void EnsureSkillTreeHUDButton()
    {
        CreateHUDButtonIfMissing();
    }

    private void UpdateHUDButtonState()
    {
        if (hudButtonText == null) return;

        int available = InventoryManager.Instance != null ? InventoryManager.Instance.GetTotalSkillDice() : 0;
        if (available > 0)
        {
            hudButtonText.text = $"SKILL TREE <color=#FFD700>[SD: {available}]</color>";
            if (hudButtonImage != null)
                hudButtonImage.color = new Color(0.18f, 0.28f, 0.45f, 0.98f);
        }
        else
        {
            hudButtonText.text = "SKILL TREE";
            if (hudButtonImage != null)
                hudButtonImage.color = new Color(0.12f, 0.16f, 0.24f, 0.92f);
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
        // 1. Semi-transparent backdrop that does NOT block inventory raycasts
        modalRoot = new GameObject("SkillTreeModal", typeof(RectTransform), typeof(Image));
        modalRoot.transform.SetParent(canvas.transform, false);
        modalRoot.transform.SetAsLastSibling();

        RectTransform rootRect = modalRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Image bgImg = modalRoot.GetComponent<Image>();
        bgImg.color = new Color(0.02f, 0.04f, 0.08f, 0.70f);
        // Important: raycastTarget = false so dragging from the 4x4 inventory on the left is never blocked!
        bgImg.raycastTarget = false;

        // 2. Main Window Panel (Spacious 1040x650, offset to the right so left 4x4 inventory is 100% visible)
        GameObject panel = new GameObject("TreePanel", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(modalRoot.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = new Vector2(130f, 0f);
        panelRect.sizeDelta = new Vector2(1040f, 650f);

        Image panelImg = panel.GetComponent<Image>();
        panelImg.color = new Color(0.06f, 0.09f, 0.14f, 0.98f);
        panelImg.raycastTarget = true; // Catches clicks inside the panel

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
        hRect.anchoredPosition = new Vector2(0f, -12f);
        hRect.sizeDelta = new Vector2(-60f, 30f);

        TextMeshProUGUI hTmp = headerGO.GetComponent<TextMeshProUGUI>();
        hTmp.text = "PROCEDURAL SKILL TREE";
        hTmp.fontSize = 22f;
        hTmp.fontStyle = FontStyles.Bold;
        hTmp.alignment = TextAlignmentOptions.Center;
        hTmp.color = new Color(0.98f, 0.88f, 0.40f);

        GameObject subGO = new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        subGO.transform.SetParent(panel.transform, false);
        RectTransform sRect = subGO.GetComponent<RectTransform>();
        sRect.anchorMin = new Vector2(0f, 1f);
        sRect.anchorMax = new Vector2(1f, 1f);
        sRect.pivot = new Vector2(0.5f, 1f);
        sRect.anchoredPosition = new Vector2(0f, -44f);
        sRect.sizeDelta = new Vector2(-60f, 22f);

        TextMeshProUGUI sTmp = subGO.GetComponent<TextMeshProUGUI>();
        sTmp.text = "Drag a <b>SkillDice</b> from your <b>Inventory</b> or the <b>Header Token</b> onto any <b>READY Socket</b> to roll & activate it!";
        sTmp.fontSize = 12f;
        sTmp.alignment = TextAlignmentOptions.Center;
        sTmp.color = new Color(0.75f, 0.85f, 0.95f);

        // 4. Currency Badge + Draggable SkillDice Token
        GameObject diceBadgeGO = new GameObject("DiceBadge", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(SkillDiceDragToken));
        diceBadgeGO.transform.SetParent(panel.transform, false);
        RectTransform dRect = diceBadgeGO.GetComponent<RectTransform>();
        dRect.anchorMin = new Vector2(0.5f, 1f);
        dRect.anchorMax = new Vector2(0.5f, 1f);
        dRect.pivot = new Vector2(0.5f, 1f);
        dRect.anchoredPosition = new Vector2(0f, -70f);
        dRect.sizeDelta = new Vector2(340f, 30f);

        diceBadgeGO.GetComponent<Image>().color = new Color(0.12f, 0.17f, 0.28f, 0.98f);
        Outline dOutline = diceBadgeGO.GetComponent<Outline>();
        dOutline.effectColor = new Color(1f, 0.85f, 0.25f, 0.9f);
        dOutline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject dtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        dtGO.transform.SetParent(diceBadgeGO.transform, false);
        RectTransform dtRect = dtGO.GetComponent<RectTransform>();
        dtRect.anchorMin = Vector2.zero;
        dtRect.anchorMax = Vector2.one;
        dtRect.offsetMin = Vector2.zero;
        dtRect.offsetMax = Vector2.zero;

        diceCounterText = dtGO.GetComponent<TextMeshProUGUI>();
        diceCounterText.fontSize = 13f;
        diceCounterText.fontStyle = FontStyles.Bold;
        diceCounterText.alignment = TextAlignmentOptions.Center;
        diceCounterText.color = Color.white;
        diceCounterText.raycastTarget = false;

        // 5. Node Canvas Area
        GameObject canvasArea = new GameObject("NodeCanvas", typeof(RectTransform));
        canvasArea.transform.SetParent(panel.transform, false);
        treeContainer = canvasArea.GetComponent<RectTransform>();
        treeContainer.anchorMin = new Vector2(0f, 0f);
        treeContainer.anchorMax = new Vector2(1f, 1f);
        treeContainer.offsetMin = new Vector2(20f, 48f);
        treeContainer.offsetMax = new Vector2(-20f, -105f);

        // Layer 0: Connector Lines Layer (Always renders behind node cards)
        GameObject linesLayerGO = new GameObject("LinesLayer", typeof(RectTransform));
        linesLayerGO.transform.SetParent(treeContainer, false);
        linesLayer = linesLayerGO.GetComponent<RectTransform>();
        linesLayer.anchorMin = Vector2.zero;
        linesLayer.anchorMax = Vector2.one;
        linesLayer.offsetMin = Vector2.zero;
        linesLayer.offsetMax = Vector2.zero;

        // Layer 1: Nodes Layer (Always renders in front of connector lines)
        GameObject nodesLayerGO = new GameObject("NodesLayer", typeof(RectTransform));
        nodesLayerGO.transform.SetParent(treeContainer, false);
        nodesLayer = nodesLayerGO.GetComponent<RectTransform>();
        nodesLayer.anchorMin = Vector2.zero;
        nodesLayer.anchorMax = Vector2.one;
        nodesLayer.offsetMin = Vector2.zero;
        nodesLayer.offsetMax = Vector2.zero;

        // 6. Close Button
        GameObject closeBtn = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        closeBtn.transform.SetParent(panel.transform, false);
        RectTransform cbRect = closeBtn.GetComponent<RectTransform>();
        cbRect.anchorMin = new Vector2(0.5f, 0f);
        cbRect.anchorMax = new Vector2(0.5f, 0f);
        cbRect.pivot = new Vector2(0.5f, 0f);
        cbRect.anchoredPosition = new Vector2(0f, 10f);
        cbRect.sizeDelta = new Vector2(180f, 32f);

        closeBtn.GetComponent<Image>().color = new Color(0.18f, 0.24f, 0.35f, 0.95f);
        Outline cOutline = closeBtn.GetComponent<Outline>();
        cOutline.effectColor = new Color(0.65f, 0.72f, 0.85f, 0.8f);
        cOutline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject cbtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        cbtGO.transform.SetParent(closeBtn.transform, false);
        RectTransform cbtRect = cbtGO.GetComponent<RectTransform>();
        cbtRect.anchorMin = Vector2.zero;
        cbtRect.anchorMax = Vector2.one;

        TextMeshProUGUI cbText = cbtGO.GetComponent<TextMeshProUGUI>();
        cbText.fontSize = 13.5f;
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
            if (available > 0)
            {
                diceCounterText.text = $"SkillDice: <color=#FFD700><b>[{available}]</b></color>  <size=11><color=#88FFAA>(DRAG TOKEN TO SOCKET)</color></size>";
            }
            else
            {
                diceCounterText.text = "SkillDice: <color=#99AACC>[0 Available]</color>";
            }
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

        // 1. Spawn/Update Node Views inside nodesLayer
        Transform parentForNodes = nodesLayer != null ? nodesLayer : treeContainer;
        while (nodeViews.Count < nodes.Count)
        {
            GameObject nGO = new GameObject("SkillNodeView", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            nGO.transform.SetParent(parentForNodes, false);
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

        // 2. Draw Connector Lines between Prerequisites and Nodes inside linesLayer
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
        Transform parentForLines = linesLayer != null ? linesLayer : treeContainer;
        if (parentForLines == null) return;

        GameObject lineGO = new GameObject($"Line_{from.id}_to_{to.id}", typeof(RectTransform), typeof(Image));
        lineGO.transform.SetParent(parentForLines, false);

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
        img.raycastTarget = false;

        if (from.isUnlocked && to.isUnlocked)
        {
            img.color = new Color(1f, 0.85f, 0.25f, 0.95f); // Bright Gold Active Connection
        }
        else if (from.isUnlocked)
        {
            img.color = new Color(0.30f, 0.75f, 1f, 0.85f); // Cyan Accessible Connection
        }
        else
        {
            img.color = new Color(0.18f, 0.24f, 0.35f, 0.55f); // Subdued Inaccessible Line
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

/// <summary>
/// Allows dragging a SkillDice directly from the Skill Tree modal header
/// into any available node socket to unlock and roll it.
/// </summary>
public class SkillDiceDragToken : MonoBehaviour, UnityEngine.EventSystems.IBeginDragHandler, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IEndDragHandler, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
{
    private Canvas rootCanvas;
    private GameObject dragVisual;
    private Outline badgeOutline;

    private void Awake()
    {
        badgeOutline = GetComponent<Outline>();
    }

    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
    {
        int available = InventoryManager.Instance != null ? InventoryManager.Instance.GetTotalSkillDice() : 0;
        if (available > 0 && badgeOutline != null)
        {
            badgeOutline.effectColor = new Color(0.4f, 1f, 0.6f, 1f);
        }
    }

    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (badgeOutline != null)
        {
            badgeOutline.effectColor = new Color(1f, 0.85f, 0.25f, 0.85f);
        }
    }

    public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData eventData)
    {
        int available = InventoryManager.Instance != null ? InventoryManager.Instance.GetTotalSkillDice() : 0;
        if (available <= 0) return;

        if (rootCanvas == null)
            rootCanvas = GetComponentInParent<Canvas>();

        if (rootCanvas == null) return;

        AudioManager.Play(SFXType.ButtonClick, 0.1f);

        // Create floating drag token visual
        dragVisual = new GameObject("SkillDiceDragGhost", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(Outline));
        dragVisual.transform.SetParent(rootCanvas.transform, false);
        dragVisual.transform.SetAsLastSibling();

        RectTransform rt = dragVisual.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(44f, 44f);
        rt.position = Input.mousePosition;

        Image img = dragVisual.GetComponent<Image>();
        img.color = new Color(0.12f, 0.18f, 0.32f, 0.95f);
        img.raycastTarget = false;

        Outline outline = dragVisual.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 0.85f, 0.25f, 1f);
        outline.effectDistance = new Vector2(2f, -2f);

        CanvasGroup cg = dragVisual.GetComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.alpha = 0.88f;

        GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGO.transform.SetParent(dragVisual.transform, false);
        RectTransform trt = txtGO.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtGO.GetComponent<TextMeshProUGUI>();
        tmp.text = "SD";
        tmp.fontSize = 18f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.92f, 0.40f);
        tmp.raycastTarget = false;
    }

    public void OnDrag(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (dragVisual != null)
        {
            dragVisual.transform.position = Input.mousePosition;
        }
    }

    public void OnEndDrag(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (dragVisual != null)
        {
            Destroy(dragVisual);
        }

        if (eventData.hovered != null)
        {
            var nodeTarget = eventData.hovered.Find(g => g != null && g.GetComponentInParent<SkillTreeNodeUI>() != null)?.GetComponentInParent<SkillTreeNodeUI>();
            if (nodeTarget != null)
            {
                nodeTarget.OnDrop(eventData);
            }
        }
    }
}
