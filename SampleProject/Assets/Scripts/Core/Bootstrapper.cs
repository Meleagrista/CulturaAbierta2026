using UnityEngine;

public static class Bootstrapper
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        // EventManager must exist before GameManager subscribes to it.
        Spawn("Managers/EventManager");
        Spawn("Managers/GameManager");
        // UI button sounds, used by every screen (kept across scenes, like the managers above).
        Spawn("Managers/UIAudioManager");
        // Music sounds, used by every screen (kept across scenes, like the managers above).
        Spawn("Managers/MusicManager");
        // Combat sounds (attacks, passives), kept across scenes like the managers above.
        Spawn("Managers/UnitAudioManager");
    }

    private static void Spawn(string path)
    {
        GameObject prefab = Resources.Load<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogWarning($"Bootstrapper: missing prefab at Resources/{path}. Run Tools > Template > Build Sample Content.");
            return;
        }

        Object.Instantiate(prefab).name = prefab.name;
    }
}
