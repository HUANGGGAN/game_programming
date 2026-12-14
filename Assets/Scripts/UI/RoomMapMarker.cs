using UnityEngine;
using UnityEngine.UI;

/// <summary>Colors a map square using the matching room's persistent clear progress.</summary>
[RequireComponent(typeof(Image))]
public class RoomMapMarker : MonoBehaviour
{
    [SerializeField, Tooltip("Match RoomController's Room ID in the RoomMode scene.")]
    private string roomID;
    [SerializeField] private Image image;
    [SerializeField] private Color discoveredColor = Color.white;
    [SerializeField] private Color undiscoveredColor = new Color(0.25f, 0.25f, 0.25f, 1f);

    private void OnEnable() => Refresh();

    public void Refresh()
    {
        if (image == null) image = GetComponent<Image>();
        RoomModeManager manager = RoomModeManager.Instance;
        bool discovered = RoomModeManager.IsRoomMode && manager != null && manager.IsRoomDiscovered(roomID);
        if (image != null) image.color = discovered ? discoveredColor : undiscoveredColor;
    }
}
