using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Visual presentation and interaction controller for a single node in the procedural skill tree.
/// Supports clicking or dropping a SkillDice to allocate and roll 1-6 pips.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SkillTreeNodeUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IDropHandler
{
    public SkillTreeNode nodeData { get; private set; }
    private SkillTreeUI parentTree;

    private Image backgroundImage;
    private Outline outline;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI descText;
    private TextMeshProUGUI badgeText;
    private GameObject badgeObj;
    private Button button;

    public void Initialize(SkillTreeNode data, SkillTreeUI tree)
    {
        nodeData = data;
        parentTree = tree;

        BuildUIHierarchyIfMissing();
        UpdateVisuals();
    }

    private void BuildUIHierarchyIfMissing()
    {
        RectTransform rt = GetComponent<RectTransform>();
        if (rt == null) rt = gameObject.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(148f, 78f);

        backgroundImage = GetComponent<Image>();
        if (backgroundImage == null) backgroundImage = gameObject.AddComponent<Image>();

        outline = GetComponent<Outline>();
        if (outline == null) outline = gameObject.AddComponent<Outline>();
        outline.effectDistance = new Vector2(2f, -2f);

        button = GetComponent<Button>();
        if (button == null) button = gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.ColorTint;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(OnNodeClicked);

        // 1. Title Text
        Transform tTrans = transform.Find("TitleText");
        if (tTrans == null)
        {
            GameObject tGO = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGO.transform.SetParent(transform, false);
            RectTransform trt = tGO.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0.58f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(8f, 0f);
            trt.offsetMax = new Vector2(-8f, -4f);

            titleText = tGO.GetComponent<TextMeshProUGUI>();
            titleText.fontSize = 12f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.textWrappingMode = TextWrappingModes.NoWrap;
        }
        else
        {
            titleText = tTrans.GetComponent<TextMeshProUGUI>();
        }

        // 2. Description Text
        Transform dTrans = transform.Find("DescText");
        if (dTrans == null)
        {
            GameObject dGO = new GameObject("DescText", typeof(RectTransform), typeof(TextMeshProUGUI));
            dGO.transform.SetParent(transform, false);
            RectTransform drt = dGO.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0f, 0f);
            drt.anchorMax = new Vector2(1f, 0.58f);
            drt.offsetMin = new Vector2(6f, 4f);
            drt.offsetMax = new Vector2(-6f, 0f);

            descText = dGO.GetComponent<TextMeshProUGUI>();
            descText.fontSize = 10f;
            descText.alignment = TextAlignmentOptions.Center;
            descText.textWrappingMode = TextWrappingModes.Normal;
            descText.lineSpacing = -10f;
        }
        else
        {
            descText = dTrans.GetComponent<TextMeshProUGUI>();
        }

        // 3. Pip / Status Badge (Top-Right or Bottom-Right)
        Transform bTrans = transform.Find("PipBadge");
        if (bTrans == null)
        {
            badgeObj = new GameObject("PipBadge", typeof(RectTransform), typeof(Image), typeof(Outline));
            badgeObj.transform.SetParent(transform, false);
            RectTransform brt = badgeObj.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(1f, 1f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(1f, 1f);
            brt.anchoredPosition = new Vector2(6f, 6f);
            brt.sizeDelta = new Vector2(32f, 20f);

            badgeObj.GetComponent<Image>().color = new Color(0.12f, 0.14f, 0.20f, 0.98f);
            Outline bOutline = badgeObj.GetComponent<Outline>();
            bOutline.effectColor = new Color(1f, 0.85f, 0.25f, 0.9f);
            bOutline.effectDistance = new Vector2(1f, -1f);

            GameObject btGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            btGO.transform.SetParent(badgeObj.transform, false);
            RectTransform btrt = btGO.GetComponent<RectTransform>();
            btrt.anchorMin = Vector2.zero;
            btrt.anchorMax = Vector2.one;
            btrt.offsetMin = Vector2.zero;
            btrt.offsetMax = Vector2.zero;

            badgeText = btGO.GetComponent<TextMeshProUGUI>();
            badgeText.fontSize = 11f;
            badgeText.fontStyle = FontStyles.Bold;
            badgeText.alignment = TextAlignmentOptions.Center;
            badgeText.color = Color.white;
        }
        else
        {
            badgeObj = bTrans.gameObject;
            badgeText = badgeObj.GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    public void UpdateVisuals()
    {
        if (nodeData == null) return;
        BuildUIHierarchyIfMissing();

        titleText.text = nodeData.title;

        bool canAllocate = ProceduralSkillTreeManager.Instance != null && ProceduralSkillTreeManager.Instance.CanAllocateNode(nodeData);
        bool isUnlocked = nodeData.isUnlocked;

        // Base theme colors by category
        Color catBg = nodeData.category switch
        {
            SkillNodeCategory.Stat => new Color(0.11f, 0.19f, 0.32f, 0.95f),
            SkillNodeCategory.Elemental => new Color(0.32f, 0.14f, 0.10f, 0.95f),
            SkillNodeCategory.Utility => new Color(0.11f, 0.26f, 0.18f, 0.95f),
            SkillNodeCategory.Keystone => new Color(0.24f, 0.11f, 0.36f, 0.95f),
            _ => new Color(0.15f, 0.18f, 0.24f, 0.95f)
        };

        Color catBorder = nodeData.category switch
        {
            SkillNodeCategory.Stat => new Color(0.26f, 0.65f, 0.95f, 1f),
            SkillNodeCategory.Elemental => new Color(1f, 0.55f, 0.20f, 1f),
            SkillNodeCategory.Utility => new Color(0.22f, 0.85f, 0.45f, 1f),
            SkillNodeCategory.Keystone => new Color(0.85f, 0.38f, 1f, 1f),
            _ => new Color(0.7f, 0.7f, 0.8f, 1f)
        };

        if (isUnlocked)
        {
            // Unlocked: full brilliance, gold accent, rolled pip displayed
            backgroundImage.color = catBg;
            outline.effectColor = new Color(1f, 0.85f, 0.25f, 1f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);

            badgeObj.SetActive(true);
            badgeText.text = $"★ {nodeData.rolledPip}";
            badgeText.color = new Color(1f, 0.92f, 0.40f);

            string valStr = FormatValue(nodeData.GetCalculatedValue());
            descText.text = nodeData.description.Replace("[Val]", $"<color=#FFE066><b>{valStr}</b></color>");
            descText.color = new Color(0.9f, 0.95f, 1f);
        }
        else if (canAllocate)
        {
            // Ready to allocate: brighter border, inviting prompt
            backgroundImage.color = Color.Lerp(catBg, Color.black, 0.2f);
            outline.effectColor = catBorder;
            outline.effectDistance = new Vector2(2f, -2f);

            badgeObj.SetActive(true);
            badgeText.text = "READY";
            badgeText.color = new Color(0.4f, 1f, 0.6f);

            string rangeStr = GetPotentialRange(nodeData);
            descText.text = nodeData.description.Replace("[Val]", $"<color=#88FFBB>{rangeStr}</color>");
            descText.color = new Color(0.85f, 0.9f, 0.95f);
        }
        else
        {
            // Locked: dimmed, subdued border
            backgroundImage.color = new Color(0.08f, 0.10f, 0.14f, 0.85f);
            outline.effectColor = new Color(0.25f, 0.28f, 0.35f, 0.8f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            badgeObj.SetActive(true);
            badgeText.text = "LOCKED";
            badgeText.color = new Color(0.6f, 0.65f, 0.72f);

            string rangeStr = GetPotentialRange(nodeData);
            descText.text = nodeData.description.Replace("[Val]", $"<color=#6A7B95>{rangeStr}</color>");
            descText.color = new Color(0.55f, 0.60f, 0.70f);
        }
    }

    private string FormatValue(float val)
    {
        if (Mathf.Abs(val - Mathf.Round(val)) < 0.001f)
        {
            return Mathf.RoundToInt(val).ToString();
        }
        if (val < 1f)
        {
            // Percentage format (e.g. 0.08 -> 8%)
            return $"{Mathf.RoundToInt(val * 100f)}";
        }
        return val.ToString("0.0");
    }

    private string GetPotentialRange(SkillTreeNode node)
    {
        if (node == null) return "1-6";

        switch (node.effectType)
        {
            case SkillEffectType.FlatDamage:
                return "1-2";
            case SkillEffectType.PercentDamage:
                return "4-24";
            case SkillEffectType.CritChance:
                return "2-12";
            case SkillEffectType.MaxHealth:
                return "2-12";
            case SkillEffectType.StartShield:
                return "1.5-9";
            case SkillEffectType.FireRate:
                return "2.5-15";
            case SkillEffectType.FireAmplification:
                return "6-36";
            case SkillEffectType.IceAmplification:
                return "1-6";
            case SkillEffectType.PoisonAmplification:
                return "10-60";
            case SkillEffectType.GoldOnKill:
                return "1-2";
            case SkillEffectType.KeystoneMinRoll:
                return "1-2";
            case SkillEffectType.KeystonePrismatic:
                return "5-30";
            default:
                return $"{(node.baseValue):0.#}-{(node.baseValue * 6):0.#}";
        }
    }

    private void OnNodeClicked()
    {
        if (nodeData == null || ProceduralSkillTreeManager.Instance == null) return;

        if (nodeData.isUnlocked)
        {
            AudioManager.Play(SFXType.ButtonClick);
            return;
        }

        if (ProceduralSkillTreeManager.Instance.CanAllocateNode(nodeData))
        {
            bool success = ProceduralSkillTreeManager.Instance.AllocateSkillDice(nodeData);
            if (success)
            {
                UpdateVisuals();
                parentTree?.RefreshUI();
            }
        }
        else
        {
            AudioManager.Play(SFXType.ButtonClick, 0.15f);
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null) return;

        InventorySlot slot = eventData.pointerDrag.GetComponentInParent<InventorySlot>();
        if (slot != null && slot.currentDice != null && slot.currentDice.isSkillDice)
        {
            OnNodeClicked();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Could surface rich node preview tooltip if needed
    }

    public void OnPointerExit(PointerEventData eventData)
    {
    }
}
