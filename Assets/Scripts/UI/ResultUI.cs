using UnityEngine;
using TMPro;

public class ResultUI : MonoBehaviour
{
    [SerializeField] private GameManager gameLoop;
    [SerializeField] private GameObject resultPanel;

    [Header("Тексты окна результатов")]
    [SerializeField] private TMP_Text gradeText;
    [SerializeField] private TMP_Text alloyStatusText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text qualityLossesText;
    [SerializeField] private TMP_Text finalQualityText;
    [SerializeField] private TMP_Text earnedCrownsText;

    [Header("Постоянный счётчик крон в углу экрана (необязательно)")]
    [SerializeField] private TMP_Text hudTotalCrownsText;

    private void Awake()
    {
        if (gameLoop == null) gameLoop = FindFirstObjectByType<GameManager>();
        if (resultPanel != null) resultPanel.SetActive(false);
    }

    private void Start()
    {
        if (hudTotalCrownsText != null && gameLoop != null)
        {
            hudTotalCrownsText.text = $"{gameLoop.TotalMoney} крон";
        }
    }

    private void OnEnable()
    {
        if (gameLoop != null) gameLoop.OnOrderEvaluated += ShowResult;
    }

    private void OnDisable()
    {
        if (gameLoop != null) gameLoop.OnOrderEvaluated -= ShowResult;
    }

    private void ShowResult(OrderResultData data)
    {
        if (gradeText != null) gradeText.text = data.GradeTitle;

        if (alloyStatusText != null)
            alloyStatusText.text = data.AlloyCorrect ? "Сплав: верный" : "Сплав: ОШИБКА";

        if (timeText != null)
        {
            int totalSec = Mathf.FloorToInt(data.CompletionSeconds);
            int mins = totalSec / 60;
            int secs = totalSec % 60;
            timeText.text = $"Время: {mins:00}:{secs:00}";
        }

        if (qualityLossesText != null)
        {
            qualityLossesText.text =
                $"Потери качества:\n" +
                $"Плавка: -{Mathf.RoundToInt(data.SmeltingLoss)}%\n" + $"Литьё: -{Mathf.RoundToInt(data.CastingLoss)}%\n" +
                $"Ковка: -{Mathf.RoundToInt(data.ForgingLoss)}%\n" + $"Закалка: -{Mathf.RoundToInt(data.QuenchingLoss)}%";
        }

        if (finalQualityText != null)
            finalQualityText.text = $"Итоговое качество: {Mathf.RoundToInt(data.FinalQuality)}%";

        if (earnedCrownsText != null)
            earnedCrownsText.text = $"+{data.EarnedCrowns} крон";

        if (hudTotalCrownsText != null)
            hudTotalCrownsText.text = $"{data.TotalCrowns} крон";

        if (resultPanel != null) resultPanel.SetActive(true);
    }

    
    public void OnNextOrderButtonClicked()
    {
        if (resultPanel != null) resultPanel.SetActive(false);
        if (gameLoop != null) gameLoop.StartNewOrder();
    }
}