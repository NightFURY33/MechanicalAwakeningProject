using System;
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

    public LevelStage CurrentStage { get; private set; }
    public int KillCount { get; private set; }
    private Health bossHealth;
    private Level4BossController bossController;
    private Level4Scout scout;
    private readonly Dictionary<Health, Action> enemies = new Dictionary<Health, Action>();
    private float nextSpawn, nextScout;
    private int spawnMask;
    private bool initialized;

    private void Start()
    {
        if (playerHealth == null || bossObject == null || bossCanvas == null ||
            objectiveText == null || chaserPrefab == null || fastEnemyPrefab == null ||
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
            if (Vector2.Distance(playerHealth.transform.position, bossObject.transform.position) > 2.2f)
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
            if (enemies.Count < cap) TrySpawnEnemy();
            nextSpawn = Time.time + Mathf.Max(.2f, interval);
        }
        RefreshObjective();
    }

    private void TrySpawnEnemy()
    {
        Vector2 playerPosition = playerHealth.transform.position;
        var clear = new List<Transform>();
        var visible = new List<Transform>();
        var fallback = new List<Transform>();
        Physics2D.SyncTransforms();
        foreach (Transform point in enemySpawnPoints)
        {
            if (point == null || Physics2D.OverlapCircle(point.position, spawnClearance, spawnMask) != null) continue;
            Vector2 p = point.position;
            float distance = Vector2.Distance(p, playerPosition);
            if (distance < minSpawnDistance) continue;
            fallback.Add(point);
            if (distance > maxSpawnDistance) continue;
            clear.Add(point);
            if (Physics2D.Linecast(playerPosition, p, wallLayer).collider == null) visible.Add(point);
        }
        // Prefer a clear route: shared EnemyChase has no pathfinding.
        var candidates = visible.Count > 0 ? visible : (clear.Count > 0 ? clear : fallback);
        if (candidates.Count == 0) return;
        Vector3 location = candidates[UnityEngine.Random.Range(0, candidates.Count)].position;
        float fastChance = CurrentStage == LevelStage.BossFight ?
            (bossController.IsPhaseTwo ? .35f : .15f) : 0f;
        Health enemy = Instantiate(UnityEngine.Random.value < fastChance ? fastEnemyPrefab : chaserPrefab,
                                   location, Quaternion.identity);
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
        scout.Initialize(playerHealth, wallLayer);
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
        RemoveScout(true);
        RefreshObjective();
    }

    private void ActivateBoss()
    {
        CurrentStage = LevelStage.BossFight;
        bossObject.SetActive(true);
        bossCanvas.SetActive(true);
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
                    objectiveText.text = $"LOCATE THE SCOUT  |  {Vector2.Distance(playerHealth.transform.position, scout.transform.position):0.0} m\nEnter its yellow detection zone. Do not destroy it.";
                break;
            case LevelStage.SignalReceived:
                objectiveText.text = "SIGNAL RECEIVED\nClear the northern plaza for the guardian.";
                break;
            case LevelStage.BossFight:
                objectiveText.text = bossController.IsPhaseTwo ?
                    "OVERDRIVE  |  REINFORCEMENTS ACCELERATED\nDefeat the mechanical guardian." :
                    "DEFEAT THE MECHANICAL GUARDIAN\nHostile reinforcements incoming.";
                break;
        }
    }

    private void OnDestroy()
    {
        if (playerHealth != null) playerHealth.Died -= EndEncounter;
        if (bossHealth != null) bossHealth.Died -= EndEncounter;
        RemoveScout(false);
        foreach (var pair in enemies) if (pair.Key != null) pair.Key.Died -= pair.Value;
    }
}
