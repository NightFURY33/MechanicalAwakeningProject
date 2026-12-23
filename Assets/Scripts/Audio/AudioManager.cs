using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Watches the game and plays sounds, so other scripts do not need any audio code.
public class AudioManager : MonoBehaviour
{
    const int FirstLevel = 1;
    const int BossLevel = 4;

    [SerializeField] AudioSource musicSource;
    [SerializeField] AudioSource soundSource;

    [Header("Music")]
    [SerializeField] AudioClip menuMusic;
    [SerializeField] AudioClip levelMusic;
    [SerializeField] AudioClip bossMusic;

    [Header("Sounds")]
    [SerializeField] AudioClip shoot;
    [SerializeField] AudioClip enemyHit;
    [SerializeField] AudioClip playerHurt;
    [SerializeField] AudioClip pickup;
    [SerializeField] AudioClip buttonClick;
    [SerializeField] AudioClip levelClear;
    [SerializeField] AudioClip victory;
    [SerializeField] AudioClip gameOver;

    Health playerHealth;
    PlayerShooting playerShooting;
    GameObject victoryPanel;
    int lastHealth;
    int lastAmmo;
    int lastEnemyHealth;
    int lastScene = -1;
    bool gameEnded;

    // Runs once when the game starts, so no scene needs an AudioManager object.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        DontDestroyOnLoad(Instantiate(Resources.Load<GameObject>("AudioManager")));
    }

    void Awake()
    {
        AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        gameEnded = false;
        PlayMusic(scene.buildIndex);

        // Moving from one level to the next means the level was cleared.
        if (lastScene >= FirstLevel && scene.buildIndex == lastScene + 1) Play(levelClear);
        lastScene = scene.buildIndex;

        foreach (Button button in FindObjectsOfType<Button>(true))
            button.onClick.AddListener(() => Play(buttonClick));

        FindPlayer();
        lastEnemyHealth = TotalEnemyHealth();

        GameScreens screens = FindObjectOfType<GameScreens>();
        Transform panel = screens ? screens.transform.Find("VictoryPanel") : null;
        victoryPanel = panel ? panel.gameObject : null;
    }

    void FindPlayer()
    {
        GameObject player = GameObject.FindWithTag("Player");
        playerHealth = player ? player.GetComponent<Health>() : null;
        playerShooting = player ? player.GetComponent<PlayerShooting>() : null;

        if (playerHealth) lastHealth = playerHealth.CurrentHealth;
        if (playerShooting) lastAmmo = playerShooting.Ammo;
    }

    void PlayMusic(int scene)
    {
        AudioClip clip = levelMusic;
        if (scene < FirstLevel) clip = menuMusic;
        if (scene == BossLevel) clip = bossMusic;

        if (musicSource.clip == clip && musicSource.isPlaying) return;

        musicSource.clip = clip;
        musicSource.Play();
    }

    // LateUpdate runs after the other scripts have changed health and ammo.
    void LateUpdate()
    {
        if (gameEnded) return;

        CheckAmmo();
        CheckEnemies();
        CheckPlayerHealth();
        if (victoryPanel && victoryPanel.activeSelf) EndGame(victory);
    }

    void CheckAmmo()
    {
        if (!playerShooting) return;

        if (playerShooting.Ammo < lastAmmo) Play(shoot);
        if (playerShooting.Ammo > lastAmmo) Play(pickup);
        lastAmmo = playerShooting.Ammo;
    }

    void CheckPlayerHealth()
    {
        if (!playerHealth) return;

        if (playerHealth.IsDead) EndGame(gameOver);
        else if (playerHealth.CurrentHealth < lastHealth) Play(playerHurt);
        else if (playerHealth.CurrentHealth > lastHealth) Play(pickup);
        lastHealth = playerHealth.CurrentHealth;
    }

    void CheckEnemies()
    {
        int total = TotalEnemyHealth();
        if (total < lastEnemyHealth) Play(enemyHit);
        lastEnemyHealth = total;
    }

    int TotalEnemyHealth()
    {
        int total = 0;
        foreach (Health health in FindObjectsOfType<Health>())
            if (health != playerHealth) total += health.CurrentHealth;
        return total;
    }

    void EndGame(AudioClip clip)
    {
        gameEnded = true;
        musicSource.Stop();
        Play(clip);
    }

    void Play(AudioClip clip)
    {
        soundSource.PlayOneShot(clip);
    }
}
