using UnityEngine;

public class Trap : MonoBehaviour
{
    public int damage = 1;
    public float freezeTime = 0.5f;
    public float cooldown = 2f;
    float nextHit;

    void OnTriggerEnter2D(Collider2D other) => Hit(other);
    void OnTriggerStay2D(Collider2D other) => Hit(other);

    void Hit(Collider2D other)
    {
        // cooldown stops the trap from hurting the player every frame
        if (Time.time < nextHit || !other.CompareTag("Player")) return;
        nextHit = Time.time + cooldown;

        other.GetComponent<PlayerMovement>().Freeze(freezeTime);
        other.GetComponent<Health>().TakeDamage(damage);
    }
}
