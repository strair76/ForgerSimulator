using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(300)] 
public class CameraMouseParallax : MonoBehaviour
{
    [Header("Насколько сильно камера двигается за курсором")]
    [SerializeField] private float maxRotateAngle = 2.5f; 
    [SerializeField] private float maxMoveOffset = 0.05f; 
    [SerializeField] private float smoothSpeed = 6f;      

    private Vector2 _currentOffset;

    private void LateUpdate()
    {
        if (Mouse.current == null || Screen.width <= 0 || Screen.height <= 0) return;

        
        Vector2 mousePos = Mouse.current.position.ReadValue();
        float targetX = Mathf.Clamp((mousePos.x / Screen.width) * 2f - 1f, -1f, 1f);
        float targetY = Mathf.Clamp((mousePos.y / Screen.height) * 2f - 1f, -1f, 1f);

        Vector2 targetOffset = new(targetX, targetY);
        _currentOffset = Vector2.Lerp(_currentOffset, targetOffset, smoothSpeed * Time.deltaTime);

        
        transform.position += transform.right * (_currentOffset.x * maxMoveOffset)
                            + transform.up * (_currentOffset.y * maxMoveOffset);

        transform.rotation *= Quaternion.Euler(
            -_currentOffset.y * maxRotateAngle,
            _currentOffset.x * maxRotateAngle,
            0f
        );
    }
}