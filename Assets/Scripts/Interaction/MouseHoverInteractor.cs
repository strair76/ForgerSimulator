using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class MouseHoverInteractor : MonoBehaviour
{
    [Header("Настройки луча и подсказки")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float maxDistance = 50f;
    [SerializeField] private LayerMask raycastMask = ~0;
    [SerializeField, Min(0f)] private float tooltipDelay = 0.45f;
    [SerializeField] private bool ignoreWhenOverUI = true;

    public Component HeldItem { get; private set; }

    private InspectableItem _hoveredItem;
    private InspectableItem _selectedInspectable;
    private float _hoverTimer;
    private bool _tooltipShown;

    private void Awake()
    {
        if (mainCamera == null) mainCamera = Camera.main;
    }

    private void Update()
    {
        if (mainCamera == null || Mouse.current == null) return;

        if (ignoreWhenOverUI && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            SetHoveredItem(null);
            return;
        }

        Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        IInteractable hitInteractable = null;
        InspectableItem hitInspectable = null;

        int mask = raycastMask & ~(1 << 2);

        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, mask, QueryTriggerInteraction.Ignore))
        {
            hitInteractable = hit.collider.GetComponentInParent<IInteractable>();
            hitInspectable = hit.collider.GetComponentInParent<InspectableItem>();

            
            if (hitInteractable != null && !hitInteractable.CanHighlight)
            {
                hitInspectable = null;
            }
        }

        if (hitInspectable != _hoveredItem)
        {
            SetHoveredItem(hitInspectable);
        }

        if (_hoveredItem != null && !_tooltipShown)
        {
            _hoverTimer += Time.deltaTime;
            if (_hoverTimer >= tooltipDelay)
            {
                _tooltipShown = true;
                HoverTooltipUI.Instance?.Show(_hoveredItem.ItemName, _hoveredItem);
            }
        }

        
        bool leftClick = Mouse.current.leftButton.wasPressedThisFrame;
        bool rightClick = Mouse.current.rightButton.wasPressedThisFrame;

        if (rightClick)
        {
            
            bool handled = hitInteractable != null && hitInteractable.OnInteractClick(this, true);
            if (!handled) ClearSelection();
        }
        else if (leftClick)
        {
            if (hitInteractable != null)
            {
                hitInteractable.OnInteractClick(this, false);
            }
            else
            {
                ClearSelection();
            }
        }

        if (Mouse.current.leftButton.wasPressedThisFrame)
{
    if (ignoreWhenOverUI && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
    {
        Debug.Log("ПРИЧИНА: Мышь перекрыта UI-элементом!");
    }
    else
    {
        Ray testRay = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(testRay, out RaycastHit testHit, maxDistance, raycastMask & ~(1 << 2), QueryTriggerInteraction.Ignore))
        {
            var inter = testHit.collider.GetComponentInParent<IInteractable>();
            var insp = testHit.collider.GetComponentInParent<InspectableItem>();
            Debug.Log($"Попали в '{testHit.collider.name}' | IInteractable: {(inter != null ? inter.GetType().Name : "НЕТ")} | CanHighlight: {(inter != null ? inter.CanHighlight.ToString() : "-")} | InspectableItem: {(insp != null ? "ЕСТЬ" : "НЕТ")}");
        }
        else
        {
            Debug.Log("ПРИЧИНА: Луч вообще ни в какой 3D-коллайдер не попал!");
        }
    }
}
    }

    public void SelectItem(Component item)
    {
        ClearSelection();
        HeldItem = item;
        if (item != null)
        {
            _selectedInspectable = item.GetComponentInParent<InspectableItem>()
                                ?? item.GetComponentInChildren<InspectableItem>();
        }
        if (_selectedInspectable != null) _selectedInspectable.SetSelected(true);
    }

    public void ClearSelection()
    {
        if (_selectedInspectable != null) _selectedInspectable.SetSelected(false);
        _selectedInspectable = null;
        HeldItem = null;
    }

    private void SetHoveredItem(InspectableItem newItem)
    {
        if (_hoveredItem != null)
        {
            _hoveredItem.SetHovered(false);
            HoverTooltipUI.Instance?.Hide(_hoveredItem);
        }

        _hoveredItem = newItem;
        _hoverTimer = 0f;
        _tooltipShown = false;

        if (_hoveredItem != null)
        {
            _hoveredItem.SetHovered(true);
        }
    }
}