using UnityEngine;

// The laser line shown before a ranged enemy shoots.
public class AimTelegraph : MonoBehaviour
{
    public float lineWidth = 0.05f;
    public Color aimColor = new Color(1f, 0.2f, 0.2f, 0.4f);
    public Color lockColor = new Color(1f, 0.9f, 0.2f, 0.9f);
    SpriteRenderer line;

    void Awake()
    {
        line = GetComponent<SpriteRenderer>();
        Hide();
    }

    public void Show(Vector2 from, Vector2 to, bool locked)
    {
        Vector2 offset = to - from;
        float parentScale = transform.parent.lossyScale.x;

        transform.position = (from + to) / 2;
        transform.right = offset.normalized;
        transform.localScale = new Vector3(offset.magnitude, lineWidth, 1) / parentScale;

        line.color = locked ? lockColor : aimColor;
        line.enabled = true;
    }

    public void Hide()
    {
        line.enabled = false;
    }
}
