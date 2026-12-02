using System;
using UnityEngine;

public class IceLakeManager : MonoBehaviour
{
    [SerializeField, Tooltip("Globally unique save ID for this ice-lake puzzle.")]
    private string saveID;
    public string SaveID => saveID;
    private MapObjectLoadManager progressManager;

    public void RestoreMapState(MapObjectLoadManager manager)
    {
        progressManager = manager;
        bool[] broken = manager.GetIceLake(saveID);
        if (broken != null && gates != null)
            for (int i = 0; i < gates.Length; i++)
            {
                IceGate gate = gates[i];
                if (gate == null) continue;
                if (i * 2 < broken.Length && broken[i * 2] && gate.firstIce != null) gate.firstIce.RestoreBrokenForMap();
                if (i * 2 + 1 < broken.Length && broken[i * 2 + 1] && gate.secondIce != null) gate.secondIce.RestoreBrokenForMap();
            }
        RefreshWalls();
    }

    [Serializable]
    public class IceGate
    {
        public FrozenEnemies firstIce;
        public FrozenEnemies secondIce;
        public GameObject invisibleWall;
    }

    [Tooltip("Pairs 1+2, 3+4, and 5+6, with their corresponding walls.")]
    [SerializeField] private IceGate[] gates = new IceGate[3];

    private void OnEnable()
    {
        if (gates == null) return;
        foreach (IceGate gate in gates)
        {
            if (gate == null) continue;
            if (gate.firstIce != null) gate.firstIce.Broken += OnIceBroken;
            if (gate.secondIce != null) gate.secondIce.Broken += OnIceBroken;
        }
        RefreshWalls();
    }

    private void OnIceBroken(FrozenEnemies ice)
    {
        if (gates != null && progressManager != null)
        {
            var broken = new bool[gates.Length * 2];
            for (int i = 0; i < gates.Length; i++)
            {
                broken[i * 2] = gates[i]?.firstIce != null && gates[i].firstIce.IsBroken;
                broken[i * 2 + 1] = gates[i]?.secondIce != null && gates[i].secondIce.IsBroken;
            }
            progressManager.SaveIceLake(saveID, broken);
        }
        RefreshWalls();
    }

    private void RefreshWalls()
    {
        if (gates == null) return;
        foreach (IceGate gate in gates)
            if (gate != null && gate.firstIce != null && gate.secondIce != null &&
                gate.firstIce.IsBroken && gate.secondIce.IsBroken && gate.invisibleWall != null)
                gate.invisibleWall.SetActive(false);
    }

    private void OnDisable()
    {
        if (gates == null) return;
        foreach (IceGate gate in gates)
        {
            if (gate == null) continue;
            if (gate.firstIce != null) gate.firstIce.Broken -= OnIceBroken;
            if (gate.secondIce != null) gate.secondIce.Broken -= OnIceBroken;
        }
    }
}
