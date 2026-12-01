using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;
using Unity.Cinemachine;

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

    [Header("Тряска камеры при ударе")]
    [SerializeField] private CinemachineImpulseSource impulseSource;
    [SerializeField] private float shakeStrength = 0.35f; // Сила тряски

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

        TutorialManager.Instance?.CompleteStep(TutorialStep.StartForging);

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

        SoundManager.Instance?.PlayHammerHit();
        
        float dist = Mathf.Abs(arrowPos - 0.5f);
        float gained = 0f;

        if (dist <= zone1HalfWidth) gained = zone1Points;

        else if (dist <= zone2HalfWidth) gained = zone2Points;

        else if (dist <= zone3HalfWidth) gained = zone3Points;


        _currentPoints += gained;

        if (impulseSource != null)
        {
            Vector3 randomDir = new Vector3(
                Random.Range(-1f, 1f),
                Random.Range(-1f, -0.3f),
                Random.Range(-0.4f, 0.4f)
            ).normalized;

            float hitFactor = zone1Points > 0f ? (0.6f + (gained / zone1Points) * 0.6f) : 1f;
            impulseSource.GenerateImpulseWithVelocity(randomDir * (shakeStrength * hitFactor));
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

        TutorialManager.Instance?.CompleteStep(TutorialStep.FinishForging);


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