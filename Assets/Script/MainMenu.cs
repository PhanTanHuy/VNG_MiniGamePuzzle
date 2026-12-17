
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenu : MonoBehaviour
{
    [Header("Level Selection")]
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private GameObject playButton;

    [Header("Scene Settings")]
    [SerializeField] private string playSceneName = "PlayScene";

    private int selectedLevelIndex;

    private void Start()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("MainMenu: Không tìm thấy GameManager!");
            return;
        }

        selectedLevelIndex = GameManager.Instance.CurrentLevelIndex;
        UpdateLevelUI();
    }

    public void NextLevel()
    {
        if (GameManager.Instance == null) return;

        selectedLevelIndex = Mathf.Min(selectedLevelIndex + 1, GameManager.Instance.TotalLevels - 1);
        UpdateLevelUI();
    }

    public void PrevLevel()
    {
        selectedLevelIndex = Mathf.Max(selectedLevelIndex - 1, 0);
        UpdateLevelUI();
    }

    public void UpdateLevelUI()
    {
        if (levelText != null)
            levelText.text = "Level " + selectedLevelIndex;

        if (playButton != null)
            playButton.SetActive(selectedLevelIndex <= GameManager.Instance.CurrentLevelIndex);
    }

    public void PlayGame()
    {
        if (GameManager.Instance == null) return;

        if (selectedLevelIndex > GameManager.Instance.CurrentLevelIndex) return;

        GameManager.Instance.SetCurrentLevelIndex(selectedLevelIndex);
        GameManager.Instance.LoadScene(playSceneName);
    }
}
