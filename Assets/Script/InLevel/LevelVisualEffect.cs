using UnityEngine;

public class LevelVisualEffect : MonoBehaviour
{
    public static LevelVisualEffect Instance { get; private set; }

    private ParkingPlanet parkingPlanet;
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        parkingPlanet = LevelManager.Instance.currentLevelDesign.ParkingParent.GetComponent<ParkingPlanet>();
    }
    public void AddForceSpinParkingPlanet(Vector2 incoming, Vector2 point)
    {
        parkingPlanet.AddSpinForce(incoming, point);
    }

}
