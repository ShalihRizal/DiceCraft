#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

public static class FindMissingScriptsUtility
{
    [InitializeOnLoadMethod]
    [MenuItem("DiceCraft/Find and Clean Missing Scripts")]
    public static void FindAndCleanMissingScripts()
    {
        int totalFound = 0;
        int totalRemoved = 0;

        // 1. Scan loaded scenes
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
        {
            var scene = EditorSceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;

            bool sceneDirty = false;
            foreach (var root in scene.GetRootGameObjects())
            {
                ScanAndClean(root, scene.path, ref totalFound, ref totalRemoved, ref sceneDirty);
            }

            if (sceneDirty)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        // 2. Scan all project scenes on disk
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
        foreach (string guid in sceneGuids)
        {
            string scenePath = AssetDatabase.GUIDToAssetPath(guid);
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            bool sceneDirty = false;

            foreach (var root in scene.GetRootGameObjects())
            {
                ScanAndClean(root, scenePath, ref totalFound, ref totalRemoved, ref sceneDirty);
            }

            if (sceneDirty)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[Cleaned Missing Scripts] Cleaned and saved scene: {scenePath}");
            }

            // Only close if it's not the primary active scene
            if (EditorSceneManager.sceneCount > 1 && scene != EditorSceneManager.GetActiveScene())
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // 3. Scan all prefabs in Assets/
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        foreach (string guid in prefabGuids)
        {
            string prefabPath = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) continue;

            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(prefab);
            if (count > 0)
            {
                totalFound += count;
                int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(prefab);
                totalRemoved += removed;
                EditorUtility.SetDirty(prefab);
                Debug.Log($"[Cleaned Missing Scripts] Removed {removed} missing script(s) from prefab: '{prefabPath}'");
            }

            // Also check children of prefab
            bool childDirty = false;
            foreach (Transform child in prefab.transform)
            {
                ScanAndClean(child.gameObject, prefabPath, ref totalFound, ref totalRemoved, ref childDirty);
            }
            if (childDirty)
            {
                EditorUtility.SetDirty(prefab);
            }
        }

        if (totalRemoved > 0)
        {
            AssetDatabase.SaveAssets();
            Debug.Log($"==== CLEANUP FINISHED: Found {totalFound} missing script references, cleaned {totalRemoved} successfully! ====");
        }
        else
        {
            Debug.Log("==== CLEANUP CHECK: No orphaned missing scripts detected in scenes or prefabs. ====");
        }
    }

    private static void ScanAndClean(GameObject go, string assetPath, ref int totalFound, ref int totalRemoved, ref bool isDirty)
    {
        if (go == null) return;

        int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
        if (count > 0)
        {
            totalFound += count;
            int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            totalRemoved += removed;
            isDirty = true;
            Debug.LogWarning($"[Missing Script] Removed {removed} missing script(s) from GameObject '{go.name}' in '{assetPath}'");
        }

        for (int i = 0; i < go.transform.childCount; i++)
        {
            Transform child = go.transform.GetChild(i);
            if (child != null)
            {
                ScanAndClean(child.gameObject, assetPath, ref totalFound, ref totalRemoved, ref isDirty);
            }
        }
    }
}
#endif
