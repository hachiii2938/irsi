using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds Player.prefab from Assets/Art/Characters/Player/PlayerCharacter.fbx —
/// the character's OWN rig with its OWN baked walk clip (mixamo.com.003_remap,
/// baked in Blender; no external animation sources).
/// Generic rig + CreateFromThisModel: skeleton, skin and clip stay self-consistent.
/// Walk = FBX clip (loop, root XZ locked — the source clip moves forward).
/// Idle = frame 1 of the same clip, frozen.
/// Menu: IRSI > Setup New Player (Own Walk)
/// </summary>
public static class IRSI_SetupNewPlayer
{
    private const string PlayerFolder = "Assets/Art/Characters/Player";
    private const string CharFbxPath = PlayerFolder + "/PlayerCharacter.fbx";
    private const string AnimFolder = PlayerFolder + "/Anims";
    private const string ControllerPath = AnimFolder + "/PlayerAnimator.controller";
    private const string PlayerPrefabPath = "Assets/Art/Prefabs/Player.prefab";

    [MenuItem("IRSI/Setup New Player (Humanoid)")]
    [MenuItem("IRSI/Setup New Player (Own Walk)")]
    public static void SetupNewPlayer()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Stop Play mode first.");
            return;
        }

        RebuildPlayerPrefabOnly();
        ResyncPlayersInScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[IRSI] Player rebuilt from own-rig FBX. Prefab: " + PlayerPrefabPath);
    }

    public static void RebuildPlayerPrefabOnly()
    {
        Directory.CreateDirectory(AnimFolder);
        AssetDatabase.Refresh();

        if (AssetDatabase.LoadAssetAtPath<GameObject>(CharFbxPath) == null)
        {
            Debug.LogError("[IRSI] Missing character FBX: " + CharFbxPath);
            return;
        }

        // Remove legacy extracted clips (Meshy muscle clips) — clips now live inside the FBX.
        TrashIfExists(AnimFolder + "/PlayerWalk.anim");
        TrashIfExists(AnimFolder + "/PlayerIdle.anim");

        ConfigureGeneric(CharFbxPath);

        var walk = FindClip(CharFbxPath, "Walk");
        var idle = FindClip(CharFbxPath, "Idle");
        if (walk == null)
        {
            Debug.LogWarning("[IRSI] Walk clip missing in FBX — bob fallback.");
            walk = CreateBobWalk(AnimFolder + "/PlayerWalk.anim");
        }
        if (idle == null) idle = walk;

        var controller = CreateLocomotionController(idle, walk);
        RebuildPlayerPrefab(controller);
    }

    private static void TrashIfExists(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
        {
            AssetDatabase.MoveAssetToTrash(path);
            Debug.Log("[IRSI] Trashed legacy clip: " + path);
        }
    }

    private static void ConfigureGeneric(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError("[IRSI] FBX missing: " + path);
            return;
        }
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        try
        {
            var bakeProp = typeof(ModelImporter).GetProperty("bakeAxisConversion");
            if (bakeProp != null && bakeProp.CanWrite)
                bakeProp.SetValue(importer, true);
        }
        catch { /* ignore */ }

        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();

        // Two clips from the single baked take: Walk (full, loop, XZ locked) + Idle (frame 1 frozen).
        // defaultClipAnimations is only reliable AFTER a reimport with importAnimation on.
        importer = AssetImporter.GetAtPath(path) as ModelImporter;
        var defaults = importer != null ? importer.defaultClipAnimations : null;
        if (defaults != null && defaults.Length > 0)
        {
            // Prefer the WalkBaked take (visual-keyed bake in Blender); fall back to the first.
            var take = defaults[0];
            foreach (var t in defaults)
                if (t.takeName.Contains("WalkBaked")) { take = t; break; }
            importer.clipAnimations = new[]
            {
                new ModelImporterClipAnimation
                {
                    name = "Walk",
                    takeName = take.takeName,
                    firstFrame = take.firstFrame,
                    lastFrame = take.lastFrame,
                    loopTime = true,
                    lockRootPositionXZ = true,
                    lockRootHeightY = false,
                    keepOriginalPositionY = true,
                    lockRootRotation = true,
                    keepOriginalOrientation = true,
                },
                new ModelImporterClipAnimation
                {
                    name = "Idle",
                    takeName = take.takeName,
                    firstFrame = take.firstFrame,
                    lastFrame = take.firstFrame + 1, // 0-length clips are discarded by Unity
                    loopTime = false,
                    lockRootPositionXZ = true,
                    lockRootHeightY = true,
                    keepOriginalPositionY = true,
                    lockRootRotation = true,
                    keepOriginalOrientation = true,
                },
            };
            Debug.Log($"[IRSI] Clips from take '{take.takeName}' frames {take.firstFrame}-{take.lastFrame}");
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
        }
        else
        {
            Debug.LogWarning("[IRSI] No takes found in FBX after reimport — listing clips for diagnosis:");
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                if (a is AnimationClip c)
                    Debug.Log("[IRSI]   clip asset: " + c.name + " len=" + c.length);
        }
    }

    private static AnimationClip FindClip(string fbxPath, string clipName)
    {
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            if (a is AnimationClip c && c.name == clipName && !c.name.StartsWith("__preview"))
                return c;
        return null;
    }

    private static AnimationClip CreateBobWalk(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
            AssetDatabase.DeleteAsset(path);
        var clip = new AnimationClip { name = "PlayerWalk", frameRate = 30f };
        var bob = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.25f, 0.08f),
            new Keyframe(0.5f, 0f), new Keyframe(0.75f, 0.08f), new Keyframe(1f, 0f));
        clip.SetCurve("", typeof(Transform), "localPosition.y", bob);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, path);
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
    }

    private static AnimatorController CreateLocomotionController(AnimationClip idle, AnimationClip walk)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            AssetDatabase.DeleteAsset(ControllerPath);

        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        var sm = controller.layers[0].stateMachine;
        var existing = sm.states;
        for (int i = existing.Length - 1; i >= 0; i--)
            sm.RemoveState(existing[i].state);

        var idleState = sm.AddState("Idle", new Vector3(200, 80, 0));
        idleState.motion = idle;
        idleState.writeDefaultValues = false;
        var walkState = sm.AddState("Walk", new Vector3(440, 80, 0));
        walkState.motion = walk;
        walkState.writeDefaultValues = false;
        // Clip ground speed ~2.6 u/s at 4m scale vs moveSpeed 7 -> speed up gait to reduce foot sliding.
        walkState.speed = 2.0f;
        sm.defaultState = idleState;

        var toWalk = idleState.AddTransition(walkState);
        toWalk.hasExitTime = false;
        toWalk.duration = 0.15f;
        toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        var toIdle = walkState.AddTransition(idleState);
        toIdle.hasExitTime = false;
        toIdle.duration = 0.3f; // softer landing into the frozen idle frame
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void RebuildPlayerPrefab(RuntimeAnimatorController controller)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(CharFbxPath);
        if (model == null)
        {
            Debug.LogError("[IRSI] Character FBX not found: " + CharFbxPath);
            return;
        }

        var root = new GameObject("Player");
        root.tag = "Player";
        var cc = root.AddComponent<CharacterController>();
        root.AddComponent<PlayerMovement>();
        root.AddComponent<LightFrequencyController>();
        root.AddComponent<PlayerAnimDriver>();

        var orient = new GameObject("CharacterOrient");
        orient.transform.SetParent(root.transform, false);

        var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
        if (visual == null) visual = Object.Instantiate(model);
        visual.name = "CharacterVisual";
        visual.transform.SetParent(orient.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;

        var bestRot = PickUprightRotation(visual);
        // CharacterController LookRotation moves along +Z. Flip yaw only if the mesh
        // itself faces -Z (detected via foot->toe direction, mesh-specific).
        bool flip = NeedsYawFlip(visual);
        orient.transform.localRotation = bestRot * (flip ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity);
        Debug.Log("[IRSI] Player yaw flip: " + flip);

        var bounds = EncapsulateRenderers(orient);
        float height = Mathf.Max(bounds.size.y, 0.01f);
        // Islands are ~40 units wide; ~4m character reads better than real-world 1.65m.
        const float targetHeight = 4.0f;
        float scale = targetHeight / height;
        orient.transform.localScale = Vector3.one * scale;

        bounds = EncapsulateRenderers(orient);
        orient.transform.localPosition = new Vector3(0f, -bounds.min.y, 0f);

        bounds = EncapsulateRenderers(root);
        cc.height = Mathf.Clamp(bounds.size.y, 2.0f, 5.0f);
        cc.radius = Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.z) * 0.22f, 0.4f, 1.0f);
        cc.center = new Vector3(0f, cc.height * 0.5f, 0f);
        // 4m character: default stepOffset 0.3 / slope 45 (tuned for 1.8m humans) blocks on
        // portal base tiers and path lips. Scale to the character.
        cc.stepOffset = 0.7f;
        cc.slopeLimit = 55f;

        var animator = visual.GetComponentInChildren<Animator>();
        if (animator == null) animator = visual.AddComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.runtimeAnimatorController = controller;
        animator.enabled = true;

        foreach (var nested in visual.GetComponentsInChildren<Animator>(true))
        {
            if (nested == animator) continue;
            nested.enabled = false;
            nested.runtimeAnimatorController = null;
        }

        foreach (var smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            smr.updateWhenOffscreen = true;
            smr.skinnedMotionVectors = false;
            smr.quality = SkinQuality.Bone4;
        }

        var driver = root.GetComponent<PlayerAnimDriver>();
        var dso = new SerializedObject(driver);
        var animProp = dso.FindProperty("animator");
        if (animProp != null) animProp.objectReferenceValue = animator;
        dso.ApplyModifiedPropertiesWithoutUndo();

        Directory.CreateDirectory("Assets/Art/Prefabs");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) != null)
            AssetDatabase.DeleteAsset(PlayerPrefabPath);
        PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        Object.DestroyImmediate(root);
        Debug.Log("[IRSI] Player prefab rebuilt: " + PlayerPrefabPath);
    }

    /// <summary>
    /// True if the mesh faces -Z in its local space (toes behind the heel),
    /// meaning the visual needs a 180° yaw so the chest faces +Z travel.
    /// Falls back to flip=true (this character's Blender FBX faces -Z).
    /// </summary>
    private static bool NeedsYawFlip(GameObject visual)
    {
        var anim = visual.GetComponentInChildren<Animator>();
        if (anim == null || !anim.isHuman) return true; // this character's FBX faces -Z
        var foot = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
        var toes = anim.GetBoneTransform(HumanBodyBones.LeftToes);
        if (foot == null || toes == null) return true;
        var dir = visual.transform.InverseTransformDirection(toes.position - foot.position);
        return dir.z < 0f;
    }

    private static Quaternion PickUprightRotation(GameObject visual)
    {
        var candidates = new[]
        {
            Quaternion.identity,
            Quaternion.Euler(-90f, 0f, 0f),
            Quaternion.Euler(90f, 0f, 0f),
            Quaternion.Euler(0f, 0f, 90f),
            Quaternion.Euler(0f, 0f, -90f),
            Quaternion.Euler(-90f, 180f, 0f),
        };

        float bestY = -1f;
        Quaternion best = Quaternion.identity;
        var parent = visual.transform.parent;
        foreach (var rot in candidates)
        {
            parent.localRotation = rot;
            var b = EncapsulateRenderers(parent.gameObject);
            if (b.size.y > bestY)
            {
                bestY = b.size.y;
                best = rot;
            }
        }
        parent.localRotation = best;
        Debug.Log($"[IRSI] Player upright euler={best.eulerAngles} height={bestY:F2}");
        return best;
    }

    private static Bounds EncapsulateRenderers(GameObject go)
    {
        var rends = go.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        return b;
    }

    private static void ResyncPlayersInScenes()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (prefab == null) return;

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
            Vector3 pos = new Vector3(0f, 0.1f, 0f);
            Quaternion rot = Quaternion.identity;
            var old = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
            var oldPos = old != null ? old.transform.position.ToString() : "NULL";
            if (old != null)
            {
                pos = old.transform.position;
                rot = old.transform.rotation;
                Object.DestroyImmediate(old);
            }
            Debug.Log($"[IRSI] Resync {path}: old={oldPos} -> new={pos}");
            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            player.name = "Player";
            player.tag = "Player";
            player.transform.SetPositionAndRotation(pos, rot);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        EditorSceneManager.OpenScene("Assets/Scenes/MainIslandScene.unity", OpenSceneMode.Single);
    }
}
