using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float zOffset = -10f;
    [SerializeField, Min(0.01f), Tooltip("Время сглаживания в секундах. Чем меньше, тем быстрее камера догоняет игрока.")]
    private float transitionTime = 0.22f;

    // SmoothDamp сохраняет скорость между кадрами.
    private Vector2 velocity;

    private void Awake()
    {
        // Масштаб задаётся стандартным полем Size компонента Camera.
        GetComponent<Camera>().orthographic = true;
    }

    private void LateUpdate()
    {
        if (!target) return;

        // Следуем после перемещения игрока, сохраняя глубину камеры.
        Vector2 position = Vector2.SmoothDamp(transform.position, target.position,
            ref velocity, transitionTime);
        transform.position = new Vector3(position.x, position.y, zOffset);
    }
}
