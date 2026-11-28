public interface IInteractable
{
    bool CanHighlight { get; }
    bool OnInteractClick(MouseHoverInteractor interactor, bool isRightClick);
}