using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public enum BladeLength
{
    Short,
    Medium,
    Long
}

public enum GameStage
{
    Order,
    SmeltingAndCasting,
    Forging,
    Quenching,
    Result
}

[Serializable]
public class OrderTemplate
{
    public string monsterName = "Упырь";
    public Sprite monsterReference;
    public BladeLength bladeLength = BladeLength.Medium;

    [Header("Нужный сплав")]
    public MetalType requiredMetal1 = MetalType.Iron;
    public MetalType requiredMetal2 = MetalType.Silver;

    [Header("Экономика")]
    [Min(1)] public int basePrice = 300;
    [Min(0)] public int priceSpread = 25;
}

public class ActiveOrder
{
    public OrderTemplate Template { get; }
    public int FinalPrice { get; }
    public Sprite CustomerPortrait { get; }

    public ActiveOrder(OrderTemplate template, int finalPrice, Sprite customerPortrait)
    {
        Template = template;
        FinalPrice = finalPrice;
        CustomerPortrait = customerPortrait;
    }
}

public class OrderResultData
{
    public string GradeTitle;
    public bool AlloyCorrect;
    public float CompletionSeconds;
    public float SmeltingLoss;
    public float CastingLoss;
    public float ForgingLoss;
    public float QuenchingLoss;
    public float FinalQuality;
    public int EarnedCrowns;
    public int TotalCrowns;
}

public class GameManager : MonoBehaviour
{
    [Header("Связи и старт")]
    [SerializeField] private CameraStationManager cameraManager;

    [Header("База заказов")]
    [SerializeField] private List<OrderTemplate> orderTemplates = new();

    [Header("Случайные фото заказчиков")]
    [SerializeField] private List<Sprite> customerPortraits = new();

    [Header("Настройки финальной оценки")]
    [SerializeField, Range(0f, 100f)] private float perfectQualityThreshold = 80f; 
    [SerializeField, Range(0f, 100f)] private float okQualityThreshold = 45f;      
    [SerializeField, Range(0f, 1f)] private float okPayMultiplier = 0.6f;
    [SerializeField, Range(0f, 1f)] private float scrapPayMultiplier = 0f;

    public GameStage CurrentStage { get; private set; }
    public ActiveOrder CurrentOrder { get; private set; }
    public IReadOnlyList<OrderTemplate> OrderTemplates => orderTemplates;

    public int OrderNumber { get; private set; }
    public bool IsTutorialOrder => TutorialManager.Instance != null ? !TutorialManager.Instance.IsCompleted : OrderNumber <= 1;
    public int TotalMoney { get; private set; }
    private const string MoneyPrefsKey = "TotalCrowns";

    public event Action<ActiveOrder> OnOrderStarted;
    public event Action<GameStage> OnStageChanged;
    public event Action<OrderResultData> OnOrderEvaluated;

    private int _lastOrderIndex = -1;
    private float _orderStartTime;
    private float _smeltingLoss;
    private float _castingLoss;
    private float _forgingLoss;
    private float _quenchingLoss;

    private void Awake()
    {
        TotalMoney = PlayerPrefs.GetInt(MoneyPrefsKey, 0);
    }

    private void Start()
    {
        StartNewOrder();
    }

    [ContextMenu("Создать новый заказ")]
    public void StartNewOrder()
    {
        if (orderTemplates.Count == 0)

        OrderNumber++;

        TutorialManager.Instance?.CompleteStep(TutorialStep.StartSecondOrder);

        int orderIndex = Random.Range(0, orderTemplates.Count);
        if (orderTemplates.Count > 1 && orderIndex == _lastOrderIndex)
        {
            orderIndex = (orderIndex + 1) % orderTemplates.Count;
        }
        _lastOrderIndex = orderIndex;
        OrderTemplate chosenTemplate = orderTemplates[orderIndex];

        int minRaw = Mathf.Max(10, chosenTemplate.basePrice - chosenTemplate.priceSpread);
        int maxRaw = Mathf.Max(minRaw, chosenTemplate.basePrice + chosenTemplate.priceSpread);
        int minTens = Mathf.CeilToInt(minRaw / 10f);
        int maxTens = Mathf.FloorToInt(maxRaw / 10f);

        int finalPrice = (minTens <= maxTens)
            ? Random.Range(minTens, maxTens + 1) * 10
            : Mathf.Max(10, Mathf.RoundToInt(chosenTemplate.basePrice / 10f) * 10);

        Sprite portrait = customerPortraits.Count > 0
            ? customerPortraits[Random.Range(0, customerPortraits.Count)]
            : null;

        ResetOrderStats();
        CurrentOrder = new ActiveOrder(chosenTemplate, finalPrice, portrait);
        SetStage(GameStage.Order);

        if (cameraManager != null) cameraManager.SwitchTo(WorkStation.Counter);
        OnOrderStarted?.Invoke(CurrentOrder);
    }

    public void AcceptCurrentOrder()
    {
        if (CurrentStage != GameStage.Order) return;
        _orderStartTime = Time.time; 
        SetStage(GameStage.SmeltingAndCasting);
    }

    public void SetStage(GameStage newStage)
    {
        CurrentStage = newStage;
        OnStageChanged?.Invoke(CurrentStage);
    }

    public void SetSmeltingLoss(float loss) => _smeltingLoss = Mathf.Max(0f, loss);
    public void SetCastingLoss(float loss) => _castingLoss = Mathf.Max(0f, loss);
    public void AddForgingLoss(float loss) => _forgingLoss += Mathf.Max(0f, loss);
    public void SetQuenchingLoss(float loss) => _quenchingLoss = Mathf.Max(0f, loss);

    public void EvaluateAndCompleteOrder(AnvilBlade blade)
    {
        if (CurrentOrder == null || blade == null) return;

        float elapsed = Time.time - _orderStartTime;

        
        MetalType need1 = CurrentOrder.Template.requiredMetal1;
        MetalType need2 = CurrentOrder.Template.requiredMetal2;
        bool alloyCorrect =
            (blade.Metal1 == need1 && blade.Metal2 == need2) ||
            (blade.Metal1 == need2 && blade.Metal2 == need1);

        string grade;
        int earned;

        if (!alloyCorrect)
        {
            grade = "БРАК (Не тот сплав)";
            earned = Mathf.RoundToInt(CurrentOrder.FinalPrice * scrapPayMultiplier);
        }
        else if (blade.Quality >= perfectQualityThreshold)
        {
            grade = "ИДЕАЛЬНО";
            earned = CurrentOrder.FinalPrice;
        }
        else if (blade.Quality >= okQualityThreshold)
        {
            grade = "СОЙДЁТ";
            earned = Mathf.RoundToInt(CurrentOrder.FinalPrice * okPayMultiplier);
        }
        else
        {
            grade = "БРАК (Низкое качество)";
            earned = Mathf.RoundToInt(CurrentOrder.FinalPrice * scrapPayMultiplier);
        }

        TotalMoney += earned;
        PlayerPrefs.SetInt(MoneyPrefsKey, TotalMoney);
        PlayerPrefs.Save();

        var result = new OrderResultData
        {
            GradeTitle = grade,
            AlloyCorrect = alloyCorrect,
            CompletionSeconds = elapsed,
            SmeltingLoss = _smeltingLoss,
            CastingLoss = _castingLoss,
            ForgingLoss = _forgingLoss,
            QuenchingLoss = _quenchingLoss,
            FinalQuality = blade.Quality,
            EarnedCrowns = earned,
            TotalCrowns = TotalMoney
        };

        SetStage(GameStage.Result);
        OnOrderEvaluated?.Invoke(result);
    }

    private void ResetOrderStats()
    {
        _orderStartTime = Time.time;
        _smeltingLoss = 0f;
        _castingLoss = 0f;
        _forgingLoss = 0f;
        _quenchingLoss = 0f;
    }
}