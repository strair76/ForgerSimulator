using UnityEngine;

public enum MetalType
{
    Iron,       
    Silver,     
    Meteorite,  
    Steel       
}

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class IngotItem : MonoBehaviour, IInteractable
{
    [SerializeField] private MetalType metalType = MetalType.Iron;

    public MetalType MetalType => metalType;
    public bool IsInCrucible { get; private set; }
    public bool CanHighlight => !IsInCrucible;

    private Rigidbody _rb;
    private Collider _col;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _col = GetComponent<Collider>();
    }

    public bool OnInteractClick(MouseHoverInteractor interactor, bool isRightClick)
    {
        if (isRightClick || IsInCrucible) return false;

        interactor.SelectItem(this);
        return true;
    }

    public void DropIntoCrucible(Transform crucibleParent, Vector3 worldDropPoint)
    {
        IsInCrucible = true;

        
        transform.rotation = Random.rotation;
        Physics.SyncTransforms();

        
        Vector3 pivotToCenter = _col.bounds.center - transform.position;
        transform.position = worldDropPoint - pivotToCenter;

        
        transform.SetParent(crucibleParent, true);

        _rb.isKinematic = false;
        _rb.useGravity = true;
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;

        
        
        SetLayerRecursively(gameObject, 2);
    }

    
    public void SyncAfterCrucibleTeleport()
    {
        _rb.position = transform.position;
        _rb.rotation = transform.rotation;
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
    }

    private static void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }
}