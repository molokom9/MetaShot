using UnityEngine;

public class CameraRotate : MonoBehaviour
{
    [Header("Настройки вращения")]
    [Tooltip("Скорость вращения (градусов в секунду)")]
    [SerializeField] private float rotationSpeed = 15f;

    [Tooltip("Направление вращения: вкл = вправо, выкл = влево")]
    [SerializeField] private bool rotateRight = true;

    [Tooltip("Ось вращения")]
    [SerializeField] private Vector3 rotationAxis = Vector3.up;

    [Header("Дополнительно")]
    [Tooltip("Плавность (0 = без плавности, 1 = максимально плавно)")]
    [Range(0f, 1f)]
    [SerializeField] private float smoothness = 0.5f;

    [Tooltip("Ограничение по углу (0 = без ограничений)")]
    [SerializeField] private float maxAngle = 0f;

    private float currentAngle = 0f;
    private float currentSpeed = 0f;
    private Quaternion startRotation;

    void Start()
    {
        startRotation = transform.rotation;
    }

    void Update()
    {
        // Определяем направление
        float direction = rotateRight ? 1f : -1f;
        float targetSpeed = rotationSpeed * direction;

        // Плавность через Lerp
        currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, smoothness * Time.deltaTime * 10f);

        // Ограничение по углу (если задано)
        if (maxAngle > 0f)
        {
            currentAngle += currentSpeed * Time.deltaTime;
            currentAngle = Mathf.Clamp(currentAngle, -maxAngle, maxAngle);

            // Поворачиваем относительно стартовой позиции
            transform.rotation = startRotation * Quaternion.AngleAxis(currentAngle, rotationAxis);
        }
        else
        {
            // Бесконечное вращение
            transform.Rotate(rotationAxis, currentSpeed * Time.deltaTime, Space.World);
        }
    }
}