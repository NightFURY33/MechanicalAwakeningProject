using System.Collections.Generic;
using UnityEngine;

public class MeleeAttack : MonoBehaviour
{
    [SerializeField] Transform attackPoint;
    [SerializeField, Min(0.1f)] float range = 1f;
    [SerializeField, Min(1)] int damage = 1;
    [SerializeField, Min(0.1f)] float cooldown = 0.5f;
    [SerializeField, Min(0f)] float windup = 0.06f;
    [SerializeField, Min(0.05f)] float sweepDuration = 0.18f;
    [SerializeField, Min(0f)] float inputBuffer = 0.12f;

    float nextAttackTime, hitTime, bufferedUntil = -1f;
    bool pending;
    Vector2 direction = Vector2.right;
    MeleeFeedback sweep;

    void Update()
    {
        if (Time.timeScale == 0f) return;
        if (Input.GetKeyDown(KeyCode.F)) bufferedUntil = Time.time + inputBuffer;
        if (!pending && bufferedUntil >= Time.time && Time.time >= nextAttackTime)
        {
            bufferedUntil = -1f;
            nextAttackTime = Time.time + Mathf.Max(cooldown, windup + sweepDuration);
            hitTime = Time.time + windup;
            pending = true;
            direction = AimDirection();
        }
        if (pending && Time.time >= hitTime)
        {
            pending = false;
            PerformSweep();
        }
    }

    Vector2 AimDirection()
    {
        Camera cam = Camera.main;
        if (cam)
        {
            Vector2 towardMouse = (Vector2)cam.ScreenToWorldPoint(Input.mousePosition) - (Vector2)transform.position;
            if (towardMouse.sqrMagnitude > 0.001f) return towardMouse.normalized;
        }
        if (attackPoint)
        {
            Vector2 towardPoint = attackPoint.position - transform.position;
            if (towardPoint.sqrMagnitude > 0.001f) return towardPoint.normalized;
        }
        return transform.right;
    }

    void PerformSweep()
    {
        float offset = attackPoint ? Vector2.Distance(transform.position, attackPoint.position) : 0.8f;
        Vector2 center = (Vector2)transform.position + direction * offset;
        if (sweep) Destroy(sweep.gameObject);
        sweep = MeleeFeedback.CreateSweep(transform, direction, offset + range * 0.65f, sweepDuration);
        var hitTargets = new HashSet<Health>();
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, range))
        {
            Health health = hit.GetComponentInParent<Health>();
            if (!health || !health.CompareTag("Enemy") || !hitTargets.Add(health)) continue;
            health.TakeDamage(damage);
            MeleeFeedback.CreateImpact(hit.ClosestPoint(center));
        }
    }

    void OnDisable()
    {
        pending = false;
        bufferedUntil = -1f;
        if (sweep) Destroy(sweep.gameObject);
    }

    void OnDrawGizmosSelected()
    {
        if (!attackPoint) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, range);
    }
}
