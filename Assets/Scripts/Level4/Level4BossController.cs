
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
        Repositioning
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

    [Header("Phase 2 Mobility - relative to initial boss position")]
    [SerializeField] private bool enablePhase2Movement = true;
    [SerializeField] private Vector2[] plazaOffsets = { Vector2.zero, new Vector2(-3f, 0f), new Vector2(3f, 0f) };
    [Min(.1f)] [SerializeField] private float moveSpeed = 3.2f;
    [Min(.1f)] [SerializeField] private float moveWarning = .65f;
    [Min(1)] [SerializeField] private int attacksPerMove = 2;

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
    private int phaseTwoAttacks;
    private Vector2 home;
    private Collider2D movementBody;
    private LayerMask moveBlockers;
    private Level4BattleFeedback feedback;

    private readonly List<Level4WarningMarker> activeMarkers =
        new List<Level4WarningMarker>();

    private void Awake()
    {
        BossHealth = GetComponent<Health>();
        movementBody = GetComponent<Collider2D>();
        home = transform.position;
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
        phaseTwoAttacks = 0;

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
        phaseTwoAttacks = 0;
        SetState(BattleState.PhaseTransition);
        PlaySound(phaseChangeSound);
        if (feedback != null) feedback.PhaseShift(transform.position);
        yield return new WaitForSeconds(1.15f);
        if (battleRunning && enablePhase2Movement) yield return Reposition();
    }

    private IEnumerator Reposition()
    {
        if (movementBody == null || plazaOffsets == null || plazaOffsets.Length < 2) yield break;
        Vector2 start = transform.position;
        var candidates = new List<Vector2>();
        foreach (Vector2 offset in plazaOffsets)
        {
            Vector2 candidate = home + offset;
            if (Vector2.Distance(start, candidate) > .5f &&
                Level4Motion.CanMove(movementBody, candidate, moveBlockers))
                candidates.Add(candidate);
        }
        // Never force a move through a wall or an occupied plaza.
        if (candidates.Count == 0) yield break;
        Vector2 destination = candidates[Random.Range(0, candidates.Count)];
        SetState(BattleState.Repositioning);
        Level4WarningMarker destinationMarker = Instantiate(circleWarning);
        float diameter = Mathf.Max(movementBody.bounds.size.x, movementBody.bounds.size.y) + .35f;
        destinationMarker.Initialize(destination, Vector2.one * diameter, 0f, new Color(1f,.68f,.12f,.42f));
        activeMarkers.Add(destinationMarker);
        if (feedback != null) feedback.MovementCue(destination, diameter * .5f);
        yield return new WaitForSeconds(Mathf.Max(.1f, moveWarning));
        // The marker is an information cue, not a damaging attack.
        ClearMarkers();
        while (battleRunning && Vector2.Distance(transform.position, destination) > .025f)
        {
            if (Time.deltaTime <= 0f) { yield return null; continue; }
            Vector2 next = Vector2.MoveTowards(transform.position, destination, Mathf.Max(.1f, moveSpeed) * Time.deltaTime);
            if (!Level4Motion.CanMove(movementBody, next, moveBlockers)) break;
            transform.position = new Vector3(next.x, next.y, transform.position.z);
            Physics2D.SyncTransforms();
            yield return null;
        }
        if (battleRunning)
        {
            SetState(BattleState.Recovering);
            yield return new WaitForSeconds(.35f);
        }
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
        else if (CurrentState == BattleState.Repositioning)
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
        yield return new WaitForSeconds(2f);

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
            if (IsPhaseTwo)
            {
                phaseTwoAttacks++;
                if (enablePhase2Movement && phaseTwoAttacks >= Mathf.Max(1, attacksPerMove))
                {
                    phaseTwoAttacks = 0;
                    yield return Reposition();
                }
            }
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

