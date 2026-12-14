using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections.Generic;

// Attach to an always-active UI manager, outside MapPanel.
public class MapUI : MonoBehaviour
{
    [SerializeField] private GameObject mapPanel;
    [SerializeField] private RectTransform map;
    [SerializeField] private RectTransform playerPosition;
    [SerializeField] private Player player;
    [Header("Map Images")]
    [SerializeField] private Sprite freeModeMapSprite;
    [SerializeField] private Sprite roomModeMapSprite;
    [Header("Map Decorations")]
    [SerializeField] private List<GameObject> freeModeDecorations = new List<GameObject>();
    [SerializeField] private List<GameObject> roomModeDecorations = new List<GameObject>();
    [Header("World Bounds")]
    [SerializeField] private Vector2 worldBottomLeft = new Vector2(-150f, -150f);
    [SerializeField] private Vector2 worldTopRight = new Vector2(150f, 150f);
    private StateManager stateManager;
    private Image mapImage;
    private Sprite originalMapSprite;
    private bool capturedMapSprite;
    private bool MapAvailable => GameDataManager.Instance != null &&
        GameDataManager.Instance.ActiveLevel != GameplayLevel.Tutorial;

    private void OnEnable()
    {
        ResolveReferences();
        stateManager = StateManager.Instance;
        stateManager.StateChanged += ApplyState;
        ApplyState(stateManager.CurrentState);
    }

    private void ResolveReferences()
    {
        if (map == null && mapPanel != null)
            map = mapPanel.transform.Find("Map") as RectTransform;
        if (playerPosition == null && map != null)
            playerPosition = map.Find("PlayerPosition") as RectTransform;
        if (player == null) player = FindFirstObjectByType<Player>();
        if (mapImage == null && map != null) mapImage = map.GetComponent<Image>();
        if (!capturedMapSprite && mapImage != null)
        {
            originalMapSprite = mapImage.sprite;
            capturedMapSprite = true;
        }
    }

    private void Update()
    {
        if (!MapAvailable) return;
        if (GameInput.Pressed(GameBinding.OpenMap))
        {
            if (stateManager != null && (stateManager.CurrentState == GameState.Playing || stateManager.CurrentState == GameState.Map))
            {
                GameInput.Consume();
                ToggleMap();
            }
        }
    }

    public void ToggleMap()
    {
        if (stateManager == null) return;
        if (stateManager.CurrentState == GameState.Map)
        {
            stateManager.CloseState(GameState.Map);
            return;
        }
        if (!MapAvailable) return;
        if (stateManager.CurrentState != GameState.Playing) return;
        ResolveReferences();
        if (mapPanel == null || map == null || playerPosition == null || player == null || player.IsDying)
            return;
        stateManager.RequestState(GameState.Map);
    }

    private void ApplyState(GameState state)
    {
        if (mapPanel == null) return;
        bool open = state == GameState.Map && MapAvailable;
        mapPanel.SetActive(open);
        if (state == GameState.Map && !open)
        {
            stateManager.CloseState(GameState.Map);
            return;
        }
        if (!open) return;
        ResolveReferences();
        List<GameObject> decorations = GameDataManager.Instance.ActiveLevel == GameplayLevel.Room
            ? roomModeDecorations : freeModeDecorations;
        ApplyDecorations(freeModeDecorations, decorations);
        ApplyDecorations(roomModeDecorations, decorations);
        if (RoomModeManager.IsRoomMode)
            foreach (RoomMapMarker marker in mapPanel.GetComponentsInChildren<RoomMapMarker>(true))
                marker.Refresh();
        if (mapImage != null)
        {
            Sprite selected = GameDataManager.Instance.ActiveLevel == GameplayLevel.Room
                ? roomModeMapSprite : freeModeMapSprite;
            mapImage.sprite = selected != null ? selected : originalMapSprite;
        }
        Canvas.ForceUpdateCanvases();
        RefreshPlayerPosition();
    }

    private static void ApplyDecorations(List<GameObject> objects, List<GameObject> visible)
    {
        if (objects == null) return;
        foreach (GameObject decoration in objects)
            if (decoration != null)
                decoration.SetActive(visible != null && visible.Contains(decoration));
    }

    public void RefreshPlayerPosition()
    {
        ResolveReferences();
        if (map == null || playerPosition == null || player == null) return;
        Vector3 world = player.transform.position;
        Vector2 normalized = new Vector2(
            Mathf.InverseLerp(worldBottomLeft.x, worldTopRight.x, world.x),
            Mathf.InverseLerp(worldBottomLeft.y, worldTopRight.y, world.y));
        playerPosition.anchorMin = map.pivot;
        playerPosition.anchorMax = map.pivot;
        playerPosition.anchoredPosition = Vector2.Scale(normalized - map.pivot, map.rect.size);
    }

    private void OnDisable()
    {
        if (stateManager != null)
        {
            stateManager.StateChanged -= ApplyState;
            stateManager.CloseState(GameState.Map);
        }
        if (mapPanel != null) mapPanel.SetActive(false);
    }
}
