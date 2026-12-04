using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Removes "Missing Prefab" placeholder instances (old Player prefab) from all scenes.
/// GameObject.Find cannot see them; they must be removed via PrefabAssetType.MissingAsset.
/// Menu: IRSI > Cleanup Missing Prefab Instances
/// </summary>
public static class IRSI_CleanupMissingPrefabs
{
    [MenuItem("IRSI/Cleanup Missing Prefab Instances")]
    public static void Cleanup()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Stop Play mode first.");
            return;
        }

        var scenes = new[]
        {
            "Assets/Scenes/MainIslandScene.unity",
            "Assets/Scenes/Island1SchoolExterior.unity",
            "Assets/Scenes/Island2HomeExterior.unity",
            "Assets/Scenes/Island3CityExterior.unity",
            "Assets/Scenes/Interior_AffirmationHall.unity",
            "Assets/Scenes/Interior_QuietLounge.unity",
            "Assets/Scenes/Interior_PlayerHome.unity",
            "Assets/Scenes/Interior_SafePavilion.unity",
            "Assets/Scenes/Interior_BottlePier.unity",
            "Assets/Scenes/ActivityAreaScene.unity",
        };

        foreach (var path in scenes)
        {
            if (!File.Exists(path)) continue;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int removed = RemoveMissingPrefabs(scene);
            if (removed > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log($"[IRSI] {path}: removed {removed} missing prefab instance(s)");
        }

        EditorSceneManager.OpenScene("Assets/Scenes/MainIslandScene.unity", OpenSceneMode.Single);
        Debug.Log("[IRSI] Missing prefab cleanup done.");
    }

    private static int RemoveMissingPrefabs(Scene scene)
    {
        int removed = 0;
        // Collect first — DestroyImmediate mutates the root list.
        var roots = scene.GetRootGameObjects();
        var doomed = new System.Collections.Generic.List<GameObject>();
        foreach (var root in roots)
        {
            if (root == null) continue;
            if (PrefabUtility.GetPrefabAssetType(root) == PrefabAssetType.MissingAsset)
                doomed.Add(root);
        }
        foreach (var go in doomed)
        {
            Debug.Log($"[IRSI] Removing missing prefab: {go.name}");
            Object.DestroyImmediate(go);
            removed++;
        }
        return removed;
    }
}
