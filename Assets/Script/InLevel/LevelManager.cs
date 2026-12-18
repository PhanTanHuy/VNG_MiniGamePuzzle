
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [HideInInspector] public LevelDesign currentLevelDesign;

    [Header("Planet Prefabs")]
    [SerializeField] private GameObject[] planetPrefabs;
    [SerializeField] private GameObject stepPrefab;

    [Header("Generation Settings")]
    [SerializeField] private int columns = 4;

    [Header("Level UI")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject levelCompletePanel;
    [SerializeField] private GameObject allLevelsCompletePanel;
    [SerializeField] private GameObject levelDesignP;
    [SerializeField] private GameObject buttons;

    private Coroutine resultPanelCoroutine;
    private bool isLoadingLevel;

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
        public int stepIndex;
    }

    private BoardCell[] leftGrid;
    private BoardCell[] rightGrid;
    private int leftRows;
    private int rightRows;

    private readonly Dictionary<Planet, BoardCell> planetCells = new Dictionary<Planet, BoardCell>();
    private readonly Dictionary<Planet, GameObject> planetSteps = new Dictionary<Planet, GameObject>();
    private readonly List<GameObject> stepObjects = new List<GameObject>();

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
    }

    private void Start()
    {
        StartCoroutine(InitializeLevel());
    }

    private IEnumerator InitializeLevel()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("LevelManager: Không tìm thấy GameManager!");
            yield break;
        }

        LevelDesign levelPrefab = GameManager.Instance.GetCurrentLevel();

        if (levelPrefab == null) yield break;

        currentLevelDesign = Instantiate(levelPrefab, levelDesignP.transform);

        Transform leftPlanets = currentLevelDesign.LeftPlanets;
        Transform rightPlanets = currentLevelDesign.RightPlanets;
        ParkingPlanet parkingPlanet = currentLevelDesign.ParkingPlanet;

        if (leftPlanets == null || rightPlanets == null || parkingPlanet == null)
        {
            Debug.LogWarning("LevelDesign is missing board or ParkingPlanet references!");
            yield break;
        }

        if (LevelVisualEffect.Instance != null)
            LevelVisualEffect.Instance.SetParkingPlanet(parkingPlanet);

        yield return StartCoroutine(GenerateRandomLevel(leftPlanets, rightPlanets));
    }

    // =====================================================
    // GENERATE LEVEL
    // =====================================================

    private IEnumerator GenerateRandomLevel(Transform leftPlanets, Transform rightPlanets)
    {
        ClearPlanetSteps();

        if (planetPrefabs == null || planetPrefabs.Length == 0)
        {
            Debug.LogError("Missing Planet Prefabs!");
            yield break;
        }

        if (currentLevelDesign.ParkingPlanet.SlotCount < 3)
        {
            Debug.LogError("Parking must have at least 3 slots!");
            yield break;
        }

        currentLevelDesign.ParkingPlanet.PlayInitialAnimation();
        SFXManager.Instance.Play(SFXType.GenerationMap);
        buttons.SetActive(false);
        buttons.transform.localScale = Vector3.zero;

        if (LevelVisualEffect.Instance != null)
        {
            LevelVisualEffect.Instance.BeginSpawnPreparation();
            PrepareBoardSpawnScale(leftPlanets);
            PrepareBoardSpawnScale(rightPlanets);
        }
        else
        {
            Debug.LogError("LevelManager: Không tìm thấy LevelVisualEffect!");
        }

        currentLevelDesign.ParkingPlanet.ResetParking();

        leftGrid = CreateBoard(leftPlanets, PlanetSide.Left, out leftRows);
        rightGrid = CreateBoard(rightPlanets, PlanetSide.Right, out rightRows);

        List<BoardCell> availableCells = new List<BoardCell>();

        CollectAvailableCells(leftGrid, availableCells);
        CollectAvailableCells(rightGrid, availableCells);

        if (availableCells.Count == 0 || availableCells.Count % 3 != 0)
        {
            Debug.LogError("Planet slot count must be greater than 0 and divisible by 3!");
            yield break;
        }

        foreach (BoardCell cell in availableCells)
            cell.planned = true;

        int groupCount = availableCells.Count / 3;
        List<int> solutionIDs = BuildSolutionPlanetIDs(groupCount);
        List<PlanetPlacement> placements = new List<PlanetPlacement>();

        for (int i = 0; i < availableCells.Count; i++)
        {
            List<BoardCell> selectableCells = new List<BoardCell>();

            foreach (BoardCell cell in availableCells)
            {
                if (cell.planned && HasOpenDirection(cell))
                    selectableCells.Add(cell);
            }

            if (selectableCells.Count == 0)
            {
                Debug.LogError("Cannot generate solution! Some planet slots are permanently blocked by rocks.");
                yield break;
            }

            int randomIndex = Random.Range(0, selectableCells.Count);
            BoardCell selectedCell = selectableCells[randomIndex];

            placements.Add(new PlanetPlacement
            {
                cell = selectedCell,
                planetID = solutionIDs[i],
                stepIndex = i + 1
            });

            selectedCell.planned = false;
        }

        // Random bên bắt đầu.
        bool leftFirst = Random.value < 0.5f;

        BoardCell[] firstGrid = leftFirst ? leftGrid : rightGrid;
        BoardCell[] secondGrid = leftFirst ? rightGrid : leftGrid;

        // Spawn toàn bộ hành tinh.
        SpawnPlanetsImmediate(placements);
        RefreshAllPlanetStates();

        // Thu thập đúng GameObject con trực tiếp của LeftPlanets / RightPlanets.
        List<Transform> animationTargets = new List<Transform>();

        CollectBoardAnimationTargets(firstGrid, animationTargets);
        CollectBoardAnimationTargets(secondGrid, animationTargets);

        // Chạy domino cho toàn bộ các ô trong tổng thời gian 3 giây.
        if (LevelVisualEffect.Instance != null)
        {
            yield return StartCoroutine(LevelVisualEffect.Instance.PlayDominoSpawnAnimations(animationTargets));
        }

        buttons.SetActive(true);
        StartCoroutine(LevelVisualEffect.Instance.ScaleTo(buttons.transform, Vector3.zero, Vector3.one, 0.25f));
        Debug.Log("Level generated successfully! Total planets: " + placements.Count);
    }

    // =====================================================
    // BOARD SPAWN SCALE
    // =====================================================

    private void PrepareBoardSpawnScale(Transform parent)
    {
        if (parent == null) return;

        foreach (Transform cell in parent)
        {
            // Chỉ đưa GameObject con trực tiếp về scale 0.
            // LevelVisualEffect đã lưu scale gốc trước khi thay đổi.
            LevelVisualEffect.Instance.SetSpawnScaleZero(cell);
        }
    }

    private void CollectBoardAnimationTargets(BoardCell[] grid, List<Transform> targets)
    {
        foreach (BoardCell cell in grid)
        {
            if (cell == null || cell.transform == null) continue;

            // Chỉ animate ô ngoài cùng, không animate các đối tượng con.
            targets.Add(cell.transform);
        }
    }

    // =====================================================
    // SPAWN PLANETS
    // =====================================================

    private void SpawnPlanetsImmediate(List<PlanetPlacement> placements)
    {
        foreach (PlanetPlacement placement in placements)
        {
            GameObject obj = SpawnPrefab(planetPrefabs[placement.planetID], placement.cell.transform);
            Planet planet = obj.GetComponent<Planet>();

            if (planet == null)
            {
                Debug.LogError("Planet prefab is missing Planet component!");
                Destroy(obj);
                continue;
            }

            planet.Initialize(placement.planetID, placement.cell.secretPlanet != null);

            CreatePlanetStep(planet, placement.stepIndex);

            placement.cell.planet = planet;
            placement.cell.planned = false;

            planetCells.Add(planet, placement.cell);

            if (placement.cell.secretPlanet != null)
                placement.cell.secretPlanet.SetHiddenPlanet(planet);
        }
    }

    // =====================================================
    // PLANET STEPS
    // =====================================================

    private void CreatePlanetStep(Planet planet, int stepIndex)
    {
        if (stepPrefab == null)
        {
            Debug.LogError("LevelManager: Step Prefab is not assigned!");
            return;
        }

        GameObject step = Instantiate(stepPrefab, transform);

        TMP_Text stepText = step.GetComponentInChildren<TMP_Text>(true);

        if (stepText != null)
            stepText.text = stepIndex.ToString();
        else
            Debug.LogWarning("Step Prefab is missing a TextMeshPro component!");

        step.SetActive(false);

        planetSteps.Add(planet, step);
        stepObjects.Add(step);
    }

    private void ClearPlanetSteps()
    {
        foreach (GameObject step in stepObjects)
        {
            if (step != null)
                Destroy(step);
        }

        stepObjects.Clear();
        planetSteps.Clear();
    }

    public void ShowPlanetStep()
    {
        foreach (KeyValuePair<Planet, GameObject> entry in planetSteps)
        {
            Planet planet = entry.Key;
            GameObject step = entry.Value;

            if (planet == null || step == null)
                continue;

            step.transform.SetParent(planet.transform, false);
            step.transform.localPosition = Vector3.zero;
            step.transform.localRotation = Quaternion.identity;
            step.transform.localScale = Vector3.one;
            step.SetActive(true);
        }
    }

    // =====================================================
    // BUILD SOLUTION PLANET IDS
    // =====================================================

    private List<int> BuildSolutionPlanetIDs(int groupCount)
    {
        List<int> solutionIDs = new List<int>();

        int maxGroupsPerBatch = Mathf.Min(planetPrefabs.Length, currentLevelDesign.ParkingPlanet.SlotCount / 2);
        int remainingGroups = groupCount;

        while (remainingGroups > 0)
        {
            List<int> availableIDs = new List<int>();

            for (int i = 0; i < planetPrefabs.Length; i++)
                availableIDs.Add(i);

            Shuffle(availableIDs);

            int batchSize = Mathf.Min(maxGroupsPerBatch, remainingGroups);
            List<int> batchIDs = availableIDs.GetRange(0, batchSize);

            for (int round = 0; round < 3; round++)
            {
                foreach (int id in batchIDs)
                    solutionIDs.Add(id);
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
            Debug.LogError(parent.name + " child count must be divisible by columns!");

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
        }

        return grid;
    }

    private void CollectAvailableCells(BoardCell[] grid, List<BoardCell> result)
    {
        foreach (BoardCell cell in grid)
        {
            if (!cell.isRock)
                result.Add(cell);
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
            return null;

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
            cell.planet.SetBlocked(!HasOpenDirection(cell));
    }

    private void RefreshAllPlanetStates()
    {
        foreach (KeyValuePair<Planet, BoardCell> entry in planetCells)
            entry.Key.SetBlocked(!HasOpenDirection(entry.Value));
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
    // SPAWN PREFAB
    // =====================================================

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
            return false;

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

        if (!currentLevelDesign.ParkingPlanet.TryGetAvailableSlot(out target))
            return false;

        cell.planet = null;
        planetCells.Remove(planet);

        BreakAdjacentSecretPlanets(cell);
        UpdateBlockersAfterRemoval(cell);

        if (planetCells.Count == 0)
            ShowLevelComplete();

        return true;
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
        bool isParkingFull = currentLevelDesign.ParkingPlanet.OnPlanetParked(planet);

        if (isParkingFull)
        {
            ShowResultPanel(gameOverPanel, 2.5f);
            SFXManager.Instance.Play(SFXType.PanelLose, 2.5f);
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

        currentLevelDesign.ParkingPlanet.ClearParking();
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

    public void ReplayLevel()
    {
        if (currentLevelDesign == null) return;

        StartCoroutine(ReplayLevelCoroutine());
    }

    private IEnumerator ReplayLevelCoroutine()
    {
        if (resultPanelCoroutine != null)
        {
            StopCoroutine(resultPanelCoroutine);
            resultPanelCoroutine = null;
        }

        ResetAllSecretPlanets();
        ClearPlanetSteps();
        ClearBoardContents();

        planetCells.Clear();

        leftGrid = null;
        rightGrid = null;
        leftRows = 0;
        rightRows = 0;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (levelCompletePanel != null)
            levelCompletePanel.SetActive(false);

        if (allLevelsCompletePanel != null)
            allLevelsCompletePanel.SetActive(false);

        yield return StartCoroutine(GenerateRandomLevel(currentLevelDesign.LeftPlanets, currentLevelDesign.RightPlanets));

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

    // =====================================================
    // LEVEL PROGRESSION
    // =====================================================

    private void ShowResultPanel(GameObject panel, float t)
    {
        if (panel == null) return;

        if (resultPanelCoroutine != null)
            StopCoroutine(resultPanelCoroutine);

        resultPanelCoroutine = StartCoroutine(ShowResultPanelCoroutine(panel, t));
    }

    private IEnumerator ShowResultPanelCoroutine(GameObject panel, float t)
    {
        yield return new WaitForSecondsRealtime(t);

        if (panel == null) yield break;

        panel.SetActive(true);

        if (LevelVisualEffect.Instance != null)
        {
            yield return StartCoroutine(LevelVisualEffect.Instance.PlayResultPanelAnimation(panel.transform));
        }
        else
        {
            yield return StartCoroutine(PlayFallbackPanelAnimation(panel.transform));
        }

        resultPanelCoroutine = null;
    }

    private IEnumerator PlayFallbackPanelAnimation(Transform target)
    {
        if (target == null) yield break;

        Vector3 originalScale = target.localScale;
        target.localScale = Vector3.zero;

        float elapsed = 0f;

        while (elapsed < 0.35f)
        {
            if (target == null) yield break;

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / 0.35f);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            target.localScale = Vector3.LerpUnclamped(Vector3.zero, originalScale, smoothT);

            yield return null;
        }

        if (target != null)
            target.localScale = originalScale;
    }

    public void ShowLevelComplete()
    {
        if (GameManager.Instance == null) return;

        if (GameManager.Instance.HasNextLevel)
        {
            ShowResultPanel(levelCompletePanel, 2.5f);
            SFXManager.Instance.Play(SFXType.PanelWin, 2.5f);
        }
        else
        {
            ShowResultPanel(allLevelsCompletePanel, 2.5f);
        }
    }

    public void LoadNextLevel()
    {
        if (isLoadingLevel) return;
        if (GameManager.Instance == null) return;

        if (!GameManager.Instance.HasNextLevel)
        {
            if (allLevelsCompletePanel != null)
                allLevelsCompletePanel.SetActive(true);

            return;
        }

        StartCoroutine(LoadNextLevelCoroutine());
    }

    private IEnumerator LoadNextLevelCoroutine()
    {
        isLoadingLevel = true;

        if (levelCompletePanel != null)
            levelCompletePanel.SetActive(false);

        yield return null;

        if (!GameManager.Instance.GoToNextLevel())
        {
            isLoadingLevel = false;
            yield break;
        }

        if (currentLevelDesign != null)
        {
            Destroy(currentLevelDesign.gameObject);
            currentLevelDesign = null;
        }

        ClearPlanetSteps();
        planetCells.Clear();

        leftGrid = null;
        rightGrid = null;
        leftRows = 0;
        rightRows = 0;

        yield return null;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (allLevelsCompletePanel != null)
            allLevelsCompletePanel.SetActive(false);

        yield return StartCoroutine(InitializeLevel());

        yield return null;

        isLoadingLevel = false;

        Debug.Log("Loaded Level: " + GameManager.Instance.CurrentLevelIndex);
    }

    public void LoadMainMenu()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.LoadScene("StartScene");
    }
}
