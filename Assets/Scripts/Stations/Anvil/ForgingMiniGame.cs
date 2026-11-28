using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

public class ForgingMiniGame : MonoBehaviour
{
    [Header("Связи")]
    [SerializeField] private GameManager gameLoop;
    [SerializeField] private AnvilBlade anvilBlade;
    [SerializeField] private HammerInteractable hammer;

    [Header("UI мини-игры ковки")]
    [SerializeField] private GameObject forgingPanel;
    [SerializeField] private RectTransform hitArrowRect;    
    [SerializeField] private RectTransform zone1CenterRect; 
    [SerializeField] private RectTransform zone2MiddleRect; 
    [SerializeField] private RectTransform zone3OuterRect;  
    [SerializeField] private Image forgeProgressFill;       
    [SerializeField] private TMP_Text hitsLeftText;
    [SerializeField] private TMP_Text feedbackText;

    [Header("Общие настройки ударов и цели")]
    [SerializeField] private float arrowSpeed = 1.8f;
    [SerializeField] private int hitsPerHeat = 3;
    [SerializeField] private float hitCooldown = 0.25f;
    [SerializeField] private float targetPoints = 30f;      

    [Header("Зоны дартса (отклонение от центра 0.5 и очки)")]
    [SerializeField] private float zone1HalfWidth = 0.05f;  
    [SerializeField] private float zone1Points = 10f;

    [SerializeField] private float zone2HalfWidth = 0.20f;  
    [SerializeField] private float zone2Points = 7f;

    [SerializeField] private float zone3HalfWidth = 0.40f;  
    [SerializeField] private float zone3Points = 4f;

    public bool IsForgingActive { get; private set; }

    private float _currentPoints;
    private int _hitsRemaining;
    private float _arrowTimer;
    private float _nextHitAllowedTime;

    private void Awake()
    {
        if (gameLoop == null) gameLoop = FindFirstObjectByType<GameManager>();
        if (anvilBlade == null) anvilBlade = FindFirstObjectByType<AnvilBlade>();
        if (hammer == null) hammer = FindFirstObjectByType<HammerInteractable>();

        if (forgingPanel != null) forgingPanel.SetActive(false);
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
        if (stage == GameStage.Forging)
        {
            _currentPoints = 0f;
            UpdateProgressUI();
        }
        else
        {
            StopAttempt(returnHammer: true);
        }
    }

    public void StartForgingAttempt()
    {
        if (anvilBlade == null || anvilBlade.State != BladeState.ReadyToHammer) return;

        IsForgingActive = true;
        _hitsRemaining = hitsPerHeat;
        _arrowTimer = 0f;
        _nextHitAllowedTime = Time.time + 0.15f;

        if (hammer != null) hammer.MoveToHand();
        if (forgingPanel != null) forgingPanel.SetActive(true);
        if (feedbackText != null) feedbackText.text = "Попадите в центр!";

        PositionAllZones();
        UpdateProgressUI();
    }

    private void Update()
    {
        if (!IsForgingActive) return;

        
        if (anvilBlade == null || anvilBlade.State != BladeState.ReadyToHammer)
        {
            if (feedbackText != null) feedbackText.text = "Остыл до 30%! Нагрейте снова.";
            StopAttempt(returnHammer: true);
            return;
        }

        _arrowTimer += Time.deltaTime;
        float arrowPos = Mathf.PingPong(_arrowTimer * arrowSpeed, 1f);

        if (hitArrowRect != null)
        {
            hitArrowRect.anchorMin = new Vector2(0f, arrowPos);
            hitArrowRect.anchorMax = new Vector2(1f, arrowPos);
            hitArrowRect.anchoredPosition = Vector2.zero;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (Time.time < _nextHitAllowedTime) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            PerformHit(arrowPos);
        }
    }

    private void PerformHit(float arrowPos)
    {
        _nextHitAllowedTime = Time.time + hitCooldown;
        _hitsRemaining--;

        if (hammer != null) hammer.TriggerSwing();

        
        float dist = Mathf.Abs(arrowPos - 0.5f);
        float gained = 0f;
        string label = "Мимо!";

        if (dist <= zone1HalfWidth)
        {
            gained = zone1Points;
            label = "В яблочко!";
        }
        else if (dist <= zone2HalfWidth)
        {
            gained = zone2Points;
            label = "Хорошо!";
        }
        else if (dist <= zone3HalfWidth)
        {
            gained = zone3Points;
            label = "Слабо!";
        }

        _currentPoints += gained;

        if (feedbackText != null)
        {
            feedbackText.text = $"{label} (+{gained})";
        }

        UpdateProgressUI();

        if (_currentPoints >= targetPoints)
        {
            CompleteForging();
            return;
        }

        if (_hitsRemaining <= 0)
        {
            anvilBlade.CoolDownAfterHits();
            StopAttempt(returnHammer: true);
        }
    }

    private void CompleteForging()
    {
        StopAttempt(returnHammer: true);

        if (anvilBlade != null)
        {
            anvilBlade.MarkAsForged();
        }

        Debug.Log($"Меч выкован! Набрано {_currentPoints}/{targetPoints} очков, Качество: {anvilBlade.Quality:F0}%");

        if (gameLoop != null)
        {
            gameLoop.SetStage(GameStage.Quenching);
        }
    }

    private void StopAttempt(bool returnHammer)
    {
        IsForgingActive = false;
        if (forgingPanel != null) forgingPanel.SetActive(false);
        if (returnHammer && hammer != null) hammer.ReturnToTable();
    }

    private void PositionAllZones()
    {
        SetZoneAnchors(zone3OuterRect, zone3HalfWidth);
        SetZoneAnchors(zone2MiddleRect, zone2HalfWidth);
        SetZoneAnchors(zone1CenterRect, zone1HalfWidth);
    }

    private static void SetZoneAnchors(RectTransform rect, float halfWidth)
    {
        if (rect == null) return;

        rect.anchorMin = new Vector2(0f, Mathf.Clamp01(0.5f - halfWidth));
        rect.anchorMax = new Vector2(1f, Mathf.Clamp01(0.5f + halfWidth));
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void UpdateProgressUI()
    {
        if (forgeProgressFill != null)
        {
            forgeProgressFill.fillAmount = targetPoints > 0f ? Mathf.Clamp01(_currentPoints / targetPoints) : 0f;
        }

        if (hitsLeftText != null)
        {
            hitsLeftText.text = $"Удары: {_hitsRemaining}/{hitsPerHeat}";
        }
    }
}