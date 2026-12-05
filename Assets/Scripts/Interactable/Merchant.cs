using UnityEngine;

public class Merchant : Interactable
{
    [SerializeField] private ShopManager shopManager;

    [SerializeField, TextArea] private string shopHint = "按下 {Interact} 交易";

    public override string GetHint() => FormatInteractionHint(shopHint);

    public override bool TryInteract()
    {
        if (!IsInRange(InteractionPlayer) || StateManager.Instance.CurrentState != GameState.Playing)
            return false;
        if (shopManager == null)
            shopManager = FindFirstObjectByType<ShopManager>(FindObjectsInactive.Include);
        if (shopManager == null)
            return false;
        return shopManager.Open(InteractionPlayer.GetComponentInParent<Player>());
    }
}
