using System;
using UnityEngine;

[RequireComponent(typeof(Health), typeof(Collider2D))]
public class Level4Scout : MonoBehaviour
{
    [Min(0.5f)] public float detectionRadius = 5f;
    [Min(0.1f)] public float scanDuration = 2.5f;
    [SerializeField] private SpriteRenderer scannerLight;
    [SerializeField] private SpriteRenderer detectionArea;
    public Health ScoutHealth { get; private set; }
    public bool IsDetecting { get; private set; }
    public float ScanProgress { get; private set; }
    public event Action<Level4Scout> SignalSent;
    private Health player;
    private LayerMask walls;
    private float scanTime;
    private bool sent;

    private void Awake()
    {
        ScoutHealth = GetComponent<Health>();
    }

    public void Initialize(Health target, LayerMask wallMask)
    {
        player = target;
        walls = wallMask;
        if (detectionArea != null && detectionArea.sprite != null)
        {
            // Sprite diameter in world units, relative to its unscaled parent.
            Vector3 parentScale = detectionArea.transform.parent.lossyScale;
            Vector2 spriteSize = detectionArea.sprite.bounds.size;
            detectionArea.transform.localScale = new Vector3(
                2f * detectionRadius / Mathf.Max(0.001f, spriteSize.x * Mathf.Abs(parentScale.x)),
                2f * detectionRadius / Mathf.Max(0.001f, spriteSize.y * Mathf.Abs(parentScale.y)), 1f);
        }
    }

    private void Update()
    {
        if (sent || ScoutHealth.IsDead || player == null || player.IsDead || Time.timeScale == 0f) return;
        Vector2 from = transform.position, to = player.transform.position;
        IsDetecting = Vector2.Distance(from, to) <= detectionRadius &&
                      Physics2D.Linecast(from, to, walls).collider == null;
        scanTime = IsDetecting ? scanTime + Time.deltaTime : 0f;
        ScanProgress = Mathf.Clamp01(scanTime / Mathf.Max(0.1f, scanDuration));
        Color signalColor = Color.Lerp(new Color(1f, .85f, .2f), new Color(1f, .2f, .1f), ScanProgress);
        if (scannerLight != null) scannerLight.color = signalColor;
        if (detectionArea != null) detectionArea.color = new Color(signalColor.r, signalColor.g, signalColor.b, .15f);
        if (ScanProgress < 1f) return;
        sent = true;
        SignalSent?.Invoke(this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}
