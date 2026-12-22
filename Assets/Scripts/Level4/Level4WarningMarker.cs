
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class Level4WarningMarker : MonoBehaviour
{
    [Header("Visual Settings")]
    [SerializeField] private float pulseSpeed = 4f;

    private SpriteRenderer visual;
    private Color warningColor;
    private float elapsed;
    private bool isImpact;

    private void Awake()
    {
        visual = GetComponent<SpriteRenderer>();
    }

    public void Initialize(
        Vector2 position,
        Vector2 size,
        float angle,
        Color color)
    {
        transform.position = new Vector3(
            position.x,
            position.y,
            0f
        );

        transform.rotation = Quaternion.Euler(
            0f, 0f, angle
        );

        // 将实际显示尺寸和攻击检测范围保持一致
        Vector2 spriteSize = visual.sprite != null
            ? (Vector2)visual.sprite.bounds.size
            : Vector2.one;

        transform.localScale = new Vector3(
            size.x / Mathf.Max(spriteSize.x, 0.001f),
            size.y / Mathf.Max(spriteSize.y, 0.001f),
            1f
        );

        warningColor = color;
        visual.color = color;

        elapsed = 0f;
        isImpact = false;
    }

    private void Update()
    {
        if (isImpact)
            return;

        elapsed += Time.deltaTime;

        float pulse = Mathf.PingPong(
            elapsed * pulseSpeed, 1f
        );

        Color color = warningColor;

        color.a = warningColor.a *
                  Mathf.Lerp(0.55f, 1f, pulse);

        visual.color = color;
    }

    public void ShowImpact()
    {
        isImpact = true;

        Color color = warningColor;
        color.a = 0.85f;

        visual.color = color;
    }
}
