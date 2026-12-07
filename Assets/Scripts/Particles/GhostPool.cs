using System.Collections.Generic;
using UnityEngine;

public static class GhostPool
{
    private static readonly Dictionary<Ghost, List<Ghost>> pools = new Dictionary<Ghost, List<Ghost>>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => pools.Clear();
    public static Ghost Spawn(Ghost prefab, Vector3 position)
    {
        if (prefab == null) return null;
        if (!pools.TryGetValue(prefab, out var pool)) pools[prefab] = pool = new List<Ghost>();
        pool.RemoveAll(ghost => ghost == null);
        Ghost instance = pool.Find(ghost => !ghost.gameObject.activeSelf);
        if (instance == null) { instance = Object.Instantiate(prefab, position, Quaternion.identity); pool.Add(instance); }
        instance.Launch(position);
        return instance;
    }
}
