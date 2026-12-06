using UnityEngine;
using TMPro;

[RequireComponent(typeof(HealthBar), typeof(CanvasGroup))]
public class BossHealthBar : MonoBehaviour
{
    [SerializeField] private Boss boss;
    [SerializeField] private TreeBoss treeBoss;
    private ApeBoss apeBoss;
    [SerializeField] private InventoryManager inventoryManager;

    [SerializeField] private TMP_Text healthValueText;
    private HealthBar healthBar;
    private CanvasGroup canvasGroup;
    [SerializeField, Range(0f, 1f)] private float visibleAlpha = 1f;

    private void Awake()
    {
        healthBar = GetComponent<HealthBar>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (boss == null && treeBoss == null)
            treeBoss = FindFirstObjectByType<TreeBoss>(FindObjectsInactive.Include);
        if (boss == null && treeBoss == null)
            boss = FindFirstObjectByType<Boss>(FindObjectsInactive.Include);
        if (inventoryManager == null)
            inventoryManager = FindFirstObjectByType<InventoryManager>(FindObjectsInactive.Include);

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        Refresh();
    }

    private void LateUpdate()
    {
        Refresh();
    }

    public void SetBoss(TreeBoss value)
    {
        treeBoss = value;
        boss = null;
        apeBoss = null;
        if (healthBar != null && canvasGroup != null) Refresh();
    }

    public void SetBoss(ApeBoss value)
    {
        apeBoss = value;
        treeBoss = null;
        boss = null;
        if (healthBar != null && canvasGroup != null) Refresh();
    }

    private void OnEnable()
    {
        if (healthBar != null && canvasGroup != null) Refresh();
    }

    private void Refresh()
    {
        if (visibleAlpha <= 0f) visibleAlpha = 1f;
        EnemyChase activeBoss = apeBoss != null ? (EnemyChase)apeBoss : treeBoss != null ? (EnemyChase)treeBoss : boss;
        bool dead = apeBoss != null ? apeBoss.IsDead : treeBoss != null ? treeBoss.IsDead : boss == null || boss.IsDead;
        bool visible = activeBoss != null && activeBoss.isActiveAndEnabled && !dead && activeBoss.CurrentHealth > 0f &&
            (inventoryManager == null || !inventoryManager.IsInventoryOpen);
        // Hide the visuals while keeping this controller active to detect inventory closing.
        canvasGroup.alpha = visible ? visibleAlpha : 0f;
        healthBar.enabled = visible;

        if (activeBoss != null)
        {
            bool apeShield = apeBoss != null && apeBoss.HasIceShield;
            float current = apeShield ? apeBoss.ShieldHealth : activeBoss.CurrentHealth;
            float maximum = apeShield ? apeBoss.ShieldMaxHealth : activeBoss.MaxHealth;
            healthBar.UpdateHealth(current, maximum);
            healthBar.SetShielded(apeShield || (treeBoss == null && boss != null && boss.ShieldCount > 0),
                apeShield ? (Color?)apeBoss.ShieldBarColor : null);
            if (healthValueText != null) healthValueText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(maximum)}";
        }
    }

    private void OnDisable()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
        if (healthBar != null)
            healthBar.enabled = false;
    }
}
