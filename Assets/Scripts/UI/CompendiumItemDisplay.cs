using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CompendiumItemDisplay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    [SerializeField] private Image itemImage;
    [SerializeField] private TMP_Text itemName;
    private WeaponSO weapon;
    private CompendiumManager manager;

    public void Initialize(CompendiumManager owner, WeaponSO item, Color nameColor)
    {
        manager = owner;
        weapon = item;
        if (itemImage == null) itemImage = transform.Find("ItemFrame/ItemImage")?.GetComponent<Image>();
        if (itemName == null) itemName = transform.Find("ItemName")?.GetComponent<TMP_Text>();
        if (itemImage != null) { itemImage.sprite = item.icon; itemImage.enabled = item.icon != null; }
        if (itemName != null) { itemName.text = item.itemName; itemName.color = nameColor; }
        // An entry needs a raycast target even when its icon is missing.
        Image hoverArea = GetComponent<Image>();
        if (hoverArea == null) { hoverArea = gameObject.AddComponent<Image>(); hoverArea.color = Color.clear; }
        hoverArea.raycastTarget = true;
    }

    public void OnPointerEnter(PointerEventData data) => manager?.ShowDescription(this, weapon, data.position);
    public void OnPointerMove(PointerEventData data) => manager?.MoveDescription(this, data.position);
    public void OnPointerExit(PointerEventData data) => manager?.HideDescription(this);
    private void OnDisable() => manager?.HideDescription(this);
}
