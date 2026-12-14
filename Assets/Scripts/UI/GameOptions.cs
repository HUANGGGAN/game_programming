using System;
using UnityEngine;

public enum GameOption { DeathPenalty, ShowMeleeRange, FixedCamera }
public static class GameOptions
{
    public static bool DeathPenalty { get; private set; } = true;
    public static bool ShowMeleeRange { get; private set; } = true;
    public static bool FixedCamera { get; private set; }
    public static int LoadedChunkLimit { get; private set; } = 4;
    public static void SetLoadedChunkLimit(int count)
    {
        if (count != 4 && count != 6 && count != 9) return;
        if (LoadedChunkLimit == count) return;
        LoadedChunkLimit = count;
        Changed?.Invoke();
    }
    public static event Action Changed;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() { DeathPenalty = ShowMeleeRange = true; FixedCamera = false; LoadedChunkLimit = 4; Changed = null; }
    public static bool Get(GameOption option) => option switch
    {
        GameOption.DeathPenalty => DeathPenalty,
        GameOption.ShowMeleeRange => ShowMeleeRange,
        GameOption.FixedCamera => FixedCamera,
        _ => false
    };
    public static void Toggle(GameOption option)
    {
        if (option == GameOption.DeathPenalty) DeathPenalty = !DeathPenalty;
        else if (option == GameOption.ShowMeleeRange) ShowMeleeRange = !ShowMeleeRange;
        else if (option == GameOption.FixedCamera) FixedCamera = !FixedCamera;
        else return;
        Changed?.Invoke();
    }
}
