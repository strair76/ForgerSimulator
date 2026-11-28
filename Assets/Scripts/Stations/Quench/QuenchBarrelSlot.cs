using UnityEngine;
using TMPro;

public class QuenchBarrelSlot : MonoBehaviour, IInteractable
{
    [Header("Связи и точки для меча")]
    [SerializeField] private GameManager gameLoop;
    [SerializeField] private Transform bladeInBarrelPoint;      
    [SerializeField] private Transform bladeReadyAfterQuench;   

    [Header("Эффекты (необязательно)")]
    [SerializeField] private ParticleSystem steamParticles;     

    [Header("UI закалки (по типу термометра / ковки)")]
    [SerializeField] private GameObject quenchPanel;
    [SerializeField] private RectTransform needleRect;          
    [SerializeField] private RectTransform tutorialZoneRect;    
    [SerializeField] private TMP_Text quenchStatusText;

    [Header("Настройки баланса и штрафов")]
    [SerializeField] private float quenchDuration = 3.5f;       
    [SerializeField, Range(0f, 1f)] private float idealMin = 0.65f;
    [SerializeField, Range(0f, 1f)] private float idealMax = 0.85f;
    [SerializeField] private float minPenalty = 5f;             
    [SerializeField] private float maxPenalty = 20f;            
    [SerializeField, Range(0f, 100f)] private float minQuenchQuality = 35f; 

    public bool IsQuenching { get; private set; }

    public bool CanHighlight =>
        gameLoop == null ||
        gameLoop.CurrentStage == GameStage.Quenching;

    private AnvilBlade _activeBlade;
    private float _progress;
    private float _canPullAtTime;

    private void Awake()
    {
        if (gameLoop == null) gameLoop = FindFirstObjectByType<GameManager>();
        if (quenchPanel != null) quenchPanel.SetActive(false);
        if (steamParticles != null) steamParticles.Stop();
    }

    private void OnEnable()
    {
        if (gameLoop != null) gameLoop.OnStageChanged += HandleStageChanged;
    }

    private void OnDisable()
    {
        if (gameLoop != null) gameLoop.OnStageChanged -= HandleStageChanged;
    }

    private void HandleStageChanged(GameStage stage)
    {
        if (stage != GameStage.Quenching)
        {
            CancelQuenching();
        }
    }

    public bool OnInteractClick(MouseHoverInteractor interactor, bool isRightClick)
    {
        if (isRightClick) return false;
        if (gameLoop != null && gameLoop.CurrentStage != GameStage.Quenching) return false;

        
        if (IsQuenching)
        {
            if (Time.time >= _canPullAtTime)
            {
                PullOutBlade();
            }
            return true;
        }

        
        if (interactor.HeldItem is AnvilBlade blade && blade.State == BladeState.Forged)
        {
            StartQuenching(blade);
            interactor.ClearSelection();
            return true;
        }

        return false;
    }

    private void StartQuenching(AnvilBlade blade)
    {
        _activeBlade = blade;
        _activeBlade.PlaceIntoQuenchBarrel(bladeInBarrelPoint != null ? bladeInBarrelPoint : transform);

        _progress = 0f;
        _canPullAtTime = Time.time + 0.25f; 
        IsQuenching = true;

        if (steamParticles != null) steamParticles.Play();
        if (quenchPanel != null) quenchPanel.SetActive(true);
        if (quenchStatusText != null) quenchStatusText.text = "Закалка... Жмите ЛКМ, чтобы достать!";

        bool showHint = gameLoop != null && gameLoop.IsTutorialOrder;
        if (tutorialZoneRect != null)
        {
            tutorialZoneRect.gameObject.SetActive(showHint);
            if (showHint)
            {
                tutorialZoneRect.anchorMin = new Vector2(0f, idealMin);
                tutorialZoneRect.anchorMax = new Vector2(1f, idealMax);
                tutorialZoneRect.offsetMin = Vector2.zero;
                tutorialZoneRect.offsetMax = Vector2.zero;
            }
        }

        UpdateNeedle();
    }

    private void Update()
    {
        if (!IsQuenching) return;

        _progress += Time.deltaTime / quenchDuration;
        UpdateNeedle();

        
        if (_progress >= 1f)
        {
            _progress = 1f;
            PullOutBlade();
        }
    }

    public void PullOutBlade()
    {
        if (!IsQuenching || _activeBlade == null) return;

        IsQuenching = false;
        if (steamParticles != null) steamParticles.Stop();
        if (quenchPanel != null) quenchPanel.SetActive(false);
        if (tutorialZoneRect != null) tutorialZoneRect.gameObject.SetActive(false);

        
        float penalty = 0f;
        string resultMsg = "Идеальная закалка!";

        if (_progress < idealMin)
        {
            float missRatio = (idealMin - _progress) / idealMin; 
            penalty = Mathf.Lerp(minPenalty, maxPenalty, missRatio);
            resultMsg = $"Недокал! (-{Mathf.RoundToInt(penalty)}%)";
        }
        else if (_progress > idealMax)
        {
            float missRatio = (_progress - idealMax) / (1f - idealMax);
            penalty = Mathf.Lerp(minPenalty, maxPenalty, missRatio);
            resultMsg = $"Перекал! (-{Mathf.RoundToInt(penalty)}%)";
        }

        float finalQuality = Mathf.Max(minQuenchQuality, _activeBlade.Quality - penalty);
        if (quenchStatusText != null) quenchStatusText.text = resultMsg;

        float actualQuenchLoss = _activeBlade.Quality - finalQuality;
if (    gameLoop != null) gameLoop.SetQuenchingLoss(actualQuenchLoss);

        Debug.Log($"{resultMsg} Итоговое качество: {finalQuality:F0}%");

        _activeBlade.FinishQuenching(finalQuality, bladeReadyAfterQuench != null ? bladeReadyAfterQuench : transform);
        _activeBlade = null;
    }

    private void UpdateNeedle()
    {
        if (needleRect == null) return;

        float norm = Mathf.Clamp01(_progress);
        needleRect.anchorMin = new Vector2(0f, norm);
        needleRect.anchorMax = new Vector2(1f, norm);
        needleRect.anchoredPosition = Vector2.zero;
    }

    private void CancelQuenching()
    {
        IsQuenching = false;
        _activeBlade = null;
        if (steamParticles != null) steamParticles.Stop();
        if (quenchPanel != null) quenchPanel.SetActive(false);
        if (tutorialZoneRect != null) tutorialZoneRect.gameObject.SetActive(false);
    }
}