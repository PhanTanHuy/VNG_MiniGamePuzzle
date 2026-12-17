
using UnityEngine;
using UnityEngine.UI;

public class LevelDesign : MonoBehaviour
{
    [Header("Board References")]
    [SerializeField] private Transform leftPlanets;
    [SerializeField] private Transform rightPlanets;
    [SerializeField] private Transform parkingParent;

    [Header("Meteor Sprites")]
    [SerializeField] private Sprite[] meteorSprites;

    [Header("Difficulty Settings")]
    [SerializeField] private int difficultyLevel = 1;

    [Tooltip("Số loại hành tinh được sử dụng trong level")]
    [SerializeField] private int planetTypeCount = 3;

    [Range(0f, 1f)]
    [SerializeField] private float generationDifficulty = 0.5f;

    public Transform LeftPlanets => leftPlanets;
    public Transform RightPlanets => rightPlanets;
    public Transform ParkingParent => parkingParent;
    public ParkingPlanet ParkingPlanet { get; private set; }

    public int DifficultyLevel => difficultyLevel;
    public int PlanetTypeCount => planetTypeCount;
    public float GenerationDifficulty => generationDifficulty;

    private void Awake()
    {
        ParkingPlanet = parkingParent != null ? parkingParent.GetComponent<ParkingPlanet>() : null;

        if (ParkingPlanet == null)
            Debug.LogWarning("LevelDesign: Không tìm thấy ParkingPlanet trên Parking Parent!");

        InitializeMeteorSprites();
    }

    private void InitializeMeteorSprites()
    {
        if (meteorSprites == null || meteorSprites.Length == 0)
        {
            Debug.LogWarning("LevelDesign: Chưa gán Meteor Sprites!");
            return;
        }

        ApplyRandomMeteorSprites(leftPlanets);
        ApplyRandomMeteorSprites(rightPlanets);
    }

    private void ApplyRandomMeteorSprites(Transform parent)
    {
        if (parent == null) return;

        foreach (Transform child in parent)
        {
            Image image = child.GetComponent<Image>();

            if (image == null || !image.enabled) continue;

            image.sprite = meteorSprites[Random.Range(0, meteorSprites.Length)];
            image.enabled = true;
        }
    }
}
