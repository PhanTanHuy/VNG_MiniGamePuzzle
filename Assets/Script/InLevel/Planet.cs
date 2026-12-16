
using UnityEngine;
using System.Collections;

[RequireComponent(typeof(RectTransform))]
public class Planet : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4000f;

    public int PlanetID { get; private set; }

    private RectTransform rectTransform;
    private bool isMoving;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    public void Initialize(int id)
    {
        PlanetID = id;
    }

    public void OnPlanetClicked()
    {
        if (isMoving) return;

        if (LevelManager.Instance == null) return;

        if (!LevelManager.Instance.TryGetParkingTarget(this, out RectTransform target)) return;

        StartCoroutine(MoveToParking(target));
    }

    private IEnumerator MoveToParking(RectTransform target)
    {
        isMoving = true;

        while (Vector3.Distance(rectTransform.position, target.position) > 1f)
        {
            rectTransform.position = Vector3.MoveTowards(rectTransform.position, target.position, moveSpeed * Time.deltaTime);
            yield return null;
        }

        rectTransform.SetParent(target, false);
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.localRotation = Quaternion.identity;
        rectTransform.localScale = Vector3.one;

        isMoving = false;

        LevelManager.Instance.OnPlanetParked(this);
    }
}
