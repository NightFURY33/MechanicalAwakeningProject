
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Level4BossHUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Level4BossController boss;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image healthFill;

    [Header("Optional Text")]
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text phaseText;
    [SerializeField] private TMP_Text statusText;

    [Header("Appearance")]
    [SerializeField] private Color phase1Color = Color.cyan;
    [SerializeField] private Color phase2Color = Color.red;

    private Health bossHealth;

    private void Start()
    {
        if (boss == null || healthSlider == null)
        {
            Debug.LogError("BossHUD references are missing.", this);
            enabled = false;
            return;
        }

        bossHealth = boss.BossHealth;

        if (bossHealth == null)
        {
            Debug.LogError("Boss Health component is missing.", this);
            enabled = false;
            return;
        }

        healthSlider.minValue = 0;
        healthSlider.maxValue = bossHealth.MaxHealth;

        healthSlider.wholeNumbers = true;
        healthSlider.interactable = false;

        bossHealth.Died += OnBossDefeated;

        RefreshHUD();
    }

    private void Update()
    {
        if (boss != null && bossHealth != null)
            RefreshHUD();
    }

    private void RefreshHUD()
    {
        healthSlider.SetValueWithoutNotify(
            bossHealth.CurrentHealth
        );

        bool phaseTwo = boss.IsPhaseTwo;

        if (healthFill != null)
        {
            healthFill.color = phaseTwo
                ? phase2Color
                : phase1Color;
        }

        if (healthText != null)
        {
            healthText.text =
                bossHealth.CurrentHealth +
                " / " +
                bossHealth.MaxHealth;
        }

        if (phaseText != null)
        {
            phaseText.text = phaseTwo
                ? "PHASE 2 - OVERDRIVE"
                : "PHASE 1";
        }

        if (statusText != null)
        {
            switch (boss.CurrentState)
            {
                case Level4BossController.BattleState.Waiting:
                    statusText.text = "SYSTEM ACTIVATING";
                    break;

                case Level4BossController.BattleState.Warning:
                    statusText.text = "WARNING!";
                    break;

                case Level4BossController.BattleState.Attacking:
                    statusText.text = "ATTACK";
                    break;

                case Level4BossController.BattleState.Recovering:
                    statusText.text = "CORE OVERHEATED";
                    break;

                case Level4BossController.BattleState.PhaseTransition:
                    statusText.text = "OVERDRIVE ACTIVATING";
                    break;

                case Level4BossController.BattleState.Pursuing:
                    statusText.text = "IN PURSUIT";
                    break;

                case Level4BossController.BattleState.SlamWarning:
                case Level4BossController.BattleState.Airborne:
                    statusText.text = "LEAP SLAM";
                    break;

                case Level4BossController.BattleState.Defeated:
                    statusText.text = "DEFEATED";
                    break;

                default:
                    statusText.text = "";
                    break;
            }
        }
    }

    private void OnBossDefeated()
    {
        healthSlider.SetValueWithoutNotify(0f);

        if (healthText != null)
            healthText.text = "0 / " + bossHealth.MaxHealth;

        if (phaseText != null)
            phaseText.text = "DEFEATED";

        if (statusText != null)
            statusText.text = "";
    }

    private void OnDestroy()
    {
        if (bossHealth != null)
            bossHealth.Died -= OnBossDefeated;
    }
}


