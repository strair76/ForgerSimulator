using UnityEngine;

[RequireComponent(typeof(Collider))]
public class HammerInteractable : MonoBehaviour, IInteractable
{
    [Header("Связи")]
    [SerializeField] private GameManager gameLoop;
    [SerializeField] private AnvilBlade anvilBlade;
    [SerializeField] private ForgingMiniGame forgingMiniGame;

    [Header("Точка возле камеры, куда переносится молот")]
    [SerializeField] private Transform hammerInHandPoint;

    [Header("Лёгкая анимация взмаха при ударе")]
    [SerializeField] private Vector3 swingEulerAngle = new(-55f, 0f, 0f);
    [SerializeField] private float swingReturnSpeed = 12f;

    
    public bool CanHighlight =>
        gameLoop != null &&
        gameLoop.CurrentStage == GameStage.Forging &&
        anvilBlade != null &&
        anvilBlade.State == BladeState.ReadyToHammer &&
        forgingMiniGame != null &&
        !forgingMiniGame.IsForgingActive;

    private Collider _col;
    private Transform _homeParent;
    private Vector3 _homeLocalPos;
    private Quaternion _homeLocalRot;
    private bool _isInHand;

    private void Awake()
    {
        _col = GetComponent<Collider>();
        if (gameLoop == null) gameLoop = FindFirstObjectByType<GameManager>();
        if (anvilBlade == null) anvilBlade = FindFirstObjectByType<AnvilBlade>();
        if (forgingMiniGame == null) forgingMiniGame = FindFirstObjectByType<ForgingMiniGame>();

        
        _homeParent = transform.parent;
        _homeLocalPos = transform.localPosition;
        _homeLocalRot = transform.localRotation;
    }

    private void Update()
    {
        if (!_isInHand) return;

        
        if (transform.localRotation != Quaternion.identity)
        {
            transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.identity, swingReturnSpeed * Time.deltaTime);
        }
    }

    public bool OnInteractClick(MouseHoverInteractor interactor, bool isRightClick)
    {
        if (isRightClick || !CanHighlight) return false;

        interactor.ClearSelection();
        forgingMiniGame.StartForgingAttempt();
        return true;
    }

    public void MoveToHand()
    {
        _isInHand = true;
        if (_col != null) _col.enabled = false; 

        var inspectable = GetComponent<InspectableItem>();
        if (inspectable != null)
        {
            inspectable.SetHovered(false);
            inspectable.SetSelected(false);
        }

        if (hammerInHandPoint != null)
        {
            transform.SetParent(hammerInHandPoint, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }
    }

    public void TriggerSwing()
    {
        if (!_isInHand) return;
        transform.localRotation = Quaternion.Euler(swingEulerAngle);
    }

    public void ReturnToTable()
    {
        _isInHand = false;
        transform.SetParent(_homeParent, false);
        transform.localPosition = _homeLocalPos;
        transform.localRotation = _homeLocalRot;

        if (_col != null) _col.enabled = true;
    }
}