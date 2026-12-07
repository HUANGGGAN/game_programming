using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Tracks all region volumes touching the player's solid colliders, including overlapping regions.</summary>
public class RegionTracker : MonoBehaviour
{
    private Collider2D[] playerColliders;
    private Player player;
    [SerializeField] private RegionEnemySpawner regionEnemySpawner;
    [Header("Tutorial Text")]
    [SerializeField, TextArea] private string deathPenaltyTutorialText = "死亡時會掉落全部金幣，以及掉落物與寶箱物品。\n回到死亡地點可以從遺體取回，不會扣除金幣。\n返回主選單後，遺體與尚未取回的物品會消失。\n你可以在暫停選單關閉死亡懲罰。";
    private float nextEffectRefresh;
    private const float EffectRefreshInterval = 1f;
    public RegionType CurrentRegions { get; private set; }
    public bool IsInWater => IsInRegion(RegionType.Water) || IsInRegion(RegionType.IceWater);
    public float MovementMultiplier => IsInRegion(RegionType.Lava) ? 0.3f : IsInWater ? 0.6f : 1f;
    public event Action<RegionType> RegionsChanged;

    public bool IsInRegion(RegionType region) => region != RegionType.None && (CurrentRegions & region) == region;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        playerColliders = GetComponentsInChildren<Collider2D>(true);
        player = GetComponent<Player>();
        if (regionEnemySpawner == null)
            regionEnemySpawner = FindFirstObjectByType<RegionEnemySpawner>(FindObjectsInactive.Include);
        nextEffectRefresh = 0f;
        RefreshRegions();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Main's player may already be inside Home before MainGame's spawner exists.
        if (regionEnemySpawner == null)
            regionEnemySpawner = FindFirstObjectByType<RegionEnemySpawner>(FindObjectsInactive.Include);
        RefreshRegions();
        if (regionEnemySpawner != null)
            regionEnemySpawner.SetHomeRegionActive(IsInRegion(RegionType.Home));
    }

    private void FixedUpdate() => RefreshRegions();

    public void RefreshRegions()
    {
        if (!isActiveAndEnabled) return;
        RegionType regions = RegionType.None;
        RegionType replacement = RegionType.None, replacementMask = RegionType.None;
        int highestPriority = int.MinValue;
        bool hasOverride = false;
        if (playerColliders == null) playerColliders = GetComponentsInChildren<Collider2D>(true);
        foreach (Region region in Region.ActiveRegions)
        {
            if (region == null || !region.isActiveAndEnabled || !region.ContainsAny(playerColliders)) continue;
            if (!region.OverridesRegions) { regions |= region.Type; continue; }
            if (!hasOverride || region.OverridePriority > highestPriority)
            {
                hasOverride = true;
                highestPriority = region.OverridePriority;
                replacement = region.Type;
                replacementMask = region.OverrideMask;
            }
            else if (region.OverridePriority == highestPriority)
            {
                // Equal-priority overrides combine deterministically, regardless of registration order.
                replacement |= region.Type;
                replacementMask |= region.OverrideMask;
            }
        }
        if (hasOverride) regions = (regions & ~replacementMask) | replacement;
        bool changed = CurrentRegions != regions;
        SetRegions(regions);
        UpdateRegionEffects(changed);
    }

    private void UpdateRegionEffects(bool regionsChanged)
    {
        if (player == null || player.Data == null || player.Data.currentHealth <= 0f) return;
        if (IsInWater) player.RemoveEffect(EffectRuntime.Fire);
        if (!regionsChanged && Time.time < nextEffectRefresh) return;
        nextEffectRefresh = Time.time + EffectRefreshInterval;

        // Water extinguishes every fire level, including fire from overlapping regions.
        if (!IsInWater)
        {
            if (IsInRegion(RegionType.Lava)) ApplyHazard(EffectRuntime.Fire, 4, 5f);
            else if (IsInRegion(RegionType.Lavarock)) ApplyHazard(EffectRuntime.Fire, 2, 2f);
            else if (IsInRegion(RegionType.Fire)) ApplyHazard(EffectRuntime.Fire, 1, 5f);
        }
        if (IsInRegion(RegionType.IceWater)) ApplyHazard(EffectRuntime.Freeze, 3, 2f);
        else if (IsInRegion(RegionType.Frozen)) ApplyHazard(EffectRuntime.Freeze, 1, 5f);
    }

    private void ApplyHazard(int effectID, int level, float duration)
    {
        player.ApplyEffects(new[] { new EffectDefinition { effectID = effectID, level = level, duration = duration } },
            stackMatchingLevels: false);
    }

    private void SetRegions(RegionType regions)
    {
        if (CurrentRegions == regions) return;
        bool wasHome = IsInRegion(RegionType.Home);
        CurrentRegions = regions;
        bool isHome = IsInRegion(RegionType.Home);
        if (wasHome != isHome)
        {
            if (regionEnemySpawner != null) regionEnemySpawner.SetHomeRegionActive(isHome);
            if (isHome) EnemyPoolSpawner.Instance?.DespawnAll();
            if (isHome && player != null && player.Data != null && !player.IsDying)
            {
                player.Data.Heal(player.Data.maxHealth);
                player.Data.RestoreMP(player.Data.maxMP);
                player.UpdatePlayerBarsFromData();
            }
        }
        if (wasHome && !isHome && isActiveAndEnabled && player != null && !player.IsDying)
        {
            Tutorial.RequestTutorial("leave-home", "找到並擊敗樹王和雪猿。\n自由探索世界，收集裝備，強化自己。\n回家可以恢復HP/MP");
            Tutorial.RequestTutorial("death-penalty", deathPenaltyTutorialText);
        }
        RegionsChanged?.Invoke(regions);
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SetRegions(RegionType.None);
    }
}
