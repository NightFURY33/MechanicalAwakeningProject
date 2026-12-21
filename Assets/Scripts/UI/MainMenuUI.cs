using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    const string VolumeKey = "MasterVolume";

    [SerializeField] string firstLevel = "Level1";
    [SerializeField] GameObject mainPanel;
    [SerializeField] GameObject controlsPanel;
    [SerializeField] GameObject settingsPanel;
    [SerializeField] Slider volumeSlider;

    void Start()
    {
        Time.timeScale = 1f;

        float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        AudioListener.volume = volume;
        volumeSlider.SetValueWithoutNotify(volume);

        ShowMain();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) ShowMain();
    }

    public void StartGame()
    {
        SceneManager.LoadScene(firstLevel);
    }

    public void ShowMain()
    {
        ShowPanel(mainPanel);
    }

    public void ShowControls()
    {
        ShowPanel(controlsPanel);
    }

    public void ShowSettings()
    {
        ShowPanel(settingsPanel);
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
    }

    public void QuitGame()
    {
        PlayerPrefs.Save();
        Application.Quit();
    }

    void ShowPanel(GameObject panel)
    {
        EventSystem.current.SetSelectedGameObject(null);

        mainPanel.SetActive(panel == mainPanel);
        controlsPanel.SetActive(panel == controlsPanel);
        settingsPanel.SetActive(panel == settingsPanel);
    }
}
