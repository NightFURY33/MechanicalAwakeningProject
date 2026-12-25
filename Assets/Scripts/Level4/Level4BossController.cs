
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class Level4BossController : MonoBehaviour
{
    public enum BattleState
    {
        Waiting,
        Warning,
        Attacking,
        Recovering,
        Defeated,
        Stopped,
        PhaseTransition,
        Pursuing,
        SlamWarning,
        Airborne
    }

    [Header("References")]
    [SerializeField] private Health playerHealth;
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private Level4WarningMarker circleWarning;
    [SerializeField] private Level4WarningMarker beamWarning;
    [SerializeField] private SpriteRenderer bossCore;

    [Header("Arena Settings")]
    [SerializeField] private Vector2 arenaCenter = Vector2.zero;
    [SerializeField] private Vector2 arenaSize = new Vector2(24f, 14f);

    [Header("Attack Settings")]
    [SerializeField] private int damage = 1;
    [SerializeField] private float blastRadius = 1.5f;
    [SerializeField] private float shockwaveRadius = 3f;
    [SerializeField] private float beamWidth = 2f;
    [SerializeField] private int chainCount = 3;
    [SerializeField] private float chainGap = 0.35f;
    [SerializeField] private float impactDuration = 0.15f;

    [Header("Phase 1")]
    [SerializeField] private float phase1Warning = 1.4f;
    [SerializeField] private float phase1Cooldown = 2f;

    [Header("Phase 2")]
    [Range(0.1f, 0.9f)]
    [SerializeField] private float phase2Threshold = 0.5f;
    [SerializeField] private float phase2Warning = 1f;
    [SerializeField] private float phase2Cooldown = 1.2f;

    [Header("Pursuit and leap slam")]
    [Min(.1f)] [SerializeField] float chaseSpeed = 2.8f;
    [Min(.1f)] [SerializeField] float overdriveSpeed = 4.2f;
    [Min(1f)] [SerializeField] float leapRange = 8f;
    [Min(.5f)] [SerializeField] float slamRadius = 2.45f;
    [Min(.5f)] [SerializeField] float jumpHeight = 3f;

    [Header("Visual Effects")]
    [SerializeField]
    private Color warningColor =
        new Color(1f, 0.1f, 0.1f, 0.35f);

    [SerializeField] private Color phase1CoreColor = Color.cyan;
    [SerializeField] private Color phase2CoreColor = Color.red;

    [Header("Optional Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip warningSound;
    [SerializeField] private AudioClip impactSound;
    [SerializeField] private AudioClip phaseChangeSound;

    public Health BossHealth { get; private set; }
    public bool IsPhaseTwo { get; private set; }

    public BattleState CurrentState { get; private set; }

    private bool battleRunning;
    private int attackIndex;
    private Vector3 baseScale;
    private Vector3 launchPoint;
    private Vector2 footprint;
    private SpriteRenderer shadow;
    private bool jumping;
    private Collider2D movementBody;
    private LayerMask moveBlockers;
    private Level4BattleFeedback feedback;

    private readonly List<Level4WarningMarker> activeMarkers =
        new List<Level4WarningMarker>();

    private void Awake()
    {
        BossHealth = GetComponent<Health>();
        movementBody = GetComponent<Collider2D>();
        baseScale = transform.localScale;
        if (movementBody) footprint = movementBody.bounds.size;
        moveBlockers = LayerMask.GetMask("Wall", "Player", "Enemy");
    }

    private void Start()
    {
        // 如果没有通过 Inspector 指定玩家，则自动寻找
        if (playerHealth == null)
        {
            GameObject player = GameObject.FindWithTag("Player");

            if (player != null)
                playerHealth = player.GetComponent<Health>();
        }

        // 如果没有手动设置 LayerMask，则使用公共 Player Layer
        if (playerLayer.value == 0)
            playerLayer = LayerMask.GetMask("Player");

        // 检查必需引用
        if (playerHealth == null ||
            circleWarning == null ||
            beamWarning == null ||
            playerLayer.value == 0)
        {
            Debug.LogError(
                "Boss setup incomplete. Check Player, Layer and Warning Prefabs.",
                this
            );

            enabled = false;
            return;
        }

        BossHealth.Died += OnBossDied;
        playerHealth.Died += OnPlayerDied;

        feedback = FindObjectOfType<Level4BattleFeedback>();
        battleRunning = true;
        IsPhaseTwo = false;
        attackIndex = 0;
        SetState(BattleState.Waiting);

        StartCoroutine(AttackLoop());
    }

    // A phase switch is handled only between attacks, so warnings never jump.
    private bool ShouldEnterPhaseTwo()
    {
        return !IsPhaseTwo && !BossHealth.IsDead &&
            (float)BossHealth.CurrentHealth / Mathf.Max(1, BossHealth.MaxHealth) <= phase2Threshold;
    }

    private IEnumerator EnterPhaseTwo()
    {
        IsPhaseTwo = true;
        attackIndex = 0;
        SetState(BattleState.PhaseTransition);
        PlaySound(phaseChangeSound);
        if (feedback != null) feedback.PhaseShift(transform.position);
        yield return new WaitForSeconds(1.15f);
        if (battleRunning) yield return PursueAndSlam();
    }

    // Follow live movement on the ground, then commit to a fixed landing zone.
    private IEnumerator PursueAndSlam()
    {
        if (!movementBody || !battleRunning) yield break;
        SetState(BattleState.Pursuing);
        float speed = IsPhaseTwo ? overdriveSpeed : chaseSpeed;
        float until = Time.time + (IsPhaseTwo ? 1.15f : 1.45f);
        while (Time.time < until && battleRunning)
        {
            if (Time.deltaTime <= 0f) { yield return null; continue; }
            Vector2 here = transform.position;
            Vector2 delta = (Vector2)playerHealth.transform.position - here;
            if (delta.magnitude <= 2.6f) break;
            Vector2 step = delta.normalized * (speed * Time.deltaTime);
            Vector2 next = here + step;
            if (!Level4Motion.CanMove(movementBody, next, moveBlockers))
            {
                // Slide along cover, or jump over it when the approach is blocked.
                next = here + new Vector2(step.x, 0);
                if (Mathf.Abs(step.x) < .001f || !Level4Motion.CanMove(movementBody, next, moveBlockers))
                {
                    next = here + new Vector2(0, step.y);
                    if (Mathf.Abs(step.y) < .001f || !Level4Motion.CanMove(movementBody, next, moveBlockers)) break;
                }
            }
            transform.position = next;
            yield return null;
        }
        if (!battleRunning || ShouldEnterPhaseTwo()) yield break;

        launchPoint = transform.position;
        Vector2 origin = launchPoint;
        Vector2 target = Vector2.MoveTowards(origin, playerHealth.transform.position, leapRange);
        Physics2D.SyncTransforms();
        if (!FindOpenSpot(target, LayerMask.GetMask("Wall"), out Vector2 center)) yield break;
        SetState(BattleState.SlamWarning);
        SpawnWarning(circleWarning, center, Vector2.one * (2f * slamRadius));
        PlaySound(warningSound);
        if (feedback) feedback.AttackWarning(warningSound == null);

        // Crouch, spring up and drop. The shadow stays on the ground plane.
        float windup = IsPhaseTwo ? .38f : .6f;
        jumping = true;
        for (float t = 0; t < windup; t += Time.deltaTime)
        {
            float crouch = t / windup;
            transform.localScale = Vector3.Scale(baseScale, new Vector3(1f + .13f*crouch, 1f - .22f*crouch, 1));
            yield return null;
        }
        movementBody.enabled = false;
        SetState(BattleState.Airborne);
        if (!shadow)
        {
            shadow = new GameObject("Guardian landing shadow").AddComponent<SpriteRenderer>();
            shadow.sprite = circleWarning.GetComponent<SpriteRenderer>().sprite;
            shadow.sortingLayerName = "Characters";
            shadow.sortingOrder = -1;
            shadow.color = new Color(0, 0, 0, .48f);
        }
        shadow.enabled = true;
        float duration = IsPhaseTwo ? .65f : .8f;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = elapsed / duration;
            float height = 4f * t * (1f - t);
            Vector2 ground = Vector2.Lerp(origin, center, Mathf.SmoothStep(0, 1, t));
            shadow.transform.position = ground;
            shadow.transform.localScale = new Vector3(2.3f, 1.1f, 1) *
                ((1f - .45f * height) / shadow.sprite.bounds.size.x);
            transform.position = ground + Vector2.up * (height * jumpHeight);
            transform.localScale = baseScale * (1f + height * .22f);
            yield return null;
        }

        // Damage only the announced circle, even if another body occupies the landing.
        Physics2D.SyncTransforms();
        Vector2 rest = FindOpenSpot(center, moveBlockers, out Vector2 open) ? open : origin;
        EndJump(rest);
        SetState(BattleState.Attacking);
        ShowImpactEffects();
        if (feedback) feedback.SlamImpact(center, slamRadius);
        if (ContainsPlayer(Physics2D.OverlapCircleAll(center, slamRadius, playerLayer))) DamagePlayer();
        if (!battleRunning) yield break;
        yield return new WaitForSeconds(impactDuration);
        ClearMarkers();
        SetState(BattleState.Recovering);
        yield return new WaitForSeconds(IsPhaseTwo ? .8f : 1.15f);
    }

    // Test the full 2.2-unit body. The arc may cross a car, but must finish on free ground.
    private bool FindOpenSpot(Vector2 target, LayerMask mask, out Vector2 spot)
    {
        Vector2 margin = (arenaSize - footprint) * .5f - Vector2.one * .3f;
        Vector2 start = Vector2.Max(arenaCenter - margin, Vector2.Min(arenaCenter + margin, target));
        for (int ring = 0; ring <= 6; ring++)
        {
            int count = ring == 0 ? 1 : 16;
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2f * Mathf.PI / count;
                spot = start + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (ring * .6f);
                Vector2 offset = spot - arenaCenter;
                if (Mathf.Abs(offset.x) > margin.x || Mathf.Abs(offset.y) > margin.y) continue;
                if (!Physics2D.OverlapBox(spot, footprint + Vector2.one * .03f, 0, mask)) return true;
            }
        }
        spot = default;
        return false;
    }

    private void EndJump(Vector2 point)
    {
        jumping = false;
        transform.position = point;
        transform.localScale = baseScale;
        if (shadow) shadow.enabled = false;
        movementBody.enabled = true;
        Physics2D.SyncTransforms();
    }

    private void SetState(BattleState state)
    {
        CurrentState = state;
        UpdateCoreColor();
    }

    private void UpdateCoreColor()
    {
        if (bossCore == null)
            return;

        if (CurrentState == BattleState.Recovering)
            bossCore.color = Color.white;
        else if (CurrentState == BattleState.Pursuing || CurrentState == BattleState.SlamWarning)
            bossCore.color = new Color(1f,.7f,.15f);
        else
            bossCore.color = IsPhaseTwo
                ? phase2CoreColor
                : phase1CoreColor;
    }

    // ==============================
    // Main Attack Loop
    // ==============================

    private IEnumerator AttackLoop()
    {
        yield return new WaitForSeconds(1.6f);
        if (battleRunning && !ShouldEnterPhaseTwo()) yield return PursueAndSlam();

        while (battleRunning &&
               playerHealth != null &&
               !playerHealth.IsDead &&
               !BossHealth.IsDead)
        {
            if (ShouldEnterPhaseTwo())
                yield return EnterPhaseTwo();
            if (!battleRunning) yield break;

            float warningTime = IsPhaseTwo
                ? phase2Warning
                : phase1Warning;

            int attackCount = IsPhaseTwo ? 4 : 3;

            switch ((attackIndex + (IsPhaseTwo ? 3 : 0)) % attackCount)
            {
                case 0:
                    yield return EnergyBlast(warningTime);
                    break;

                case 1:
                    yield return Shockwave(warningTime);
                    break;

                case 2:
                    yield return CrossBeam(warningTime);
                    break;

                case 3:
                    yield return ChainBlast(warningTime);
                    break;
            }

            if (!battleRunning)
                yield break;

            SetState(BattleState.Recovering);

            float cooldown = IsPhaseTwo
                ? phase2Cooldown
                : phase1Cooldown;

            yield return new WaitForSeconds(cooldown);

            attackIndex++;
            // A leap supplements the rotation. Never cancel a telegraphed attack.
            if (!ShouldEnterPhaseTwo() && (IsPhaseTwo || attackIndex % 2 == 0))
                yield return PursueAndSlam();
        }
    }

    // ==============================
    // Attack 1: Energy Blast
    // ==============================

    private IEnumerator EnergyBlast(float warningTime)
    {
        if (playerHealth == null || playerHealth.IsDead)
            yield break;

        // 保存位置，而不是一直跟踪玩家
        Vector2 targetPosition = playerHealth.transform.position;

        yield return CircleAttack(
            targetPosition,
            blastRadius,
            warningTime
        );
    }

    // ==============================
    // Attack 2: Shockwave
    // ==============================

    private IEnumerator Shockwave(float warningTime)
    {
        yield return CircleAttack(
            transform.position,
            shockwaveRadius,
            warningTime
        );
    }

    // Shared circular attack
    private IEnumerator CircleAttack(
        Vector2 center,
        float radius,
        float warningTime)
    {
        if (!battleRunning)
            yield break;

        SetState(BattleState.Warning);

        SpawnWarning(
            circleWarning,
            center,
            Vector2.one * radius * 2f
        );

        PlaySound(warningSound);
        if (feedback != null) feedback.AttackWarning(warningSound == null);

        yield return new WaitForSeconds(warningTime);

        if (!battleRunning)
            yield break;

        SetState(BattleState.Attacking);
        ShowImpactEffects();

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            center,
            radius,
            playerLayer
        );

        if (ContainsPlayer(hits))
            DamagePlayer();

        if (!battleRunning)
            yield break;

        yield return new WaitForSeconds(impactDuration);

        ClearMarkers();
    }

    // ==============================
    // Attack 3: Cross Beam
    // ==============================

    private IEnumerator CrossBeam(float warningTime)
    {
        SetState(BattleState.Warning);

        Vector2 horizontalCenter = new Vector2(
            arenaCenter.x,
            transform.position.y
        );

        Vector2 verticalCenter = new Vector2(
            transform.position.x,
            arenaCenter.y
        );

        Vector2 horizontalSize = new Vector2(
            arenaSize.x,
            beamWidth
        );

        Vector2 verticalSize = new Vector2(
            beamWidth,
            arenaSize.y
        );

        SpawnWarning(
            beamWarning,
            horizontalCenter,
            horizontalSize
        );

        SpawnWarning(
            beamWarning,
            verticalCenter,
            verticalSize
        );

        PlaySound(warningSound);
        if (feedback != null) feedback.AttackWarning(warningSound == null);

        yield return new WaitForSeconds(warningTime);

        if (!battleRunning)
            yield break;

        SetState(BattleState.Attacking);
        ShowImpactEffects();

        Collider2D[] horizontalHits = Physics2D.OverlapBoxAll(
            horizontalCenter,
            horizontalSize,
            0f,
            playerLayer
        );

        Collider2D[] verticalHits = Physics2D.OverlapBoxAll(
            verticalCenter,
            verticalSize,
            0f,
            playerLayer
        );

        // 即使玩家位于十字交叉处，也只造成一次伤害
        if (ContainsPlayer(horizontalHits) ||
            ContainsPlayer(verticalHits))
        {
            DamagePlayer();
        }

        if (!battleRunning)
            yield break;

        yield return new WaitForSeconds(impactDuration);

        ClearMarkers();
    }

    // ==============================
    // Attack 4: Chain Blast
    // ==============================

    private IEnumerator ChainBlast(float warningTime)
    {
        for (int i = 0; i < chainCount; i++)
        {
            if (!battleRunning ||
                playerHealth == null ||
                playerHealth.IsDead)
            {
                yield break;
            }

            Vector2 targetPosition =
                playerHealth.transform.position;

            yield return CircleAttack(
                targetPosition,
                blastRadius,
                warningTime
            );

            if (i < chainCount - 1 && battleRunning)
                yield return new WaitForSeconds(chainGap);
        }
    }

    // ==============================
    // Shared Helpers
    // ==============================

    private void SpawnWarning(
        Level4WarningMarker prefab,
        Vector2 position,
        Vector2 size)
    {
        Level4WarningMarker marker = Instantiate(prefab);

        marker.Initialize(
            position,
            size,
            0f,
            warningColor
        );

        activeMarkers.Add(marker);
    }

    private void ShowImpactEffects()
    {
        foreach (Level4WarningMarker marker in activeMarkers)
        {
            if (marker != null)
                marker.ShowImpact();
        }

        PlaySound(impactSound);
        if (feedback != null) feedback.Impact(impactSound == null);
    }

    private bool ContainsPlayer(Collider2D[] hits)
    {
        foreach (Collider2D hit in hits)
        {
            Health health = hit.GetComponentInParent<Health>();

            if (health != null && health == playerHealth)
                return true;
        }

        return false;
    }

    private void DamagePlayer()
    {
        if (battleRunning &&
            playerHealth != null &&
            !playerHealth.IsDead)
        {
            playerHealth.TakeDamage(damage);
        }
    }

    private void ClearMarkers()
    {
        foreach (Level4WarningMarker marker in activeMarkers)
        {
            if (marker != null)
            {
                marker.gameObject.SetActive(false);
                Destroy(marker.gameObject);
            }
        }

        activeMarkers.Clear();
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    // ==============================
    // Battle Outcomes
    // ==============================

    private void StopBattle()
    {
        battleRunning = false;

        StopAllCoroutines();
        if (jumping) EndJump(launchPoint);
        if (movementBody) transform.localScale = baseScale;
        if (shadow) Destroy(shadow.gameObject);
        ClearMarkers();

        if (CurrentState != BattleState.Defeated)
            SetState(BattleState.Stopped);

        if (audioSource != null)
            audioSource.Stop();
    }

    private void OnBossDied()
    {
        if (!battleRunning)
            return;

        SetState(BattleState.Defeated);

        StopBattle();

        if (feedback != null && feedback.isActiveAndEnabled)
            feedback.BossDefeated(transform.position);
        else if (GameScreens.Instance != null)
            GameScreens.Instance.ShowVictory();
        else
            Debug.LogWarning("GameScreens is missing.");
    }

    private void OnPlayerDied()
    {
        StopBattle();
    }

    private void OnDisable()
    {
        StopBattle();

        if (BossHealth != null)
            BossHealth.Died -= OnBossDied;

        if (playerHealth != null)
            playerHealth.Died -= OnPlayerDied;
    }
}

