using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class SmeltingStageManager : MonoBehaviour
{
    [Header("Связи")]
    [SerializeField] private GameManager gameLoop;
    [SerializeField] private ForgeCrucibleSlot forgeSlot;
    [SerializeField] private MouseHoverInteractor hoverInteractor;
    [SerializeField] private CastingMoldSlot moldSlot;

    [Header("Пустышки-шаблоны на сцене (или префабы)")]
    [SerializeField] private List<GameObject> spawnLayouts = new();

    [Header("Когда удалять копию предметов")]
    [SerializeField] private bool destroyImmediatelyAfterSmelting = false;

    private GameObject _activeCopy;
    private int _lastLayoutIndex = -1;

    private void Awake()
    {
        
        foreach (var layout in spawnLayouts)
        {
            if (layout != null && layout.scene.IsValid())
            {
                layout.SetActive(false);
            }
        }
    }

    private void OnEnable()
    {
        if (gameLoop == null) return;

        gameLoop.OnStageChanged += HandleStageChanged;

        if (gameLoop.CurrentStage == GameStage.SmeltingAndCasting)
        {
            SpawnRandomLayout();
        }
    }

    private void OnDisable()
    {
        if (gameLoop != null)
        {
            gameLoop.OnStageChanged -= HandleStageChanged;
        }
    }

    private void HandleStageChanged(GameStage stage)
    {
        if (stage == GameStage.SmeltingAndCasting)
        {
            SpawnRandomLayout();
        }
        else if (stage == GameStage.Order || stage == GameStage.Result || destroyImmediatelyAfterSmelting)
        {
            ClearActiveLayout();
        }
    }

    private void SpawnRandomLayout()
    {
        if (spawnLayouts.Count == 0)
        {
            Debug.LogWarning("Список Spawn Layouts пуст!");
            return;
        }

        int index = Random.Range(0, spawnLayouts.Count);
        if (spawnLayouts.Count > 1 && index == _lastLayoutIndex)
        {
            index = (index + 1) % spawnLayouts.Count;
        }

        SpawnLayoutByIndex(index);
    }

    public void RespawnSameLayout()
    {
        if (_lastLayoutIndex >= 0 && _lastLayoutIndex < spawnLayouts.Count)
        {
            SpawnLayoutByIndex(_lastLayoutIndex);
        }
        else
        {
            SpawnRandomLayout();
        }
    }

    private void SpawnLayoutByIndex(int index)
    {
        ClearActiveLayout();
        _lastLayoutIndex = index;

        GameObject template = spawnLayouts[index];
        if (template == null) return;

        _activeCopy = Instantiate(template, template.transform.parent, false);
        _activeCopy.SetActive(true);
    }

    public void ClearActiveLayout()
    {
        if (moldSlot != null) moldSlot.ResetMold();
        if (hoverInteractor != null) hoverInteractor.ClearSelection();
        if (forgeSlot != null) forgeSlot.ClearSlot();

        if (_activeCopy != null)
        {
            _activeCopy.SetActive(false); 
            Destroy(_activeCopy);
            _activeCopy = null;
        }
    }
}