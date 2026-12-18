
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;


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
    [SerializeField] private GameObject cheatPlanetStep;
    public int PlanetID { get; private set; }
    public bool IsBlocked { get; private set; }
    public bool IsSecretPlanet { get; set; }

    [HideInInspector] public RectTransform rectTransform;
    private bool isMoving;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        imageSpritePlanet = transform.GetChild(0).GetComponentInChildren<Image>();
        cheatPlanetStep.SetActive(false);

    }

    private void Update()
    {
        if (imageSpritePlanet != null)
        {
            imageSpritePlanet.rectTransform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
        }
    }
    public void SetStep(int step)
    {
        cheatPlanetStep.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = step.ToString();
    }
    public void ShowStep()
    {
        cheatPlanetStep.SetActive(true);
    }
    public void Initialize(int id, bool isSecretPlanet)
    {
        PlanetID = id;
        IsBlocked = false;
        IsSecretPlanet = isSecretPlanet;
        block.SetActive(false);
    }

    public void SetBlocked(bool blocked)
    {
        if (IsBlocked == blocked) return;
        IsBlocked = blocked;
        if (IsBlocked) block.SetActive(true);

        if (IsBlocked) OnBlocked();
        else OnUnblocked();
    }

  

    private void OnBlocked()
    {
        Debug.Log(name + " is Blocked!");
        block.GetComponent<Animator>().enabled = false;
    }

    private void OnUnblocked()
    {
        if (IsSecretPlanet)
        {
            block.SetActive(false);
            return;
        }
        Debug.Log(name + " is Unblocked!");
        LevelVisualEffect.Instance.PlayParticle(LevelVisualEffect.EffectType.MatXich, rectTransform.position);
        block.GetComponent<Animator>().enabled = true;
    }

    public void OnPlanetClicked()
    {
        if (isMoving || IsBlocked) return;
        if (LevelManager.Instance == null) return;
        if (!LevelManager.Instance.TryGetParkingTarget(this, out RectTransform target)) return;

        SFXManager.Instance.Play(SFXType.PlanetClick);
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
