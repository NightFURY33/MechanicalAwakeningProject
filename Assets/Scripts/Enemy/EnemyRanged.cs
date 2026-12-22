using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Health))]
public class EnemyRanged : MonoBehaviour
{
    enum State { Idle, Aim, Cooldown }

    public EnemyBullet bullet;
    public AimTelegraph aimLine;
    public LayerMask wallLayer;

    public float detectionRange = 9;
    public float keepDistance = 4;
    public float speed = 1.5f;
    public float aimTime = 0.9f;
    public float lockTime = 0.3f;
    public float cooldownTime = 1.4f;

    Rigidbody2D body;
    Transform player;
    State state = State.Idle;
    float timer;
    Vector2 aimDirection;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        body.velocity = Vector2.zero;

        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found == null)
            {
                StopAiming();
                return;
            }
            player = found.transform;
        }

        // the player object is turned off when it dies
        if (!player.gameObject.activeInHierarchy)
        {
            StopAiming();
            return;
        }

        timer -= Time.fixedDeltaTime;

        switch (state)
        {
            case State.Idle:
                KeepDistance();
                if (CanSeePlayer()) StartAiming();
                break;

            case State.Aim:
                Aim();
                break;

            case State.Cooldown:
                KeepDistance();
                if (timer <= 0) state = State.Idle;
                break;
        }
    }

    bool CanSeePlayer()
    {
        float distance = Vector2.Distance(transform.position, player.position);
        if (distance > detectionRange) return false;

        // if the line hits a wall, the player is behind cover
        return !Physics2D.Linecast(transform.position, player.position, wallLayer);
    }

    void KeepDistance()
    {
        Vector2 away = transform.position - player.position;
        if (away.magnitude < keepDistance) body.velocity = away.normalized * speed;
    }

    void StartAiming()
    {
        state = State.Aim;
        timer = aimTime;
    }

    void Aim()
    {
        bool locked = timer <= lockTime;

        // follow the player first, then lock so the player can dodge
        if (!locked)
        {
            if (!CanSeePlayer())
            {
                StopAiming();
                return;
            }
            aimDirection = (player.position - transform.position).normalized;
        }

        ShowAimLine(locked);
        if (timer <= 0) Shoot();
    }

    void ShowAimLine(bool locked)
    {
        Vector2 start = transform.position;
        Vector2 end = start + aimDirection * detectionRange;

        RaycastHit2D wall = Physics2D.Raycast(start, aimDirection, detectionRange, wallLayer);
        if (wall) end = wall.point;

        aimLine.Show(start, end, locked);
    }

    void Shoot()
    {
        float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        Instantiate(bullet, transform.position, Quaternion.Euler(0, 0, angle));

        aimLine.Hide();
        state = State.Cooldown;
        timer = cooldownTime;
    }

    void StopAiming()
    {
        aimLine.Hide();
        state = State.Idle;
    }
}
