
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Level Design")]
    [SerializeField] private LevelDesign levelDesignPrefab;

    [HideInInspector] public LevelDesign currentLevelDesign;

    [Header("Planet Prefabs")]
    [SerializeField] private GameObject[] planetPrefabs;
    [SerializeField] private GameObject rockPrefab;

    [Header("Generation Settings")]
    [SerializeField] private int columns = 4;

    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject levelDesignP;

    private class BoardCell
    {
        public Transform transform;
        public PlanetSide side;
        public int x;
        public int y;
        public bool isRock;
        public bool planned;
        public Planet planet;
        public SecretPlanet secretPlanet;

        public bool Occupied => isRock || planned || (secretPlanet != null && !secretPlanet.IsBroken) || planet != null;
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

    private readonly Dictionary<Planet, BoardCell> planetCells =
        new Dictionary<Planet, BoardCell>();

    private readonly List<Planet> parkedPlanets =
        new List<Planet>();

    // =====================================================
    // INITIALIZATION
    // =====================================================

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        InitializeLevel();

    }


    private void InitializeLevel()
    {
        if (levelDesignPrefab == null)
        {
            Debug.LogError("LevelManager: LevelDesign Prefab is missing!");
            return;
        }

        // Instantiate LevelDesign prefab
        currentLevelDesign = Instantiate(levelDesignPrefab, levelDesignP.transform);
        // Lấy các Transform từ LevelDesign
        Transform leftPlanets = currentLevelDesign.LeftPlanets;
        Transform rightPlanets = currentLevelDesign.RightPlanets;
        Transform parkingParent = currentLevelDesign.ParkingParent;

        if (leftPlanets == null || rightPlanets == null || parkingParent == null)
        {
            Debug.LogError("LevelDesign is missing board references!");
            return;
        }

        // Cache Parking Slots sau khi Instantiate LevelDesign
        CacheParkingSlots(parkingParent);

        // Tạo màn chơi sau khi đã có đầy đủ references
        GenerateRandomLevel(leftPlanets, rightPlanets);
    }

    private void CacheParkingSlots(Transform parkingParent)
    {
        parkingSlots = new RectTransform[parkingParent.childCount];
        parkingOccupied = new bool[parkingParent.childCount];

        for (int i = 0; i < parkingParent.childCount; i++)
        {
            parkingSlots[i] = parkingParent.GetChild(i) as RectTransform;
        }
    }

    // =====================================================
    // GENERATE LEVEL
    // =====================================================

    private void GenerateRandomLevel(Transform leftPlanets, Transform rightPlanets)
    {
        if (planetPrefabs == null || planetPrefabs.Length == 0 || rockPrefab == null)
        {
            Debug.LogError("Missing Planet Prefabs or Rock Prefab!");
            return;
        }

        if (parkingSlots == null || parkingSlots.Length < 3)
        {
            Debug.LogError("Parking must have at least 3 slots!");
            return;
        }

        for (int i = 0; i < parkingOccupied.Length; i++)
        {
            parkingOccupied[i] = false;
        }

        leftGrid = CreateBoard(leftPlanets, PlanetSide.Left, out leftRows);
        rightGrid = CreateBoard(rightPlanets, PlanetSide.Right, out rightRows);

        List<BoardCell> availableCells = new List<BoardCell>();

        CollectAvailableCells(leftGrid, availableCells);
        CollectAvailableCells(rightGrid, availableCells);

        if (availableCells.Count == 0 || availableCells.Count % 3 != 0)
        {
            Debug.LogError("Planet slot count must be greater than 0 and divisible by 3!");
            return;
        }

        foreach (BoardCell cell in availableCells)
        {
            cell.planned = true;
        }

        int groupCount = availableCells.Count / 3;

        List<int> solutionIDs = BuildSolutionPlanetIDs(groupCount);

        List<PlanetPlacement> placements = new List<PlanetPlacement>();

        for (int i = 0; i < availableCells.Count; i++)
        {
            List<BoardCell> selectableCells = new List<BoardCell>();

            foreach (BoardCell cell in availableCells)
            {
                if (cell.planned && HasOpenDirection(cell))
                {
                    selectableCells.Add(cell);
                    Debug.Log(cell.side + " Cell (" + cell.x + ", " + cell.y + ")");
                }
                else
                {
                    Debug.Log(cell.side + " Cell (" + cell.x + ", " + cell.y + ") is blocked or not planned.");
                }
            }

            if (selectableCells.Count == 0)
            {
                Debug.LogError("Cannot generate solution! Some planet slots are permanently blocked by rocks.");
                return;
            }

            int randomIndex = Random.Range(0, selectableCells.Count);
            BoardCell selectedCell = selectableCells[randomIndex];

            int planetID = solutionIDs[i];

            placements.Add(new PlanetPlacement
            {
                cell = selectedCell,
                planetID = planetID
            });

            selectedCell.planned = false;
        }

        SpawnPlanets(placements);

        RefreshAllPlanetStates();

        Debug.Log("Level generated successfully! Total planets: " + placements.Count);
    }

    // =====================================================
    // BUILD SOLUTION PLANET IDS
    // =====================================================

    private List<int> BuildSolutionPlanetIDs(int groupCount)
    {
        List<int> solutionIDs = new List<int>();

        int maxGroupsPerBatch = Mathf.Min(planetPrefabs.Length, parkingSlots.Length / 2);

        int remainingGroups = groupCount;

        while (remainingGroups > 0)
        {
            List<int> availableIDs = new List<int>();

            for (int i = 0; i < planetPrefabs.Length; i++)
            {
                availableIDs.Add(i);
            }

            Shuffle(availableIDs);

            int batchSize = Mathf.Min(maxGroupsPerBatch, remainingGroups);

            List<int> batchIDs = availableIDs.GetRange(0, batchSize);

            for (int round = 0; round < 3; round++)
            {
                foreach (int id in batchIDs)
                {
                    solutionIDs.Add(id);
                }
            }

            remainingGroups -= batchSize;
        }

        return solutionIDs;
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            T temp = list[i];
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    // =====================================================
    // CREATE BOARD
    // =====================================================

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
                isRock = image != null && image.enabled,
                secretPlanet = cellTransform.GetComponentInChildren<SecretPlanet>()
            };

            if (cell.secretPlanet != null)
                cell.secretPlanet.ResetSecretPlanet();

            grid[i] = cell;

            if (cell.isRock)
                SpawnPrefab(rockPrefab, cellTransform);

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

    // =====================================================
    // CHECK ADJACENT CELLS
    // =====================================================

    private bool IsDirectionInsideBoard(BoardCell cell, int dx, int dy)
    {
        int x = cell.x + dx;
        int y = cell.y + dy;

        int rows = cell.side == PlanetSide.Left ? leftRows : rightRows;

        return x >= 0 && x < columns && y >= 0 && y < rows;
    }

    private BoardCell GetNeighborCell(BoardCell cell, int dx, int dy)
    {
        if (!IsDirectionInsideBoard(cell, dx, dy))
        {
            return null;
        }

        BoardCell[] grid = cell.side == PlanetSide.Left ? leftGrid : rightGrid;
        int rows = cell.side == PlanetSide.Left ? leftRows : rightRows;

        int x = cell.x + dx;
        int y = cell.y + dy;

        return grid[x * rows + y];
    }

    // =====================================================
    // CHECK PLANET BLOCK STATE
    // =====================================================

    private bool HasOpenDirection(BoardCell cell)
    {
        return cell.x == 0 ||
               IsDirectionClear(cell, -1, 0) ||
               IsDirectionClear(cell, 1, 0) ||
               IsDirectionClear(cell, 0, -1) ||
               IsDirectionClear(cell, 0, 1);
    }

    private bool IsDirectionClear(BoardCell cell, int dx, int dy)
    {
        BoardCell neighbor = GetNeighborCell(cell, dx, dy);

        return neighbor != null && !neighbor.Occupied;
    }

    private void RefreshPlanetState(BoardCell cell)
    {
        if (cell != null && cell.planet != null)
        {
            cell.planet.SetBlocked(!HasOpenDirection(cell));
        }
    }

    private void RefreshAllPlanetStates()
    {
        foreach (KeyValuePair<Planet, BoardCell> entry in planetCells)
        {
            entry.Key.SetBlocked(!HasOpenDirection(entry.Value));
        }
    }

    // =====================================================
    // UPDATE NEIGHBORS AFTER REMOVAL
    // =====================================================

    private void UpdateBlockersAfterRemoval(BoardCell removedCell)
    {
        RefreshPlanetState(GetNeighborCell(removedCell, -1, 0));
        RefreshPlanetState(GetNeighborCell(removedCell, 1, 0));
        RefreshPlanetState(GetNeighborCell(removedCell, 0, -1));
        RefreshPlanetState(GetNeighborCell(removedCell, 0, 1));
    }

    // =====================================================
    // SPAWN PLANETS
    // =====================================================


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

            // Nếu ô có SecretPlanet, ẩn hành tinh thật phía sau.
            if (placement.cell.secretPlanet != null)
                placement.cell.secretPlanet.SetHiddenPlanet(obj);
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

    // =====================================================
    // PARKING
    // =====================================================

    public bool TryGetParkingTarget(Planet planet, out RectTransform target)
    {
        target = null;
        if (!planetCells.TryGetValue(planet, out BoardCell cell))
        {
            return false;
        }
        if (cell.secretPlanet != null && !cell.secretPlanet.IsBroken)
        {
            Debug.Log("Planet is blocked by SecretPlanet!");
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

                BreakAdjacentSecretPlanets(cell);

                UpdateBlockersAfterRemoval(cell);

                return true;
            }
        }

        Debug.Log("Parking is full!");
        return false;
    }


    private void BreakAdjacentSecretPlanets(BoardCell cell)
    {
        if (cell == null) return;

        BoardCell[] neighbors =
        {
            GetNeighborCell(cell, -1, 0),
            GetNeighborCell(cell, 1, 0),
            GetNeighborCell(cell, 0, -1),
            GetNeighborCell(cell, 0, 1)
        };

        foreach (BoardCell neighbor in neighbors)
        {
            if (neighbor == null || neighbor.secretPlanet == null)
                continue;

            if (neighbor.secretPlanet.gameObject.activeSelf)
            {
                neighbor.secretPlanet.BreakSecretPlanet();
                Debug.Log("Broken SecretPlanet at " + neighbor.side + " (" + neighbor.x + ", " + neighbor.y + ")");
            }
        }
    }

    public void OnPlanetParked(Planet planet)
    {
        parkedPlanets.Add(planet);

        List<Planet> matched = new List<Planet>();

        foreach (Planet p in parkedPlanets)
        {
            if (p.PlanetID == planet.PlanetID)
                matched.Add(p);

            if (matched.Count == 3)
                break;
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

        bool isParkingFull = true;

        foreach (bool occupied in parkingOccupied)
        {
            if (!occupied)
            {
                isParkingFull = false;
                break;
            }
        }

        if (isParkingFull && matched.Count != 3)
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(true);

            Debug.Log("GAME OVER!");
        }
    }


    // =====================================================
    // CLEAR BOARD CONTENTS
    // =====================================================


    private void ClearBoardContents()
    {
        if (currentLevelDesign == null) return;

        ClearCellChildren(currentLevelDesign.LeftPlanets);
        ClearCellChildren(currentLevelDesign.RightPlanets);

        foreach (RectTransform slot in parkingSlots)
        {
            ClearChildren(slot);
        }
    }


    private void ClearCellChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform cell = parent.GetChild(i);

            for (int j = cell.childCount - 1; j >= 0; j--)
            {
                Transform child = cell.GetChild(j);

                SecretPlanet secret = child.GetComponentInChildren<SecretPlanet>(true);

                if (secret != null)
                    continue;

                Destroy(child.gameObject);
            }
        }
    }


    private void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }
    }


    public void ReplayLevel()
    {
        if (currentLevelDesign == null) return;

        ResetAllSecretPlanets();

        ClearBoardContents();

        planetCells.Clear();
        parkedPlanets.Clear();

        for (int i = 0; i < parkingOccupied.Length; i++)
            parkingOccupied[i] = false;

        leftGrid = null;
        rightGrid = null;
        leftRows = 0;
        rightRows = 0;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        GenerateRandomLevel(currentLevelDesign.LeftPlanets, currentLevelDesign.RightPlanets);

        Debug.Log("Replay level successfully!");
    }


    private void ResetAllSecretPlanets()
    {
        ResetSecretPlanetsInBoard(currentLevelDesign.LeftPlanets);
        ResetSecretPlanetsInBoard(currentLevelDesign.RightPlanets);
    }

    private void ResetSecretPlanetsInBoard(Transform parent)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform cell = parent.GetChild(i);

            SecretPlanet secret = cell.GetComponentInChildren<SecretPlanet>(true);

            if (secret != null)
                secret.ResetSecretPlanet();
        }
    }


}
