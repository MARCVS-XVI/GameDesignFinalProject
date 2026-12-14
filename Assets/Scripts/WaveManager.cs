using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

[System.Serializable]
public class Wave
{
    [Min(0)]
    public int numberOfEnemies;

    [Min(1)]
    public int enemiesPerSpawn = 1;

    [Min(0f)]
    public float spawnDelay = 0.5f;

    public GameObject enemyPrefab;

    [Header("Enemy Stats For This Wave")]

    [Min(1f)]
    public float enemyMaxHealth = 10f;

    [Min(0f)]
    public float enemyAttackDamage = 1f;
}

[System.Serializable]
public class Level
{
    public string levelName;
    public Transform playerStartPoint;
    public Transform[] spawnPoints;
    public Wave[] waves;
    public Collider areaBounds;
}

public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance;

    [Header("Intro")]
    public CameraFollow cameraFollow;

    [Header("Game Progression")]
    public Level[] gameLevels;
    public Transform player;

    [Header("Gear Effect Integration")]
    [Tooltip(
        "Assign the GearLoadout on the real Player. " +
        "If empty, searches the Player hierarchy."
    )]
    [SerializeField]
    private GearLoadout playerGearLoadout;

    [Header("Spawn Telegraph")]
    public GameObject spawnMarkerPrefab;
    public float spawnSpread = 1.5f;
    public LayerMask groundLayers = ~0;
    public float telegraphTime = 1f;

    [Header("Ground Snap")]
    public float groundRayHeight = 1.5f;     // how far above the spawn point the ray starts
    public float groundRayDistance = 30f;    // how far down it searches

    [Header("UI")]
    public TMP_Text statusText;
    public GearPullManager gearPullManager;
    public float autoContinueDelay = 2f;

    [Header("End Screens")]
    public float endScreenDelay = 2f;
    public string winSceneName = "Win";
    public string lossSceneName = "Loss";
    public float lossScreenDelay = 3f;      // how long the death animation gets before the Loss screen
    public GameObject[] hideOnGameEnd;      // StatusText is hidden automatically; add anything else here

    [Header("End Sounds")]
    public AudioClip winSound;
    public AudioClip loseSound;
    [Range(0f, 1f)] public float endSoundVolume = 0.9f;

    private AudioSource sfxSource;

    [Header("Optional Events")]
    public UnityEvent OnWaveComplete;
    public UnityEvent OnLevelComplete;
    public UnityEvent OnGameWon;

    [Header("Area Progression")]
    public float areaStartDelay = 3f;

    [Header("Debug")]
    public bool debugLogs = true;

    private int currentLevelIndex = 0;
    private int currentWaveIndex = 0;
    private int enemiesAlive = 0;

    private bool finishedSpawning = false;
    private bool waveCompletionHandled = false;

    private bool awaitingAreaEntry = false;
    private bool playerEnteredArea = false;

    private bool gameOver = false;
    private bool waitingForGearSelection = false;

    public bool IsWaitingForGearSelection =>
        waitingForGearSelection;

    public bool IsGameOver => gameOver;

    public float minSpawnDistanceFromPlayer = 6f;

    private void Log(string msg)
    {
        if (debugLogs)
        {
            Debug.Log(
                "[WaveManager] " + msg,
                this
            );
        }
    }

    private void Warn(string msg)
    {
        Debug.LogWarning(
            "[WaveManager] " + msg,
            this
        );
    }

    private void Err(string msg)
    {
        Debug.LogError(
            "[WaveManager] " + msg,
            this
        );
    }

    private string State()
    {
        return "level " + currentLevelIndex +
               ", wave " + currentWaveIndex +
               " | alive " + enemiesAlive +
               ", finishedSpawning " + finishedSpawning +
               " | waitingForGear " + waitingForGearSelection +
               ", awaitingAreaEntry " + awaitingAreaEntry +
               ", playerEntered " + playerEnteredArea +
               ", gameOver " + gameOver;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Warn(
                "A second WaveManager exists " +
                "in the scene. Only one should."
            );
        }

        Instance = this;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;   // 2D, same volume everywhere
    }

    private IEnumerator LoadSceneAfterDelay(string sceneName, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);

        Time.timeScale = 0f;
        SceneManager.LoadScene(sceneName, LoadSceneMode.Additive);
    }

    private Transform PickSpawnPoint(Transform[] points)
    {
        for (int tries = 0; tries < 10; tries++)
        {
            Transform candidate = points[Random.Range(0, points.Length)];

            if (candidate != null && player != null &&
                Vector3.Distance(candidate.position, player.position) >= minSpawnDistanceFromPlayer)
            {
                return candidate;
            }
        }

        // Fall back to any spawn point if none are far enough
        return points[Random.Range(0, points.Length)];
    }

    private void MovePlayerToStart(int levelIndex)
    {
        if (player == null || levelIndex < 0 || levelIndex >= gameLevels.Length)
            return;

        Transform start = gameLevels[levelIndex].playerStartPoint;

        if (start == null)
        {
            Warn("Level " + levelIndex + " has no Player Start Point assigned.");
            return;
        }

        // CharacterControllers snap back to their old position unless disabled during a teleport
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        player.position = start.position;
        ApplyBounds(levelIndex);

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
        }

        if (cc != null) cc.enabled = true;

        Physics.SyncTransforms();

        Log("Moved player to start point of level " + levelIndex);
    }

    private IEnumerator StartFirstWave()
    {
        // wait for the camera pan to finish and the Knight's view to take over
        if (cameraFollow != null)
        {
            yield return new WaitUntil(() => cameraFollow.IntroFinished);
        }

        StartWave();
    }

    // Finds the floor below a point. Used for both spawn markers and enemies.
    private Vector3 GetGroundPosition(Vector3 from)
    {
        // Start above the point so the ray doesn't begin inside the floor,
        // but low enough that it doesn't hit a ceiling in the castle interior
        Vector3 origin = from + Vector3.up * groundRayHeight;

        if (Physics.Raycast(
                origin,
                Vector3.down,
                out RaycastHit hit,
                groundRayDistance,
                groundLayers,
                QueryTriggerInteraction.Ignore))
        {
            return hit.point;
        }

        // No ground found, so use the original position
        return from;
    }

    // Spawns just above the floor and lets the enemy's gravity settle it the rest of the way
    private Vector3 GetSpawnPosition(Vector3 from, GameObject prefab)
    {
        return GetGroundPosition(from) + Vector3.up * 0.3f;
    }

    private void SpawnEnemy(Wave wave, Vector3 position, Quaternion rotation, int number)
    {
        Vector3 spawnPos = GetSpawnPosition(position, wave.enemyPrefab);

        GameObject enemy = Instantiate(
            wave.enemyPrefab,
            spawnPos,
            rotation
        );

        enemiesAlive++;

        EnemyManager enemyManager =
            enemy.GetComponentInChildren<EnemyManager>(true);

        if (enemyManager != null)
        {
            enemyManager.SetWaveStats(
                wave.enemyMaxHealth,
                wave.enemyAttackDamage
            );
        }
        else
        {
            Warn(
                "Spawned '" + enemy.name +
                "' has no EnemyManager. " +
                "HP/damage cannot be set, and " +
                "the wave may never receive a death callback."
            );
        }

        Log(
            "Spawned enemy " + number +
            "/" + wave.numberOfEnemies +
            " '" + enemy.name + "' | alive now " + enemiesAlive
        );
    }

    private GearPullManager.GameArea AreaForLevel(
        int levelIndex)
    {
        switch (levelIndex)
        {
            case 0:
                return GearPullManager.GameArea.CastleExterior;

            case 1:
                return GearPullManager.GameArea.CastleInterior;

            default:
                return GearPullManager.GameArea.ThroneRoom;
        }
    }

    private void ResolvePlayerGearLoadout()
    {
        if (player == null)
            return;

        GearLoadout actual =
            player.GetComponent<GearLoadout>();

        if (actual == null)
        {
            actual =
                player.GetComponentInChildren<GearLoadout>(
                    true
                );
        }

        if (actual == null)
        {
            actual =
                player.GetComponentInParent<GearLoadout>();
        }

        if (actual == null)
        {
            Warn(
                "No GearLoadout is attached to the " +
                "Player hierarchy. Timed buffs and " +
                "selected rewards cannot modify player stats."
            );

            playerGearLoadout = null;
            return;
        }

        if (playerGearLoadout != null &&
            playerGearLoadout != actual)
        {
            Warn(
                "Player Gear Loadout pointed at a " +
                "different object; using the actual " +
                "Player's GearLoadout."
            );
        }

        playerGearLoadout = actual;

        if (gearPullManager != null)
        {
            gearPullManager.SetPlayerLoadout(
                playerGearLoadout
            );
        }
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindWithTag("Player");

            if (playerObject != null)
            {
                player = playerObject.transform;

                Log(
                    "Player found by tag: '" +
                    player.name + "'"
                );
            }
            else
            {
                Err(
                    "No Player assigned and no object " +
                    "tagged 'Player' found."
                );
            }
        }

        ResolvePlayerGearLoadout();

        if (playerGearLoadout == null)
        {
            Warn(
                "No player GearLoadout found. " +
                "Timed and wave-count buffs " +
                "will NOT activate. " +
                "Assign Player Gear Loadout."
            );
        }

        if (cameraFollow == null)
            cameraFollow = FindFirstObjectByType<CameraFollow>();

        ApplyBounds(0);
        StartCoroutine(StartFirstWave());
    }

    private bool HasValidCurrentWave()
    {
        if (gameLevels == null ||
            gameLevels.Length == 0 ||
            currentLevelIndex < 0 ||
            currentLevelIndex >= gameLevels.Length)
        {
            Err(
                "Game Levels is empty or current " +
                "level index is invalid."
            );

            return false;
        }

        Level level =
            gameLevels[currentLevelIndex];

        if (level == null ||
            level.waves == null ||
            level.waves.Length == 0 ||
            currentWaveIndex < 0 ||
            currentWaveIndex >= level.waves.Length)
        {
            Err(
                "Current level has no valid " +
                "Waves configuration."
            );

            return false;
        }

        if (level.spawnPoints == null ||
            level.spawnPoints.Length == 0)
        {
            Err(
                "Current level has no Spawn Points."
            );

            return false;
        }

        return true;
    }

    public void StartWave()
    {
        if (gameOver)
        {
            Log(
                "StartWave ignored: game is over"
            );

            return;
        }

        if (!HasValidCurrentWave())
            return;

        Level currentLevel =
            gameLevels[currentLevelIndex];

        Wave wave =
            currentLevel.waves[currentWaveIndex];

        if (wave.enemyPrefab == null)
        {
            Err(
                "Current wave's Enemy Prefab " +
                "is not assigned."
            );

            return;
        }

        if (gearPullManager != null)
        {
            gearPullManager.SetArea(
                AreaForLevel(currentLevelIndex)
            );
        }

        ResolvePlayerGearLoadout();

        if (playerGearLoadout != null)
        {
            playerGearLoadout.OnWaveStarted();

            Log(
                "Notified GearLoadout.OnWaveStarted() " +
                "on '" + playerGearLoadout.name +
                "'; current HP " +
                playerGearLoadout.CurrentHP +
                "/" + playerGearLoadout.MaxHP +
                ", ATK " + playerGearLoadout.Attack +
                ", DEF " + playerGearLoadout.Defense
            );
        }

        finishedSpawning = false;
        waveCompletionHandled = false;
        enemiesAlive = 0;

        Log(
            "StartWave -> '" +
            currentLevel.levelName +
            "' wave " +
            (currentWaveIndex + 1) +
            "/" + currentLevel.waves.Length +
            " | enemies " + wave.numberOfEnemies +
            " | HP " + wave.enemyMaxHealth +
            " | damage " + wave.enemyAttackDamage
        );

        ShowStatus(
            currentLevel.levelName +
            " - Wave " +
            (currentWaveIndex + 1) +
            "/" + currentLevel.waves.Length
        );

        StartCoroutine(SpawnWaveRoutine());
    }

    private IEnumerator SpawnWaveRoutine()
    {
        Level currentLevel =
            gameLevels[currentLevelIndex];

        Wave currentWave =
            currentLevel.waves[currentWaveIndex];

        int groupSize = Mathf.Max(1, currentWave.enemiesPerSpawn);
        int spawned = 0;

        while (spawned < currentWave.numberOfEnemies)
        {
            // The last group can be smaller than the rest
            int thisGroup = Mathf.Min(
                groupSize,
                currentWave.numberOfEnemies - spawned
            );

            // Step 1: choose a spot for every enemy in this group
            List<Transform> spots = new List<Transform>();
            List<Vector3> offsets = new List<Vector3>();

            for (int g = 0; g < thisGroup; g++)
            {
                Transform spot = null;

                // Try to find a spot this group isn't already using
                for (int tries = 0; tries < 10; tries++)
                {
                    spot = PickSpawnPoint(currentLevel.spawnPoints);

                    if (!spots.Contains(spot))
                    {
                        break;
                    }
                }

                if (spot == null)
                {
                    Warn(
                        "One Spawn Point is null; " +
                        "skipping this enemy."
                    );

                    continue;
                }

                // If the spot is already taken, spread this enemy out a little
                Vector3 offset = Vector3.zero;

                if (spots.Contains(spot))
                {
                    Vector2 random = Random.insideUnitCircle * spawnSpread;
                    offset = new Vector3(random.x, 0f, random.y);
                }

                spots.Add(spot);
                offsets.Add(offset);
            }

            // Step 2: show every marker at once on the ground, then wait one telegraph
            if (spawnMarkerPrefab != null && spots.Count > 0)
            {
                for (int s = 0; s < spots.Count; s++)
                {
                    Vector3 groundPosition =
                        GetGroundPosition(spots[s].position + offsets[s]);

                    GameObject marker = Instantiate(
                        spawnMarkerPrefab,
                        groundPosition + Vector3.up * 0.05f,
                        Quaternion.identity
                    );

                    Destroy(marker, telegraphTime);
                }

                yield return new WaitForSeconds(telegraphTime);
            }

            // Step 3: spawn the whole group together (SpawnEnemy snaps each one to the ground)
            for (int s = 0; s < spots.Count; s++)
            {
                SpawnEnemy(
                    currentWave,
                    spots[s].position + offsets[s],
                    spots[s].rotation,
                    spawned + s + 1
                );
            }

            spawned += thisGroup;

            // Pause between groups (skip it after the last one)
            if (spawned < currentWave.numberOfEnemies)
            {
                yield return new WaitForSeconds(
                    currentWave.spawnDelay
                );
            }
        }

        finishedSpawning = true;

        Log(
            "Finished spawning. Alive: " +
            enemiesAlive
        );

        if (enemiesAlive <= 0)
        {
            WaveCompleted();
        }
    }

    public void EnemyDefeated()
    {
        if (gameOver || waveCompletionHandled)
            return;

        enemiesAlive--;

        Log(
            "Enemy defeated. Alive now " +
            enemiesAlive +
            " (finishedSpawning " +
            finishedSpawning + ")"
        );

        if (enemiesAlive < 0)
        {
            Warn(
                "enemiesAlive went negative; " +
                "check for duplicate enemy death callbacks."
            );
        }

        if (enemiesAlive <= 0 && finishedSpawning)
        {
            WaveCompleted();
        }
    }

    private void WaveCompleted()
    {
        if (gameOver ||
            waitingForGearSelection ||
            waveCompletionHandled)
        {
            Log(
                "WaveCompleted ignored. " +
                State()
            );

            return;
        }

        waveCompletionHandled = true;

        if (playerGearLoadout != null)
        {
            playerGearLoadout.OnWaveEnded();

            Log(
                "Notified GearLoadout.OnWaveEnded() " +
                "on '" +
                playerGearLoadout.name + "'."
            );
        }

        bool lastWaveOfLevel =
            currentWaveIndex >=
            gameLevels[currentLevelIndex].waves.Length - 1;

        bool lastLevel =
            currentLevelIndex >= gameLevels.Length - 1;

        Log(
            "WaveCompleted. lastWaveOfLevel " +
            lastWaveOfLevel +
            ", lastLevel " + lastLevel
        );

        if (lastWaveOfLevel && lastLevel)
        {
            Log(
                "Final wave of the final level " +
                "cleared -> WinGame"
            );

            WinGame();

            return;
        }

        OnWaveComplete?.Invoke();

        ShowStatus("Wave cleared!");

        currentWaveIndex++;

        if (lastWaveOfLevel)
        {
            Log("Level " + currentLevelIndex + " cleared.");

            OnLevelComplete?.Invoke();

            // Advance to the next area.
            currentLevelIndex++;
            currentWaveIndex = 0;

            awaitingAreaEntry = true;
            playerEnteredArea = false;

            Log(
                "Now waiting for the player to enter level " +
                currentLevelIndex +
                " (an AreaTrigger with Level Index " +
                currentLevelIndex + " must fire)"
            );

            ShowStatus(
                "Walk forward to move to the next level!"
            );
        }

        waitingForGearSelection = true;

        Log(
            "Waiting for gear selection. " +
            State()
        );

        if (gearPullManager != null)
        {
            gearPullManager.OpenPull();
        }
        else
        {
            Warn(
                "No GearPullManager; nothing may call " +
                "ContinueToNextWave()."
            );
        }
    }

    public void ContinueToNextWave()
    {
        if (gameOver ||
            !waitingForGearSelection)
        {
            Log(
                "ContinueToNextWave ignored. " +
                State()
            );

            return;
        }

        waitingForGearSelection = false;

        Log(
            "Gear screen closed. " +
            State()
        );

        if (gearPullManager != null)
        {
            gearPullManager.HideOpenButton();
        }

        if (awaitingAreaEntry)
        {
            Log(
                "Still need the player to walk " +
                "into the next room"
            );

            TryBeginNextArea();

            return;
        }

        StartWave();
    }

    public bool IsAwaitingArea(int levelIndex)
    {
        return awaitingAreaEntry &&
               levelIndex == currentLevelIndex;
    }

    public void PlayerEnteredArea(int levelIndex)
    {
        Log(
            "PlayerEnteredArea(" +
            levelIndex + "). " +
            State()
        );

        if (!awaitingAreaEntry)
        {
            Log(
                "Ignored: not waiting for an " +
                "area entry right now"
            );

            return;
        }

        if (levelIndex != currentLevelIndex)
        {
            Log(
                "Ignored: trigger level " +
                levelIndex +
                " but the next level is " +
                currentLevelIndex
            );

            return;
        }

        if (playerEnteredArea) return; // already teleported, ignore repeat triggers

        playerEnteredArea = true;

        MovePlayerToStart(currentLevelIndex);

        TryBeginNextArea();
    }

    private void TryBeginNextArea()
    {
        if (gameOver ||
            !awaitingAreaEntry ||
            !playerEnteredArea ||
            waitingForGearSelection)
        {
            Log(
                "TryBeginNextArea not ready. " +
                State()
            );

            return;
        }

        awaitingAreaEntry = false;

        Log(
            "Player is in the new area and " +
            "gear screen closed. Starting in " +
            areaStartDelay + "s"
        );

        StartCoroutine(
            StartWaveAfterDelay()
        );
    }

    private IEnumerator StartWaveAfterDelay()
    {
        ShowStatus("Get ready...");

        yield return new WaitForSeconds(
            areaStartDelay
        );

        StartWave();
    }

    private void WinGame()
    {
        gameOver = true;

        Log("GAME WON");

        PlayEndSound(winSound);  

        OnGameWon?.Invoke();

        HideEndUI();
        StartCoroutine(LoadSceneAfterDelay(winSceneName, endScreenDelay));
    }

    public void PlayerDied()
    {
        if (gameOver)
            return;

        gameOver = true;

        PlayEndSound(loseSound); 

        if (playerGearLoadout != null)
        {
            playerGearLoadout.OnWaveEnded();
        }

        Log("GAME LOST");

        StopAllCoroutines();

        HideEndUI();
        StartCoroutine(LoadSceneAfterDelay(lossSceneName, lossScreenDelay));
    }

    private void ShowStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    private void ApplyBounds(int levelIndex)
    {
        if (player == null || levelIndex < 0 || levelIndex >= gameLevels.Length)
            return;

        PlayerController pc = player.GetComponent<PlayerController>();
        if (pc != null) pc.areaBounds = gameLevels[levelIndex].areaBounds;
    }

    private void HideEndUI()
    {
        if (statusText != null)
            statusText.gameObject.SetActive(false);

        if (hideOnGameEnd == null) return;

        foreach (GameObject go in hideOnGameEnd)
        {
            if (go != null) go.SetActive(false);
        }
    }

    private void PlayEndSound(AudioClip clip)
    {
        if (sfxSource == null || clip == null)
            return;

        sfxSource.PlayOneShot(clip, endSoundVolume);
    }
}