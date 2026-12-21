using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Bullet : MonoBehaviour
{
    [Min(1)] public int damage = 1;
    [Min(1)] public float speed = 16;
    bool hit;

    void Start()
    {
        GetComponent<Rigidbody2D>().velocity = transform.right * speed;
        Destroy(gameObject, 3f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hit || other.isTrigger || other.CompareTag("Player")) return;
        var target = other.GetComponentInParent<Health>();
        if (target && target.CompareTag("Player")) return;
        hit = true;
        if (target) target.TakeDamage(damage);
        Destroy(gameObject);
    }
}
