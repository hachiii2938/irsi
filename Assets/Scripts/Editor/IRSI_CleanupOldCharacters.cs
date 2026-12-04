using UnityEditor;
using UnityEngine;

/// <summary>
/// Moves all superseded character assets to the macOS Trash (recoverable).
/// Keeps: Assets/Art/Characters/Player/ (new character + muscle clips) and
/// Assets/Art/Characters/character_3d_model_rig.blend (latest rig source).
/// Menu: IRSI > Cleanup Old Character Assets
/// </summary>
public static class IRSI_CleanupOldCharacters
{
    [MenuItem("IRSI/Cleanup Old Character Assets")]
    public static void Cleanup()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Stop Play mode first.");
            return;
        }

        var targets = new[]
        {
            // Old Meshy character + animation FBXs (Walk/Alert clips already extracted to Player/Anims/)
            "Assets/Art/Characters/Meshy_AI_tripo_convert_18b8827_biped",
            // Old unrigged tripo FBX (not used by the new rig blend)
            "Assets/Art/Characters/character_3d_model",
            // Old textures folder (textures are now packed inside the rig blend and copied to Player/Textures/)
            "Assets/Art/Characters/character_3d_model_updated",
            // Old Generic-rig .anim files + old PlayerAnimator.controller
            "Assets/Art/Characters/Animations",
            // Old player build script (replaced by IRSI_SetupNewPlayer)
            "Assets/Scripts/Editor/IRSI_FixPlayerCharacter.cs",
            // Disabled legacy bootstrap component — no scene references
            "Assets/Scripts/Systems/PlayerCharacterBootstrap.cs",
            // Old Meshy preview blend + painted texture (unreferenced)
            "Assets/Art/Characters/Meshy_character_preview.blend",
            "Assets/Art/Characters/Meshy_character_preview.blend1",
            "Assets/Art/Characters/PaintTextures",
        };

        foreach (var path in targets)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) == null &&
                !AssetDatabase.IsValidFolder(path))
            {
                Debug.Log("[IRSI] Skip (not found): " + path);
                continue;
            }
            if (AssetDatabase.MoveAssetToTrash(path))
                Debug.Log("[IRSI] Trashed: " + path);
            else
                Debug.LogError("[IRSI] FAILED to trash: " + path);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[IRSI] Old character cleanup done. Kept: Assets/Art/Characters/Player/ + character_3d_model_rig.blend");
    }
}
