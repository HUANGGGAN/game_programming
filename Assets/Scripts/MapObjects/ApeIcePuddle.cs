using UnityEngine;

[RequireComponent(typeof(Region))]
public class ApeIcePuddle : MonoBehaviour
{
    [SerializeField] private SpriteRenderer puddleRenderer;
    [Header("Stage 1")]
    [SerializeField] private Sprite puddlePhase1;
    [SerializeField, Min(0.01f)] private float phase1Duration = 10f;
    [SerializeField] private Collider2D phase1Collider;
    [Header("Stage 2")]
    [SerializeField] private Sprite puddlePhase2;
    [SerializeField, Min(0.01f)] private float phase2Duration = 10f;
    [SerializeField] private Collider2D phase2Collider;
    [Header("Stage 3")]
    [SerializeField] private Sprite puddlePhase3;
    [SerializeField, Min(0.01f)] private float phase3Duration = 10f;
    [SerializeField] private Collider2D phase3Collider;
    [Header("Stage 4")]
    [SerializeField] private Sprite puddlePhase4;
    [SerializeField, Min(0.01f)] private float phase4Duration = 10f;
    [SerializeField] private Collider2D phase4Collider;
    private float age;
    private int activePhase = -1;
    private Collider2D[] areas;
    private Collider2D[] phaseColliders;
    private Sprite[] phaseSprites;
    private float[] durations;
    private bool[] sharedColliderStates;

    public void Configure(Sprite phase1, Sprite phase2, float firstDuration, float secondDuration,
        Sprite phase3 = null, Sprite phase4 = null, float thirdDuration = 10f, float fourthDuration = 10f)
    {
        if (phase1 != null) puddlePhase1 = phase1;
        if (phase2 != null) puddlePhase2 = phase2;
        if (phase3 != null) puddlePhase3 = phase3;
        if (phase4 != null) puddlePhase4 = phase4;
        phase1Duration = Mathf.Max(0.01f, firstDuration);
        phase2Duration = Mathf.Max(0.01f, secondDuration);
        phase3Duration = Mathf.Max(0.01f, thirdDuration);
        phase4Duration = Mathf.Max(0.01f, fourthDuration);
        Initialize();
    }
    private void OnEnable() => Initialize();
    private void Initialize()
    {
        age = 0f;
        activePhase = -1;
        if (puddleRenderer == null) puddleRenderer = GetComponentInChildren<SpriteRenderer>(true);
        Region region = GetComponent<Region>();
        phaseColliders = new[] { phase1Collider, phase2Collider, phase3Collider, phase4Collider };
        phaseSprites = new[] { puddlePhase1, puddlePhase2, puddlePhase3, puddlePhase4 };
        durations = new[] { Mathf.Max(0.01f, phase1Duration), Mathf.Max(0.01f, phase2Duration),
            Mathf.Max(0.01f, phase3Duration), Mathf.Max(0.01f, phase4Duration) };
        if (areas == null)
        {
            areas = System.Array.FindAll(GetComponentsInChildren<Collider2D>(true),
                area => area.GetComponentInParent<Region>() == region);
            sharedColliderStates = System.Array.ConvertAll(areas, area => area.enabled);
        }
        foreach (Collider2D area in areas) if (area != null) area.isTrigger = true;
        region.SetType(RegionType.IceWater);
        SetPhase(0);
    }
    private void Update()
    {
        age += Time.deltaTime;
        float end = 0f;
        for (int phase = 0; phase < durations.Length; phase++)
        {
            end += durations[phase];
            if (age < end) { SetPhase(phase); return; }
        }
        // Remove the region immediately; Destroy itself is deferred until the end of the frame.
        foreach (Collider2D area in areas) if (area != null) area.enabled = false;
        enabled = false;
        Destroy(gameObject);
    }

    private void SetPhase(int phase)
    {
        if (activePhase == phase) return;
        activePhase = phase;
        if (puddleRenderer != null && phaseSprites[phase] != null) puddleRenderer.sprite = phaseSprites[phase];
        Collider2D selected = phaseColliders[phase];
        for (int i = 0; i < areas.Length; i++)
        {
            Collider2D area = areas[i];
            if (area == null) continue;
            bool stageCollider = System.Array.IndexOf(phaseColliders, area) >= 0;
            area.enabled = selected != null ? area == selected : !stageCollider && sharedColliderStates[i];
        }
        Physics2D.SyncTransforms();
    }
}
