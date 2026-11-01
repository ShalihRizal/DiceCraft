using UnityEngine;

public class LootPickup : MonoBehaviour
{
    public LootDrop lootDrop;
    public float collectRadius = 1.5f;
    public float autoCollectDelay = 1.2f;

    private float spawnTime;
    private bool collected = false;

    void OnEnable()
    {
        GameEvents.OnCombatEnded += Collect;
    }

    void Start()
    {
        spawnTime = Time.time;
        CreateVisual();
    }

    void CreateVisual()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            
            Color color = lootDrop.type switch
            {
                LootType.Gold => Color.yellow,
                LootType.DicePips => Color.cyan,
                LootType.Relic => Color.magenta,
                LootType.Dice => Color.white,
                LootType.HealthOrb => Color.green,
                _ => Color.white
            };
            
            sr.color = color;
            
            Texture2D texture = new Texture2D(32, 32);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(16, 16));
                    texture.SetPixel(x, y, dist < 12 ? color : Color.clear);
                }
            }
            texture.Apply();
            
            sr.sprite = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
        }
        
        if (gameObject.GetComponent<Collider2D>() == null)
        {
            CircleCollider2D col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.5f; 
            col.isTrigger = true; 
        }
    }

    void Update()
    {
        if (!collected && Time.time - spawnTime > autoCollectDelay)
        {
            Collect();
        }
    }

    void OnDisable()
    {
        GameEvents.OnCombatEnded -= Collect;
        if (TooltipManager.Instance != null)
        {
            TooltipManager.Instance.HideTooltip();
        }
    }

    void OnMouseDown()
    {
        if (!collected)
        {
            Collect();
        }
    }

    void OnMouseEnter()
    {
        if (TooltipManager.IsAnyModalOverlayActive()) return;
        if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return;

        if (TooltipManager.Instance != null && !collected)
        {
            TooltipManager.Instance.ShowTooltip(lootDrop, transform.position);
        }
    }

    void OnMouseExit()
    {
        if (TooltipManager.Instance != null)
        {
            TooltipManager.Instance.HideTooltip();
        }
    }

    void Collect()
    {
        if (collected) return;
        collected = true;

        switch (lootDrop.type)
        {
            case LootType.Gold:
                if (PlayerCurrency.Instance != null)
                {
                    PlayerCurrency.Instance.AddGold(lootDrop.amount);
                }
                break;

            case LootType.DicePips:
                break;

            case LootType.Relic:
                break;

            case LootType.Dice:
                break;

            case LootType.HealthOrb:
                if (PlayerHealth.Instance != null)
                {
                    PlayerHealth.Instance.Heal(lootDrop.amount);
                }
                break;
        }

        Destroy(gameObject);
    }
}
