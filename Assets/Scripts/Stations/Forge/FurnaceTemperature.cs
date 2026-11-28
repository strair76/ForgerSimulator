using UnityEngine;
using TMPro;

public class FurnaceTemperature : MonoBehaviour
{
    [Header("Границы единой шкалы (для плавки и ковки)")]
    [SerializeField] private float minTemp = 600f;
    [SerializeField] private float maxTemp = 1800f;
    [SerializeField] private float startTemp = 800f;
    [SerializeField] private float runawayThreshold = 1400f;

    [Header("Скорость самопроизвольного изменения (°C в сек)")]
    [SerializeField] private float coolDriftSpeed = 35f;     
    [SerializeField] private float heatDriftSpeed = 45f;     

    [Header("Эффект от клика по мехам и плавность")]
    [SerializeField] private float heatPerRightClick = 75f;  
    [SerializeField] private float coolPerLeftClick = 85f;   
    [SerializeField, Min(0.5f)] private float tempSmoothSpeed = 6f; 

    [Header("Общий UI термометра")]
    [SerializeField] private GameObject thermometerPanel;
    [SerializeField] private RectTransform needleRect;
    [SerializeField] private TMP_Text currentTempText;
    [SerializeField] private string tempTextTemplate = "{temp} °C";

    [Header("Свет огня в печи (необязательно)")]
    [SerializeField] private Light forgeFireLight;

    public float MinTemp => minTemp;
    public float MaxTemp => maxTemp;
    public float CurrentTemp { get; private set; }
    public bool IsRunning { get; private set; }

    private float _targetTemp; 

    private void Awake()
    {
        _targetTemp = startTemp;
        CurrentTemp = startTemp;
        SetActive(false);
    }

    private void Update()
    {
        if (!IsRunning) return;

        
        if (_targetTemp < runawayThreshold)
        {
            _targetTemp = Mathf.MoveTowards(_targetTemp, minTemp, coolDriftSpeed * Time.deltaTime);
        }
        else
        {
            _targetTemp = Mathf.MoveTowards(_targetTemp, maxTemp, heatDriftSpeed * Time.deltaTime);
        }

        
        CurrentTemp = Mathf.Lerp(CurrentTemp, _targetTemp, tempSmoothSpeed * Time.deltaTime);

        UpdateVisuals();
    }

    public void SetActive(bool active)
    {
        IsRunning = active;
        if (thermometerPanel != null) thermometerPanel.SetActive(active);
        if (active) UpdateVisuals();
    }

    public void ResetToStartTemp()
    {
        _targetTemp = Mathf.Clamp(startTemp, minTemp, maxTemp);
        CurrentTemp = _targetTemp;
        UpdateVisuals();
    }

    public void PumpHeat()
    {
        if (!IsRunning) return;
        _targetTemp = Mathf.Clamp(_targetTemp + heatPerRightClick, minTemp, maxTemp);
    }

    public void BlowCool()
    {
        if (!IsRunning) return;
        _targetTemp = Mathf.Clamp(_targetTemp - coolPerLeftClick, minTemp, maxTemp);
    }

    private void UpdateVisuals()
    {
        float norm = Mathf.InverseLerp(minTemp, maxTemp, CurrentTemp);

        if (needleRect != null)
        {
            needleRect.anchorMin = new Vector2(0f, norm);
            needleRect.anchorMax = new Vector2(1f, norm);
            needleRect.anchoredPosition = Vector2.zero;
        }

        if (currentTempText != null)
        {
            string formatted = tempTextTemplate.Replace("{temp}", Mathf.RoundToInt(CurrentTemp).ToString());
            if (currentTempText.text != formatted) currentTempText.text = formatted;
        }

        if (forgeFireLight != null)
        {
            forgeFireLight.intensity = Mathf.Lerp(0.8f, 7f, norm);
        }
    }

    public void ApplyTempSurge(float delta)
    {
        if (!IsRunning) return;
        _targetTemp = Mathf.Clamp(_targetTemp + delta, minTemp, maxTemp);
    }
}