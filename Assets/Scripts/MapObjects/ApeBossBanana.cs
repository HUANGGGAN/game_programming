using UnityEngine;

public class ApeBossBanana : Interactable
{
    [SerializeField] private BossManager bossManager;
    [SerializeField] private string hint = "?";
    private bool available = true;
    public override string GetHint() => available ? hint : string.Empty;
    public void Initialize(BossManager manager) => bossManager = manager;
    public void SetAvailable(bool value)
    {
        available = value;
        enabled = value;
    }
    public override bool TryInteract()
    {
        if (!available || bossManager == null || !IsInRange(InteractionPlayer)) return false;
        bossManager.ActivateEncounter();
        return bossManager.State == BossManager.EncounterState.Awakening;
    }
}
