using UnityEngine;

public enum GameplayObjectMode { FreeOnly, RoomOnly, Both }
public class GameplayModeObject : MonoBehaviour
{
    [SerializeField] private GameplayObjectMode mode;
    public bool IsAvailableFor(GameplayLevel level) => level == GameplayLevel.Tutorial ||
        mode == GameplayObjectMode.Both || (mode == GameplayObjectMode.RoomOnly) == (level == GameplayLevel.Room);
    private void Awake() => Apply();
    private void OnEnable() => Apply();
    private void Apply()
    {
        GameplayLevel level = GameDataManager.Instance.ActiveLevel;
        if (level == GameplayLevel.Tutorial) return;
        gameObject.SetActive(IsAvailableFor(level));
    }
}
