using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Health))]
public class EnemyChase : MonoBehaviour
{
    public float detectionRange = 7, speed = 2, attackInterval = 1;
    public int damage = 1;
    Rigidbody2D body;
    Transform target;
    float nextAttack;

    void Awake() => body = GetComponent<Rigidbody2D>();

    void FixedUpdate()
    {
        if (!target) target = GameObject.FindWithTag("Player")?.transform;
        body.velocity = Vector2.zero;
        if (!target || !target.gameObject.activeInHierarchy) return;
        Vector2 offset = target.position - transform.position;
        if (offset.magnitude <= detectionRange) body.velocity = offset.normalized * speed;
    }

    void OnCollisionEnter2D(Collision2D collision) => Attack(collision);
    void OnCollisionStay2D(Collision2D collision) => Attack(collision);

    void Attack(Collision2D collision)
    {
        if (Time.time < nextAttack || !collision.gameObject.CompareTag("Player")) return;
        nextAttack = Time.time + attackInterval;
        collision.gameObject.GetComponent<Health>()?.TakeDamage(damage);
    }
}
