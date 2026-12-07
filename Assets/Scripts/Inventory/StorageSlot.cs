using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class StorageSlot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
    IDropHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image itemIconImage;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private Color maxStackCountColor = Color.green;
    public StorageManager Manager { get; private set; }
    public bool IsStorage { get; private set; }
    public int Index { get; private set; }
    public ItemSO CurrentItem { get; private set; }
    public bool IsDragging { get; private set; }
    public static StorageSlot DraggedSlot { get; private set; }
    public static event System.Action DragEnded;
    [SerializeField, Min(0f)] private float descriptionHoverDelay = 0.5f;
    private InventoryUIController descriptionUI;
    private PointerEventData hoverEvent;
    private bool pointerInside;
    private float hoverStartedAt;
    private CanvasGroup iconGroup;

    public void OnPointerEnter(PointerEventData data)
    {
        pointerInside = true;
        hoverEvent = data;
        hoverStartedAt = Time.unscaledTime;
    }
    public void OnPointerExit(PointerEventData data)
    {
        pointerInside = false;
        descriptionUI?.HideItemDescription(this);
    }
    private void Update()
    {
        if (!pointerInside) return;
        if (DraggedSlot != null || InventorySlot.DraggedSlot != null)
        {
            hoverStartedAt = Time.unscaledTime;
            descriptionUI?.HideItemDescription(this);
            return;
        }
        if (Time.unscaledTime - hoverStartedAt < descriptionHoverDelay) return;
        if (descriptionUI == null) descriptionUI = FindFirstObjectByType<InventoryUIController>(FindObjectsInactive.Include);
        Vector2 cursor = UnityEngine.InputSystem.Mouse.current != null
            ? UnityEngine.InputSystem.Mouse.current.position.ReadValue() : hoverEvent.position;
        descriptionUI?.ShowItemDescription(this, CurrentItem, cursor, hoverEvent.enterEventCamera);
    }
    private Transform originalParent;
    private int originalSibling;
    private Vector3 originalPosition;
    private Vector3 originalScale;
    private Quaternion originalRotation;

    public void Initialize(StorageManager manager, bool storage, int index)
    {
        Manager = manager;
        IsStorage = storage;
        Index = index;
        if (itemIconImage == null) itemIconImage = GetComponent<Image>();
        if (countText == null) countText = GetComponentInChildren<TMP_Text>(true);
        if (itemIconImage != null)
            iconGroup = itemIconImage.GetComponent<CanvasGroup>() ?? itemIconImage.gameObject.AddComponent<CanvasGroup>();
        Refresh();
    }

    public void Refresh()
    {
        InventorySlotData data = Manager != null ? Manager.GetSlot(IsStorage, Index) : null;
        CurrentItem = data != null && data.count > 0 ? data.item : null;
        if (itemIconImage != null)
        {
            itemIconImage.sprite = CurrentItem != null ? CurrentItem.icon : null;
            itemIconImage.color = CurrentItem != null && CurrentItem.icon != null ? Color.white : Color.clear;
        }
        if (countText != null)
        {
            countText.raycastTarget = false;
            countText.text = CurrentItem != null && CurrentItem.maxStackSize > 1 ? data.count.ToString() : string.Empty;
            countText.color = CurrentItem != null && data.count == CurrentItem.maxStackSize ? maxStackCountColor : Color.black;
        }
    }

    public bool CanReceiveDropFrom(StorageSlot source) => source != null && source != this &&
        source.IsDragging && Manager != null && Manager.CanMove(source, this);

    public void OnBeginDrag(PointerEventData data)
    {
        if (CurrentItem == null || itemIconImage == null || itemIconImage.sprite == null || Manager == null ||
            StateManager.Instance.CurrentState != GameState.Storage)
            return;
        descriptionUI?.HideItemDescription(this);
        IsDragging = true;
        DraggedSlot = this;
        Transform icon = itemIconImage.transform;
        originalParent = icon.parent;
        originalSibling = icon.GetSiblingIndex();
        originalPosition = icon.localPosition;
        originalScale = icon.localScale;
        originalRotation = icon.localRotation;
        iconGroup.blocksRaycasts = false;
        icon.SetParent(Manager.GetDragLayer(), true);
    }

    public void OnDrag(PointerEventData data)
    {
        if (IsDragging) itemIconImage.transform.position = data.position;
    }

    public void OnEndDrag(PointerEventData data) => EndDrag();
    public void CancelDrag() => EndDrag();

    private void EndDrag()
    {
        if (!IsDragging) return;
        IsDragging = false;
        if (DraggedSlot == this) DraggedSlot = null;
        if (itemIconImage != null && originalParent != null)
        {
            Transform icon = itemIconImage.transform;
            icon.SetParent(originalParent, false);
            icon.SetSiblingIndex(originalSibling);
            icon.localPosition = originalPosition;
            icon.localScale = originalScale;
            icon.localRotation = originalRotation;
        }
        if (iconGroup != null) iconGroup.blocksRaycasts = true;
        DragEnded?.Invoke();
    }

    public void OnDrop(PointerEventData data)
    {
        StorageSlot source = DraggedSlot;
        if (CanReceiveDropFrom(source)) Manager.Move(source, this);
    }

    public void OnPointerClick(PointerEventData data)
    {
        if (data.dragging || DraggedSlot != null) return;
        if (data.button == PointerEventData.InputButton.Right)
        {
            Manager?.SplitStack(this);
            return;
        }
        if (data.button != PointerEventData.InputButton.Left) return;
        if (data.clickCount == 2)
        {
            Manager?.QuickMove(this);
            return;
        }
        GetComponentInParent<Frame>()?.Select();
    }

    private void OnDisable()
    {
        pointerInside = false;
        descriptionUI?.HideItemDescription(this);
        EndDrag();
    }
}
