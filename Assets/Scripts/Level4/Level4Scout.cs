using System;
using UnityEngine;

[RequireComponent(typeof(Health), typeof(Collider2D))]
public class Level4Scout : MonoBehaviour
{
    [Min(0.5f)] public float detectionRadius = 5f;
    [Min(0.1f)] public float scanDuration = 2.5f;
    [SerializeField] private SpriteRenderer scannerLight;
    [SerializeField] private SpriteRenderer detectionArea;
    [Header("Scout patrol - offsets from ScoutSpawn")]
    [SerializeField] private bool patrolEnabled = true;
    [SerializeField] private Vector2[] patrolOffsets = { new Vector2(-4,0), new Vector2(-4,-4),
        new Vector2(4,-4), new Vector2(4,0), Vector2.zero };
    [Min(.1f)] [SerializeField] private float patrolSpeed = 1.65f;
    [Min(0f)] [SerializeField] private float waypointPause = .35f;
    public Health ScoutHealth { get; private set; }
    public bool IsDetecting { get; private set; }
    public float ScanProgress { get; private set; }
    public event Action<Level4Scout> SignalSent;
    private Health player;
    private LayerMask walls;
    private float scanTime;
    private bool sent;
    private Collider2D body;
    private Vector2 patrolOrigin;
    private int waypointIndex;
    private float pauseRemaining, blockedTime;
    private LayerMask moveBlockers;
    private Level4BattleFeedback feedback;

    private void Awake()
    {
        ScoutHealth = GetComponent<Health>();
        body = GetComponent<Collider2D>();
    }

    public void Initialize(Health target, LayerMask wallMask, Level4BattleFeedback battleFeedback = null)
    {
        player = target;
        walls = wallMask;
        feedback = battleFeedback;
        patrolOrigin = transform.position;
        waypointIndex = 0;
        moveBlockers = wallMask.value | LayerMask.GetMask("Player", "Enemy");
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
        bool wasDetecting = IsDetecting;
        IsDetecting = Vector2.Distance(from, to) <= detectionRadius &&
                      Physics2D.Linecast(from, to, walls).collider == null;
        if (IsDetecting && !wasDetecting && feedback != null) feedback.ScanStarted();
        scanTime = IsDetecting ? scanTime + Time.deltaTime : 0f;
        if (!IsDetecting) Patrol();
        ScanProgress = Mathf.Clamp01(scanTime / Mathf.Max(0.1f, scanDuration));
        Color signalColor = Color.Lerp(new Color(1f, .85f, .2f), new Color(1f, .2f, .1f), ScanProgress);
        if (scannerLight != null) scannerLight.color = signalColor;
        if (detectionArea != null) detectionArea.color = new Color(signalColor.r, signalColor.g, signalColor.b, .15f);
        if (ScanProgress < 1f) return;
        sent = true;
        SignalSent?.Invoke(this);
    }

    private void Patrol()
    {
        if (!patrolEnabled || body == null || patrolOffsets == null || patrolOffsets.Length == 0) return;
        if (pauseRemaining > 0f) { pauseRemaining -= Time.deltaTime; return; }
        Vector2 goal = patrolOrigin + patrolOffsets[waypointIndex];
        Vector2 next = Vector2.MoveTowards(transform.position, goal, Mathf.Max(.1f, patrolSpeed) * Time.deltaTime);
        if (!Level4Motion.CanMove(body, next, moveBlockers))
        {
            blockedTime += Time.deltaTime;
            // Skip a blocked waypoint rather than clipping through newly added scenery.
            if (blockedTime >= .9f) AdvanceWaypoint();
            return;
        }
        blockedTime = 0f;
        transform.position = new Vector3(next.x, next.y, transform.position.z);
        Physics2D.SyncTransforms();
        if (Vector2.Distance(next, goal) <= .035f) AdvanceWaypoint();
    }

    private void AdvanceWaypoint()
    {
        waypointIndex = (waypointIndex + 1) % patrolOffsets.Length;
        pauseRemaining = Mathf.Max(0f, waypointPause);
        blockedTime = 0f;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}

