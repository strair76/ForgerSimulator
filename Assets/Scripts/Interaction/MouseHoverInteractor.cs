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

    private bool _waitMouseMoveAfterUI;
    private Vector2 _uiExitMousePos;

    private void Awake()
    {
        if (mainCamera == null) mainCamera = Camera.main;
    }

    private void Update()
    {
        if (mainCamera == null || Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        bool leftPressed = Mouse.current.leftButton.wasPressedThisFrame;
        bool leftReleased = Mouse.current.leftButton.wasReleasedThisFrame;
        bool rightPressed = Mouse.current.rightButton.wasPressedThisFrame;

        if (ignoreWhenOverUI && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            _waitMouseMoveAfterUI = true;
            _uiExitMousePos = mousePos;
            SetHoveredItem(null);
            return;
        }

        if (leftPressed || leftReleased)
        {
            _waitMouseMoveAfterUI = true;
            _uiExitMousePos = mousePos;
        }

        if (_waitMouseMoveAfterUI && Vector2.Distance(mousePos, _uiExitMousePos) >= 15f)
        {
            _waitMouseMoveAfterUI = false;
        }

        Ray ray = mainCamera.ScreenPointToRay(mousePos);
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

        if (rightPressed)
        {
            bool handled = hitInteractable != null && hitInteractable.OnInteractClick(this, true);
            if (!handled) ClearSelection();
        }
        else if (leftPressed)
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
    }

    public void SelectItem(Component item)
    {
        ClearSelection();
        HeldItem = item;
        _selectedInspectable = item != null ? item.GetComponentInParent<InspectableItem>() : null;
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
            TutorialManager.Instance?.CompleteStep(TutorialStep.HoverAnyItem);
        }
    }
}