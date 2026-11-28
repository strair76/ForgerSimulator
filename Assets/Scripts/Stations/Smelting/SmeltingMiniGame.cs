using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Random = UnityEngine.Random;

public class SmeltingMiniGame : MonoBehaviour
{
    [Header("Связи")]
    [SerializeField] private GameManager gameLoop;
    [SerializeField] private ForgeCrucibleSlot forgeSlot;
    [SerializeField] private FurnaceTemperature furnace;
    [SerializeField] private SmeltingStageManager smeltingStageManager;

    [Header("UI плавки")]
    [SerializeField] private GameObject smeltingProgressPanel;
    [SerializeField] private RectTransform tutorialZoneRect;
    [SerializeField] private Image meltProgressFill;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text smeltTimerText; 

    [Header("Шаблоны текста при плавке")]
    [Tooltip("Доступные теги: {progress} — проценты плавки, {temp} — градусы, {quality} — качество")]
    [SerializeField, TextArea(1, 2)] private string meltingTextTemplate = "Плавится... {progress}%";
    [SerializeField, TextArea(1, 2)] private string underheatTextTemplate = "Остывает! Жмите ПКМ по мехам";
    [SerializeField, TextArea(1, 2)] private string overheatTextTemplate = "ПЕРЕГРЕВ! Жмите ЛКМ по мехам";

    [Header("Параметры плавки и качества")]
    [SerializeField] private float tempTolerance = 60f;
    [SerializeField] private float meltDuration = 6f;
    [SerializeField] private float maxSmeltTime = 35f;         
    [SerializeField] private float overheatPenaltyRate = 8f;
    [SerializeField, Range(0f, 100f)] private float minQuality = 70f; 

    [Header("Случайный скачок температуры (0 или 1 раз за плавку)")]
    [SerializeField, Range(0f, 1f)] private float surgeChance = 0.6f;
    [SerializeField] private float surgeAmount = 200f;
    [SerializeField] private float surgePivotTemp = 1350f;
    [SerializeField] private bool allowSurgeInTutorial = false;

    public bool IsSmeltingActive { get; private set; }
    public float CurrentQuality { get; private set; } = 100f;

    public event Action<MetalType, MetalType, float> OnSmeltingCompleted;

    private CrucibleContainer _activeCrucible;
    private MetalType _metal1;
    private MetalType _metal2;
    private float _targetTemp;
    private float _meltProgress;
    private float _elapsedSmeltTime;

    private bool _surgeTriggered;
    private float _surgeAtProgress;

    private void Awake()
    {
        if (gameLoop == null) gameLoop = FindFirstObjectByType<GameManager>();
        if (smeltingStageManager == null) smeltingStageManager = FindFirstObjectByType<SmeltingStageManager>();

        if (smeltingProgressPanel != null) smeltingProgressPanel.SetActive(false);
        if (tutorialZoneRect != null) tutorialZoneRect.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (forgeSlot != null) forgeSlot.OnCruciblePlaced += StartSmelting;
        if (gameLoop != null) gameLoop.OnStageChanged += HandleStageChanged;
    }

    private void OnDisable()
    {
        if (forgeSlot != null) forgeSlot.OnCruciblePlaced -= StartSmelting;
        if (gameLoop != null) gameLoop.OnStageChanged -= HandleStageChanged;
    }

    private void HandleStageChanged(GameStage stage)
    {
        if (stage != GameStage.SmeltingAndCasting)
        {
            StopSmelting();
        }
    }

    private void StartSmelting(CrucibleContainer crucible)
    {
        if (crucible == null || crucible.Ingots.Count < 2 || furnace == null) return;

        _activeCrucible = crucible;
        _metal1 = crucible.Ingots[0].MetalType;
        _metal2 = crucible.Ingots[1].MetalType;
        _targetTemp = AlloyCalculator.CalculateAlloyMeltingTemp(_metal1, _metal2);

        _meltProgress = 0f;
        _elapsedSmeltTime = 0f;
        CurrentQuality = 100f;
        IsSmeltingActive = true;

        bool isTutorial = gameLoop != null && gameLoop.IsTutorialOrder;

        bool canSurge = !isTutorial || allowSurgeInTutorial;
        if (canSurge && Random.value <= surgeChance)
        {
            _surgeTriggered = false;
            _surgeAtProgress = Random.Range(0.25f, 0.75f);
        }
        else
        {
            _surgeTriggered = true;
        }

        furnace.ResetToStartTemp();
        furnace.SetActive(true);

        if (meltProgressFill != null) meltProgressFill.fillAmount = 0f;
        if (smeltingProgressPanel != null) smeltingProgressPanel.SetActive(true);

        if (tutorialZoneRect != null)
        {
            tutorialZoneRect.gameObject.SetActive(isTutorial);
            if (isTutorial) PositionTutorialZone();
        }
    }

    private void Update()
    {
        if (!IsSmeltingActive || furnace == null) return;

        
        _elapsedSmeltTime += Time.deltaTime;
        if (smeltTimerText != null && maxSmeltTime > 0f)
        {
            int secondsLeft = Mathf.CeilToInt(Mathf.Max(0f, maxSmeltTime - _elapsedSmeltTime));
            smeltTimerText.text = $"Осталось: {secondsLeft} с";
        }

        
        if (!_surgeTriggered && _meltProgress >= _surgeAtProgress)
        {
            _surgeTriggered = true;
            float direction = (_targetTemp < surgePivotTemp) ? 1f : -1f;
            furnace.ApplyTempSurge(direction * surgeAmount);
        }

        
        float diff = furnace.CurrentTemp - _targetTemp;

        if (Mathf.Abs(diff) <= tempTolerance)
        {
            _meltProgress += Time.deltaTime / meltDuration;
            SetStatusText(meltingTextTemplate);
        }
        else if (diff > tempTolerance)
        {
            
            CurrentQuality = Mathf.Max(minQuality, CurrentQuality - overheatPenaltyRate * Time.deltaTime);
            SetStatusText(overheatTextTemplate);
        }
        else
        {
            SetStatusText(underheatTextTemplate);
        }

        if (meltProgressFill != null)
        {
            meltProgressFill.fillAmount = Mathf.Clamp01(_meltProgress);
        }

        
        if (_meltProgress >= 1f)
        {
            CompleteSmelting();
        }
        else if (maxSmeltTime > 0f && _elapsedSmeltTime >= maxSmeltTime)
        {
            FailSmeltingByTimeout();
        }
    }

    private void FailSmeltingByTimeout()
    {
        Debug.Log("Плавка шла слишком долго! Сплав испорчен, нужно переплавить заново.");
        StopSmelting();

        if (smeltingStageManager != null)
        {
            smeltingStageManager.RespawnSameLayout();
        }
        else if (forgeSlot != null)
        {
            forgeSlot.ClearSlot();
        }
    }

    private void SetStatusText(string template)
    {
        if (statusText == null) return;

        string formatted = template
            .Replace("{progress}", Mathf.Clamp(Mathf.RoundToInt(_meltProgress * 100f), 0, 100).ToString())
            .Replace("{temp}", Mathf.RoundToInt(furnace.CurrentTemp).ToString())
            .Replace("{quality}", Mathf.RoundToInt(CurrentQuality).ToString());

        if (statusText.text != formatted)
        {
            statusText.text = formatted;
        }
    }

    private void PositionTutorialZone()
    {
        float minNorm = Mathf.InverseLerp(furnace.MinTemp, furnace.MaxTemp, _targetTemp - tempTolerance);
        float maxNorm = Mathf.InverseLerp(furnace.MinTemp, furnace.MaxTemp, _targetTemp + tempTolerance);

        tutorialZoneRect.anchorMin = new Vector2(0f, minNorm);
        tutorialZoneRect.anchorMax = new Vector2(1f, maxNorm);
        tutorialZoneRect.offsetMin = Vector2.zero;
        tutorialZoneRect.offsetMax = Vector2.zero;
    }

    private void CompleteSmelting()
    {
        IsSmeltingActive = false;
        if (smeltingProgressPanel != null) smeltingProgressPanel.SetActive(false);
        if (tutorialZoneRect != null) tutorialZoneRect.gameObject.SetActive(false);
        if (furnace != null) furnace.SetActive(false);
        if (gameLoop != null) gameLoop.SetSmeltingLoss(100f - CurrentQuality);

        if (_activeCrucible != null)
        {
            _activeCrucible.ReturnFromForgeAfterSmelting(_metal1, _metal2, CurrentQuality);
            _activeCrucible = null;
        }

        if (forgeSlot != null)
        {
            forgeSlot.ClearSlot();
        }

        Debug.Log($"Плавка завершена! Сплав: {_metal1} + {_metal2}, Качество: {CurrentQuality:F0}%");
        OnSmeltingCompleted?.Invoke(_metal1, _metal2, CurrentQuality);
    }

    public void StopSmelting()
    {
        IsSmeltingActive = false;
        if (smeltingProgressPanel != null) smeltingProgressPanel.SetActive(false);
        if (tutorialZoneRect != null) tutorialZoneRect.gameObject.SetActive(false);
        if (furnace != null) furnace.SetActive(false);
        _activeCrucible = null;
    }
}