
using UnityEngine;

public class LevelDesign : MonoBehaviour
{
    [Header("Board References")]
    [SerializeField] private Transform leftPlanets;
    [SerializeField] private Transform rightPlanets;
    [SerializeField] private Transform parkingParent;

    [Header("Difficulty Settings")]
    [SerializeField] private int difficultyLevel = 1;

    [Tooltip("Số loại hành tinh được sử dụng trong level")]
    [SerializeField] private int planetTypeCount = 3;

    [Range(0f, 1f)]
    [SerializeField] private float generationDifficulty = 0.5f;

    public Transform LeftPlanets => leftPlanets;
    public Transform RightPlanets => rightPlanets;
    public Transform ParkingParent => parkingParent;

    public int DifficultyLevel => difficultyLevel;
    public int PlanetTypeCount => planetTypeCount;
    public float GenerationDifficulty => generationDifficulty;

}
