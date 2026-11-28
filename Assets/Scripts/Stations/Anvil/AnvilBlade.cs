using UnityEngine;

public enum BladeState
{
    Hidden,
    Cold,           
    HeatingInForge, 
    HeatedAtForge,  
    ReadyToHammer,  
    Forged,         
    QuenchingInBarrel,  
    Quenched            
}

public class AnvilBlade : MonoBehaviour, IInteractable
{
    [Header("Связи")]
    [SerializeField] private GameManager gameLoop;
    [SerializeField] private GameObject bladeVisual;
    [SerializeField] private Renderer bladeRenderer;
    [SerializeField] private Transform defaultAnvilPoint;

    [Header("Цвета и штраф за частые нагревы")]
    [SerializeField] private int bladeMaterialIndex = 0;
    [SerializeField] private Color hotEmissionColor = new(1f, 0.35f, 0.02f);
    [SerializeField] private float maxEmissionIntensity = 4f;     
    [SerializeField] private int freeHeatCount = 4;
    [SerializeField] private float extraHeatPenalty = 8f;
    [SerializeField, Range(0f, 100f)] private float minForgingQuality = 50f;

    [Header("Остывание (1 = максимум, 0.3 = считается остывшим, но остывает дальше до 0)")]
    [SerializeField, Range(0f, 1f)] private float minWorkableHeat = 0.30f;
    [SerializeField, Min(0f)] private float coolRateHeatedAtForge = 0.05f;
    [SerializeField, Min(0f)] private float coolRateReadyToHammer = 0.08f;

    public MetalType Metal1 { get; private set; }
    public MetalType Metal2 { get; private set; }
    public float Quality { get; private set; }
    public int HeatCount { get; private set; }
    public float HeatLevel { get; private set; }
    public bool IsOnAnvil { get; private set; }
    public BladeState State { get; private set; } = BladeState.Hidden;

    public bool CanHighlight =>
        State == BladeState.Cold ||
        State == BladeState.HeatedAtForge ||
        State == BladeState.Forged ||
        State == BladeState.Quenched;

    private MaterialPropertyBlock _propBlock;

    private void Awake()
    {
        if (gameLoop == null) gameLoop = FindFirstObjectByType<GameManager>();
        _propBlock = new MaterialPropertyBlock();
        Hide();
    }

    private void OnEnable()
    {
        if (gameLoop != null) gameLoop.OnStageChanged += HandleStageChanged;
    }

    private void OnDisable()
    {
        if (gameLoop != null) gameLoop.OnStageChanged -= HandleStageChanged;
    }

    private void Update()
    {
        
        if (HeatLevel <= 0f) return;
        if (State == BladeState.Hidden || State == BladeState.HeatingInForge || State == BladeState.Forged) return;

        float coolRate = IsOnAnvil ? coolRateReadyToHammer : coolRateHeatedAtForge;
        if (coolRate <= 0f) return;

        HeatLevel = Mathf.Max(0f, HeatLevel - coolRate * Time.deltaTime);
        UpdateHeatVisual(HeatLevel);

        
        if (HeatLevel <= minWorkableHeat && (State == BladeState.HeatedAtForge || State == BladeState.ReadyToHammer))
        {
            State = BladeState.Cold;
        }
    }

    private void HandleStageChanged(GameStage stage)
    {
        if (stage == GameStage.Order || stage == GameStage.SmeltingAndCasting)
        {
            Hide();
        }
    }

    public bool OnInteractClick(MouseHoverInteractor interactor, bool isRightClick)
    {
        if (isRightClick || !CanHighlight) return false;

        interactor.SelectItem(this);
        return true;
    }

    public void AppearOnAnvil(MetalType m1, MetalType m2, float quality)
    {
        Metal1 = m1;
        Metal2 = m2;
        Quality = quality;
        HeatCount = 0;
        HeatLevel = 0f;
        IsOnAnvil = true;

        MoveToPoint(defaultAnvilPoint);
        State = BladeState.Cold;
        UpdateHeatVisual(0f);

        if (bladeVisual != null) bladeVisual.SetActive(true);
    }

    public void PlaceIntoForge(Transform forgeHeatPoint)
    {
        HeatCount++;
        if (HeatCount > freeHeatCount)
        {
            float newQuality = Mathf.Max(minForgingQuality, Quality - extraHeatPenalty);
            float actualLoss = Quality - newQuality;
            Quality = newQuality;

            if (gameLoop != null) gameLoop.AddForgingLoss(actualLoss);
            Debug.Log($"Частый нагрев ({HeatCount}-й раз)! Качество упало до {Quality:F0}%");
        }

        IsOnAnvil = false;
        HeatLevel = 0f;
        MoveToPoint(forgeHeatPoint);
        State = BladeState.HeatingInForge;
        UpdateHeatVisual(0f);
    }

    public void PlaceOnCounter(Transform counterPoint)
    {
        IsOnAnvil = false;
        MoveToPoint(counterPoint);
        State = BladeState.Hidden; 
    }

    public void MoveToReadyPointNearForge(Transform readyPoint)
    {
        IsOnAnvil = false;
        HeatLevel = 1f;
        MoveToPoint(readyPoint);
        State = BladeState.HeatedAtForge;
        UpdateHeatVisual(1f);
    }

    public void PlaceOnAnvilForHammering(Transform anvilPoint)
    {
        IsOnAnvil = true;
        MoveToPoint(anvilPoint != null ? anvilPoint : defaultAnvilPoint);
        State = BladeState.ReadyToHammer;
        UpdateHeatVisual(HeatLevel);
    }

    
    public void CoolDownAfterHits()
    {
        HeatLevel = Mathf.Min(HeatLevel, minWorkableHeat);
        State = BladeState.Cold;
        UpdateHeatVisual(HeatLevel);
    }

    public void MarkAsForged()
    {
        HeatLevel = 1f;
        State = BladeState.Forged;
        UpdateHeatVisual(HeatLevel);
    }

    public void Hide()
    {
        IsOnAnvil = false;
        HeatLevel = 0f;
        State = BladeState.Hidden;
        if (bladeVisual != null) bladeVisual.SetActive(false);
    }

    private void MoveToPoint(Transform target)
    {
        if (target == null) return;
        transform.SetPositionAndRotation(target.position, target.rotation);
    }

    public void PlaceIntoQuenchBarrel(Transform barrelPoint)
    {
        IsOnAnvil = false;
        MoveToPoint(barrelPoint);
        State = BladeState.QuenchingInBarrel;
    }

    public void FinishQuenching(float newQuality, Transform readyPoint)
    {
        Quality = newQuality;
        HeatLevel = 0f;
        UpdateHeatVisual(0f);
        MoveToPoint(readyPoint);
        State = BladeState.Quenched;
    }

    private void UpdateHeatVisual(float heat)
    {
        if (bladeRenderer == null) return;

        
        Color emission = hotEmissionColor * (Mathf.Clamp01(heat) * maxEmissionIntensity);

        bladeRenderer.GetPropertyBlock(_propBlock, bladeMaterialIndex);
        _propBlock.SetColor("_EmissionColor", emission);
        bladeRenderer.SetPropertyBlock(_propBlock, bladeMaterialIndex);
    }
}