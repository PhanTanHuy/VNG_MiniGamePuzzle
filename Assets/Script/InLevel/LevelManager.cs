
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

        public int leftBlockers;
        public int rightBlockers;
        public int upBlockers;
        public int downBlockers;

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

    // =====================================================
    // GENERATE LEVEL
    // =====================================================

    public void GenerateRandomLevel()
    {
        //ClearBoardContents();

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

        if (parkingSlots.Length < 3)
        {
            Debug.LogError("Parking must have at least 3 slots!");
            return;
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

        // Đánh dấu các ô trống đang có hành tinh trong lời giải giả lập
        foreach (BoardCell cell in availableCells)
        {
            cell.planned = true;
        }

        int groupCount = availableCells.Count / 3;

        // Tạo thứ tự ID hành tinh xen kẽ
        List<int> solutionIDs = BuildSolutionPlanetIDs(groupCount);

        List<PlanetPlacement> placements = new List<PlanetPlacement>();

        // Tạo lời giải bằng cách chọn ngẫu nhiên các ô có thể lấy
        for (int i = 0; i < availableCells.Count; i++)
        {
            List<BoardCell> selectableCells = new List<BoardCell>();

            foreach (BoardCell cell in availableCells)
            {
                if (cell.planned && HasOpenDirectionForGeneration(cell))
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

            // Chọn ngẫu nhiên một ô đang có thể lấy
            int randomIndex = Random.Range(0, selectableCells.Count);
            BoardCell selectedCell = selectableCells[randomIndex];

            // Gán loại hành tinh theo chuỗi lời giải
            int planetID = solutionIDs[i];

            placements.Add(new PlanetPlacement
            {
                cell = selectedCell,
                planetID = planetID
            });

            // Giả lập người chơi đã lấy hành tinh khỏi bàn
            selectedCell.planned = false;
        }

        // Sinh các hành tinh lên bàn chơi
        SpawnPlanets(placements);

        // Khởi tạo bộ đếm vật cản
        BuildBlockerCounts();

        // Cập nhật trạng thái Block ban đầu
        RefreshAllPlanetStates();

        Debug.Log("Level generated successfully! Total planets: " + placements.Count);
    }

    // =====================================================
    // BUILD SOLUTION PLANET IDS
    // =====================================================

    private List<int> BuildSolutionPlanetIDs(int groupCount)
    {
        List<int> solutionIDs = new List<int>();

        // Số nhóm khác loại có thể xen kẽ mà không làm đầy Parking
        int maxGroupsPerBatch = Mathf.Min(planetPrefabs.Length, parkingSlots.Length / 2);

        int remainingGroups = groupCount;

        while (remainingGroups > 0)
        {
            // Tạo danh sách ID prefab
            List<int> availableIDs = new List<int>();

            for (int i = 0; i < planetPrefabs.Length; i++)
            {
                availableIDs.Add(i);
            }

            // Trộn thứ tự loại hành tinh
            Shuffle(availableIDs);

            int batchSize = Mathf.Min(maxGroupsPerBatch, remainingGroups);

            // Lấy các loại hành tinh khác nhau trong nhóm này
            List<int> batchIDs = availableIDs.GetRange(0, batchSize);

            // Phân bố theo từng lượt để các hành tinh không xuất hiện thành cụm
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

    // Fisher-Yates Shuffle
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

    // =====================================================
    // GENERATION RAYCAST
    // =====================================================
    private bool IsDirectionInsideBoard(BoardCell cell, int dx, int dy)
    {
        int x = cell.x + dx;
        int y = cell.y + dy;

        return x < columns && y >= 0 && y < (cell.side == PlanetSide.Left ? leftRows : rightRows);
    }
    private bool HasOpenDirectionForGeneration(BoardCell cell)
    {
        return IsDirectionClearForGeneration(cell, -1, 0) ||
               IsDirectionClearForGeneration(cell, 1, 0) ||
               IsDirectionClearForGeneration(cell, 0, -1) ||
               IsDirectionClearForGeneration(cell, 0, 1);
    }

    private bool IsDirectionClearForGeneration(BoardCell cell, int dx, int dy)
    {
        // Nếu hướng đó nằm ngoài board thì không tính là hướng tự do
        if (IsDirectionInsideBoard(cell, dx, dy))
        {
            return true;
        }

        BoardCell[] grid = cell.side == PlanetSide.Left ? leftGrid : rightGrid;
        int rows = cell.side == PlanetSide.Left ? leftRows : rightRows;

        // Chỉ lấy ô kế bên
        int x = cell.x + dx;
        int y = cell.y + dy;

        BoardCell neighbor = grid[x * rows + y];

        // Ô kế bên không có vật cản thì hướng này tự do
        return !neighbor.Occupied;
    }

    // =====================================================
    // BLOCKER COUNTS
    // =====================================================

    private void BuildBlockerCounts()
    {
        BuildGridBlockerCounts(leftGrid, leftRows);
        BuildGridBlockerCounts(rightGrid, rightRows);
    }

    private void BuildGridBlockerCounts(BoardCell[] grid, int rows)
    {
        foreach (BoardCell cell in grid)
        {
            cell.leftBlockers = CountBlockers(grid, rows, cell, -1, 0);
            cell.rightBlockers = CountBlockers(grid, rows, cell, 1, 0);
            cell.upBlockers = CountBlockers(grid, rows, cell, 0, -1);
            cell.downBlockers = CountBlockers(grid, rows, cell, 0, 1);
        }
    }

    private int CountBlockers(BoardCell[] grid, int rows, BoardCell cell, int dx, int dy)
    {
        int count = 0;

        int x = cell.x + dx;
        int y = cell.y + dy;

        while (x >= 0 && x < columns && y >= 0 && y < rows)
        {
            if (grid[x * rows + y].Occupied)
            {
                count++;
            }

            x += dx;
            y += dy;
        }

        return count;
    }

    private bool HasOpenDirection(BoardCell cell)
    {
        return (IsDirectionInsideBoard(cell, -1, 0) && cell.leftBlockers == 0) ||
               (IsDirectionInsideBoard(cell, 1, 0) && cell.rightBlockers == 0) ||
               (IsDirectionInsideBoard(cell, 0, -1) && cell.upBlockers == 0) ||
               (IsDirectionInsideBoard(cell, 0, 1) && cell.downBlockers == 0);
    }
    private void RefreshAllPlanetStates()
    {
        foreach (KeyValuePair<Planet, BoardCell> entry in planetCells)
        {
            entry.Key.SetBlocked(!HasOpenDirection(entry.Value));
        }
    }

    // =====================================================
    // UPDATE BLOCKERS AFTER REMOVAL
    // =====================================================

    private void UpdateBlockersAfterRemoval(BoardCell removedCell)
    {
        BoardCell[] grid = removedCell.side == PlanetSide.Left ? leftGrid : rightGrid;
        int rows = removedCell.side == PlanetSide.Left ? leftRows : rightRows;

        // Cập nhật các ô cùng hàng
        for (int x = 0; x < columns; x++)
        {
            if (x == removedCell.x) continue;

            BoardCell cell = grid[x * rows + removedCell.y];

            if (x < removedCell.x)
            {
                cell.rightBlockers--;
            }
            else
            {
                cell.leftBlockers--;
            }

            if (cell.planet != null)
            {
                cell.planet.SetBlocked(!HasOpenDirection(cell));
            }
        }

        // Cập nhật các ô cùng cột
        for (int y = 0; y < rows; y++)
        {
            if (y == removedCell.y) continue;

            BoardCell cell = grid[removedCell.x * rows + y];

            if (y < removedCell.y)
            {
                cell.downBlockers--;
            }
            else
            {
                cell.upBlockers--;
            }

            if (cell.planet != null)
            {
                cell.planet.SetBlocked(!HasOpenDirection(cell));
            }
        }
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

                UpdateBlockersAfterRemoval(cell);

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

    // =====================================================
    // CLEAR BOARD CONTENTS
    // =====================================================

    private void ClearBoardContents()
    {
        ClearCellChildren(leftPlanets);
        ClearCellChildren(rightPlanets);

        if (parkingParent != null)
        {
            foreach (RectTransform slot in parkingSlots)
            {
                ClearChildren(slot);
            }
        }
    }

    private void ClearCellChildren(Transform parent)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            ClearChildren(parent.GetChild(i));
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
