using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class GameScreens : MonoBehaviour
{
    public static GameScreens Instance { get; private set; }

    [SerializeField] GameObject pausePanel;
    [SerializeField] GameObject gameOverPanel;
    [SerializeField] GameObject victoryPanel;

    bool gameEnded;

    void Awake()
    {
        Instance = this;
        ShowPanel(null);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
    }

    public void TogglePause()
    {
        if (gameEnded) return;

        if (pausePanel.activeSelf) ShowPanel(null);
        else ShowPanel(pausePanel);
    }

    public void ShowGameOver()
    {
        EndGame(gameOverPanel);
    }

    public void ShowVictory()
    {
        EndGame(victoryPanel);
    }

    public void RestartLevel()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public void PlayAgain()
    {
        LoadScene("Level1");
    }

    public void BackToMenu()
    {
        LoadScene("MainMenu");
    }

    void EndGame(GameObject panel)
    {
        if (gameEnded) return;

        gameEnded = true;
        ShowPanel(panel);
    }

    void ShowPanel(GameObject panel)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

        pausePanel.SetActive(panel == pausePanel);
        gameOverPanel.SetActive(panel == gameOverPanel);
        victoryPanel.SetActive(panel == victoryPanel);

        Time.timeScale = panel == null ? 1f : 0f;
    }

    void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
