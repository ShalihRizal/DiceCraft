using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;

/// <summary>
/// Visual presentation, layout, and socket drop controller for a procedural skill tree node.
/// Unlocking requires dragging a SkillDice from the inventory (or modal header tray)
/// directly into the node's Skill Socket to roll 1-6 pips and permanently activate it.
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
    private Image badgeImage;
    private Outline badgeOutline;
    private Button button;

    // Dedicated Skill Socket
    private GameObject socketObj;
    private Image socketImage;
    private Outline socketOutline;
    private TextMeshProUGUI socketText;

    private Tween socketPulseTween;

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
        rt.sizeDelta = new Vector2(240f, 145f);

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

        // 1. Title Text (Top Left)
        Transform tTrans = transform.Find("TitleText");
        if (tTrans == null)
        {
            GameObject tGO = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGO.transform.SetParent(transform, false);
            RectTransform trt = tGO.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0.66f);
            trt.anchorMax = new Vector2(0.68f, 1f);
            trt.offsetMin = new Vector2(10f, 2f);
            trt.offsetMax = new Vector2(0f, -6f);

            titleText = tGO.GetComponent<TextMeshProUGUI>();
            titleText.fontSize = 16.5f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.MidlineLeft;
            titleText.textWrappingMode = TextWrappingModes.Normal;
            titleText.lineSpacing = -4f;
        }
        else
        {
            titleText = tTrans.GetComponent<TextMeshProUGUI>();
            if (titleText != null)
            {
                titleText.fontSize = 16.5f;
                titleText.fontStyle = FontStyles.Bold;
            }
        }

        // 2. Status Badge (Top Right)
        Transform bTrans = transform.Find("PipBadge");
        if (bTrans == null)
        {
            badgeObj = new GameObject("PipBadge", typeof(RectTransform), typeof(Image), typeof(Outline));
            badgeObj.transform.SetParent(transform, false);
            RectTransform brt = badgeObj.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(1f, 1f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(1f, 1f);
            brt.anchoredPosition = new Vector2(-8f, -8f);
            brt.sizeDelta = new Vector2(68f, 26f);

            badgeImage = badgeObj.GetComponent<Image>();
            badgeImage.color = new Color(0.12f, 0.14f, 0.20f, 0.98f);
            badgeOutline = badgeObj.GetComponent<Outline>();
            badgeOutline.effectColor = new Color(1f, 0.85f, 0.25f, 0.9f);
            badgeOutline.effectDistance = new Vector2(1f, -1f);

            GameObject btGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            btGO.transform.SetParent(badgeObj.transform, false);
            RectTransform btrt = btGO.GetComponent<RectTransform>();
            btrt.anchorMin = Vector2.zero;
            btrt.anchorMax = Vector2.one;
            btrt.offsetMin = Vector2.zero;
            btrt.offsetMax = Vector2.zero;

            badgeText = btGO.GetComponent<TextMeshProUGUI>();
            badgeText.fontSize = 13.5f;
            badgeText.fontStyle = FontStyles.Bold;
            badgeText.alignment = TextAlignmentOptions.Center;
            badgeText.textWrappingMode = TextWrappingModes.NoWrap;
            badgeText.color = Color.white;
        }
        else
        {
            badgeObj = bTrans.gameObject;
            badgeImage = badgeObj.GetComponent<Image>();
            badgeOutline = badgeObj.GetComponent<Outline>();
            badgeText = badgeObj.GetComponentInChildren<TextMeshProUGUI>();
            if (badgeText != null)
            {
                badgeText.fontSize = 13.5f;
                badgeText.fontStyle = FontStyles.Bold;
            }
            RectTransform brt = badgeObj.GetComponent<RectTransform>();
            if (brt != null)
            {
                brt.anchoredPosition = new Vector2(-8f, -8f);
                brt.sizeDelta = new Vector2(68f, 26f);
            }
        }

        // 3. Description Text (Middle)
        Transform dTrans = transform.Find("DescText");
        if (dTrans == null)
        {
            GameObject dGO = new GameObject("DescText", typeof(RectTransform), typeof(TextMeshProUGUI));
            dGO.transform.SetParent(transform, false);
            RectTransform drt = dGO.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0f, 0.28f);
            drt.anchorMax = new Vector2(1f, 0.66f);
            drt.offsetMin = new Vector2(10f, 2f);
            drt.offsetMax = new Vector2(-10f, -2f);

            descText = dGO.GetComponent<TextMeshProUGUI>();
            descText.fontSize = 14.5f;
            descText.alignment = TextAlignmentOptions.Center;
            descText.textWrappingMode = TextWrappingModes.Normal;
            descText.lineSpacing = -3f;
        }
        else
        {
            descText = dTrans.GetComponent<TextMeshProUGUI>();
            if (descText != null)
            {
                descText.fontSize = 14.5f;
                descText.lineSpacing = -3f;
            }
        }

        // 4. Dedicated Skill Socket (Bottom)
        Transform sTrans = transform.Find("SkillSocket");
        if (sTrans == null)
        {
            socketObj = new GameObject("SkillSocket", typeof(RectTransform), typeof(Image), typeof(Outline));
            socketObj.transform.SetParent(transform, false);
            RectTransform srt = socketObj.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.04f, 0.04f);
            srt.anchorMax = new Vector2(0.96f, 0.28f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;

            socketImage = socketObj.GetComponent<Image>();
            socketOutline = socketObj.GetComponent<Outline>();
            socketOutline.effectDistance = new Vector2(1.2f, -1.2f);

            GameObject stGO = new GameObject("SocketText", typeof(RectTransform), typeof(TextMeshProUGUI));
            stGO.transform.SetParent(socketObj.transform, false);
            RectTransform strt = stGO.GetComponent<RectTransform>();
            strt.anchorMin = Vector2.zero;
            strt.anchorMax = Vector2.one;
            strt.offsetMin = Vector2.zero;
            strt.offsetMax = Vector2.zero;

            socketText = stGO.GetComponent<TextMeshProUGUI>();
            socketText.alignment = TextAlignmentOptions.Center;
            socketText.fontStyle = FontStyles.Bold;
            socketText.fontSize = 13.5f;
            socketText.textWrappingMode = TextWrappingModes.NoWrap;
        }
        else
        {
            socketObj = sTrans.gameObject;
            socketImage = socketObj.GetComponent<Image>();
            socketOutline = socketObj.GetComponent<Outline>();
            socketText = socketObj.GetComponentInChildren<TextMeshProUGUI>();
            if (socketText != null)
            {
                socketText.fontSize = 13.5f;
                socketText.fontStyle = FontStyles.Bold;
            }
        }
    }

    public void UpdateVisuals()
    {
        if (nodeData == null) return;
        BuildUIHierarchyIfMissing();

        if (titleText != null)
            titleText.text = nodeData.title ?? "";

        bool canAllocate = ProceduralSkillTreeManager.Instance != null && ProceduralSkillTreeManager.Instance.CanAllocateNode(nodeData);
        bool isUnlocked = nodeData.isUnlocked;

        // Base theme colors by category
        Color catBg = nodeData.category switch
        {
            SkillNodeCategory.Stat => new Color(0.09f, 0.15f, 0.25f, 0.98f),
            SkillNodeCategory.Elemental => new Color(0.24f, 0.12f, 0.08f, 0.98f),
            SkillNodeCategory.Utility => new Color(0.08f, 0.20f, 0.14f, 0.98f),
            SkillNodeCategory.Keystone => new Color(0.20f, 0.09f, 0.30f, 0.98f),
            _ => new Color(0.12f, 0.15f, 0.20f, 0.98f)
        };

        Color catBorder = nodeData.category switch
        {
            SkillNodeCategory.Stat => new Color(0.25f, 0.65f, 1f, 1f),
            SkillNodeCategory.Elemental => new Color(1f, 0.55f, 0.18f, 1f),
            SkillNodeCategory.Utility => new Color(0.20f, 0.88f, 0.45f, 1f),
            SkillNodeCategory.Keystone => new Color(0.85f, 0.35f, 1f, 1f),
            _ => new Color(0.7f, 0.75f, 0.85f, 1f)
        };

        if (socketPulseTween != null)
        {
            socketPulseTween.Kill();
            socketPulseTween = null;
        }

        string rawDesc = !string.IsNullOrEmpty(nodeData.description) ? nodeData.description : "+[Val] Power";

        if (isUnlocked)
        {
            // Unlocked State: Radiant gold accents, rolled pip displayed, active socket
            if (backgroundImage != null) backgroundImage.color = catBg;
            if (outline != null)
            {
                outline.effectColor = new Color(1f, 0.85f, 0.25f, 1f);
                outline.effectDistance = new Vector2(2.5f, -2.5f);
            }

            if (badgeObj != null) badgeObj.SetActive(true);
            if (badgeText != null)
            {
                badgeText.text = $"PIP {nodeData.rolledPip}";
                badgeText.color = new Color(1f, 0.92f, 0.40f);
            }
            if (badgeImage != null) badgeImage.color = new Color(0.25f, 0.20f, 0.05f, 0.95f);
            if (badgeOutline != null) badgeOutline.effectColor = new Color(1f, 0.85f, 0.25f, 1f);

            string valStr = FormatValue(nodeData.GetCalculatedValue());
            if (descText != null)
            {
                descText.text = rawDesc.Replace("[Val]", $"<color=#FFE066><b>{valStr}</b></color>");
                descText.color = new Color(0.92f, 0.96f, 1f);
            }

            // Socket: Active Slotted state
            if (socketImage != null) socketImage.color = new Color(0.18f, 0.15f, 0.05f, 0.95f);
            if (socketOutline != null) socketOutline.effectColor = new Color(1f, 0.85f, 0.25f, 1f);
            if (socketText != null)
            {
                socketText.text = $"<color=#FFD700><b>ACTIVE  [PIP {nodeData.rolledPip}]</b></color>";
                socketText.fontSize = 13.5f;
            }
        }
        else if (canAllocate)
        {
            // Ready to Allocate State: Bright glowing socket inviting SkillDice drop
            if (backgroundImage != null) backgroundImage.color = Color.Lerp(catBg, Color.black, 0.15f);
            if (outline != null)
            {
                outline.effectColor = catBorder;
                outline.effectDistance = new Vector2(2f, -2f);
            }

            if (badgeObj != null) badgeObj.SetActive(true);
            if (badgeText != null)
            {
                badgeText.text = "READY";
                badgeText.color = new Color(0.35f, 1f, 0.65f);
            }
            if (badgeImage != null) badgeImage.color = new Color(0.08f, 0.22f, 0.14f, 0.95f);
            if (badgeOutline != null) badgeOutline.effectColor = new Color(0.35f, 1f, 0.65f, 0.9f);

            string rangeStr = GetPotentialRange(nodeData);
            if (descText != null)
            {
                descText.text = rawDesc.Replace("[Val]", $"<color=#88FFBB>{rangeStr}</color>");
                descText.color = new Color(0.90f, 0.96f, 1f);
            }

            // Socket: Pulsing drop target
            if (socketImage != null) socketImage.color = new Color(0.10f, 0.25f, 0.18f, 0.95f);
            if (socketOutline != null) socketOutline.effectColor = new Color(0.35f, 1f, 0.65f, 1f);
            if (socketText != null)
            {
                socketText.text = "<color=#38FF88><b>[ + DROP SKILLDICE + ]</b></color>";
                socketText.fontSize = 13.5f;
            }

            // Breathing pulse animation on socket
            if (socketImage != null)
            {
                socketPulseTween = socketImage.DOFade(0.6f, 0.75f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine);
            }
        }
        else
        {
            // Locked State: Dimmed card, locked socket
            if (backgroundImage != null) backgroundImage.color = new Color(0.07f, 0.09f, 0.13f, 0.88f);
            if (outline != null)
            {
                outline.effectColor = new Color(0.20f, 0.24f, 0.32f, 0.75f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }

            if (badgeObj != null) badgeObj.SetActive(true);
            if (badgeText != null)
            {
                badgeText.text = "LOCK";
                badgeText.color = new Color(0.65f, 0.72f, 0.82f);
            }
            if (badgeImage != null) badgeImage.color = new Color(0.06f, 0.08f, 0.12f, 0.90f);
            if (badgeOutline != null) badgeOutline.effectColor = new Color(0.25f, 0.28f, 0.35f, 0.6f);

            string rangeStr = GetPotentialRange(nodeData);
            if (descText != null)
            {
                descText.text = rawDesc.Replace("[Val]", $"<color=#8FA0B8>{rangeStr}</color>");
                descText.color = new Color(0.72f, 0.78f, 0.88f);
            }

            // Socket: Locked recessed bar
            if (socketImage != null) socketImage.color = new Color(0.05f, 0.07f, 0.10f, 0.75f);
            if (socketOutline != null) socketOutline.effectColor = new Color(0.18f, 0.22f, 0.28f, 0.5f);
            if (socketText != null)
            {
                socketText.text = "<color=#8898AF><b>LOCKED (Needs Prereq)</b></color>";
                socketText.fontSize = 12.5f;
            }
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

    public void OnNodeClicked()
    {
        if (nodeData == null || ProceduralSkillTreeManager.Instance == null) return;

        if (nodeData.isUnlocked)
        {
            AudioManager.Play(SFXType.ButtonClick, 0.1f);
            return;
        }

        // Clicking does NOT automatically unlock: instructs the player to drag the SkillDice into the socket!
        if (ProceduralSkillTreeManager.Instance.CanAllocateNode(nodeData))
        {
            AudioManager.Play(SFXType.ButtonClick);
            FlashSocketHint("DRAG SKILLDICE HERE TO UNLOCK!");
        }
        else
        {
            AudioManager.Play(SFXType.ButtonClick, 0.2f);
            FlashSocketHint("PREREQUISITE REQUIRED!");
            ShakeCard();
        }
    }

    private void FlashSocketHint(string message)
    {
        if (socketText == null) return;
        socketText.text = $"<color=#FFD700><b>{message}</b></color>";
        DOTween.Kill(socketText);
        socketText.DOFade(0.2f, 0.25f).SetLoops(4, LoopType.Yoyo).OnComplete(() =>
        {
            if (this != null) UpdateVisuals();
        });
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null) return;

        InventorySlot slot = eventData.pointerDrag.GetComponentInParent<InventorySlot>();
        SkillDiceDragToken token = eventData.pointerDrag.GetComponentInParent<SkillDiceDragToken>();

        bool isSkillDice = (slot != null && slot.currentDice != null && slot.currentDice.isSkillDice) || (token != null);

        if (isSkillDice)
        {
            TryUnlockViaSkillDice();
        }
    }

    public bool TryUnlockViaSkillDice(bool consumeInventory = true)
    {
        if (nodeData == null) return false;
        if (nodeData.isUnlocked) return false;

        if (ProceduralSkillTreeManager.Instance != null && !ProceduralSkillTreeManager.Instance.CanAllocateNode(nodeData))
        {
            AudioManager.Play(SFXType.ButtonClick, 0.25f);
            FlashSocketHint("CANNOT UNLOCK: PREREQUISITE LOCKED!");
            ShakeCard();
            return false;
        }

        bool success = false;
        if (ProceduralSkillTreeManager.Instance != null)
        {
            success = ProceduralSkillTreeManager.Instance.AllocateSkillDice(nodeData, consumeInventory);
        }
        else
        {
            // Direct allocation fallback for testing
            nodeData.isUnlocked = true;
            nodeData.rolledPip = UnityEngine.Random.Range(1, 7);
            success = true;
        }

        if (success)
        {
            AudioManager.Play(SFXType.DiceRoll);
            AudioManager.Play(SFXType.DiceMerge);

            UpdateVisuals();
            parentTree?.RefreshUI();
            PlayUnlockCelebration();
            return true;
        }

        return false;
    }

    private void ShakeCard()
    {
        transform.DOComplete();
        transform.DOShakePosition(0.35f, new Vector3(8f, 0f, 0f), 15, 90f, false, true);
    }

    private void PlayUnlockCelebration()
    {
        transform.DOComplete();
        transform.DOPunchScale(new Vector3(0.18f, 0.18f, 0f), 0.4f, 10, 1f);

        if (socketOutline != null)
        {
            socketOutline.DOKill();
            socketOutline.DOColor(Color.white, 0.15f)
                .SetLoops(3, LoopType.Yoyo)
                .SetLink(socketOutline.gameObject)
                .OnComplete(() =>
                {
                    if (socketOutline != null) socketOutline.effectColor = new Color(1f, 0.85f, 0.25f, 1f);
                });
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
    }

    public void OnPointerExit(PointerEventData eventData)
    {
    }

    private void OnDestroy()
    {
        if (socketPulseTween != null)
        {
            socketPulseTween.Kill();
            socketPulseTween = null;
        }
        if (socketOutline != null) socketOutline.DOKill();
        if (socketText != null) socketText.DOKill();
        if (socketImage != null) socketImage.DOKill();
        transform.DOKill();
    }
}
