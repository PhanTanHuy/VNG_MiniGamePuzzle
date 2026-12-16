
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Planet Prefabs")]
    [SerializeField] private GameObject[] planetPrefabs;
    [SerializeField] private GameObject rockPrefab;

    [Header("Board Parents")]
    [SerializeField] private Transform leftPlanets;
    [SerializeField] private Transform rightPlanets;

    [Header("Parking")]
    [SerializeField] private Transform parkingParent;

    [Header("Generation Settings")]
    [SerializeField] private int columns = 4;

    private class BoardCell
    {
        public Transform transform;
        public PlanetSide side;
        public int x;
        public int y;
        public bool isRock;
        public bool planned;
        public Planet planet;

        public bool Occupied => isRock || planned || planet != null;
    }

    private enum PlanetSide
    {
        Left,
        Right
    }

    private class PlanetPlacement
    {
        public BoardCell cell;
        public int planetID;
    }

    private BoardCell[] leftGrid;
    private BoardCell[] rightGrid;

    private int leftRows;
    private int rightRows;

    private RectTransform[] parkingSlots;
    private bool[] parkingOccupied;

    private readonly Dictionary<Planet, BoardCell> planetCells = new Dictionary<Planet, BoardCell>();
    private readonly List<Planet> parkedPlanets = new List<Planet>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        CacheParkingSlots();
    }

    private void Start()
    {
        GenerateRandomLevel();
    }

    private void CacheParkingSlots()
    {
        parkingSlots = new RectTransform[parkingParent.childCount];
        parkingOccupied = new bool[parkingParent.childCount];

        for (int i = 0; i < parkingParent.childCount; i++)
        {
            parkingSlots[i] = parkingParent.GetChild(i) as RectTransform;
        }
    }

    public void GenerateRandomLevel()
    {
        //ClearBoard();

        //planetCells.Clear();
        //parkedPlanets.Clear();

        for (int i = 0; i < parkingOccupied.Length; i++)
        {
            parkingOccupied[i] = false;
        }

        if (planetPrefabs == null || planetPrefabs.Length == 0 || rockPrefab == null)
        {
            Debug.LogError("Missing Planet Prefabs or Rock Prefab!");
            return;
        }

        leftGrid = CreateBoard(leftPlanets, PlanetSide.Left, out leftRows);
        rightGrid = CreateBoard(rightPlanets, PlanetSide.Right, out rightRows);

        List<BoardCell> availableCells = new List<BoardCell>();

        CollectAvailableCells(leftGrid, availableCells);
        CollectAvailableCells(rightGrid, availableCells);

        if (availableCells.Count % 3 != 0)
        {
            Debug.LogError("Number of planet slots must be divisible by 3! Current: " + availableCells.Count);
            return;
        }

        foreach (BoardCell cell in availableCells)
        {
            cell.planned = true;
        }

        List<PlanetPlacement> placements = new List<PlanetPlacement>();

        int groupCount = availableCells.Count / 3;

        for (int group = 0; group < groupCount; group++)
        {
            int planetID = Random.Range(0, planetPrefabs.Length);

            for (int i = 0; i < 3; i++)
            {
                BoardCell selectedCell = null;

                foreach (BoardCell cell in availableCells)
                {
                    if (cell.planned && HasOpenDirection(cell))
                    {
                        selectedCell = cell;
                        break;
                    }
                }

                if (selectedCell == null)
                {
                    Debug.LogError("Cannot generate solution! No selectable planet found.");
                    return;
                }

                placements.Add(new PlanetPlacement { cell = selectedCell, planetID = planetID });

                selectedCell.planned = false;
            }
        }

        SpawnPlanets(placements);

        Debug.Log("Level generated! Total planets: " + placements.Count);
    }

    private BoardCell[] CreateBoard(Transform parent, PlanetSide side, out int rows)
    {
        int count = parent.childCount;

        if (count % columns != 0)
        {
            Debug.LogError(parent.name + " child count must be divisible by columns!");
        }

        rows = count / columns;

        BoardCell[] grid = new BoardCell[count];

        for (int i = 0; i < count; i++)
        {
            Transform cellTransform = parent.GetChild(i);
            Image image = cellTransform.GetComponent<Image>();

            BoardCell cell = new BoardCell
            {
                transform = cellTransform,
                side = side,
                x = i / rows,
                y = i % rows,
                isRock = image != null && image.enabled
            };

            grid[i] = cell;

            if (cell.isRock)
            {
                SpawnPrefab(rockPrefab, cellTransform);
            }
        }

        return grid;
    }

    private void CollectAvailableCells(BoardCell[] grid, List<BoardCell> result)
    {
        foreach (BoardCell cell in grid)
        {
            if (!cell.isRock)
            {
                result.Add(cell);
            }
        }
    }


    private bool HasOpenDirection(BoardCell cell)
    {
        return IsDirectionClear(cell, -1, 0) ||
               IsDirectionClear(cell, 1, 0) ||
               IsDirectionClear(cell, 0, -1) ||
               IsDirectionClear(cell, 0, 1);
    }

    private bool IsDirectionClear(BoardCell cell, int dx, int dy)
    {
        BoardCell[] grid = cell.side == PlanetSide.Left ? leftGrid : rightGrid;
        int rows = cell.side == PlanetSide.Left ? leftRows : rightRows;

        int x = cell.x + dx;
        int y = cell.y + dy;

        while (x >= 0 && x < columns && y >= 0 && y < rows)
        {
            BoardCell targetCell = grid[x * rows + y];

            if (targetCell.Occupied)
            {
                return false;
            }

            x += dx;
            y += dy;
        }

        return true;
    }


    private void SpawnPlanets(List<PlanetPlacement> placements)
    {
        foreach (PlanetPlacement placement in placements)
        {
            GameObject obj = SpawnPrefab(planetPrefabs[placement.planetID], placement.cell.transform);

            Planet planet = obj.GetComponent<Planet>();

            if (planet == null)
            {
                Debug.LogError("Planet prefab is missing Planet component!");
                continue;
            }

            planet.Initialize(placement.planetID);

            placement.cell.planet = planet;
            placement.cell.planned = false;

            planetCells.Add(planet, placement.cell);
        }
    }

    private GameObject SpawnPrefab(GameObject prefab, Transform parent)
    {
        GameObject obj = Instantiate(prefab, parent);

        RectTransform rect = obj.GetComponent<RectTransform>();

        if (rect != null)
        {
            rect.localPosition = Vector3.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }
        else
        {
            obj.transform.localPosition = Vector3.zero;
            obj.transform.localRotation = Quaternion.identity;
            obj.transform.localScale = Vector3.one;
        }

        return obj;
    }


    public bool TryGetParkingTarget(Planet planet, out RectTransform target)
    {
        target = null;

        if (!planetCells.TryGetValue(planet, out BoardCell cell))
        {
            return false;
        }

        if (!HasOpenDirection(cell))
        {
            Debug.Log("Planet is blocked!");
            return false;
        }

        for (int i = 0; i < parkingSlots.Length; i++)
        {
            if (!parkingOccupied[i])
            {
                parkingOccupied[i] = true;
                target = parkingSlots[i];

                cell.planet = null;
                planetCells.Remove(planet);

                return true;
            }
        }

        Debug.Log("Parking is full!");
        return false;
    }

    public void OnPlanetParked(Planet planet)
    {
        parkedPlanets.Add(planet);

        List<Planet> matched = new List<Planet>();

        foreach (Planet p in parkedPlanets)
        {
            if (p.PlanetID == planet.PlanetID)
            {
                matched.Add(p);
            }

            if (matched.Count == 3)
            {
                break;
            }
        }

        if (matched.Count == 3)
        {
            foreach (Planet p in matched)
            {
                for (int i = 0; i < parkingSlots.Length; i++)
                {
                    if (p.transform.parent == parkingSlots[i])
                    {
                        parkingOccupied[i] = false;
                        break;
                    }
                }

                parkedPlanets.Remove(p);
                Destroy(p.gameObject);
            }

            Debug.Log("Matched 3 planets!");
        }
    }

    private void ClearBoard()
    {
        ClearChildren(leftPlanets);
        ClearChildren(rightPlanets);

        foreach (RectTransform slot in parkingSlots)
        {
            ClearChildren(slot);
        }
    }

    private void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }
    }
}
