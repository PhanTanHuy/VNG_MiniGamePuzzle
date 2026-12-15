
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Parking Slots")]
    [SerializeField] private Transform parkingParent;

    private RectTransform[] parkingSlots;

    private int currentSlotIndex = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        parkingSlots = new RectTransform[parkingParent.childCount];
        for (int i = 0; i < parkingParent.childCount; i++)
        {
            parkingSlots[i] = parkingParent.GetChild(i) as RectTransform;
        }
    }

    public RectTransform GetNextParkingPosition()
    {
        if (currentSlotIndex >= parkingSlots.Length)
        {
            Debug.LogWarning("Parking is full!");
            return null;
        }
        return parkingSlots[currentSlotIndex++];
    }

    public void ResetParking()
    {
        currentSlotIndex = 0;
    }
}
