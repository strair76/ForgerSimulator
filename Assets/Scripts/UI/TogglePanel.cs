using UnityEngine;

[RequireComponent(typeof(Collider))]
public class TogglePanel : MonoBehaviour, IInteractable
{
    [SerializeField] private GameObject targetPanel;
    [SerializeField] private bool hidePanelOnStart = true;

    [Header("Закрывать ли панель, если переключил камеру? (необязательно)")]
    [SerializeField] private CameraStationManager cameraManager;
    [SerializeField] private bool closeOnStationChange = true;

    public bool CanHighlight => true;

    private void Awake()
    {
        if (hidePanelOnStart && targetPanel != null)
        {
            targetPanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (cameraManager != null) cameraManager.OnStationChanged += HandleStationChanged;
    }

    private void OnDisable()
    {
        if (cameraManager != null) cameraManager.OnStationChanged -= HandleStationChanged;
    }

    private void HandleStationChanged(WorkStation station)
    {
        if (closeOnStationChange)
        {
            ClosePanel();
        }
    }

    public bool OnInteractClick(MouseHoverInteractor interactor, bool isRightClick)
    {
        if (isRightClick || targetPanel == null) return false;

        targetPanel.SetActive(!targetPanel.activeSelf);
        return true;
    }

    public void ClosePanel()
    {
        if (targetPanel != null) targetPanel.SetActive(false);
    }
}