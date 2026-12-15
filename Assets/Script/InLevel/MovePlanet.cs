
using UnityEngine;
using System.Collections;

public class MovePlanet : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 4000f;

    private RectTransform rectTransform;
    private bool isMoving;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    public void BE_MoveToParking()
    {
        if (isMoving) return;
        RectTransform target = LevelManager.Instance.GetNextParkingPosition();
        if (target == null) return;
        StartCoroutine(MoveToTarget(target));
    }

    private IEnumerator MoveToTarget(RectTransform target)
    {
        isMoving = true;
        Vector3 targetPosition = target.position;
        while (Vector3.Distance(rectTransform.position, targetPosition) > 0.5f)
        {
            rectTransform.position = Vector3.MoveTowards(
                rectTransform.position,
                targetPosition,
                moveSpeed * Time.deltaTime
            );
            yield return null;
        }
        rectTransform.position = targetPosition;
        rectTransform.SetParent(target, true);
        isMoving = false;
    }
}
