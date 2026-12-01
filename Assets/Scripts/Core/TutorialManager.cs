using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum TutorialStep
{
    HoverAnyItem,
    FillCrucible,
    StartSmelting,
    FinishSmelting,
    PourIntoMold,
    PlaceBlankOnAnvil,
    StartHeating,
    FinishHeating,
    StartForging,
    FinishForging,
    MoveToBarrel,
    FinishQuenching,
    StartSecondOrder
}

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    private const string PrefsKey = "TutorialCompleted";

    [Serializable]
    public struct StepHint
    {
        public TutorialStep step;
        [TextArea(1, 2)] public string titleText;
        [TextArea(1, 3)] public string hintText;
        [Tooltip("0 = использовать общее время Hint Display Duration")]
        public float customDuration;
    }

    [Header("Связи")]
    [SerializeField] private CameraStationManager cameraManager;

    [Header("UI всплывающей подсказки")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private TMP_Text stepTitleText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private Image tutorialIconImage;
    [SerializeField] private Sprite tutorialIconSprite;

    [Header("Время показа подсказок")]
    [SerializeField, Min(0.5f)] private float hintDisplayDuration = 5f;

    [Header("Тексты для каждого шага")]
    [SerializeField] private List<StepHint> stepHints = new();

    public bool IsCompleted { get; private set; }
    public TutorialStep CurrentStep => (TutorialStep)_currentStepIndex;

    private int _currentStepIndex;
    private float _hideAtTime = -1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        IsCompleted = PlayerPrefs.GetInt(PrefsKey, 0) == 1;
        _currentStepIndex = 0;
        SetTutorialVisible(false);
    }

    private void OnEnable()
    {
        if (cameraManager != null) cameraManager.OnStationChanged += HandleStationChanged;
    }

    private void OnDisable()
    {
        if (cameraManager != null) cameraManager.OnStationChanged -= HandleStationChanged;
    }

    private void Update()
    {
        if (_hideAtTime > 0f && Time.time >= _hideAtTime)
        {
            _hideAtTime = -1f;
            SetTutorialVisible(false);
        }
    }

    private void HandleStationChanged(WorkStation station)
    {
        if (station == WorkStation.QuenchBarrel)
        {
            CompleteStep(TutorialStep.MoveToBarrel);
        }
    }

    public void CompleteStep(TutorialStep step)
    {
        if (IsCompleted) return;
        if (step != CurrentStep) return;

        ShowHintForStep(step);

        _currentStepIndex++;

        if (_currentStepIndex >= Enum.GetValues(typeof(TutorialStep)).Length)
        {
            IsCompleted = true;
            PlayerPrefs.SetInt(PrefsKey, 1);
            PlayerPrefs.Save();
            return;
        }

        if (CurrentStep == TutorialStep.MoveToBarrel &&
            cameraManager != null &&
            cameraManager.CurrentStation == WorkStation.QuenchBarrel)
        {
            CompleteStep(TutorialStep.MoveToBarrel);
        }
    }

    public void RestartTutorial()
    {
        PlayerPrefs.SetInt(PrefsKey, 0);
        PlayerPrefs.Save();

        IsCompleted = false;
        _currentStepIndex = 0;
        _hideAtTime = -1f;
        SetTutorialVisible(false);
    }

    public void RepeatLastHint()
    {
        if (IsCompleted || _currentStepIndex <= 0) return;
        ShowHintForStep((TutorialStep)(_currentStepIndex - 1));
    }

    private void ShowHintForStep(TutorialStep step)
    {
        StepHint data = GetHintData(step);
        float duration = data.customDuration > 0f ? data.customDuration : hintDisplayDuration;
        string title = data.titleText ?? "";
        string body = string.IsNullOrEmpty(data.hintText) ? $"Шаг: {step}" : data.hintText;

        if (stepTitleText != null) stepTitleText.text = title;
        if (hintText != null) hintText.text = body;
        SoundManager.Instance?.PlayTutorialHint();

        SetTutorialVisible(true);
        _hideAtTime = Time.time + duration;
    }

    private void SetTutorialVisible(bool visible)
    {
        if (tutorialPanel != null) tutorialPanel.SetActive(visible);

        if (tutorialIconImage != null)
        {
            if (visible && tutorialIconSprite != null)
            {
                tutorialIconImage.sprite = tutorialIconSprite;
                tutorialIconImage.gameObject.SetActive(true);
            }
            else
            {
                tutorialIconImage.gameObject.SetActive(false);
            }
        }
    }

    private StepHint GetHintData(TutorialStep step)
    {
        foreach (var item in stepHints)
        {
            if (item.step == step) return item;
        }
        return default;
    }
}