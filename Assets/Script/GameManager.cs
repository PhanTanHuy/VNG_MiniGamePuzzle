
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Level Settings")]
    [SerializeField] private LevelDesign[] levels;

    private const string LEVEL_KEY = "CurrentLevelIndex";

    public int CurrentLevelIndex { get; private set; }
    public int TotalLevels => levels != null ? levels.Length : 0;
    public bool HasNextLevel => CurrentLevelIndex + 1 < TotalLevels;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadProgress();
    }

    private void LoadProgress()
    {
        CurrentLevelIndex = PlayerPrefs.GetInt(LEVEL_KEY, 0);
        CurrentLevelIndex = Mathf.Clamp(CurrentLevelIndex, 0, Mathf.Max(0, TotalLevels - 1));
    }

    public LevelDesign GetCurrentLevel()
    {
        if (levels == null || levels.Length == 0)
        {
            Debug.LogError("GameManager: Chưa gán Level Prefabs!");
            return null;
        }

        if (CurrentLevelIndex < 0 || CurrentLevelIndex >= levels.Length)
        {
            Debug.LogError("GameManager: Level Index không hợp lệ!");
            return null;
        }

        return levels[CurrentLevelIndex];
    }

    public bool GoToNextLevel()
    {
        if (!HasNextLevel)
        {
            Debug.Log("Đã hoàn thành tất cả level!");
            return false;
        }

        CurrentLevelIndex++;
        SaveProgress();

        return true;
    }

    private void SaveProgress()
    {
        PlayerPrefs.SetInt(LEVEL_KEY, CurrentLevelIndex);
        PlayerPrefs.Save();

        Debug.Log("Saved Level Index: " + CurrentLevelIndex);
    }

    public void SetCurrentLevelIndex(int index)
    {
        if (index < 0 || index >= TotalLevels)
        {
            Debug.LogError("GameManager: Level Index không hợp lệ!");
            return;
        }

        CurrentLevelIndex = index;
        SaveProgress();
    }

    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public void ResetProgress()
    {
        CurrentLevelIndex = 0;
        SaveProgress();
    }
}
