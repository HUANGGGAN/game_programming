using UnityEngine;

[RequireComponent(typeof(Region))]
public class ApeIcePuddle : MonoBehaviour
{
    [SerializeField] private SpriteRenderer puddleRenderer;
    [SerializeField] private Sprite puddlePhase1;
    [SerializeField] private Sprite puddlePhase2;
    [SerializeField, Min(0.01f)] private float phase1Duration = 20f;
    [SerializeField, Min(0.01f)] private float phase2Duration = 20f;
    private float age;
    public void Configure(Sprite phase1, Sprite phase2, float firstDuration, float secondDuration)
    {
        if (phase1 != null) puddlePhase1 = phase1;
        if (phase2 != null) puddlePhase2 = phase2;
        phase1Duration = Mathf.Max(0.01f, firstDuration);
        phase2Duration = Mathf.Max(0.01f, secondDuration);
        Initialize();
    }
    private void OnEnable() => Initialize();
    private void Initialize()
    {
        age = 0f;
        if (puddleRenderer == null) puddleRenderer = GetComponentInChildren<SpriteRenderer>(true);
        foreach (Collider2D area in GetComponentsInChildren<Collider2D>(true)) area.isTrigger = true;
        GetComponent<Region>().SetType(RegionType.IceWater);
        if (puddleRenderer != null && puddlePhase1 != null) puddleRenderer.sprite = puddlePhase1;
    }
    private void Update()
    {
        age += Time.deltaTime;
        if (age >= phase1Duration + phase2Duration) { Destroy(gameObject); return; }
        if (age >= phase1Duration && puddleRenderer != null && puddlePhase2 != null) puddleRenderer.sprite = puddlePhase2;
    }
}
