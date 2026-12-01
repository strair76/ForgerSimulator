using UnityEngine;
using TMPro;

public class ForgeBladeHeating : MonoBehaviour, IInteractable
{
    [Header("Связи")]
    [SerializeField] private GameManager gameLoop;
    [SerializeField] private CameraStationManager cameraManager;
    [SerializeField] private FurnaceTemperature furnace;

    [Header("Пустышки для меча")]
    [SerializeField] private Transform bladeHeatPoint;
    [SerializeField] private Transform bladeReadyPoint;

    [Header("UI нагрева ковки")]
    [SerializeField] private GameObject heatingPanel;
    [SerializeField] private RectTransform tutorialZoneRect;
    [SerializeField] private TMP_Text heatingStatusText;

    [Header("Настройки нагрева")]
    [SerializeField] private float cameraArriveDelay = 0.6f; 
    [SerializeField] private float tempTolerance = 60f;
    [SerializeField] private float heatHoldTime = 1.5f;

    public bool CanHighlight =>
        gameLoop != null &&
        gameLoop.CurrentStage == GameStage.Forging &&
        _currentBlade == null;

    private AnvilBlade _currentBlade;
    private float _targetForgeTemp;
    private float _arriveTimer;
    private float _holdTimer;
    private bool _isHeating;

    private void Awake()
    {
        if (gameLoop == null) gameLoop = FindFirstObjectByType<GameManager>();
        if (cameraManager == null) cameraManager = FindFirstObjectByType<CameraStationManager>();
        if (furnace == null) furnace = FindFirstObjectByType<FurnaceTemperature>();

        if (heatingPanel != null) heatingPanel.SetActive(false);
    }

    private void OnEnable()
    {
        if (gameLoop != null) gameLoop.OnStageChanged += HandleStageChanged;
        if (cameraManager != null) cameraManager.OnStationChanged += HandleStationChanged;
    }

    private void OnDisable()
    {
        if (gameLoop != null) gameLoop.OnStageChanged -= HandleStageChanged;
        if (cameraManager != null) cameraManager.OnStationChanged -= HandleStationChanged;
    }

    private void HandleStageChanged(GameStage stage)
    {
        if (stage != GameStage.Forging)
        {
            CancelHeating();
        }
    }

    private void HandleStationChanged(WorkStation station)
    {
        if (_currentBlade == null || _isHeating) return;

        if (station == WorkStation.Forge)
        {
            
            cameraManager.SetLocked(true);
            _arriveTimer = cameraArriveDelay;
        }
    }

    public bool OnInteractClick(MouseHoverInteractor interactor, bool isRightClick)
    {
        if (isRightClick || _currentBlade != null) return false;
        if (gameLoop != null && gameLoop.CurrentStage != GameStage.Forging) return false;

        if (interactor.HeldItem is AnvilBlade blade && blade.State == BladeState.Cold)
        {
            PutBladeInFurnace(blade);
            interactor.ClearSelection();
            return true;
        }

        return false;
    }

    private void PutBladeInFurnace(AnvilBlade blade)
    {
        _currentBlade = blade;
        _currentBlade.PlaceIntoForge(bladeHeatPoint);

        _targetForgeTemp = AlloyCalculator.CalculateAlloyForgingTemp(blade.Metal1, blade.Metal2);
        _holdTimer = 0f;
        _isHeating = false;

        
        if (cameraManager != null && cameraManager.CurrentStation == WorkStation.Forge)
        {
            cameraManager.SetLocked(true);
            _arriveTimer = 0f;
        }
    }

    private void Update()
    {
        if (_currentBlade == null) return;

        
        bool isAtForge = cameraManager == null || cameraManager.CurrentStation == WorkStation.Forge;
        if (!isAtForge) return;

        if (!_isHeating)
        {
            _arriveTimer -= Time.deltaTime;
            if (_arriveTimer <= 0f)
            {
                BeginHeating();
            }
            return;
        }

        if (furnace == null) return;

        float diff = furnace.CurrentTemp - _targetForgeTemp;

        if (Mathf.Abs(diff) <= tempTolerance)
        {
            _holdTimer += Time.deltaTime;
            if (heatingStatusText != null) heatingStatusText.text = "Нагревается...";
        }
        else if (diff > tempTolerance)
        {
            if (heatingStatusText != null) heatingStatusText.text = "Слишком жарко! ЛКМ по мехам";
        }
        else
        {
            if (heatingStatusText != null) heatingStatusText.text = "Грейте мехами (ПКМ)!";
        }

        if (_holdTimer >= heatHoldTime)
        {
            FinishHeating();
        }
    }

    private void BeginHeating()
    {
        _isHeating = true;

        if (furnace != null)
        {
            furnace.ResetToStartTemp();
            furnace.SetActive(true);
        }

        TutorialManager.Instance?.CompleteStep(TutorialStep.StartHeating);

        if (heatingPanel != null) heatingPanel.SetActive(true);

        bool showHint = gameLoop != null && gameLoop.IsTutorialOrder;
        if (tutorialZoneRect != null)
        {
            tutorialZoneRect.gameObject.SetActive(showHint);
            if (showHint && furnace != null)
            {
                float minNorm = Mathf.InverseLerp(furnace.MinTemp, furnace.MaxTemp, _targetForgeTemp - tempTolerance);
                float maxNorm = Mathf.InverseLerp(furnace.MinTemp, furnace.MaxTemp, _targetForgeTemp + tempTolerance);
                tutorialZoneRect.anchorMin = new Vector2(0f, minNorm);
                tutorialZoneRect.anchorMax = new Vector2(1f, maxNorm);
                tutorialZoneRect.offsetMin = Vector2.zero;
                tutorialZoneRect.offsetMax = Vector2.zero;
            }
        }
    }

    private void FinishHeating()
    {
        StopHeatingUI();
        TutorialManager.Instance?.CompleteStep(TutorialStep.FinishHeating);

        if (cameraManager != null) cameraManager.SetLocked(false);

        if (_currentBlade != null)
        {
            _currentBlade.MoveToReadyPointNearForge(bladeReadyPoint);
            _currentBlade = null;
        }
    }

    private void CancelHeating()
    {
        StopHeatingUI();
        if (cameraManager != null) cameraManager.SetLocked(false);
        _currentBlade = null;
    }

    private void StopHeatingUI()
    {
        _isHeating = false;
        if (heatingPanel != null) heatingPanel.SetActive(false);
        if (tutorialZoneRect != null) tutorialZoneRect.gameObject.SetActive(false);
        if (furnace != null) furnace.SetActive(false);
    }
}