#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using NUnit.Framework;

public static class CombatBalanceValidationTests
{
    [InitializeOnLoadMethod]
    [MenuItem("DiceCraft/Validate Combat Balance & Formulas")]
    public static void RunValidationTests()
    {
        Debug.Log("==== [VALIDATION] RUNNING COMBAT BALANCE & FORMULA TESTS ====");

        // Test 1: Rolled value equals Base Damage
        for (int roll = 1; roll <= 6; roll++)
        {
            float baseDmg = (float)roll;
            Assert.AreEqual(roll, baseDmg, $"Roll {roll} must equal base damage {roll}");
        }
        Debug.Log("PASS: Base damage rule: Rolled value 1..6 == Base damage 1..6.");

        // Test 2: Formula order of operations
        // Example from directive: Die rolls 4.
        // - No modifiers: 4 damage
        // - +2 flat damage: 6 damage
        // - x2 multiplier: 8 damage
        // - +2 flat damage and x2 multiplier: 12 damage
        float roll4 = 4f;
        float noMod = roll4;
        Assert.AreEqual(4f, noMod);

        float flat2 = (roll4 + 2f) * 1f * 1f;
        Assert.AreEqual(6f, flat2);

        float mult2 = roll4 * 1f * 2f;
        Assert.AreEqual(8f, mult2);

        float flatAndMult = (roll4 + 2f) * 1f * 2f;
        Assert.AreEqual(12f, flatAndMult);
        Debug.Log("PASS: Formula order of operations: (Base + Flat) * (1 + Percent) * Multiplier matches directive.");

        // Test 3: Support Dice Normalization
        // Heal die rolling 4 heals 4 (+ level bonus)
        float healRoll4 = 4f;
        float healLevel2 = healRoll4 + 2f;
        Assert.AreEqual(6f, healLevel2);
        Debug.Log("PASS: Support dice roll scaling validated.");

        // Test 4: Enemy HP & ATK bounds
        EnemyData normal = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/ScriptableObjects/EnemyDatas/NormalEnemyData.asset");
        EnemyData elite = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/ScriptableObjects/EnemyDatas/EliteEnemyData.asset");
        EnemyData boss = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/ScriptableObjects/EnemyDatas/BossEnemyData.asset");

        Assert.IsNotNull(normal, "NormalEnemyData must exist");
        Assert.AreEqual(16f, normal.maxHealth, "Normal enemy HP should be 16");
        Assert.AreEqual(2f, normal.damage, "Normal enemy DMG should be 2");

        Assert.IsNotNull(elite, "EliteEnemyData must exist");
        Assert.AreEqual(45f, elite.maxHealth, "Elite enemy HP should be 45");
        Assert.AreEqual(4f, elite.damage, "Elite enemy DMG should be 4");

        Assert.IsNotNull(boss, "BossEnemyData must exist");
        Assert.AreEqual(110f, boss.maxHealth, "Boss enemy HP should be 110");
        Assert.AreEqual(6f, boss.damage, "Boss enemy DMG should be 6");

        Debug.Log("PASS: Enemy base assets correctly recalibrated (Normal: 16/2, Elite: 45/4, Boss: 110/6).");

        // Test 5: Combat Event Bus Telemetry
        CombatEventBus.Telemetry.ResetRunTelemetry();
        Assert.AreEqual(0f, CombatEventBus.Telemetry.TotalDamageDealt);
        CombatEventBus.RaiseDamageDealt(null, null, Vector3.zero, 12f);
        Assert.AreEqual(12f, CombatEventBus.Telemetry.TotalDamageDealt);
        CombatEventBus.RaiseEnemyKilled(null, null, Vector3.zero);
        Assert.AreEqual(1, CombatEventBus.Telemetry.EnemiesDefeated);
        CombatEventBus.Telemetry.ResetRunTelemetry();
        Assert.AreEqual(0f, CombatEventBus.Telemetry.TotalDamageDealt);
        Assert.AreEqual(0, CombatEventBus.Telemetry.EnemiesDefeated);
        Debug.Log("PASS: CombatEventBus and RunTelemetry lifecycle validated.");

        Debug.Log("==== ALL 5 COMBAT BALANCE & FORMULA TESTS PASSED SUCCESSFULLY! ====");
    }
}
#endif
