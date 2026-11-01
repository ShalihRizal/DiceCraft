// [UNITY-SKILL:SPRITEATLAS]
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace DiceCraft.Editor
{
    public static class SpriteAtlasGeneratorTool
    {
        [MenuItem("Tools/DiceCraft/Generate Sprite Atlases", priority = 100)]
        public static void GenerateAllSpriteAtlases()
        {
            GenerateAtlasForCategory("Assets/Resources/Sprites/Dice", "Assets/Resources/Sprites/DiceAtlas.spriteatlasv2");
            GenerateAtlasForCategory("Assets/Resources/Sprites/Relics", "Assets/Resources/Sprites/RelicAtlas.spriteatlasv2");
            GenerateAtlasForCategory("Assets/Resources/Sprites/Enemies", "Assets/Resources/Sprites/EnemyAtlas.spriteatlasv2");
            GenerateAtlasForCategory("Assets/Resources/Sprites/VFX", "Assets/Resources/Sprites/VFXAtlas.spriteatlasv2");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("✅ [SpriteAtlas] Generated and configured all Sprite Atlases successfully!");
        }

        private static void GenerateAtlasForCategory(string folderPath, string outputPath)
        {
            if (!Directory.Exists(folderPath))
            {
                Debug.LogWarning($"[SpriteAtlas] Folder not found: {folderPath}");
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folderPath });
            if (guids == null || guids.Length == 0)
            {
                Debug.LogWarning($"[SpriteAtlas] No sprites found in: {folderPath}");
                return;
            }

            var sprites = new Object[guids.Length];
            for (int i = 0; i < guids.Length; i++)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            }

            var atlasAsset = new SpriteAtlasAsset();
            atlasAsset.Add(sprites);
            SpriteAtlasAsset.Save(atlasAsset, outputPath);
            AssetDatabase.ImportAsset(outputPath);

            var importer = AssetImporter.GetAtPath(outputPath) as SpriteAtlasImporter;
            if (importer != null)
            {
                importer.includeInBuild = true;
                var packingSettings = importer.packingSettings;
                packingSettings.enableTightPacking = false; // standard quad packing for UI/grid sprites prevents seam bleeding
                packingSettings.enableRotation = false;
                packingSettings.padding = 4;
                importer.packingSettings = packingSettings;
                importer.SaveAndReimport();
            }

            Debug.Log($"✅ [SpriteAtlas] Created {outputPath} with {sprites.Length} sprites.");
        }
    }
}
