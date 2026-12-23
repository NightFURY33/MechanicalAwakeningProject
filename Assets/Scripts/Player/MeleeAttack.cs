using UnityEngine;

public class MeleeAttack : MonoBehaviour
{
    [SerializeField] Transform attackPoint;
    [SerializeField] float range = 1f;
    [SerializeField] int damage = 1;
    [SerializeField] float cooldown = 0.5f;

    float nextAttackTime;

    void Update()
    {
        if (Time.timeScale == 0) return;

        if (Input.GetKeyDown(KeyCode.F) && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + cooldown;

            Collider2D[] hits =
                Physics2D.OverlapCircleAll(attackPoint.position, range);

            foreach (Collider2D hit in hits)
            {
                if (!hit.CompareTag("Enemy")) continue;

                Health health = hit.GetComponentInParent<Health>();
                if (health != null) health.TakeDamage(damage);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        if (attackPoint == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, range);
    }
}