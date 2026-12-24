using UnityEngine;

// Opens once when the player approaches. The solid collider blocks the doorway until it opens.
public class SlidingDoor : MonoBehaviour
{
    [SerializeField] Transform leftPanel;
    [SerializeField] Transform rightPanel;
    [SerializeField] BoxCollider2D blockingCollider;
    [SerializeField, Min(0.05f)] float openSeconds = 0.7f;

    Vector3 leftPosition, rightPosition, leftScale, rightScale;
    float progress;
    bool opening;

    void Awake()
    {
        if (!leftPanel || !rightPanel || !blockingCollider) return;
        leftPosition = leftPanel.localPosition;
        rightPosition = rightPanel.localPosition;
        leftScale = leftPanel.localScale;
        rightScale = rightPanel.localScale;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") ||
            (other.attachedRigidbody && other.attachedRigidbody.CompareTag("Player"))) Open();
    }

    public void Open()
    {
        if (leftPanel && rightPanel && blockingCollider) opening = true;
    }

    void Update()
    {
        if (!opening || progress >= 1f) return;
        progress = Mathf.MoveTowards(progress, 1f, Time.deltaTime / Mathf.Max(openSeconds, 0.05f));
        float t = Mathf.SmoothStep(0f, 1f, progress);
        // Panels slide toward the frame as they retract.
        leftPanel.localPosition = leftPosition + Vector3.left * Mathf.Abs(leftPosition.x) * t;
        rightPanel.localPosition = rightPosition + Vector3.right * Mathf.Abs(rightPosition.x) * t;
        leftPanel.localScale = Vector3.Scale(leftScale, new Vector3(Mathf.Max(0.001f, 1f - t), 1f, 1f));
        rightPanel.localScale = Vector3.Scale(rightScale, new Vector3(Mathf.Max(0.001f, 1f - t), 1f, 1f));
        if (t >= 0.95f) blockingCollider.enabled = false;
        if (progress >= 1f)
        {
            leftPanel.gameObject.SetActive(false);
            rightPanel.gameObject.SetActive(false);
        }
    }
}
