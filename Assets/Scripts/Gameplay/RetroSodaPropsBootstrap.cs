using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 主島場景自動載入 RetroSodaTV_Props（Resources/RetroProps/RetroSodaTV_Props），並替電視加上碰撞與互動。
/// </summary>
public class RetroSodaPropsBootstrap : MonoBehaviour
{
    /// <summary>
    /// 若 FBX 內仍帶 Blender 遠端座標（例如 X≈28，超出主島地面 ±10），預設改為「移到玩家附近島面」才看得到。
    /// </summary>
    [SerializeField] private bool repositionToIslandNearPlayer = true;

    [SerializeField] private Vector3 offsetFromPlayer = new Vector3(4f, 0f, 5f);

    [SerializeField] private Vector3 spawnWorldPosition = Vector3.zero;

    [SerializeField] private Vector3 spawnEulerAngles = Vector3.zero;

    [Tooltip("場景裡已有 RetroSodaTV_Props 時：false＝完全保留你在編輯器裡調的位置／子物件偏移；true＝每次 Play 再自動貼到玩家附近草坪。")]
    [SerializeField] private bool snapExistingInstanceInScene = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void TrySpawn()
    {
        if (SceneManager.GetActiveScene().name != SceneNames.MainIsland)
            return;

        var go = new GameObject(nameof(RetroSodaPropsBootstrap));
        go.AddComponent<RetroSodaPropsBootstrap>();
    }

    private void Start()
    {
        if (SceneManager.GetActiveScene().name != SceneNames.MainIsland)
        {
            Destroy(gameObject);
            return;
        }

        var existing = GameObject.Find("RetroSodaTV_Props");
        GameObject instanceGo;

        if (existing != null)
        {
            instanceGo = existing;
            if (snapExistingInstanceInScene && repositionToIslandNearPlayer)
                MoveGroupOntoIslandNearPlayer(instanceGo.transform, offsetFromPlayer);

            EnsureInteractableComponents(instanceGo.transform);
            Destroy(gameObject);
            return;
        }

        var prefab = Resources.Load<GameObject>("RetroProps/RetroSodaTV_Props");
        if (prefab == null)
        {
            foreach (var o in Resources.LoadAll<GameObject>("RetroProps"))
            {
                if (o != null && o.name.IndexOf("RetroSodaTV", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    prefab = o;
                    break;
                }
            }
        }

        if (prefab == null)
        {
            Debug.LogWarning("[RetroSoda] 找不到 Resources/RetroProps/RetroSodaTV_Props。請確認 FBX 已匯入且位於 Resources。");
            Destroy(gameObject);
            return;
        }

        instanceGo = Instantiate(prefab);
        instanceGo.name = "RetroSodaTV_Props";
        instanceGo.transform.SetPositionAndRotation(spawnWorldPosition, Quaternion.Euler(spawnEulerAngles));

        if (repositionToIslandNearPlayer)
            MoveGroupOntoIslandNearPlayer(instanceGo.transform, offsetFromPlayer);

        EnsureInteractableComponents(instanceGo.transform);

        Destroy(gameObject);
    }

    private static void EnsureInteractableComponents(Transform root)
    {
        var tv = FindDeepChild(root, "Prop_RetroTV");
        if (tv == null)
        {
            Debug.LogWarning("[RetroSoda] 找不到 Prop_RetroTV，請檢查 FBX 階層。");
            return;
        }
        if (tv.GetComponent<Collider>() == null)
        {
            var box = tv.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.17f, 0f);
            box.size = new Vector3(0.55f, 0.4f, 0.4f);
        }

        if (tv.GetComponent<RetroTVInteractable>() == null)
            tv.gameObject.AddComponent<RetroTVInteractable>();
    }

    private static Transform FindDeepChild(Transform parent, string name)
    {
        if (parent.name == name)
            return parent;
        for (var i = 0; i < parent.childCount; i++)
        {
            var r = FindDeepChild(parent.GetChild(i), name);
            if (r != null)
                return r;
        }

        return null;
    }

    private static void MoveGroupOntoIslandNearPlayer(Transform root, Vector3 fromPlayerOffset)
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            player = GameObject.Find("Player");
        var targetXZ = player != null
            ? player.transform.position + fromPlayerOffset
            : new Vector3(6f, 0f, 5f);

        var renders = root.GetComponentsInChildren<Renderer>();
        if (renders == null || renders.Length == 0)
        {
            Debug.LogWarning("[RetroSoda] 沒有 Renderer，無法對齊島面位置。");
            return;
        }

        var b = renders[0].bounds;
        for (var i = 1; i < renders.Length; i++)
            b.Encapsulate(renders[i].bounds);
        var center = b.center;

        var deltaXz = new Vector3(targetXZ.x - center.x, 0f, targetXZ.z - center.z);
        root.position += deltaXz;
        Physics.SyncTransforms();
        b = renders[0].bounds;
        for (var i = 1; i < renders.Length; i++)
            b.Encapsulate(renders[i].bounds);

        var groundY = TryRaycastGroundY(new Vector3(targetXZ.x, 0f, targetXZ.z), b.center);
        if (groundY.HasValue)
        {
            b = renders[0].bounds;
            for (var i = 1; i < renders.Length; i++)
                b.Encapsulate(renders[i].bounds);
            var lift = groundY.Value - b.min.y + 0.02f;
            root.position += new Vector3(0f, lift, 0f);
        }
        else
        {
            var island = GameObject.Find("MainIsland");
            if (island != null)
            {
                var surf = island.transform.position.y;
                b = renders[0].bounds;
                for (var i = 1; i < renders.Length; i++)
                    b.Encapsulate(renders[i].bounds);
                root.position += new Vector3(0f, surf - b.min.y + 0.02f, 0f);
            }
            else
                root.position += new Vector3(0f, 0.06f, 0f);
        }
    }

    /// <summary>從高空向下射線，優先取用 MainIsland .mesh collider。</summary>
    private static float? TryRaycastGroundY(Vector3 targetXz, Vector3 boundsCenterFallback)
    {
        var from = new Vector3(targetXz.x, 200f, targetXz.z);
        const float maxDist = 250f;
        var hits = Physics.RaycastAll(from, Vector3.down, maxDist, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var h in hits)
        {
            var n = h.collider != null ? h.collider.gameObject.name : "";
            if (n.IndexOf("MainIsland", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return h.point.y;
        }

        foreach (var h in hits)
        {
            if (h.normal.y > 0.5f)
                return h.point.y;
        }

        from = new Vector3(boundsCenterFallback.x, 200f, boundsCenterFallback.z);
        hits = Physics.RaycastAll(from, Vector3.down, maxDist, ~0, QueryTriggerInteraction.Ignore);
        if (hits.Length > 0)
        {
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            return hits[0].point.y;
        }

        return null;
    }
}

