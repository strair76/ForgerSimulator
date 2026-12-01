using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BookUI : MonoBehaviour
{
    [Header("Окно книги и связь с камерой")]
    [SerializeField] private CameraStationManager cameraManager;
    [SerializeField] private GameObject bookPanel;
    [SerializeField] private bool openWhenCameraAtBook = false;  
    [SerializeField] private bool closeWhenCameraMoves = true;   

    public bool IsOpen => bookPanel != null && bookPanel.activeSelf;

    [Header("Готовые страницы)")]
    [SerializeField] private List<GameObject> pages = new();

    [Header("Кнопки перелистывания")]
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text pageCounterText; 

    private int _currentPageIndex;

    private void Awake()
    {
        if (cameraManager == null) cameraManager = FindFirstObjectByType<CameraStationManager>();
        if (bookPanel != null) bookPanel.SetActive(false);
    }

    private void OnEnable()
    {
        if (cameraManager != null) cameraManager.OnStationChanged += HandleStationChanged;
    }

    private void OnDisable()
    {
        if (cameraManager != null) cameraManager.OnStationChanged -= HandleStationChanged;
    }

    private void HandleStationChanged(WorkStation station)
    {
        if (openWhenCameraAtBook && station == WorkStation.Book)
        {
            OpenBook();
        }
        else if (closeWhenCameraMoves && station != WorkStation.Book)
        {
            CloseBook();
        }
    }

    public void ToggleBook()
    {
        if (IsOpen) CloseBook();
        else OpenBook();
    }

    public void OpenBook()
    {
        if (bookPanel != null) bookPanel.SetActive(true);
        ShowPage(_currentPageIndex);
        SoundManager.Instance?.PlayPageFlip();
    }

    public void CloseBook()
    {
        if (bookPanel != null) bookPanel.SetActive(false);
    }

    
    public void NextPage()
    {
        if (pages.Count == 0) return;
        int next = Mathf.Min(_currentPageIndex + 1, pages.Count - 1);
        if (next != _currentPageIndex)
        {
            ShowPage(next);
            SoundManager.Instance?.PlayPageFlip();
        }
    }

    
    public void PrevPage()
    {
        if (pages.Count == 0) return;
        int prev = Mathf.Min(_currentPageIndex - 1, pages.Count - 1, 0);
        if (prev != _currentPageIndex)
        {
            ShowPage(prev);
            SoundManager.Instance?.PlayPageFlip();
        }
    }

    private void ShowPage(int index)
    {
        if (pages.Count == 0) return;

        _currentPageIndex = Mathf.Clamp(index, 0, pages.Count - 1);

        for (int i = 0; i < pages.Count; i++)
        {
            if (pages[i] != null) pages[i].SetActive(i == _currentPageIndex);
        }

        if (prevButton != null) prevButton.interactable = _currentPageIndex > 0;
        if (nextButton != null) nextButton.interactable = _currentPageIndex < pages.Count - 1;

        if (pageCounterText != null)
        {
            pageCounterText.text = $"{_currentPageIndex + 1} / {pages.Count}";
        }
    }
}