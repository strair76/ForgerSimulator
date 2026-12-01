using System.Collections.Generic;
using UnityEngine;

public class StageObjectsToggle : MonoBehaviour
{
    [SerializeField] private GameManager gameLoop;

    [SerializeField] private GameStage targetStage = GameStage.Forging;
    [SerializeField] private List<GameObject> objectsToEnable = new();
    [SerializeField] private List<GameObject> objectsToDisable = new();

    private void Awake()
    {
        if (gameLoop == null) gameLoop = FindFirstObjectByType<GameManager>();
    }

    private void OnEnable()
    {
        if (gameLoop == null) return;

        gameLoop.OnStageChanged += HandleStageChanged;
        HandleStageChanged(gameLoop.CurrentStage);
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
        if (stage != targetStage) return;

        foreach (var obj in objectsToEnable)
        {
            if (obj != null) obj.SetActive(true);
        }

        foreach (var obj in objectsToDisable)
        {
            if (obj != null) obj.SetActive(false);
        }
    }
}