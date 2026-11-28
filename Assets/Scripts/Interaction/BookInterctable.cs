using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BookInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private BookUI bookUI;

    
    public bool CanHighlight => bookUI == null || !bookUI.IsOpen;

    private void Awake()
    {
        if (bookUI == null) bookUI = FindFirstObjectByType<BookUI>();
    }

    public bool OnInteractClick(MouseHoverInteractor interactor, bool isRightClick)
    {
        if (isRightClick || bookUI == null) return false;

        bookUI.ToggleBook();
        return true;
    }
}