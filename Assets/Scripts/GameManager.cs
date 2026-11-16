using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Player Setup")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform spawnPoint;

    [Header("Pause UI (Optional)")]
    [SerializeField] private GameObject pauseMenuUI;

    
    public System.Action<int> onScoreChanged;
    public System.Action onPause;
    public System.Action onResume;
    public System.Action onLoose;
    public System.Action onWin;

    private HiddenBlockActivator[] sceneActivators;

    private Vector3 initialPlayerPosition;
    private Quaternion initialPlayerRotation;
    private Rigidbody playerRb;
    private Health playerHealth;
    private MovementController playerMovement;

    private List<EnemyResetData> trackedEnemies = new List<EnemyResetData>();
    private bool isPaused = false;

    public bool IsPaused => isPaused;

    private struct EnemyResetData
    {
        public EnemyAI enemyAI;
        public Health health;
        public Vector3 startPosition;
        public Quaternion startRotation;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
            else
            {
                MovementController mc = Object.FindFirstObjectByType<MovementController>();
                if (mc != null) player = mc.transform;
            }
        }

        if (player != null)
        {
            playerRb = player.GetComponent<Rigidbody>();
            playerHealth = player.GetComponent<Health>();
            playerMovement = player.GetComponent<MovementController>();

            initialPlayerPosition = spawnPoint != null ? spawnPoint.position : player.position;
            initialPlayerRotation = spawnPoint != null ? spawnPoint.rotation : player.rotation;
        }

        originalStartPosition = initialPlayerPosition;
        originalStartRotation = initialPlayerRotation;

        
        EnemyAI[] enemies = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (EnemyAI enemy in enemies)
        {
            trackedEnemies.Add(new EnemyResetData
            {
                enemyAI = enemy,
                health = enemy.GetComponent<Health>(),
                startPosition = enemy.transform.position,
                startRotation = enemy.transform.rotation
            });
        }

        if (pauseMenuUI != null) pauseMenuUI.SetActive(false);

        
        if (!GameSettings.IsHardcoreMode)
        {
            LoadCheckpointProgress();
        }
        else
        {
            CurrentCheckpointId = 0;
        }

        sceneActivators = Object.FindObjectsByType<HiddenBlockActivator>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }

    [SerializeField] private Checkpoint[] checkpoints = new Checkpoint[0];
    [SerializeField] private string checkpointSaveKey = "Forest.Checkpoint.v1";
    public int CurrentCheckpointId { get; private set; }
    public event System.Action<int> CheckpointActivated;
    public event System.Action CheckpointProgressReset;
    private Vector3 originalStartPosition;
    private Quaternion originalStartRotation;

    private void OnEnable()
    {
        foreach (var checkpoint in checkpoints)
            if (checkpoint != null) checkpoint.Reached += OnCheckpointReached;
    }

    private void OnDisable()
    {
        foreach (var checkpoint in checkpoints)
            if (checkpoint != null) checkpoint.Reached -= OnCheckpointReached;
    }

    private void OnCheckpointReached(Checkpoint checkpoint)
    {
        ActivateCheckpoint(checkpoint);
    }

    public bool ActivateCheckpoint(Checkpoint checkpoint)
    {
        
        if (GameSettings.IsHardcoreMode) return false;

        if (checkpoint == null || checkpoint.RespawnPoint == null || checkpoint.Id <= CurrentCheckpointId ||
            System.Array.IndexOf(checkpoints, checkpoint) < 0) return false;

        SetCheckpoint(checkpoint.RespawnPoint);
        CurrentCheckpointId = checkpoint.Id;
        PlayerPrefs.SetInt(checkpointSaveKey, CurrentCheckpointId);
        PlayerPrefs.Save();
        CheckpointActivated?.Invoke(CurrentCheckpointId);
        return true;
    }

    public void ResetCheckpointProgress()
    {
        PlayerPrefs.DeleteKey(checkpointSaveKey);
        PlayerPrefs.Save();
        CurrentCheckpointId = 0;
        initialPlayerPosition = originalStartPosition;
        initialPlayerRotation = originalStartRotation;
        CheckpointProgressReset?.Invoke();
        RespawnAll();
    }

    private void LoadCheckpointProgress()
    {
        int savedId = PlayerPrefs.GetInt(checkpointSaveKey, 0);
        if (savedId == 0) return;

        foreach (var checkpoint in checkpoints)
        {
            if (checkpoint == null || checkpoint.Id != savedId || checkpoint.RespawnPoint == null) continue;
            CurrentCheckpointId = savedId;
            SetCheckpoint(checkpoint.RespawnPoint);
            if (playerRb != null)
            {
                playerRb.linearVelocity = Vector3.zero;
                playerRb.angularVelocity = Vector3.zero;
                playerRb.position = initialPlayerPosition;
                playerRb.rotation = initialPlayerRotation;
            }
            if (player != null) player.SetPositionAndRotation(initialPlayerPosition, initialPlayerRotation);
            if (playerMovement != null) playerMovement.ResetMovementAndLook(initialPlayerRotation);
            return;
        }
        Debug.LogWarning("Saved checkpoint is unavailable; starting at the original spawn.", this);
    }

    private void Update()
    {
        if (!MenuManager.IsMenuOpen && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
        {
            RespawnAll();
        }
    }

    public void TogglePause()
    {
        SetPauseState(!isPaused);
    }

    public void OnResume()
    {
        SetPauseState(false);
    }

    public void SetPauseState(bool pause)
    {
        isPaused = pause;
        Time.timeScale = isPaused ? 0f : 1f;

        Cursor.lockState = isPaused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isPaused;

        if (pauseMenuUI != null)
        {
            pauseMenuUI.SetActive(isPaused);
        }

        if (isPaused)
        {
            onPause?.Invoke();
        }
        else
        {
            onResume?.Invoke();
        }
    }

    public void RespawnAll()
    {
        if (isPaused || MenuManager.IsMenuOpen)
        {
            MenuManager menu = Object.FindFirstObjectByType<MenuManager>();
            if (menu != null)
            {
                menu.ResumeGame();
            }
            else
            {
                OnResume();
            }
        }

        
        if (GameSettings.IsHardcoreMode)
        {
            initialPlayerPosition = originalStartPosition;
            initialPlayerRotation = originalStartRotation;
        }

        
        if (player != null)
        {
            if (playerRb != null)
            {
                playerRb.linearVelocity = Vector3.zero;
                playerRb.angularVelocity = Vector3.zero;
                playerRb.position = initialPlayerPosition;
                playerRb.rotation = initialPlayerRotation;
            }

            player.SetPositionAndRotation(initialPlayerPosition, initialPlayerRotation);

            if (playerMovement != null)
            {
                playerMovement.ResetMovementAndLook(initialPlayerRotation);
            }

            if (playerHealth != null)
            {
                playerHealth.ResetHealth();
            }
        }

        
        foreach (var data in trackedEnemies)
        {
            if (data.enemyAI == null) continue;

            GameObject enemyObj = data.enemyAI.gameObject;
            enemyObj.SetActive(true);

            NavMeshAgent agent = enemyObj.GetComponent<NavMeshAgent>();
            bool hasValidNavMesh = NavMesh.SamplePosition(data.startPosition, out NavMeshHit navHit, 2.0f, NavMesh.AllAreas);

            if (agent != null && hasValidNavMesh)
            {
                if (!agent.enabled) agent.enabled = true;
                agent.Warp(navHit.position);
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = false;
                }
            }
            else
            {
                if (agent != null && agent.enabled)
                {
                    agent.enabled = false;
                }
                enemyObj.transform.position = data.startPosition;
            }

            enemyObj.transform.rotation = data.startRotation;

            if (data.health != null)
            {
                data.health.ResetHealth();
            }
        }

        
        Projectile[] bullets = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None);
        foreach (Projectile p in bullets)
        {
            Destroy(p.gameObject);
        }

        
        if (sceneActivators != null)
        {
            foreach (HiddenBlockActivator activator in sceneActivators)
            {
                if (activator != null)
                {
                    activator.ResetActivator();
                }
            }
        }
    }

    public void SetCheckpoint(Transform newCheckpoint)
    {
        if (GameSettings.IsHardcoreMode) return;

        if (newCheckpoint != null)
        {
            initialPlayerPosition = newCheckpoint.position;
            initialPlayerRotation = newCheckpoint.rotation;
        }
    }
}