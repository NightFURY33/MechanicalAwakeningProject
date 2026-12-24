using UnityEngine;
using System.Collections;

public class Health : MonoBehaviour
{
    [Min(1)] public int maxHealth = 5;
    [Min(0)] public float invincibleSeconds = 0.8f;
    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsDead => CurrentHealth <= 0;
    public event System.Action Died;
    float nextHit;
    SpriteRenderer visual;
    Color normal;

    void Awake()
    {
        CurrentHealth = maxHealth;
        visual = GetComponent<SpriteRenderer>();
        if (visual) normal = visual.color;
    }

    public void Heal(int amount)
    {
        if (!IsDead && amount > 0) CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
    }

    public void TakeDamage(int amount)
    {
        if (IsDead || amount <= 0 || Time.time < nextHit) return;
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        nextHit = Time.time + invincibleSeconds;
        if (!IsDead)
        {
            if (visual) StartCoroutine(Flash());
            return;
        }

        FinishDeath();
    }

    // The Level 2 shutdown pulse disables enemy robots immediately.
    public void ShutDownEnemy()
    {
        if (IsDead || !CompareTag("Enemy")) return;
        CurrentHealth = 0;
        FinishDeath();
    }

    void FinishDeath()
    {
        Died?.Invoke();
        if (!CompareTag("Player"))
        {
            Destroy(gameObject);
            return;
        }
        if (GameScreens.Instance) GameScreens.Instance.ShowGameOver();
        else Debug.LogWarning("Player died. Add GameScreens to the scene for retry UI.");
        gameObject.SetActive(false);
    }

    IEnumerator Flash()
    {
        visual.color = Color.white;
        yield return new WaitForSeconds(0.1f);
        if (visual) visual.color = normal;
    }
}
