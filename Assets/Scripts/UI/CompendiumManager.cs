using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Keep this controller active outside CompendiumPanel.</summary>
[DefaultExecutionOrder(-100)]
public class CompendiumManager : MonoBehaviour
{
    [Serializable]
    public class RarityColor
    {
        public ItemRarity rarity;
        public Color color = Color.white;
    }
    [SerializeField] private List<WeaponSO> weapons = new List<WeaponSO>();
    [SerializeField] private GameObject compendiumPanel;
    [SerializeField] private Transform slotGrid;
    [SerializeField] private GameObject itemDisplayPrefab;
    [SerializeField] private Button compendiumButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private List<RarityColor> rarityColors = new List<RarityColor>
    {
        new RarityColor { rarity = ItemRarity.Common },
        new RarityColor { rarity = ItemRarity.Uncommon, color = Color.green },
        new RarityColor { rarity = ItemRarity.Rare, color = Color.cyan },
        new RarityColor { rarity = ItemRarity.Epic, color = new Color(0.7f, 0.3f, 1f) },
        new RarityColor { rarity = ItemRarity.Legendary, color = new Color(1f, 0.6f, 0f) },
        new RarityColor { rarity = ItemRarity.Mythic, color = Color.red }
    };
    [Header("Hover Description")]
    [SerializeField] private RectTransform descriptionPanel;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Vector2 descriptionOffset = new Vector2(20f, -20f);
    private CompendiumItemDisplay descriptionOwner;
    private Vector2 pointerPosition;
    private bool built;

    private void Awake()
    {
        compendiumButton?.onClick.AddListener(Open);
        closeButton?.onClick.AddListener(Close);
        if (descriptionPanel != null)
        {
            if (descriptionText == null) descriptionText = descriptionPanel.GetComponentInChildren<TMP_Text>(true);
            CanvasGroup group = descriptionPanel.GetComponent<CanvasGroup>();
            if (group == null) group = descriptionPanel.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
        }
        Close();
    }

    private void Start() => Build();

    private void Update()
    {
        if (SceneLoader.IsLoading || GameInput.Capturing != null) return;
        if (compendiumPanel != null && compendiumPanel.activeSelf &&
            (GameInput.Pressed(GameBinding.Inventory) || GameInput.Pressed(GameBinding.Leave)))
        {
            GameInput.Consume();
            Close();
            return;
        }
        if (GameInput.Pressed(GameBinding.Compendium))
        {
            GameInput.Consume();
            Toggle();
        }
    }

    public void Toggle()
    {
        if (compendiumPanel == null) return;
        if (compendiumPanel.activeSelf) Close();
        else Open();
    }

    private void Build()
    {
        if (built || slotGrid == null || itemDisplayPrefab == null) return;
        built = true;
        foreach (WeaponSO weapon in weapons)
        {
            if (weapon == null) continue;
            GameObject root = Instantiate(itemDisplayPrefab, slotGrid);
            CompendiumItemDisplay display = root.GetComponent<CompendiumItemDisplay>();
            if (display == null) display = root.AddComponent<CompendiumItemDisplay>();
            Color color = Color.white;
            foreach (RarityColor entry in rarityColors)
                if (entry != null && entry.rarity == weapon.rarity) { color = entry.color; break; }
            display.Initialize(this, weapon, color);
            root.SetActive(true);
        }
    }

    public void Open()
    {
        Build();
        if (compendiumPanel != null) compendiumPanel.SetActive(true);
    }

    public void Close()
    {
        HideDescription();
        if (compendiumPanel != null) compendiumPanel.SetActive(false);
    }

    public void ShowDescription(CompendiumItemDisplay owner, WeaponSO weapon, Vector2 position)
    {
        if (weapon == null || string.IsNullOrWhiteSpace(weapon.description)) { HideDescription(); return; }
        if (descriptionPanel == null || descriptionText == null) return;
        descriptionOwner = owner;
        pointerPosition = position;
        descriptionText.text = weapon.description;
        descriptionPanel.gameObject.SetActive(true);
        descriptionPanel.SetAsLastSibling();
        PositionDescription();
    }

    public void HideDescription(CompendiumItemDisplay owner = null)
    {
        if (owner != null && descriptionOwner != owner) return;
        descriptionOwner = null;
        if (descriptionPanel != null) descriptionPanel.gameObject.SetActive(false);
    }

    public void MoveDescription(CompendiumItemDisplay owner, Vector2 position)
    {
        if (descriptionOwner != owner) return;
        pointerPosition = position;
        PositionDescription();
    }

    private void PositionDescription()
    {
        if (descriptionPanel == null || descriptionPanel.parent is not RectTransform parent) return;
        Canvas canvas = descriptionPanel.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, pointerPosition + descriptionOffset, camera, out Vector3 world))
            descriptionPanel.position = world;
    }

    private void OnDisable() => HideDescription();
    private void OnDestroy()
    {
        compendiumButton?.onClick.RemoveListener(Open);
        closeButton?.onClick.RemoveListener(Close);
    }
}
