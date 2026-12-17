
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

[RequireComponent(typeof(RectTransform))]
public class Planet : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4000f;

    [Header("Planet Rotation")]
    [SerializeField] private Image imageSpritePlanet;
    [SerializeField] private float rotationSpeed = 50f;

    [Header("Block Visual")]
    [SerializeField] private GameObject block;

    public int PlanetID { get; private set; }
    public bool IsBlocked { get; private set; }

    private RectTransform rectTransform;
    private bool isMoving;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    private void Update()
    {
        if (imageSpritePlanet != null)
        {
            imageSpritePlanet.rectTransform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
        }
    }

    public void Initialize(int id)
    {
        PlanetID = id;
        IsBlocked = false;
        UpdateVisual();
    }

    public void SetBlocked(bool blocked)
    {
        if (IsBlocked == blocked) return;

        IsBlocked = blocked;
        UpdateVisual();

        if (IsBlocked) OnBlocked();
        else OnUnblocked();
    }

    private void UpdateVisual()
    {
        if (block != null) block.SetActive(IsBlocked);
    }

    private void OnBlocked()
    {
        Debug.Log(name + " is Blocked!");
    }

    private void OnUnblocked()
    {
        Debug.Log(name + " is Unblocked!");
    }

    public void OnPlanetClicked()
    {
        if (isMoving || IsBlocked) return;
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
