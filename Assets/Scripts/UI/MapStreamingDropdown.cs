using System.Collections.Generic;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Dropdown))]
public class MapStreamingDropdown : MonoBehaviour
{
    [Header("Appearance")]
    [SerializeField] private TMP_FontAsset font;
    [SerializeField, Min(1f)] private float fontSize = 28f;
    [SerializeField, Min(100f)] private float dropdownWidth = 420f;
    [SerializeField, Min(24f)] private float dropdownHeight = 64f;
    [SerializeField, Min(24f)] private float optionHeight = 64f;
    private TMP_Dropdown dropdown;
    private static readonly int[] Limits = { 4, 6, 9 };
    private void Awake()
    {
        dropdown = GetComponent<TMP_Dropdown>();
        ApplyAppearance();
        dropdown.ClearOptions();
        dropdown.AddOptions(new List<string> { "低記憶體（4 區塊）", "平衡（6 區塊）", "高記憶體（9 區塊）" });
        dropdown.onValueChanged.AddListener(Select);
        Refresh();
    }
    private void OnEnable() { GameOptions.Changed += Refresh; Refresh(); }
    private void OnDisable() => GameOptions.Changed -= Refresh;
    private void OnDestroy() { if (dropdown != null) dropdown.onValueChanged.RemoveListener(Select); }
    private void Select(int index)
    {
        if (index >= 0 && index < Limits.Length) GameOptions.SetLoadedChunkLimit(Limits[index]);
    }
    private void Refresh()
    {
        if (dropdown != null) dropdown.SetValueWithoutNotify(System.Array.IndexOf(Limits, GameOptions.LoadedChunkLimit));
    }

    [ContextMenu("Apply Appearance")]
    public void ApplyAppearance()
    {
        if (dropdown == null) dropdown = GetComponent<TMP_Dropdown>();
        if (dropdown == null) return;
        TMP_FontAsset selectedFont = font != null ? font : dropdown.captionText != null ? dropdown.captionText.font : null;
        foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
        {
            if (selectedFont != null) text.font = selectedFont;
            text.enableAutoSizing = false;
            text.fontSize = fontSize;
        }
        RectTransform root = (RectTransform)transform;
        root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, dropdownWidth);
        root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, dropdownHeight);
        var rootLayout = GetComponent<UnityEngine.UI.LayoutElement>();
        if (rootLayout != null) { rootLayout.preferredWidth = dropdownWidth; rootLayout.preferredHeight = dropdownHeight; }
        if (dropdown.itemText != null)
        {
            var toggle = dropdown.itemText.GetComponentInParent<UnityEngine.UI.Toggle>(true);
            if (toggle != null)
            {
                ((RectTransform)toggle.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, optionHeight);
                var layout = toggle.GetComponent<UnityEngine.UI.LayoutElement>();
                if (layout != null) layout.minHeight = layout.preferredHeight = optionHeight;
            }
            RectTransform label = dropdown.itemText.rectTransform;
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.offsetMin = new Vector2(28f, 4f);
            label.offsetMax = new Vector2(-12f, -4f);
        }
        if (dropdown.template != null)
            dropdown.template.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, optionHeight * 3f + 12f);
    }

    private void Reset()
    {
#if UNITY_EDITOR
        font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/zpix.asset");
#endif
        ApplyAppearance();
    }
    private void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall -= ApplyEditorAppearance;
        UnityEditor.EditorApplication.delayCall += ApplyEditorAppearance;
#endif
    }
#if UNITY_EDITOR
    private void ApplyEditorAppearance() { if (this != null) ApplyAppearance(); }
#endif
}
