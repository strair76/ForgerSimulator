using System;
using UnityEngine;

public class ForgeCrucibleSlot : MonoBehaviour, IInteractable
{
    [SerializeField] private Transform crucibleSlot;

    public CrucibleContainer CurrentCrucible { get; private set; }
    public bool IsOccupied => CurrentCrucible != null;

    public event Action<CrucibleContainer> OnCruciblePlaced;

    public bool CanHighlight => !IsOccupied;

    public bool OnInteractClick(MouseHoverInteractor interactor, bool isRightClick)
    {
        if (isRightClick) return false;

        if (interactor.HeldItem is CrucibleContainer heldCrucible && !heldCrucible.IsMoltenReady)
        {
            if (TryPlaceCrucible(heldCrucible)) interactor.ClearSelection();
            return true;
        }

        return false;
    }

    public bool TryPlaceCrucible(CrucibleContainer crucible)
    {
        if (IsOccupied || crucible == null || crucible.IsInForge) return false;

        if (crucible.Ingots.Count < 2)
        {
            Debug.Log("Сначала положите в тигель 2 слитка!");
            return false;
        }

        CurrentCrucible = crucible;
        crucible.PlaceIntoForge(crucibleSlot != null ? crucibleSlot : transform);
        OnCruciblePlaced?.Invoke(crucible);
        return true;
    }

    public void ClearSlot()
    {
        CurrentCrucible = null;
    }
}