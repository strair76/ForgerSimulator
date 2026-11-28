using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CounterDropSlot : MonoBehaviour, IInteractable
{
    [SerializeField] private GameManager gameLoop;
    [SerializeField] private AnvilBlade anvilBlade;
    [SerializeField] private Transform bladeOnCounterPoint; 

    
    public bool CanHighlight =>
        gameLoop != null &&
        gameLoop.CurrentStage == GameStage.Quenching &&
        anvilBlade != null &&
        anvilBlade.State == BladeState.Quenched;

    private void Awake()
    {
        if (gameLoop == null) gameLoop = FindFirstObjectByType<GameManager>();
        if (anvilBlade == null) anvilBlade = FindFirstObjectByType<AnvilBlade>();
    }

    public bool OnInteractClick(MouseHoverInteractor interactor, bool isRightClick)
    {
        if (isRightClick) return false;
        if (gameLoop == null || gameLoop.CurrentStage != GameStage.Quenching) return false;

        if (interactor.HeldItem is AnvilBlade blade && blade.State == BladeState.Quenched)
        {
            blade.PlaceOnCounter(bladeOnCounterPoint != null ? bladeOnCounterPoint : transform);
            interactor.ClearSelection();
            gameLoop.EvaluateAndCompleteOrder(blade);
            return true;
        }

        return false;
    }
}