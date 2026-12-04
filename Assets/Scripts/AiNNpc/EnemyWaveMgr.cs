using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Responsible for spawning enemies.
/// </summary>
public class EnemyWaveMgr : Singleton<EnemyWaveMgr> {
    [Header("Waves")]
    [SerializeField] So_EnemyWaveConfig waveConfig;

    [Header("Spawn Points")]
    [SerializeField] EnemySpawnPt[] spawnPoints;

    [Header("Enemy Kill Counter")]
    // TODO: Quickly put together.
    [SerializeField] TMP_Text killCounter;

    int currentWaveIndex = -1;
    int currentEnemyCount;
    int killedEnemies;
    int nextSpawnPtI;
    float nextWaveTime;
    bool spawningWavesStarted;
    bool spawningWave;

    public int CurrentWaveIndex => currentWaveIndex;
    public int CurrentEnemyCount => currentEnemyCount;

    // -----------------------------------------------------------------------------
    // Tick Methods
    // -----------------------------------------------------------------------------

    public void Tick(float dt, float now) {
        if (!spawningWavesStarted)
            return;
        if (spawningWave)
            return;
        if (!HasNextWave())
            return;
        EnemyWave currentWave = waveConfig.waves[currentWaveIndex];
        if (ShouldForceNextWave(currentWave)) {
            StartNextWave(false);
            return;
        }
        if (now < nextWaveTime)
            return;
        if (ShouldBlockNextWave(currentWave))
            return;
        StartNextWave(false);
    }

    // -----------------------------------------------------------------------------
    // Other Methods
    // -----------------------------------------------------------------------------

    bool HasNextWave()
        => currentWaveIndex + 1 < waveConfig.waves.Length;

    public void OnEnemyDied(ICp cp) {
        killedEnemies++;
        killCounter.text = killedEnemies + " Enemies Killed";
        cp.CommonData.action_Died -= OnEnemyDied;
        currentEnemyCount--;
        if (currentEnemyCount == 0 && spawningWave == false && !HasNextWave())
            Debug.Log("Player completed all enemy waves!!!", this);
        Debug.Assert(currentEnemyCount >= 0, $"{nameof(currentEnemyCount)} went below zero.", this);
    }

    public void OnSpawnPtFinishedSpawning(AiCtrlHandle spawnedEnemy) {
        spawnedEnemy.Data.cp.CommonData.action_Died += OnEnemyDied;
    }
    
    bool ShouldBlockNextWave(EnemyWave wave) {
        if (wave.blockNextWaveAtEnemyCount < 0)
            return false;
        return currentEnemyCount > wave.blockNextWaveAtEnemyCount;
    }

    bool ShouldForceNextWave(EnemyWave wave) {
        if (wave.forceNextWaveAtEnemyCount < 0)
            return false;
        return currentEnemyCount <= wave.forceNextWaveAtEnemyCount;
    }

    IEnumerator SpawnWaveRoutine(EnemyWave wave, bool instaSpawnWave) {
        spawningWave = true;
        for (int i = 0; i < wave.enemies.Length; i++) {
            EnemyWave_EnemyEntry entry = wave.enemies[i];
            if (entry.aiCpConfigId == "") {
                Debug.LogError($"Wave {currentWaveIndex}'s {nameof(entry.aiCpConfigId)} at index {i} contains "
                    + $"an empty id for the enemy.");
                continue;
            }
            for (int j = 0; j < entry.amount; j++) {
                while (!TrySpawnToNextAvailableSpawnPt(instaSpawnWave, entry.aiCpConfigId))
                    yield return null; // No free spawn point available, wait.
                currentEnemyCount++;
            }
        }
        spawningWave = false;
        nextWaveTime = Time.time + wave.timeUntilNextWave;
    }

    void StartNextWave(bool instaSpawnWave) {
        currentWaveIndex++;
        EnemyWave wave = waveConfig.waves[currentWaveIndex];
        //Debug.Log($"Starting enemy wave {currentWaveIndex}: {wave.name}");
        StartCoroutine(SpawnWaveRoutine(wave, instaSpawnWave));
    }

    /// <summary>
    /// Call this when you want to start spawning waves.
    /// </summary>
    /// <param name="instaSpawnFirstWave">
    /// Should we skip spawning animations for the first wave (e.g. if we want the enemies to already be in
    /// the room when the game starts)?
    /// </param>
    public void StartSpawningWaves(bool instaSpawnFirstWave) {
        Debug.Assert(
            spawnPoints != null && spawnPoints.Length != 0,
            $"{nameof(EnemyWaveMgr)} has no spawn points.",
            this
        );
        if(waveConfig.waves == null || waveConfig.waves.Length == 0) {
            Dbg.LogWrn($"{nameof(EnemyWaveMgr)} has no waves.", this);
            return;
        }
        Debug.Assert(!spawningWavesStarted, $"{nameof(StartSpawningWaves)} was called more than once.", this);
        spawningWavesStarted = true;
        // Randomize first pawn pt
        nextSpawnPtI = UnityEngine.Random.Range(0, spawnPoints.Length);
        StartNextWave(instaSpawnFirstWave);
    }

    /// <summary>
    /// Returns true if spawn point started spawning. Retruns false if all spawn points were occupied.
    /// </summary>
    /// <param name="forceGetSpawnPt">
    /// Should this force spawn point to spawn an enemy even if it were occupied?
    /// </param>
    bool TrySpawnToNextAvailableSpawnPt(bool forceGetSpawnPt, string aiCpConfigId) {
        for (int i = 0; i < spawnPoints.Length; i++) {
            EnemySpawnPt spawnPt = spawnPoints[nextSpawnPtI];
            nextSpawnPtI++;
            if (nextSpawnPtI >= spawnPoints.Length)
                nextSpawnPtI = 0;
            if (forceGetSpawnPt) {
                spawnPt.QuickSpawn(aiCpConfigId);
                return true;
            }
            if(spawnPt.TryBeginSpawning(aiCpConfigId))
                return true;
        }
        return false;
    }
}