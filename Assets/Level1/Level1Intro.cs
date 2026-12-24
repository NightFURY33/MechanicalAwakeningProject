using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class Level1Intro : MonoBehaviour
{
    [SerializeField] Button startButton;
    [SerializeField] CanvasGroup gameHud;

    GameScreens gameScreens;
    float previousTimeScale;
    float previousHudAlpha;
    bool previousPauseEnabled;
    bool waiting;

    void Start()
    {
        if (!startButton)
        {
            gameObject.SetActive(false);
            return;
        }

        previousTimeScale = Time.timeScale;
        gameScreens = GameScreens.Instance;
        if (gameScreens)
        {
            previousPauseEnabled = gameScreens.enabled;
            gameScreens.enabled = false;
        }

        if (gameHud)
        {
            previousHudAlpha = gameHud.alpha;
            gameHud.alpha = 0f;
        }

        waiting = true;
        Time.timeScale = 0f;
        startButton.onClick.AddListener(Begin);

        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(startButton.gameObject);
    }

    public void Begin()
    {
        if (!waiting) return;
        if (EventSystem.current && EventSystem.current.currentSelectedGameObject == startButton.gameObject)
            EventSystem.current.SetSelectedGameObject(null);

        ReleasePause();
        gameObject.SetActive(false);
    }

    void OnDisable()
    {
        if (startButton)
            startButton.onClick.RemoveListener(Begin);
        ReleasePause();
    }

    void ReleasePause()
    {
        if (!waiting) return;
        waiting = false;
        Time.timeScale = previousTimeScale;

        if (gameScreens)
            gameScreens.enabled = previousPauseEnabled;

        if (gameHud)
            gameHud.alpha = previousHudAlpha;
    }
}
