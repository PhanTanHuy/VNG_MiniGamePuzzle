
using UnityEngine;

public class ParkingPlanet : MonoBehaviour
{
    [Header("Circle Settings")]
    [SerializeField] private float radius = 200f;
    [SerializeField] private float startAngle = 90f;
    [SerializeField] private bool clockwise = true;

    [ContextMenu("Arrange Circle")]
    public void ArrangeCircle()
    {
        int childCount = transform.childCount;

        if (childCount == 0)
            return;

        float angleStep = 360f / childCount;

        for (int i = 0; i < childCount; i++)
        {
            float angle = startAngle + (clockwise ? -1 : 1) * angleStep * i;
            float radian = angle * Mathf.Deg2Rad;

            float x = Mathf.Cos(radian) * radius;
            float y = Mathf.Sin(radian) * radius;

            Transform child = transform.GetChild(i);

            child.localPosition = new Vector3(x, y, 0f);
        }
    }

    private void OnValidate()
    {
        if (transform.childCount > 0)
        {
            ArrangeCircle();
        }
    }
}
