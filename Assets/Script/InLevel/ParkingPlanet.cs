
using System.Collections;
using UnityEngine;

public class ParkingPlanet : MonoBehaviour
{
    [Header("Circle Settings")]
    [SerializeField] private float radius = 200f;
    [SerializeField] private float startAngle = 90f;
    [SerializeField] private bool clockwise = true;

    [Header("Rotation Settings")]
    [SerializeField] private bool rotateContinuously = false;
    [SerializeField] private float rotationSpeed = 30f;

    [Header("Physics-like Rotation")]
    [SerializeField] private float forceMultiplier = 2f;
    [SerializeField] private float angularDamping = 2f;
    [SerializeField] private float stopThreshold = 0.1f;
    [SerializeField] private float minTorque = 0.01f;

    private RectTransform rectTransform;
    private float angularVelocity;
    private Coroutine rotationCoroutine;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    private void Update()
    {
        if (!rotateContinuously) return;

        float direction = clockwise ? -1f : 1f;
        rectTransform.Rotate(0f, 0f, direction * rotationSpeed * Time.deltaTime);
    }

    [ContextMenu("Arrange Circle")]
    public void ArrangeCircle()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();

        int childCount = rectTransform.childCount;
        if (childCount == 0) return;

        float angleStep = 360f / childCount;

        for (int i = 0; i < childCount; i++)
        {
            float angle = startAngle + (clockwise ? -1f : 1f) * angleStep * i;
            float radian = angle * Mathf.Deg2Rad;
            float x = Mathf.Cos(radian) * radius;
            float y = Mathf.Sin(radian) * radius;

            RectTransform child = rectTransform.GetChild(i) as RectTransform;
            if (child == null) continue;

            child.anchoredPosition = new Vector2(x, y);
        }
    }

    public void AddSpinForce(Vector2 incomingDirection, Vector2 impactPoint)
    {
        if (rotateContinuously) return;
        if (incomingDirection.sqrMagnitude <= 0.001f) return;

        incomingDirection.Normalize();

        float torque = impactPoint.x * incomingDirection.y - impactPoint.y * incomingDirection.x;

        Debug.Log($"[ParkingPlanet] Direction: {incomingDirection} | Impact: {impactPoint} | Torque: {torque}");

        if (Mathf.Abs(torque) < minTorque)
        {
            Debug.Log("[ParkingPlanet] Torque quá nhỏ, không tạo chuyển động xoay.");
            return;
        }

        angularVelocity += torque * forceMultiplier;

        Debug.Log($"[ParkingPlanet] Angular Velocity: {angularVelocity}");

        if (rotationCoroutine == null)
            rotationCoroutine = StartCoroutine(RotateWithInertia());
    }

    private IEnumerator RotateWithInertia()
    {
        while (Mathf.Abs(angularVelocity) > stopThreshold)
        {
            float rotation = angularVelocity * Time.deltaTime;
            rectTransform.Rotate(0f, 0f, rotation);

            angularVelocity *= Mathf.Exp(-angularDamping * Time.deltaTime);

            yield return null;
        }

        angularVelocity = 0f;
        rotationCoroutine = null;
    }

    public void SetContinuousRotation(bool enabled)
    {
        rotateContinuously = enabled;

        if (enabled)
        {
            angularVelocity = 0f;

            if (rotationCoroutine != null)
            {
                StopCoroutine(rotationCoroutine);
                rotationCoroutine = null;
            }
        }
    }

    private void OnValidate()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();

        if (rectTransform != null && rectTransform.childCount > 0)
            ArrangeCircle();
    }
}
