using System.Collections.Generic;
using UnityEngine;

public class SpawnMarkerPool : MonoBehaviour
{
    [SerializeField] private SpawnMarker markerPrefab;
    private readonly List<SpawnMarker> markers = new List<SpawnMarker>();
    public bool IsConfigured => markerPrefab != null && isActiveAndEnabled;

    public SpawnMarker Show(Vector3 position, float duration)
    {
        if (!IsConfigured) return null;
        markers.RemoveAll(marker => marker == null);
        SpawnMarker marker = markers.Find(entry => !entry.gameObject.activeSelf);
        if (marker == null)
        {
            marker = Instantiate(markerPrefab, transform);
            markers.Add(marker);
        }
        marker.Show(position, duration);
        return marker;
    }
    public void Release(SpawnMarker marker)
    {
        if (marker != null) marker.gameObject.SetActive(false);
    }
    private void OnDisable()
    {
        foreach (SpawnMarker marker in markers) Release(marker);
    }
}
