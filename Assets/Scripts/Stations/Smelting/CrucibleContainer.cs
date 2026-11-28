using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CrucibleContainer : MonoBehaviour, IInteractable
{
    [Header("Точка над отверстием тигля, откуда падают слитки")]
    [SerializeField] private Transform ingotDropPoint;
    [SerializeField] private float dropSpreadRadius = 0.03f;
    [SerializeField] private int maxIngots = 2;

    [Header("Визуал жидкого металла и скрытие после заливки")]
    [SerializeField] private GameObject moltenMetalVisual;
    [SerializeField] private float hideAfterPourDelay = 1.5f; 

    [Header("Порча качества и таймер провала, если долго не заливать в форму")]
    [SerializeField] private float gracePeriodSeconds = 4f;     
    [SerializeField] private float qualityLossPerSecond = 5f;   
    [SerializeField, Range(0f, 100f)] private float minQuality = 60f;
    [SerializeField] private float maxPourWaitTime = 25f;       
    [SerializeField] private TMP_Text pourTimerText;            
    [SerializeField] private SmeltingStageManager smeltingStageManager;
    

    public bool IsInForge { get; private set; }
    public bool IsMoltenReady { get; private set; }
    public bool IsPoured { get; private set; }
    public bool CanAcceptIngot => !IsInForge && !IsMoltenReady && !IsPoured && _ingots.Count < maxIngots;
    public bool CanHighlight => !IsInForge && !IsPoured;

    public MetalType Metal1 { get; private set; }
    public MetalType Metal2 { get; private set; }
    public float CurrentQuality { get; private set; } = 100f;
    private float _initialMoltenQuality;
    public float PourWaitLoss => Mathf.Max(0f, _initialMoltenQuality - CurrentQuality);

    public IReadOnlyList<IngotItem> Ingots => _ingots;

    private readonly List<IngotItem> _ingots = new();
    private Collider _mainCollider;

    private Transform _tableParent;
    private Vector3 _tableLocalPos;
    private Quaternion _tableLocalRot;
    private float _moltenWaitTimer;
    private float _hideAtTime;
    private bool _isPourWaitActive;

    private void Awake()
    {
        _mainCollider = GetComponentInChildren<Collider>();
        if (smeltingStageManager == null) smeltingStageManager = FindFirstObjectByType<SmeltingStageManager>();
        if (moltenMetalVisual != null) moltenMetalVisual.SetActive(false);
    }

    private void OnDisable()
    {
        if (_isPourWaitActive && pourTimerText != null)
        {
            pourTimerText.text = "";
        }
        _isPourWaitActive = false;
    }

    private void Update()
    {
        
        if (IsMoltenReady && !IsPoured)
        {
            _moltenWaitTimer += Time.deltaTime;

            if (pourTimerText != null && maxPourWaitTime > 0f)
            {
                int secondsLeft = Mathf.CeilToInt(Mathf.Max(0f, maxPourWaitTime - _moltenWaitTimer));
                pourTimerText.text = $"Залейте в форму: {secondsLeft} с";
            }

            if (_moltenWaitTimer > gracePeriodSeconds)
            {
                CurrentQuality = Mathf.Max(minQuality, CurrentQuality - qualityLossPerSecond * Time.deltaTime);
            }

            if (maxPourWaitTime > 0f && _moltenWaitTimer >= maxPourWaitTime)
            {
                FailPourByTimeout();
                return;
            }
        }

        
        if (IsPoured && Time.time >= _hideAtTime)
        {
            gameObject.SetActive(false);
        }
    }

    private void FailPourByTimeout()
    {
        _isPourWaitActive = false;
        IsMoltenReady = false;

        if (pourTimerText != null)
        {
            pourTimerText.text = "Металл застыл в тигле! Плавьте заново.";
        }

        Debug.Log("Вы не успели залить металл в форму! Расплав застыл.");

        if (smeltingStageManager != null)
        {
            smeltingStageManager.RespawnSameLayout();
        }
    }

    public bool OnInteractClick(MouseHoverInteractor interactor, bool isRightClick)
    {
        if (isRightClick) return false;

        if (interactor.HeldItem is IngotItem heldIngot)
        {
            if (TryAddIngot(heldIngot)) interactor.ClearSelection();
            return true;
        }

        if (!IsInForge && !IsPoured)
        {
            interactor.SelectItem(this);
            return true;
        }

        return false;
    }

    public bool TryAddIngot(IngotItem ingot)
    {
        if (!CanAcceptIngot || ingot == null || ingot.IsInCrucible) return false;

        Vector3 basePos = ingotDropPoint != null ? ingotDropPoint.position : transform.position + Vector3.up * 0.2f;
        Vector2 randomCircle = Random.insideUnitCircle * dropSpreadRadius;
        Vector3 dropPos = basePos + new Vector3(randomCircle.x, 0f, randomCircle.y);

        ingot.DropIntoCrucible(transform, dropPos);
        _ingots.Add(ingot);
        return true;
    }

    public void PlaceIntoForge(Transform forgeSlot)
    {
        if (forgeSlot == null) return;

        _tableParent = transform.parent;
        _tableLocalPos = transform.localPosition;
        _tableLocalRot = transform.localRotation;

        transform.rotation = forgeSlot.rotation;
        Physics.SyncTransforms();

        if (_mainCollider != null)
        {
            Vector3 bottomCenter = new Vector3(
                _mainCollider.bounds.center.x,
                _mainCollider.bounds.min.y,
                _mainCollider.bounds.center.z
            );
            Vector3 offset = transform.position - bottomCenter;
            transform.position = forgeSlot.position + offset;
        }
        else
        {
            transform.position = forgeSlot.position;
        }

        Physics.SyncTransforms();

        foreach (var ingot in _ingots)
        {
            if (ingot != null) ingot.SyncAfterCrucibleTeleport();
        }

        IsInForge = true;
    }

    public void ReturnFromForgeAfterSmelting(MetalType m1, MetalType m2, float qualityAfterSmelting)
    {
        IsInForge = false;
        IsMoltenReady = true;
        _isPourWaitActive = true;
        Metal1 = m1;
        Metal2 = m2;
        CurrentQuality = qualityAfterSmelting;
        _initialMoltenQuality = qualityAfterSmelting;
        _moltenWaitTimer = 0f;

        foreach (var ingot in _ingots)
        {
            if (ingot != null) ingot.gameObject.SetActive(false);
        }
        if (moltenMetalVisual != null) moltenMetalVisual.SetActive(true);

        transform.SetParent(_tableParent, false);
        transform.localPosition = _tableLocalPos;
        transform.localRotation = _tableLocalRot;
        Physics.SyncTransforms();
    }

    public void MoveAndPourToMold(Transform pourPoint)
    {
        if (pourPoint != null)
        {
            transform.rotation = pourPoint.rotation;
            Physics.SyncTransforms();

            if (_mainCollider != null)
            {
                Vector3 pivotToCenter = _mainCollider.bounds.center - transform.position;
                transform.position = pourPoint.position - pivotToCenter;
            }
            else
            {
                transform.position = pourPoint.position;
            }
            Physics.SyncTransforms();
        }

        IsMoltenReady = false;
        _isPourWaitActive = false;
        IsPoured = true;

        if (pourTimerText != null) pourTimerText.text = "";
        if (moltenMetalVisual != null) moltenMetalVisual.SetActive(false);

        foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;
        var inspectable = GetComponent<InspectableItem>();
        if (inspectable != null)
        {
            inspectable.SetHovered(false);
            inspectable.SetSelected(false);
        }

        if (hideAfterPourDelay <= 0f)
        {
            gameObject.SetActive(false);
        }
        else
        {
            _hideAtTime = Time.time + hideAfterPourDelay;
        }
    }
}