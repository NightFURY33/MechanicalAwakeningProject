using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Health))]
public class PlayerMovement : MonoBehaviour
{
    [Min(0)] public float speed = 5;
    Rigidbody2D body;
    Health health;
    float frozenUntil;
    Vector2 input;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
    }

    void Update()
    {
        input = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")), 1);
    }

    void FixedUpdate()
    {
        body.velocity = health.IsDead || Time.time < frozenUntil ? Vector2.zero : input * speed;
    }

    public void Freeze(float seconds)
    {
        frozenUntil = Mathf.Max(frozenUntil, Time.time + seconds);
        body.velocity = Vector2.zero;
    }
}
