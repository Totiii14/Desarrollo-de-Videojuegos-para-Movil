using UnityEngine;
using DG.Tweening;

public class PuppetRotator2D : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Rigidbody2D targetRigidbody;
    [SerializeField] private Transform targetVisualTransform;

    [Header("Ajustes de Inclinación")]
    [SerializeField] private float upRotationAngle = 30f;   // Ángulo al subir
    [SerializeField] private float downRotationAngle = -70f; // Ángulo al caer
    [SerializeField] private float duration = 0.15f;       // Tiempo de transición

    float currentTargetAngle;

    void Update()
    {
        if (targetRigidbody == null || targetVisualTransform == null) return;

        float verticalVelocity = targetRigidbody.linearVelocity.y;
        float desiredAngle = verticalVelocity > 0f ? upRotationAngle : downRotationAngle;

        if (Mathf.Abs(verticalVelocity) < 0.1f) desiredAngle = 0f;

        // Solo disparamos el Tween si hubo cambio de inclinación pretendida
        if (!Mathf.Approximately(currentTargetAngle, desiredAngle))
        {
            currentTargetAngle = desiredAngle;
            targetVisualTransform.DOKill();
            targetVisualTransform.DOLocalRotate(new Vector3(0f, 0f, currentTargetAngle), duration)
                .SetEase(Ease.OutQuad);
        }
    }

    public void ResetRotation()
    {
        if (targetVisualTransform != null)
        {
            targetVisualTransform.DOKill();
            targetVisualTransform.localRotation = Quaternion.identity;
            currentTargetAngle = 0f;
        }
    }

    void OnDisable()
    {
        if (targetVisualTransform != null)
            targetVisualTransform.DOKill(); // Blindaje contra leaks
    }
}