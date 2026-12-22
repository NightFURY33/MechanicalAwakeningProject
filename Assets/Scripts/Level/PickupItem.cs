using UnityEngine;

public class PickupItem : MonoBehaviour
{
    public enum PickupType { Ammo, Health }

    [SerializeField] PickupType type;
    [SerializeField] int amount = 5;
    bool collected;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player")) return;

        bool applied = false;

        if (type == PickupType.Ammo)
        {
            PlayerShooting shooting = other.GetComponent<PlayerShooting>();
            if (shooting != null)
            {
                shooting.AddAmmo(amount);
                applied = true;
            }
        }
        else
        {
            Health health = other.GetComponent<Health>();
            if (health != null && !health.IsDead &&
                health.CurrentHealth < health.MaxHealth)
            {
                health.Heal(amount);
                applied = true;
            }
        }

        if (applied)
        {
            collected = true;
            gameObject.SetActive(false);
        }
    }
}