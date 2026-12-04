using UnityEngine;

/// <summary>
/// Previously cleared leftover Player on Interior_PlayerHome load.
/// Disabled so the room capsule Player can persist. Keep ClearPlayers for manual editor use if needed.
/// </summary>
public static class ClearPlayerOnHomeEnter
{
    public static void ClearPlayers()
    {
        foreach (var p in Object.FindObjectsOfType<PlayerMovement>())
        {
            if (p != null) Object.Destroy(p.gameObject);
        }
        try
        {
            var tagged = GameObject.FindGameObjectsWithTag("Player");
            foreach (var t in tagged)
            {
                if (t != null) Object.Destroy(t);
            }
        }
        catch (UnityException)
        {
            // Tag may be unused
        }
        var named = GameObject.Find("Player");
        if (named != null) Object.Destroy(named);
    }
}
