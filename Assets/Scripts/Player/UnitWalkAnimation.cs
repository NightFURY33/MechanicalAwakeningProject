using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public class UnitWalkAnimation : MonoBehaviour
{
    [SerializeField] private Sprite[] walkFrames;
    [SerializeField, Min(1)] private float framesPerSecond = 10f;
    [SerializeField] private Transform aim;

    private Rigidbody2D body;
    private SpriteRenderer visual;
    private Sprite idle;
    private float elapsed;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        visual = GetComponent<SpriteRenderer>();
        idle = visual.sprite;
    }

    private void LateUpdate()
    {
        if (Time.deltaTime == 0f) return;

        Vector2 velocity = body.velocity;
        float facing = aim ? aim.right.x : velocity.x;
        if (Mathf.Abs(facing) > 0.01f)
            visual.flipX = facing < 0f;

        if (velocity.sqrMagnitude < 0.001f || walkFrames.Length == 0)
        {
            visual.sprite = idle;
            elapsed = 0f;
            return;
        }

        int frame = Mathf.FloorToInt(elapsed * framesPerSecond) % walkFrames.Length;
        visual.sprite = walkFrames[frame];
        elapsed += Time.deltaTime;
    }
}
