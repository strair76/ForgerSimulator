using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.InputSystem;

public enum WorkStation
{
    Counter,       
    Book,          
    Forge,         
    Anvil,         
    QuenchBarrel   
}

public class CameraStationManager : MonoBehaviour
{
    [Serializable]
    public struct StationCamera
    {
        public WorkStation station;
        public CinemachineCamera camera;
    }

    [Header("Порядок камер = порядок переключения стрелками")]
    [SerializeField] private List<StationCamera> cameras = new();
    [SerializeField] private WorkStation defaultStation = WorkStation.Counter;

    [Header("Настройки переключения")]
    [SerializeField] private bool enableArrowKeys = true;
    [SerializeField] private bool loopStations = true;
    [SerializeField, Min(0f)] private float switchCooldown = 0.6f; 
    
    [SerializeField] private FurnaceTemperature furnace;
    [SerializeField] private bool lockWhileFurnaceRunning = true;

    public WorkStation CurrentStation { get; private set; }
    public event Action<WorkStation> OnStationChanged;

    private int _currentIndex = -1;
    private float _nextSwitchTime;

    private bool _isExternallyLocked;
    public bool IsNavigationLocked =>
        _isExternallyLocked ||
        (lockWhileFurnaceRunning && furnace != null && furnace.IsRunning);

    public void SetLocked(bool locked)
    {
        _isExternallyLocked = locked;
    }

    private void Start()
    {
        if (cameras.Count == 0)
        {
            Debug.LogWarning("Список камер пуст!");
            return;
        }

        int startIndex = cameras.FindIndex(c => c.station == defaultStation);
        SwitchToIndex(startIndex >= 0 ? startIndex : 0, instant: true);
    }

    private void Update()
    {
        if (!enableArrowKeys || cameras.Count == 0) return;
        if (Keyboard.current == null) return;

        if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
        {
            PreviousStation();
        }
        else if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
        {
            NextStation();
        }
    }

    public void NextStation()
    {
        if (IsNavigationLocked || cameras.Count == 0) return;

        int nextIndex = _currentIndex + 1;
        if (nextIndex >= cameras.Count)
        {
            nextIndex = loopStations ? 0 : cameras.Count - 1;
        }

        SwitchToIndex(nextIndex);
    }

    public void PreviousStation()
    {
        if (IsNavigationLocked || cameras.Count == 0) return;

        int prevIndex = _currentIndex - 1;
        if (prevIndex < 0)
        {
            prevIndex = loopStations ? cameras.Count - 1 : 0;
        }

        SwitchToIndex(prevIndex);
    }

    public void SwitchTo(WorkStation target)
    {
        if (IsNavigationLocked) return;
        int index = cameras.FindIndex(c => c.station == target);
        if (index < 0)
        {
            Debug.LogWarning($"Камера для станции {target} не добавлена в список!");
            return;
        }

        SwitchToIndex(index);
    }

    private void SwitchToIndex(int index, bool instant = false)
    {
        if (index == _currentIndex) return;

        
        if (!instant && Time.time < _nextSwitchTime) return;

        if (cameras[index].camera != null)
        {
            cameras[index].camera.Prioritize();
        }

        if (instant && CinemachineBrain.ActiveBrainCount > 0)
        {
            CinemachineBrain.GetActiveBrain(0).ResetState();
        }
        else
        {
            
            _nextSwitchTime = Time.time + switchCooldown;
        }

        _currentIndex = index;
        CurrentStation = cameras[index].station;
        OnStationChanged?.Invoke(CurrentStation);
    }
}