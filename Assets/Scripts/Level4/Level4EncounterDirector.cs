using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Level4EncounterDirector : MonoBehaviour
{
    public enum LevelStage { Clearing, Scouting, SignalReceived, BossFight, Finished }
    [Header("Scene references")]
    public Health playerHealth;
    public GameObject bossObject, bossCanvas;
    public TMP_Text objectiveText;
    public Health chaserPrefab, fastEnemyPrefab;
    public EnemyRanged rangedPrefab;
    public Transform[] enemySpawnPoints;
    public Level4Scout scoutPrefab;
    public Transform scoutSpawnPoint;
    public LayerMask wallLayer;
    [Header("Clearing")]
    [Min(1)] public int requiredKills = 10;
    [Min(0)] public int initialEnemies = 3;
    [Min(1)] public int clearingMaxEnemies = 4;
    [Min(.2f)] public float clearingSpawnInterval = 3.5f;
    [Header("Scouting")]
    [Min(.2f)] public float scoutRespawnDelay = 4f;
    [Min(0)] public int scoutingMaxEnemies = 2;
    [Header("Boss reinforcements")]
    [Min(1)] public int bossPhase1MaxEnemies = 3, bossPhase2MaxEnemies = 4;
    [Min(.2f)] public float bossPhase1SpawnInterval = 5f, bossPhase2SpawnInterval = 3.5f;
    [Header("Spawn safety")]
    [Min(1f)] public float minSpawnDistance = 4.5f;
    [Min(5f)] public float maxSpawnDistance = 14f;
    [Min(.1f)] public float spawnClearance = .75f;

    [Header("Combat feedback")]
    public bool enableCameraShake = true;
    [Range(0f,.25f)] public float shakeScale = .12f;
    [InspectorName("Enable Library Audio")] public bool enableGeneratedAudio = true;
    [Range(0f,1f)] public float cueVolume = .42f;
    [Min(.2f)] public float enemyArrivalWarning = .7f;
    [Min(.2f)] public float signalToBossDelay = 1.25f;

    public LevelStage CurrentStage { get; private set; }
    public int KillCount { get; private set; }
    private Health bossHealth;
    private Level4BossController bossController;
    private Level4Scout scout;
    private EnemyRanged gunner;
    private bool gunnerReserved;
    private float nextGunner;
    private readonly Dictionary<Health, Action> enemies = new Dictionary<Health, Action>();
    private float nextSpawn, nextScout;
    private int spawnMask;
    private bool initialized;
    private Level4BattleFeedback feedback;
    private float bossArrivalTime;
    private readonly HashSet<Transform> reservedSpawns = new HashSet<Transform>();

    private void Start()
    {
        if (playerHealth == null || bossObject == null || bossCanvas == null ||
            objectiveText == null || chaserPrefab == null || fastEnemyPrefab == null || rangedPrefab == null ||
            enemySpawnPoints == null || enemySpawnPoints.Length == 0 ||
            scoutPrefab == null || scoutSpawnPoint == null || wallLayer.value == 0 ||
            bossObject.activeSelf || bossCanvas.activeSelf)
        {
            Debug.LogError("Level4 setup incomplete. Boss and BossCanvas must start inactive.", this);
            enabled = false;
            return;
        }
        bossHealth = bossObject.GetComponent<Health>();
        bossController = bossObject.GetComponent<Level4BossController>();
        if (bossHealth == null || bossController == null)
        {
            Debug.LogError("Level4 boss requires Health and Level4BossController.", this);
            enabled = false;
            return;
        }
        spawnMask = wallLayer.value | LayerMask.GetMask("Player", "Enemy");
        playerHealth.Died += EndEncounter;
        bossHealth.Died += EndEncounter;
        CurrentStage = LevelStage.Clearing;
        feedback = GetComponent<Level4BattleFeedback>();
        if (feedback == null) feedback = gameObject.AddComponent<Level4BattleFeedback>();
        feedback.enableCameraShake = enableCameraShake;
        feedback.shakeScale = shakeScale;
        feedback.enableGeneratedAudio = enableGeneratedAudio;
        feedback.cueVolume = cueVolume;
        feedback.Initialize(playerHealth);
        initialized = true;
        Physics2D.SyncTransforms();
        for (int i = 0; i < Mathf.Min(initialEnemies, clearingMaxEnemies); i++)
            TrySpawnEnemy();
        nextSpawn = Time.time + clearingSpawnInterval;
        RefreshObjective();
    }

    private void Update()
    {
        if (!initialized || CurrentStage == LevelStage.Finished || Time.timeScale == 0f) return;
        if (playerHealth == null || playerHealth.IsDead) { EndEncounter(); return; }
        PruneDestroyedEnemies();
        if (CurrentStage == LevelStage.Scouting && scout == null && Time.time >= nextScout)
            TrySpawnScout();
        if (CurrentStage == LevelStage.SignalReceived)
        {
            // Do not materialize a boss on top of the player.
            if (Time.time >= bossArrivalTime &&
                Vector2.Distance(playerHealth.transform.position, bossObject.transform.position) > 2.2f)
                ActivateBoss();
        }
        if (CurrentStage != LevelStage.SignalReceived && Time.time >= nextSpawn)
        {
            int cap = clearingMaxEnemies;
            float interval = clearingSpawnInterval;
            if (CurrentStage == LevelStage.Scouting) cap = scoutingMaxEnemies;
            if (CurrentStage == LevelStage.BossFight)
            {
                bool phaseTwo = bossController.IsPhaseTwo;
                cap = phaseTwo ? bossPhase2MaxEnemies : bossPhase1MaxEnemies;
                interval = phaseTwo ? bossPhase2SpawnInterval : bossPhase1SpawnInterval;
            }
            if (enemies.Count + reservedSpawns.Count < cap) TrySpawnEnemy();
            nextSpawn = Time.time + Mathf.Max(.2f, interval);
        }
        RefreshObjective();
    }

    private void TrySpawnEnemy()
    {
        Vector2 playerPosition = playerHealth.transform.position;
        var clear = new List<Transform>();
        var visible = new List<Transform>();
        var firingPositions = new List<Transform>();
        var fallback = new List<Transform>();
        Physics2D.SyncTransforms();
        foreach (Transform point in enemySpawnPoints)
        {
            if (point == null || reservedSpawns.Contains(point) ||
                Physics2D.OverlapCircle(point.position, spawnClearance, spawnMask) != null) continue;
            Vector2 p = point.position;
            float distance = Vector2.Distance(p, playerPosition);
            if (distance < minSpawnDistance) continue;
            fallback.Add(point);
            if (distance > maxSpawnDistance) continue;
            clear.Add(point);
            if (Physics2D.Linecast(playerPosition, p, wallLayer).collider != null) continue;
            visible.Add(point);
            // Level 3 gunners only back away. They must spawn with a clear shot.
            if (distance <= rangedPrefab.detectionRange) firingPositions.Add(point);
        }
        // Prefer a clear route: shared EnemyChase has no pathfinding.
        var candidates = visible.Count > 0 ? visible : (clear.Count > 0 ? clear : fallback);
        if (candidates.Count == 0) return;
        bool ranged = CurrentStage != LevelStage.Scouting && !gunner && !gunnerReserved &&
                      Time.time >= nextGunner && firingPositions.Count > 0;
        if (ranged)
        {
            candidates = firingPositions;
            gunnerReserved = true;
        }
        Transform selected = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        reservedSpawns.Add(selected);
        float wait = Mathf.Max(.2f, enemyArrivalWarning);
        if (feedback != null) feedback.SpawnWarning(selected.position, wait);
        StartCoroutine(SpawnAfterWarning(selected, wait, ranged));
    }

    private int ActiveEnemyCap()
    {
        switch (CurrentStage)
        {
            case LevelStage.Clearing: return clearingMaxEnemies;
            case LevelStage.Scouting: return scoutingMaxEnemies;
            case LevelStage.BossFight: return bossController.IsPhaseTwo ? bossPhase2MaxEnemies : bossPhase1MaxEnemies;
            default: return 0;
        }
    }

    private IEnumerator SpawnAfterWarning(Transform point, float wait, bool ranged)
    {
        yield return new WaitForSeconds(wait);
        reservedSpawns.Remove(point);
        if (ranged) gunnerReserved = false;
        if (point == null || playerHealth == null || playerHealth.IsDead || enemies.Count >= ActiveEnemyCap()) yield break;
        Vector3 location = point.position;
        Vector2 playerPosition = playerHealth.transform.position;
        Physics2D.SyncTransforms();
        // Cancel if the area became unsafe while the warning was displayed.
        if (Vector2.Distance(location, playerPosition) < minSpawnDistance ||
            Physics2D.OverlapCircle(location, spawnClearance, spawnMask) != null)
            yield break;
        float fastChance = CurrentStage == LevelStage.BossFight ?
            (bossController.IsPhaseTwo ? .35f : .15f) : 0f;
        Health enemy;
        if (ranged && CurrentStage != LevelStage.Scouting &&
            Vector2.Distance(location, playerPosition) <= rangedPrefab.detectionRange &&
            !Physics2D.Linecast(location, playerPosition, wallLayer))
        {
            gunner = Instantiate(rangedPrefab, location, Quaternion.identity);
            enemy = gunner.GetComponent<Health>();
        }
        else
        {
            enemy = Instantiate(UnityEngine.Random.value < fastChance ? fastEnemyPrefab : chaserPrefab,
                                location, Quaternion.identity);
        }
        EnemyChase chase = enemy.GetComponent<EnemyChase>();
        if (chase != null) chase.detectionRange = Mathf.Max(chase.detectionRange, maxSpawnDistance + 2f,
            Vector2.Distance(location, playerPosition) + 2f);
        Action handler = () => OnEnemyDied(enemy);
        enemies.Add(enemy, handler);
        enemy.Died += handler;
    }

    private void OnEnemyDied(Health enemy)
    {
        if (!enemies.TryGetValue(enemy, out Action handler)) return;
        enemy.Died -= handler;
        enemies.Remove(enemy);
        if (gunner && enemy.gameObject == gunner.gameObject)
        {
            gunner = null;
            nextGunner = Time.time + 6f;
        }
        if (CurrentStage != LevelStage.Clearing) return;
        KillCount++;
        if (KillCount >= requiredKills)
        {
            CurrentStage = LevelStage.Scouting;
            nextScout = Time.time;
        }
        RefreshObjective();
    }

    private void TrySpawnScout()
    {
        Physics2D.SyncTransforms();
        if (Physics2D.OverlapCircle(scoutSpawnPoint.position, .6f, spawnMask) != null)
        {
            nextScout = Time.time + .5f;
            return;
        }
        scout = Instantiate(scoutPrefab, scoutSpawnPoint.position, Quaternion.identity);
        scout.Initialize(playerHealth, wallLayer, feedback);
        scout.SignalSent += OnSignal;
        scout.ScoutHealth.Died += OnScoutDied;
    }

    private void OnScoutDied()
    {
        if (CurrentStage != LevelStage.Scouting) return;
        RemoveScout(false); // Health itself destroys a defeated scout.
        nextScout = Time.time + scoutRespawnDelay;
        RefreshObjective();
    }

    private void OnSignal(Level4Scout sender)
    {
        if (CurrentStage != LevelStage.Scouting || sender != scout || sender.ScoutHealth.IsDead) return;
        CurrentStage = LevelStage.SignalReceived;
        bossArrivalTime = Time.time + Mathf.Max(.2f, signalToBossDelay);
        if (feedback != null) feedback.SignalTransmitted(sender.transform.position);
        RemoveScout(true);
        RefreshObjective();
    }

    private void ActivateBoss()
    {
        CurrentStage = LevelStage.BossFight;
        bossObject.SetActive(true);
        bossCanvas.SetActive(true);
        if (feedback != null) feedback.GuardianArrival(bossObject.transform.position);
        nextSpawn = Time.time + bossPhase1SpawnInterval;
    }

    private void RemoveScout(bool destroy)
    {
        if (scout == null) return;
        Level4Scout old = scout;
        old.SignalSent -= OnSignal;
        if (old.ScoutHealth != null) old.ScoutHealth.Died -= OnScoutDied;
        scout = null;
        if (destroy)
        {
            old.gameObject.SetActive(false);
            Destroy(old.gameObject);
        }
    }

    private void PruneDestroyedEnemies()
    {
        var dead = new List<Health>();
        foreach (var pair in enemies) if (pair.Key == null) dead.Add(pair.Key);
        foreach (Health enemy in dead) enemies.Remove(enemy);
    }

    private void EndEncounter()
    {
        if (CurrentStage == LevelStage.Finished) return;
        CurrentStage = LevelStage.Finished;
        StopAllCoroutines();
        reservedSpawns.Clear();
        // The victory effect lasts 0.95 s. A final step must not turn a win into a loss.
        foreach (Trap trap in FindObjectsOfType<Trap>())
        {
            if (trap.gameObject.scene == gameObject.scene && trap.TryGetComponent(out Collider2D trigger))
                trigger.enabled = false;
        }
        // Stop incoming gunfire during the delayed victory sequence.
        foreach (var bullet in FindObjectsOfType<EnemyBullet>())
        {
            bullet.gameObject.SetActive(false);
            Destroy(bullet.gameObject);
        }
        RemoveScout(true);
        foreach (var pair in enemies)
        {
            if (pair.Key == null) continue;
            pair.Key.Died -= pair.Value;
            pair.Key.gameObject.SetActive(false);
            Destroy(pair.Key.gameObject);
        }
        enemies.Clear();
        if (objectiveText != null) objectiveText.text = "";
        // Shared Health and existing BossController own the game-over/victory UI.
    }

    private void RefreshObjective()
    {
        if (objectiveText == null) return;
        switch (CurrentStage)
        {
            case LevelStage.Clearing:
                objectiveText.text = $"CLEAR THE DISTRICT  |  {KillCount}/{requiredKills}\nExplore and eliminate enemy units.";
                break;
            case LevelStage.Scouting:
                if (scout == null)
                    objectiveText.text = "SCOUT INCOMING\nInvestigate the central avenue (north).";
                else if (scout.IsDetecting)
                    objectiveText.text = $"SIGNAL TRANSMISSION  |  {Mathf.RoundToInt(scout.ScanProgress * 100)}%\nStay in range. DO NOT SHOOT.";
                else
                    objectiveText.text = $"LOCATE THE PATROLLING SCOUT  |  {Vector2.Distance(playerHealth.transform.position, scout.transform.position):0.0} m {DirectionToScout()}\nEnter its yellow zone. Do not destroy it.";
                break;
            case LevelStage.SignalReceived:
                objectiveText.text = "SIGNAL RECEIVED\nGuardian inbound. Clear the northern plaza.";
                break;
            case LevelStage.BossFight:
                if (bossController.CurrentState == Level4BossController.BattleState.Pursuing)
                    objectiveText.text = "GUARDIAN IN PURSUIT\nKeep moving. Watch for the landing zone.";
                else if (bossController.CurrentState == Level4BossController.BattleState.SlamWarning ||
                         bossController.CurrentState == Level4BossController.BattleState.Airborne)
                    objectiveText.text = "LEAP SLAM  |  DODGE\nGet outside the red circle before impact!";
                else if (bossController.CurrentState == Level4BossController.BattleState.PhaseTransition)
                    objectiveText.text = "OVERDRIVE ACTIVATING\nFaster pursuit and consecutive blasts.";
                else if (bossController.CurrentState == Level4BossController.BattleState.Recovering)
                    objectiveText.text = "CORE OVERHEATED\nUse the recovery window. Watch for reinforcements.";
                else
                    objectiveText.text = bossController.IsPhaseTwo ?
                        "OVERDRIVE  |  REINFORCEMENTS ACCELERATED\nDefeat the mechanical guardian." :
                        "DEFEAT THE MECHANICAL GUARDIAN\nHostile reinforcements incoming.";
                break;
        }
    }

    private string DirectionToScout()
    {
        Vector2 offset = scout.transform.position - playerHealth.transform.position;
        if (Mathf.Abs(offset.x) > Mathf.Abs(offset.y)) return offset.x >= 0 ? "E" : "W";
        return offset.y >= 0 ? "N" : "S";
    }

    private void OnDestroy()
    {
        if (playerHealth != null) playerHealth.Died -= EndEncounter;
        if (bossHealth != null) bossHealth.Died -= EndEncounter;
        RemoveScout(false);
        foreach (var pair in enemies) if (pair.Key != null) pair.Key.Died -= pair.Value;
    }
}


