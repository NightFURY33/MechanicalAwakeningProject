using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class HUD : MonoBehaviour
{
    [SerializeField] Slider healthBar;
    [SerializeField] TMP_Text healthText;
    [SerializeField] TMP_Text ammoText;
    [SerializeField] TMP_Text levelText;
    [SerializeField] string[] levelNames;

    Health playerHealth;
    PlayerShooting playerShooting;

    void Start()
    {
        ShowLevelName();
        FindPlayer();
    }

    void Update()
    {
        if (playerHealth != null)
        {
            healthBar.maxValue = playerHealth.MaxHealth;
            healthBar.value = playerHealth.CurrentHealth;
            healthText.text = playerHealth.CurrentHealth + " / " + playerHealth.MaxHealth;
        }

        if (playerShooting != null)
        {
            ammoText.text = "Ammo: " + playerShooting.Ammo;
        }
    }

    void FindPlayer()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("HUD: no Player in this scene.");
            return;
        }

        playerHealth = player.GetComponent<Health>();
        playerShooting = player.GetComponent<PlayerShooting>();
    }

    void ShowLevelName()
    {
        int index = SceneManager.GetActiveScene().buildIndex - 1;
        if (index >= 0 && index < levelNames.Length) levelText.text = levelNames[index];
    }
}
