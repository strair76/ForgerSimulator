using UnityEngine;

public class InspectableItem : MonoBehaviour
{
    [SerializeField] private string itemName = "Предмет";
    [SerializeField] private ObjectOutline outline;

    public string ItemName => itemName;

    private bool _isHovered;
    private bool _isSelected;

    public void SetHovered(bool active)
    {
        _isHovered = active;
        UpdateOutline();
    }

    public void SetSelected(bool active)
    {
        _isSelected = active;
        UpdateOutline();
    }

    private void UpdateOutline()
    {
        if (outline != null)
        {
            outline.SetOutline(_isHovered || _isSelected);
        }
    }
}