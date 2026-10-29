using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class MapNodeUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Image hexImage; // The background hex
    public Image typeIcon; // The icon on top
    
    [Header("Colors")]
    public Color lockedColor = new Color(0.45f, 0.48f, 0.54f, 1f);
    public Color availableColor = Color.white;
    public Color completedColor = new Color(0.25f, 0.88f, 0.45f, 1f);
    public Color bossColor = new Color(1f, 0.25f, 0.28f, 1f);
    public Color highlightColor = new Color(1f, 0.88f, 0.25f, 1f);
    public Color currentNodeColor = new Color(0.25f, 0.92f, 1f, 1f);

    private MapUI mapUI;
    public MapNode node;

    private void Awake()
    {
        if (hexImage == null) hexImage = GetComponent<Image>();
        
        if (typeIcon == null)
        {
            var iconObj = transform.Find("TypeIcon");
            if (iconObj != null) typeIcon = iconObj.GetComponent<Image>();
        }
    }

    public void Setup(MapNode mapNode, MapUI ui)
    {
        node = mapNode;
        mapUI = ui;
        UpdateVisuals();
    }

    public void SetIcon(Sprite sprite)
    {
        if (hexImage == null) hexImage = GetComponent<Image>();
        if (hexImage != null && hexImage.sprite == null)
        {
            hexImage.sprite = DiceVFXManager.LoadSprite("Sprites/Map/HexNode");
            hexImage.preserveAspect = true;
        }

        if (typeIcon != null)
        {
            if (sprite == null && node != null)
            {
                string key = node.nodeType switch
                {
                    NodeType.Combat => "combat",
                    NodeType.Elite => "elite",
                    NodeType.Shop => "shop",
                    NodeType.Campfire => "campfire",
                    NodeType.Event => "event",
                    NodeType.Boss => "boss",
                    _ => "combat"
                };
                sprite = DiceVFXManager.LoadSprite($"Sprites/Map/{key}");
            }
            typeIcon.sprite = sprite;
            typeIcon.preserveAspect = true;
            typeIcon.gameObject.SetActive(sprite != null);
        }
    }

    public void UpdateVisuals()
    {
        if (node == null) return;
        
        Color color = node.isLocked ? lockedColor : availableColor;
        
        if (node.isAvailable && !node.isLocked && !node.isCompleted)
        {
            color = highlightColor;
        }
        
        if (node.isCompleted) color = completedColor;
        
        if (MapManager.Instance != null && MapManager.Instance.currentNode == node)
        {
            color = currentNodeColor;
        }

        if (node.nodeType == NodeType.Boss && !node.isCompleted && !node.isLocked) color = bossColor;
        
        if (hexImage != null)
        {
            if (hexImage.sprite == null)
            {
                hexImage.sprite = DiceVFXManager.LoadSprite("Sprites/Map/HexNode");
            }
            hexImage.color = color;
        }
        
        if (typeIcon != null)
        {
            typeIcon.color = node.isLocked ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (node != null && node.isAvailable && !node.isLocked)
        {
            mapUI.OnNodeClicked(node);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (node != null && TooltipManager.Instance != null)
        {
            TooltipManager.Instance.ShowTooltip(node, transform.position);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (TooltipManager.Instance != null)
        {
            TooltipManager.Instance.HideTooltip();
        }
    }
}
