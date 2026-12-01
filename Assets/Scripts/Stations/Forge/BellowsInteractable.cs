using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BellowsInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private FurnaceTemperature furnace;

    [Header("Задержка между нажатиями")]
    [SerializeField, Min(0f)] private float clickCooldown = 0.35f;

    [Header("Анимация сжатия мехов")]
    [SerializeField] private Transform animatedPart;
    [SerializeField] private Vector3 squeezedScale = new(1f, 0.75f, 1f);
    [SerializeField] private float returnSpeed = 10f;

    public bool CanHighlight => furnace != null && furnace.IsRunning;

    private Vector3 _normalScale;
    private float _nextClickTime;

    private void Awake()
    {
        if (animatedPart == null) animatedPart = transform;
        _normalScale = animatedPart.localScale;
    }

    private void Update()
    {
        if (animatedPart.localScale != _normalScale)
        {
            animatedPart.localScale = Vector3.Lerp(animatedPart.localScale, _normalScale, returnSpeed * Time.deltaTime);
        }
    }

    public bool OnInteractClick(MouseHoverInteractor interactor, bool isRightClick)
    {
        if (furnace == null || !furnace.IsRunning) return false;

        if (isRightClick) OnRightClickHeat();
        else OnLeftClickCool();

        return true;
    }

    public void OnRightClickHeat()
    {
        if (!CanClickNow()) return;

        SoundManager.Instance?.PlayBellows();

        furnace.PumpHeat();
        TriggerSqueeze();
    }

    public void OnLeftClickCool()
    {
        if (!CanClickNow()) return;

        SoundManager.Instance?.PlayBellows();

        furnace.BlowCool();
        TriggerSqueeze();
    }

    private bool CanClickNow()
    {
        if (furnace == null || !furnace.IsRunning) return false;
        if (Time.time < _nextClickTime) return false;

        _nextClickTime = Time.time + clickCooldown;
        return true;
    }

    private void TriggerSqueeze()
    {
        animatedPart.localScale = Vector3.Scale(_normalScale, squeezedScale);
    }
}