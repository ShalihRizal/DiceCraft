using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runtime content registry that injects the 4 new Synergy Dice, 4 new Relics,
/// and 12 Plane-specific Enemies & Bosses (Planes 1-3) directly into the live pools.
/// </summary>
public class ContentExpansionManager : MonoBehaviour
{
    private static ContentExpansionManager _instance;
    private static bool _isShuttingDown;

    public static bool HasInstance => _instance != null && !_isShuttingDown;

    public static ContentExpansionManager Instance
    {
        get
        {
            if (_isShuttingDown || !Application.isPlaying) return _instance;
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<ContentExpansionManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("ContentExpansionManager");
                    _instance = go.AddComponent<ContentExpansionManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _isShuttingDown = false;
    }

    public readonly List<DiceData> ExtraDice = new List<DiceData>();
    public readonly List<RelicData> ExtraRelics = new List<RelicData>();

    private readonly Dictionary<int, List<EnemyData>> _planeEnemies = new Dictionary<int, List<EnemyData>>();
    private bool _diceBuilt = false;
    private bool _relicsBuilt = false;
    private bool _enemiesBuilt = false;

    private void Awake()
    {
        _isShuttingDown = false;
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        if (Application.isPlaying)
        {
            DontDestroyOnLoad(gameObject);
        }

        EnsureAllContentRegistered();
    }

    private void OnApplicationQuit()
    {
        _isShuttingDown = true;
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    public void EnsureAllContentRegistered()
    {
        EnsureRelicsBuilt();
        EnsureDiceInjectedIntoPools();
        InjectRelicsIntoShop();
    }

    // =========================================================
    // 1. FOUR NEW SYNERGY DICE
    // =========================================================
    public void EnsureDiceInjectedIntoPools()
    {
        DicePool pool = null;
        DiceSpawner spawner = FindAnyObjectByType<DiceSpawner>();
        if (spawner != null && spawner.dicePool != null) pool = spawner.dicePool;
        if (pool == null && ShopManager.Instance != null && ShopManager.Instance.dicePool != null) pool = ShopManager.Instance.dicePool;
        if (pool == null && RewardManager.Instance != null && RewardManager.Instance.dicePool != null) pool = RewardManager.Instance.dicePool;

        if (pool == null || pool.allDice == null) return;

        // Clean up any destroyed runtime instances from previous editor sessions
        pool.allDice.RemoveAll(d => d == null);

        GameObject templatePrefab = null;
        GameObject templateDropVfx = null;
        foreach (var existing in pool.allDice)
        {
            if (existing != null && existing.prefab != null)
            {
                templatePrefab = existing.prefab;
                templateDropVfx = existing.vfxDrop;
                break;
            }
        }
        if (templatePrefab == null) return;

        if (!_diceBuilt || ExtraDice.Count == 0 || ExtraDice[0] == null)
        {
            ExtraDice.Clear();

            // 1. Vampire Dice (Epic)
            VampirePassive vampPassive = ScriptableObject.CreateInstance<VampirePassive>();
            vampPassive.name = "VampirePassive";
            vampPassive.passiveName = "Crimson Drain";
            vampPassive.description = "Lifesteals 2+ HP on every hit and deals +25% bonus damage to enemies below 60% HP.";
            vampPassive.hideFlags = HideFlags.DontUnloadUnusedAsset;

            ExtraDice.Add(BuildDiceData(
                "Vampire Dice",
                "Lifesteals HP on hit and executes wounded foes.",
                "Vampire Dice",
                DiceRarity.Epic,
                6, 0f, 1.85f, 11f, 150, 0.08f,
                vampPassive, templatePrefab, templateDropVfx,
                new List<DiceTag> { DiceTag.Magic, DiceTag.Dark }
            ));

            // 2. Gold Dice (Rare)
            GoldPassive goldPassive = ScriptableObject.CreateInstance<GoldPassive>();
            goldPassive.name = "GoldPassive";
            goldPassive.passiveName = "Midas Fortune";
            goldPassive.description = "Gains +1% DMG per 10 Gold held (up to +120%) and has a 25%+ chance on hit to mint bonus Gold.";
            goldPassive.hideFlags = HideFlags.DontUnloadUnusedAsset;

            ExtraDice.Add(BuildDiceData(
                "Gold Dice",
                "Mints bonus Gold on hit and scales damage with your Gold.",
                "Gold Dice",
                DiceRarity.Rare,
                6, 0f, 1.80f, 11.5f, 130, 0.06f,
                goldPassive, templatePrefab, templateDropVfx,
                new List<DiceTag> { DiceTag.Ranged, DiceTag.Light }
            ));

            // 3. Nova Dice (Epic)
            NovaPassive novaPassive = ScriptableObject.CreateInstance<NovaPassive>();
            novaPassive.name = "NovaPassive";
            novaPassive.passiveName = "Solar Supernova";
            novaPassive.description = "Explodes on impact, dealing 45%+ AoE splash damage to all nearby enemies.";
            novaPassive.hideFlags = HideFlags.DontUnloadUnusedAsset;

            ExtraDice.Add(BuildDiceData(
                "Nova Dice",
                "Unleashes explosive AoE splash damage around struck targets.",
                "Nova Dice",
                DiceRarity.Epic,
                6, 0f, 2.05f, 10.5f, 150, 0.06f,
                novaPassive, templatePrefab, templateDropVfx,
                new List<DiceTag> { DiceTag.Magic, DiceTag.Fire }
            ));

            // 4. Assassin Dice (Rare)
            AssassinPassive assassinPassive = ScriptableObject.CreateInstance<AssassinPassive>();
            assassinPassive.name = "AssassinPassive";
            assassinPassive.passiveName = "Shadow Ambush";
            assassinPassive.description = "Grants +10% Crit Chance to adjacent dice and deals +35% DMG to enemies above 70% or below 30% HP.";
            assassinPassive.hideFlags = HideFlags.DontUnloadUnusedAsset;

            ExtraDice.Add(BuildDiceData(
                "Assassin Dice",
                "Buffs adjacent neighbors' Crit Chance and strikes vital thresholds.",
                "Assassin Dice",
                DiceRarity.Rare,
                6, 1f, 1.70f, 13.5f, 140, 0.15f,
                assassinPassive, templatePrefab, templateDropVfx,
                new List<DiceTag> { DiceTag.Melee, DiceTag.Dark }
            ));

            _diceBuilt = true;
        }

        foreach (var newDice in ExtraDice)
        {
            if (newDice == null) continue;
            bool alreadyInPool = false;
            for (int i = 0; i < pool.allDice.Count; i++)
            {
                if (pool.allDice[i] != null && pool.allDice[i].diceName == newDice.diceName)
                {
                    pool.allDice[i] = newDice;
                    alreadyInPool = true;
                    break;
                }
            }
            if (!alreadyInPool)
            {
                pool.allDice.Add(newDice);
            }
        }
    }

    private DiceData BuildDiceData(
        string diceName,
        string desc,
        string spriteFolder,
        DiceRarity rarity,
        int sides,
        float baseDamage,
        float fireInterval,
        float projSpeed,
        int cost,
        float critChance,
        DicePassive passive,
        GameObject prefab,
        GameObject dropVfx,
        List<DiceTag> tags)
    {
        DiceData d = ScriptableObject.CreateInstance<DiceData>();
        d.name = diceName.Replace(" ", "");
        d.hideFlags = HideFlags.DontUnloadUnusedAsset;
        d.diceName = diceName;
        d.description = desc;
        d.rarity = rarity;
        d.sides = sides;
        d.baseDamage = 0f;
        d.flatDamageBonus = baseDamage;
        d.baseFireInterval = fireInterval;
        d.projectileSpeed = projSpeed;
        d.cost = cost;
        d.diceCritChance = critChance;
        d.passive = passive;
        d.maxUpgradeLevel = 5;
        d.canAttack = true;
        d.prefab = prefab;
        d.vfxDrop = dropVfx;
        d.tags = tags;

        d.upgradeSprites = new Sprite[6];
        for (int i = 0; i < 6; i++)
        {
            d.upgradeSprites[i] = DiceVFXManager.LoadSprite($"Sprites/Dice/{spriteFolder}/{i + 1}");
        }
        if (passive != null)
        {
            passive.icon = d.upgradeSprites[0];
        }

        return d;
    }

    // =========================================================
    // 2. FOUR NEW RELICS
    // =========================================================
    public void EnsureRelicsBuilt()
    {
        if (_relicsBuilt && ExtraRelics.Count > 0 && ExtraRelics[0] != null) return;
        ExtraRelics.Clear();

        ExtraRelics.Add(BuildRelic(
            "Aegis Buckler",
            "Gain +8 Shield at the start of every combat.",
            "Sprites/Relics/AegisBuckler",
            RelicRarity.Rare,
            95,
            RelicEffectType.OnCombatStart,
            8f
        ));

        ExtraRelics.Add(BuildRelic(
            "Chrono Hourglass",
            "All dice roll and attack +18% faster.",
            "Sprites/Relics/ChronoHourglass",
            RelicRarity.Epic,
            135,
            RelicEffectType.StatBoost,
            0.18f
        ));

        ExtraRelics.Add(BuildRelic(
            "Alchemist's Stone",
            "Merging dice grants +6 Gold and heals +2 HP.",
            "Sprites/Relics/AlchemistsStone",
            RelicRarity.Rare,
            110,
            RelicEffectType.OnDiceMerge,
            6f
        ));

        ExtraRelics.Add(BuildRelic(
            "Executioner's Axe",
            "Grants +25% Global Damage and +10% Crit Chance.",
            "Sprites/Relics/ExecutionersAxe",
            RelicRarity.Legendary,
            165,
            RelicEffectType.StatBoost,
            0.25f
        ));

        _relicsBuilt = true;
    }

    private RelicData BuildRelic(string relicName, string desc, string spritePath, RelicRarity rarity, int cost, RelicEffectType type, float val)
    {
        RelicData r = ScriptableObject.CreateInstance<RelicData>();
        r.name = relicName.Replace(" ", "").Replace("'", "");
        r.hideFlags = HideFlags.DontUnloadUnusedAsset;
        r.relicName = relicName;
        r.description = desc;
        r.icon = DiceVFXManager.LoadSprite(spritePath);
        r.rarity = rarity;
        r.cost = cost;
        r.effectType = type;
        r.effectValue = val;
        return r;
    }

    public void InjectRelicsIntoShop()
    {
        EnsureRelicsBuilt();
        if (ShopManager.Instance == null) return;
        if (ShopManager.Instance.relicPool == null)
        {
            ShopManager.Instance.relicPool = new List<RelicData>();
        }
        ShopManager.Instance.relicPool.RemoveAll(r => r == null);

        foreach (var extra in ExtraRelics)
        {
            if (extra == null) continue;
            bool exists = false;
            for (int i = 0; i < ShopManager.Instance.relicPool.Count; i++)
            {
                if (ShopManager.Instance.relicPool[i] != null && ShopManager.Instance.relicPool[i].relicName == extra.relicName)
                {
                    ShopManager.Instance.relicPool[i] = extra;
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                ShopManager.Instance.relicPool.Add(extra);
            }
        }
    }

    public List<RelicData> GetCombinedRelicPool()
    {
        EnsureRelicsBuilt();
        List<RelicData> combined = new List<RelicData>();
        var resRelics = Resources.LoadAll<RelicData>("Relics");
        if (resRelics != null)
        {
            foreach (var r in resRelics)
            {
                if (r != null) combined.Add(r);
            }
        }
        foreach (var extra in ExtraRelics)
        {
            if (extra != null && !combined.Exists(c => c != null && c.relicName == extra.relicName))
            {
                combined.Add(extra);
            }
        }
        return combined;
    }

    // =========================================================
    // 3. PLANE 1-3 ENEMY & BOSS ROSTER
    // =========================================================
    public List<EnemyData> GetEnemiesForPlane(int plane, EnemyType type, EnemySpawner spawner)
    {
        EnsureEnemiesBuilt(spawner);
        int clampedPlane = Mathf.Clamp(plane, 1, 3);
        List<EnemyData> result = new List<EnemyData>();

        if (_planeEnemies.TryGetValue(clampedPlane, out var list))
        {
            foreach (var e in list)
            {
                if (e != null && e.enemyType == type)
                {
                    result.Add(e);
                }
            }
        }
        return result;
    }

    private void EnsureEnemiesBuilt(EnemySpawner spawner)
    {
        if (_enemiesBuilt && _planeEnemies.ContainsKey(1) && _planeEnemies[1].Count > 0 && _planeEnemies[1][0] != null)
            return;

        GameObject basePrefab = spawner != null ? spawner.enemyPrefab : null;
        LootTable baseLoot = null;
        if (spawner != null && spawner.randomEnemyPool != null)
        {
            foreach (var ed in spawner.randomEnemyPool)
            {
                if (ed == null) continue;
                if (basePrefab == null && ed.prefab != null) basePrefab = ed.prefab;
                if (baseLoot == null && ed.lootTable != null) baseLoot = ed.lootTable;
            }
        }

        _planeEnemies.Clear();

        // ---------------- PLANE 1: EMERALD WILDS ----------------
        List<EnemyData> p1 = new List<EnemyData>
        {
            BuildEnemy("Slime Stalker", EnemyType.Normal, "Sprites/Enemies/Enemy_P1_Slime", 16f, 2f, 2.05f, basePrefab, baseLoot,
                MakeRegenTrait("Slime Regen", EnemyEventTrigger.On50Percent, 15f)),
            BuildEnemy("Goblin Raider", EnemyType.Normal, "Sprites/Enemies/Enemy_P1_Goblin", 14f, 2f, 1.75f, basePrefab, baseLoot,
                MakeVolleyTrait("Raider Rush", EnemyEventTrigger.On50Percent, 30f)),
            BuildEnemy("Thorn Golem", EnemyType.Elite, "Sprites/Enemies/Enemy_P1_Elite", 45f, 3.5f, 2.05f, basePrefab, baseLoot,
                MakeBarrierTrait("Barkskin Ward", EnemyEventTrigger.OnSpawned, 25f),
                MakeBerserkTrait("Bramble Fury", 1.5f)),
            BuildEnemy("Treant Overlord", EnemyType.Boss, "Sprites/Enemies/Enemy_P1_Boss", 100f, 5f, 1.90f, basePrefab, baseLoot,
                MakeBarrierTrait("Ancient Bark", EnemyEventTrigger.On50Percent, 30f),
                MakeSummonTrait("Sapling Call", EnemyEventTrigger.On50Percent, basePrefab, 2),
                MakeRegenTrait("Deep Roots", EnemyEventTrigger.On25Percent, 18f))
        };
        _planeEnemies[1] = p1;

        // ---------------- PLANE 2: FROSTSPIRE CITADEL ----------------
        List<EnemyData> p2 = new List<EnemyData>
        {
            BuildEnemy("Frost Wraith", EnemyType.Normal, "Sprites/Enemies/Enemy_P2_Wraith", 20f, 2.5f, 1.80f, basePrefab, baseLoot,
                MakeVampiricTrait("Chill Drain", 25f)),
            BuildEnemy("Glacial Construct", EnemyType.Normal, "Sprites/Enemies/Enemy_P2_Construct", 24f, 2.5f, 2.15f, basePrefab, baseLoot,
                MakeBarrierTrait("Permafrost Shell", EnemyEventTrigger.OnSpawned, 25f)),
            BuildEnemy("Cryo Executioner", EnemyType.Elite, "Sprites/Enemies/Enemy_P2_Elite", 55f, 4.5f, 1.85f, basePrefab, baseLoot,
                MakeBarrierTrait("Glacial Aegis", EnemyEventTrigger.On50Percent, 32f),
                MakeVolleyTrait("Blizzard Flurry", EnemyEventTrigger.On50Percent, 35f)),
            BuildEnemy("Lich King Boreas", EnemyType.Boss, "Sprites/Enemies/Enemy_P2_Boss", 120f, 6f, 1.80f, basePrefab, baseLoot,
                MakeBarrierTrait("Phylactery Ward", EnemyEventTrigger.OnSpawned, 25f),
                MakeSacrificeTrait("Frozen Thralls", EnemyEventTrigger.On50Percent, basePrefab, 2),
                MakeVolleyTrait("Winter Tempest", EnemyEventTrigger.On25Percent, 40f))
        };
        _planeEnemies[2] = p2;

        // ---------------- PLANE 3: INFERNAL ABYSS ----------------
        List<EnemyData> p3 = new List<EnemyData>
        {
            BuildEnemy("Magma Imp", EnemyType.Normal, "Sprites/Enemies/Enemy_P3_Imp", 25f, 3f, 1.62f, basePrefab, baseLoot,
                MakeVolleyTrait("Cinder Barrage", EnemyEventTrigger.On50Percent, 35f)),
            BuildEnemy("Void Reaver", EnemyType.Normal, "Sprites/Enemies/Enemy_P3_Reaver", 28f, 3.5f, 1.85f, basePrefab, baseLoot,
                MakeVampiricTrait("Void Siphon", 30f)),
            BuildEnemy("Abyssal Juggernaut", EnemyType.Elite, "Sprites/Enemies/Enemy_P3_Elite", 65f, 5f, 1.80f, basePrefab, baseLoot,
                MakeBarrierTrait("Obsidian Bastion", EnemyEventTrigger.OnSpawned, 30f),
                MakeSummonTrait("Rift Spawn", EnemyEventTrigger.On50Percent, basePrefab, 2)),
            BuildEnemy("Archdemon Malakor", EnemyType.Boss, "Sprites/Enemies/Enemy_P3_Boss", 140f, 7f, 1.72f, basePrefab, baseLoot,
                MakeBarrierTrait("Hellfire Aegis", EnemyEventTrigger.OnSpawned, 30f),
                MakeSacrificeTrait("Blood Pact", EnemyEventTrigger.On50Percent, basePrefab, 2),
                MakeBerserkTrait("Doom Frenzy", 1.75f))
        };
        _planeEnemies[3] = p3;

        _enemiesBuilt = true;
    }

    private EnemyData BuildEnemy(
        string name,
        EnemyType type,
        string spritePath,
        float hp,
        float dmg,
        float attackInterval,
        GameObject prefab,
        LootTable loot,
        params EnemyTrait[] traits)
    {
        EnemyData ed = ScriptableObject.CreateInstance<EnemyData>();
        ed.name = name.Replace(" ", "");
        ed.hideFlags = HideFlags.DontUnloadUnusedAsset;
        ed.enemyName = name;
        ed.enemyType = type;
        ed.icon = DiceVFXManager.LoadSprite(spritePath);
        ed.maxHealth = hp;
        ed.damage = dmg;
        ed.attackInterval = attackInterval;
        ed.prefab = prefab;
        ed.lootTable = loot;
        ed.traits = new List<EnemyTrait>();
        if (traits != null)
        {
            foreach (var t in traits)
            {
                if (t != null) ed.traits.Add(t);
            }
        }
        return ed;
    }

    private ArcaneBarrierTrait MakeBarrierTrait(string title, EnemyEventTrigger trig, float pct)
    {
        var t = ScriptableObject.CreateInstance<ArcaneBarrierTrait>();
        t.hideFlags = HideFlags.DontUnloadUnusedAsset;
        t.traitName = title;
        t.triggerEvent = trig;
        t.barrierPercent = pct;
        t.icon = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Barrier");
        string when = trig == EnemyEventTrigger.OnSpawned ? "On spawn" : "At 50% HP";
        t.description = $"{when}, gains a Shield equal to {pct:F0}% of Max HP.";
        return t;
    }

    private RapidVolleyTrait MakeVolleyTrait(string title, EnemyEventTrigger trig, float speedPct)
    {
        var t = ScriptableObject.CreateInstance<RapidVolleyTrait>();
        t.hideFlags = HideFlags.DontUnloadUnusedAsset;
        t.traitName = title;
        t.triggerEvent = trig;
        t.speedBoostPercent = speedPct;
        t.icon = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Volley");
        string when = trig == EnemyEventTrigger.On25Percent ? "At 25% HP" : "At 50% HP";
        t.description = $"{when}, accelerates attack speed by +{speedPct:F0}%.";
        return t;
    }

    private RegenerationTrait MakeRegenTrait(string title, EnemyEventTrigger trig, float pct)
    {
        var t = ScriptableObject.CreateInstance<RegenerationTrait>();
        t.hideFlags = HideFlags.DontUnloadUnusedAsset;
        t.traitName = title;
        t.triggerEvent = trig;
        t.healPercent = pct;
        t.icon = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Regen");
        string when = trig == EnemyEventTrigger.On25Percent ? "At 25% HP" : "At 50% HP";
        t.description = $"{when}, regenerates {pct:F0}% of Max HP.";
        return t;
    }

    private BerserkerTrait MakeBerserkTrait(string title, float mult)
    {
        var t = ScriptableObject.CreateInstance<BerserkerTrait>();
        t.hideFlags = HideFlags.DontUnloadUnusedAsset;
        t.traitName = title;
        t.triggerEvent = EnemyEventTrigger.On50Percent;
        t.attackSpeedMultiplier = mult;
        t.icon = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Berserker");
        t.description = $"At 50% HP, enters a frenzy and attacks {mult:F2}x faster.";
        return t;
    }

    private VampiricTrait MakeVampiricTrait(string title, float pct)
    {
        var t = ScriptableObject.CreateInstance<VampiricTrait>();
        t.hideFlags = HideFlags.DontUnloadUnusedAsset;
        t.traitName = title;
        t.triggerEvent = EnemyEventTrigger.OnAttack;
        t.lifestealPercent = pct;
        t.icon = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Vampiric");
        t.description = $"Heals for {pct:F0}% of damage dealt on every attack.";
        return t;
    }

    private SummonMinionsTrait MakeSummonTrait(string title, EnemyEventTrigger trig, GameObject prefab, int count)
    {
        var t = ScriptableObject.CreateInstance<SummonMinionsTrait>();
        t.hideFlags = HideFlags.DontUnloadUnusedAsset;
        t.traitName = title;
        t.triggerEvent = trig;
        t.minionPrefab = prefab;
        t.minionCount = count;
        t.icon = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Summon");
        t.description = $"At 50% HP, summons {count} Void Minions as reinforcements.";
        return t;
    }

    private TrollsSacrificeTrait MakeSacrificeTrait(string title, EnemyEventTrigger trig, GameObject prefab, int count)
    {
        var t = ScriptableObject.CreateInstance<TrollsSacrificeTrait>();
        t.hideFlags = HideFlags.DontUnloadUnusedAsset;
        t.traitName = title;
        t.triggerEvent = trig;
        t.pawnPrefab = prefab;
        t.pawnCount = count;
        t.icon = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Sacrifice");
        t.description = $"At 50% HP, summons {count} Sacrificial Pawns and becomes IMMUNE until they fall.";
        return t;
    }
}
