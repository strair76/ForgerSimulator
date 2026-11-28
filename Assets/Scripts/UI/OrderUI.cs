using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class OrderUI : MonoBehaviour
{
    [SerializeField] private GameManager gameLoop;
    [SerializeField] private CameraStationManager cameraManager;

    [Header("Дочерняя панель, которую будем скрывать/показывать")]
    [SerializeField] private GameObject orderPanel;
    [SerializeField] private bool hideOnStart = true;
    [SerializeField] private bool showOnNewOrder = true;

    [Header("Элементы интерфейса")]
    [SerializeField] private TMP_Text monsterNameText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private Image monsterReferenceImage;
    [SerializeField] private Image customerPortraitImage;

    private void Awake()
    {
        if (orderPanel == gameObject)
        {
            Debug.LogError("OrderPanel должен быть ДОЧЕРНИМ объектом, а не тем же объектом, где висит OrderUI!", this);
            return;
        }

        if (hideOnStart && orderPanel != null)
        {
            orderPanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (gameLoop != null) gameLoop.OnOrderStarted += HandleNewOrder;

        if (gameLoop.CurrentOrder != null)
        {
            UpdateVisuals(gameLoop.CurrentOrder);
        }
    }

    private void OnDisable()
    {
        if (gameLoop != null) gameLoop.OnOrderStarted -= HandleNewOrder;
    }


    private void HandleNewOrder(ActiveOrder order)
    {
        if (showOnNewOrder)
        {
            ShowOrder();
        }
        else
        {
            UpdateVisuals(order);
        }
    }

    public void ShowOrder()
    {
        if (orderPanel == null || gameLoop == null || gameLoop.CurrentOrder == null) return;

        UpdateVisuals(gameLoop.CurrentOrder);
        orderPanel.SetActive(true);

        if (cameraManager != null) cameraManager.SetLocked(true);
    }

    public void HideOrder()
    {
        if (orderPanel != null)
        {
            orderPanel.SetActive(false);
        }

        if (cameraManager != null) cameraManager.SetLocked(false);
    }

    public void ToggleOrder()
    {
        if (orderPanel == null) return;

        if (orderPanel.activeSelf)
            HideOrder();
        else
            ShowOrder();
    }

    private void UpdateVisuals(ActiveOrder order)
    {
        if (order == null || order.Template == null) return;

        if (monsterNameText != null)
            monsterNameText.text = order.Template.monsterName;

        if (priceText != null)
            priceText.text = $"{order.FinalPrice} крон";

        if (monsterReferenceImage != null)
        {
            monsterReferenceImage.sprite = order.Template.monsterReference;
            monsterReferenceImage.enabled = order.Template.monsterReference != null;
        }

        if (customerPortraitImage != null)
        {
            customerPortraitImage.sprite = order.CustomerPortrait;
            customerPortraitImage.enabled = order.CustomerPortrait != null;
        }
    }
}