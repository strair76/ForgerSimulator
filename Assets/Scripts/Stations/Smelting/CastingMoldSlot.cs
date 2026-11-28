using System;
using UnityEngine;
using TMPro;

public class CastingMoldSlot : MonoBehaviour, IInteractable
{
    [Header("Точка возле формы, куда встаёт тигель при заливке")]
    [SerializeField] private Transform cruciblePourPoint;

    [Header("Таймеры заливки и остывания заготовки")]
    [SerializeField, Min(0f)] private float pourDuration = 1.5f; 
    [SerializeField, Min(0.5f)] private float coolDuration = 5f; 

    [Header("Заготовка внутри формы")]
    [SerializeField] private GameObject blankInMoldVisual;
    [SerializeField] private Renderer blankRenderer;
    [SerializeField] private int blankMaterialIndex = 0;
    [SerializeField] private Color hotEmissionColor = new(1f, 0.35f, 0.02f);
    [SerializeField] private float maxEmissionIntensity = 4f;     
    [SerializeField] private TMP_Text moldStatusText;

    [Header("Связи (если не назначены — найдутся сами)")]
    [SerializeField] private GameManager gameLoop;
    [SerializeField] private SmeltingStageManager smeltingStageManager;

    public bool IsPouring { get; private set; }
    public bool HasBlank { get; private set; }
    public bool IsCooled { get; private set; }
    public MetalType Metal1 { get; private set; }
    public MetalType Metal2 { get; private set; }
    public float CastingQuality { get; private set; }

    public bool CanHighlight => true;

    public event Action<MetalType, MetalType, float> OnBlankReady;
    public event Action<MetalType, MetalType, float> OnBlankTaken;

    private float _pourTimer;
    private float _coolTimer;
    private MaterialPropertyBlock _propBlock;

    private void Awake()
    {
        if (gameLoop == null) gameLoop = FindFirstObjectByType<GameManager>();
        if (smeltingStageManager == null) smeltingStageManager = FindFirstObjectByType<SmeltingStageManager>();

        _propBlock = new MaterialPropertyBlock();
        ResetMold();
    }

    private void Update()
    {
        
        if (IsPouring)
        {
            _pourTimer += Time.deltaTime;

            if (moldStatusText != null)
            {
                int sec = Mathf.CeilToInt(Mathf.Max(0f, pourDuration - _pourTimer));
                moldStatusText.text = $"Заливка... {sec} с";
            }

            if (_pourTimer >= pourDuration)
            {
                FinishPouring();
            }
            return;
        }

        
        if (!HasBlank || IsCooled) return;

        _coolTimer += Time.deltaTime;
        float t = Mathf.Clamp01(_coolTimer / coolDuration);

         UpdateBlankHeatVisual(1f - t);

        if (moldStatusText != null)
        {
            moldStatusText.text = $"Остывает... {Mathf.CeilToInt(coolDuration - _coolTimer)} с";
        }

        if (t >= 1f)
        {
            IsCooled = true;
            if (moldStatusText != null) moldStatusText.text = "Заготовка остыла! Можно доставать.";
            OnBlankReady?.Invoke(Metal1, Metal2, CastingQuality);
        }
    }

    public bool OnInteractClick(MouseHoverInteractor interactor, bool isRightClick)
    {
        if (isRightClick || IsPouring) return false;

        if (interactor.HeldItem is CrucibleContainer heldCrucible && heldCrucible.IsMoltenReady)
        {
            if (TryPourFromCrucible(heldCrucible)) interactor.ClearSelection();
            return true;
        }

        if (HasBlank)
        {
            if (!IsCooled)
            {
                BreakBlankAndRestart();
            }
            else
            {
                interactor.SelectItem(this);
            }
            return true;
        }

        return false;
    }

    public bool TryPourFromCrucible(CrucibleContainer crucible)
    {
        if (IsPouring || HasBlank || crucible == null || !crucible.IsMoltenReady) return false;

        Metal1 = crucible.Metal1;
        Metal2 = crucible.Metal2;
        CastingQuality = crucible.CurrentQuality;
        if (gameLoop != null) gameLoop.SetCastingLoss(crucible.PourWaitLoss);

        crucible.MoveAndPourToMold(cruciblePourPoint != null ? cruciblePourPoint : transform);

        if (pourDuration <= 0f)
        {
            FinishPouring();
        }
        else
        {
            IsPouring = true;
            _pourTimer = 0f;
        }

        return true;
    }

    private void FinishPouring()
    {
        IsPouring = false;
        HasBlank = true;
        IsCooled = false;
        _coolTimer = 0f;

        if (blankInMoldVisual != null) blankInMoldVisual.SetActive(true);
        UpdateBlankHeatVisual(1f);
    }

    private void BreakBlankAndRestart()
    {
        ResetMold();
        if (moldStatusText != null) moldStatusText.text = "Сломалась! Начинайте плавку заново.";

        if (smeltingStageManager != null)
        {
            smeltingStageManager.RespawnSameLayout();
        }
    }

    public void MoveBlankToAnvil(AnvilBlade targetBlade)
    {
        if (!HasBlank || !IsCooled) return;

        MetalType m1 = Metal1;
        MetalType m2 = Metal2;
        float quality = CastingQuality;

        ResetMold();

        if (targetBlade != null)
        {
            targetBlade.AppearOnAnvil(m1, m2, quality);
        }

        OnBlankTaken?.Invoke(m1, m2, quality);
    }

    private void UpdateBlankHeatVisual(float heat)
    {
        if (blankRenderer == null) return;

        Color emission = hotEmissionColor * (Mathf.Clamp01(heat) * maxEmissionIntensity);

        blankRenderer.GetPropertyBlock(_propBlock, blankMaterialIndex);
        _propBlock.SetColor("_EmissionColor", emission);
        blankRenderer.SetPropertyBlock(_propBlock, blankMaterialIndex);
    }

    public void ResetMold()
    {
        IsPouring = false;
        HasBlank = false;
        IsCooled = false;
        _pourTimer = 0f;
        _coolTimer = 0f;

        if (blankInMoldVisual != null) blankInMoldVisual.SetActive(false);
        if (moldStatusText != null) moldStatusText.text = "";
    }
}