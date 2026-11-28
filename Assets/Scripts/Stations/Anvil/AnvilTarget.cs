using UnityEngine;

public class AnvilTarget : MonoBehaviour, IInteractable
{
    [SerializeField] private GameManager gameLoop;
    [SerializeField] private AnvilBlade anvilBlade;
    [SerializeField] private Transform bladeOnAnvilPoint; 

    
    public bool CanHighlight =>
        gameLoop == null ||
        gameLoop.CurrentStage != GameStage.Forging ||
        (anvilBlade != null && !anvilBlade.IsOnAnvil);

    private void Awake()
    {
        if (gameLoop == null) gameLoop = FindFirstObjectByType<GameManager>();
        if (anvilBlade == null) anvilBlade = FindFirstObjectByType<AnvilBlade>();
    }

    public bool OnInteractClick(MouseHoverInteractor interactor, bool isRightClick)
    {
        if (isRightClick) return false;

        
        if (interactor.HeldItem is CastingMoldSlot mold && mold.HasBlank && mold.IsCooled)
        {
            mold.MoveBlankToAnvil(anvilBlade);
            interactor.ClearSelection();

            if (gameLoop != null) gameLoop.SetStage(GameStage.Forging);
            return true;
        }

        
        if (interactor.HeldItem is AnvilBlade blade && blade.State == BladeState.HeatedAtForge)
        {
            blade.PlaceOnAnvilForHammering(bladeOnAnvilPoint != null ? bladeOnAnvilPoint : transform);
            interactor.ClearSelection();
            return true;
        }

        return false;
    }
}