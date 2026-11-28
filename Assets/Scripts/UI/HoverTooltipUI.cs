using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class HoverTooltipUI : MonoBehaviour
{
    public static HoverTooltipUI Instance { get; private set; }

    [SerializeField] private RectTransform tooltipPanel;
    [SerializeField] private TMP_Text labelText;
    [SerializeField] private Vector2 cursorOffset = new(18f, -18f);
    [SerializeField] private float screenPadding = 10f;

    private object _currentOwner;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (tooltipPanel != null)
        {
            tooltipPanel.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (tooltipPanel == null || !tooltipPanel.gameObject.activeSelf) return;
        FollowCursor();
    }

    public void Show(string text, object owner)
    {
        if (tooltipPanel == null || labelText == null) return;

        _currentOwner = owner;
        labelText.text = text;
        tooltipPanel.gameObject.SetActive(true);
        FollowCursor();
    }

    public void Hide(object owner)
    {
        
        if (_currentOwner != owner) return;

        _currentOwner = null;
        if (tooltipPanel != null)
        {
            tooltipPanel.gameObject.SetActive(false);
        }
    }

    private void FollowCursor()
    {
        if (Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        Vector2 targetPos = mousePos + cursorOffset;

        
        Vector2 size = tooltipPanel.rect.size;
        targetPos.x = Mathf.Clamp(targetPos.x, screenPadding, Screen.width - size.x - screenPadding);
        targetPos.y = Mathf.Clamp(targetPos.y, size.y + screenPadding, Screen.height - screenPadding);

        tooltipPanel.position = targetPos;
    }
}