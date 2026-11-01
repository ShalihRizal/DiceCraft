using UnityEngine;
using System.Collections.Generic;
using TheBazaarFramework;

public enum DiceTag { None, Melee, Ranged, Magic, Fire, Ice, Light, Dark, Support, Living, Mechanical, Object }

[System.Serializable]
public struct DiceTierData {
    public float baseDamage;
    public float flatDamageBonus;
    public float baseFireInterval;
    public float diceCritChance;
    public float projectileSpeed;
    public int costUpgradeToNext;
}

[CreateAssetMenu(fileName = "NewDiceData", menuName = "Dice/Dice Data")]
public class DiceData : ScriptableObject
{
    public string diceName;
    [TextArea(2, 5)]
    public string description;
    public Sprite[] upgradeSprites;
    public GameObject prefab;
    public DiceRarity rarity;
    public int sides = 6;
    [Tooltip("Legacy field; normalized combat derives base damage from rolled pips (1-6).")]
    public float baseDamage;
    [Tooltip("Flat bonus added to the rolled pip.")]
    public float flatDamageBonus = 0f;
    public float baseFireInterval = 2f;
    public float projectileSpeed = 10f;
    public int cost;
    public float luck = 0f;
    public float diceCritChance = 0f;

    [Header("Passive Behavior")]
    public DicePassive passive; // 🎯 Reference to a ScriptableObject

    [Header("Upgrade")]
    public int maxUpgradeLevel = 3;

    [Header("Behavior")]
    public bool canAttack = true;

    [Header("Visual Effects")]
    public GameObject vfxIdle;
    public GameObject vfxSpawn;
    public GameObject vfxDestroy;
    public GameObject vfxSold;
    public GameObject vfxBought;
    public GameObject vfxDrag;
    public GameObject vfxDrop;
    public GameObject vfxMerge;
    public GameObject vfxPassive;

    [Header("Tags & Scaling")]
    public List<DiceTag> tags = new List<DiceTag>();
    public DiceTierData[] tierScaling;

    [Header("Abilities (Modular Graph)")]
    [SerializeReference]
    public List<TAbility> abilities = new List<TAbility>();

    public bool HasTag(DiceTag tag) => tags != null && tags.Contains(tag);
}
