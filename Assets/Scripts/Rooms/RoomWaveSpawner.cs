using System.Collections.Generic;
using UnityEngine;

public static class RoomWaveSpawner
{
    public static List<GameObject> Spawn(RoomController room, RoomWave wave, float points)
    {
        if (room.spawnArea == null || EnemyPoolSpawner.Instance == null) return new List<GameObject>();
        Player player = Object.FindFirstObjectByType<Player>();
        float distance = RoomModeManager.Instance != null ? Mathf.Max(0f, RoomModeManager.Instance.minimumEnemySpawnDistance) : 5f;
        Vector2 playerPosition = player != null ? (Vector2)player.transform.position : (Vector2)room.EntryPosition;
        float minimumDistanceSquared = distance * distance;
        Bounds bounds = room.spawnArea.bounds;
        List<GameObject> enemies = EnemyPoolSpawner.Instance.ReserveBatch(new SpawnRequest {
            centerPosition = room.EntryPosition, minRadius = 0f,
            maxRadius = Vector2.Distance(room.EntryPosition, bounds.center) + ((Vector2)bounds.extents).magnitude,
            totalPoint = points, ignoreDifficulty = true, statMultiplier = 1f,
            allowedPrefabs = wave.enemyPrefabs,
            enemyDataOverride = prefab => RoomModeManager.Instance != null ? RoomModeManager.Instance.GetEnemyDataOverride(prefab) : null,
            isPositionAllowed = (prefab, point) => ((Vector2)point - playerPosition).sqrMagnitude >= minimumDistanceSquared && room.Contains(point) &&
                (MapChunkStreamer.Instance == null || MapChunkStreamer.Instance.IsPositionLoaded(point))
        });
        float eliteChance = Mathf.Clamp01(wave.eliteChance);
        foreach (GameObject enemy in enemies)
            enemy.GetComponent<EnemyChase>().ConfigureElite(eliteChance >= 1f ||
                (eliteChance > 0f && Random.value < eliteChance));
        return enemies;
    }
}
