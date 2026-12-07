using System.Collections.Generic;
using UnityEngine;

public sealed class WeaponKillCounter : MonoBehaviour
{
    private readonly Dictionary<WeaponSO, int> kills = new Dictionary<WeaponSO, int>();
    public static int Count(Player player, WeaponSO weapon) => player != null && weapon != null &&
        player.TryGetComponent<WeaponKillCounter>(out var counter) && counter.kills.TryGetValue(weapon, out int count) ? count : 0;
    public static void Record(Player player, WeaponSO weapon)
    {
        if (player == null || weapon is not MeleeSO { attackType: 3 }) return;
        if (!player.TryGetComponent<WeaponKillCounter>(out var counter)) counter = player.gameObject.AddComponent<WeaponKillCounter>();
        counter.kills[weapon] = Count(player, weapon) + 1;
    }
    public static void ResetCount(Player player, WeaponSO weapon)
    {
        if (player != null && player.TryGetComponent<WeaponKillCounter>(out var counter)) counter.kills[weapon] = 0;
    }
}
