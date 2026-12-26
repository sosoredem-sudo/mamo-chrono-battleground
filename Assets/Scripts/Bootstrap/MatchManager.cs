using System;
using MAMO.AI;
using MAMO.Arena;
using MAMO.Audio;
using MAMO.Chrono;
using MAMO.Combat;
using MAMO.Core;
using MAMO.Player;
using MAMO.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MAMO.Bootstrap
{
    /// <summary>
    /// Orchestrates the offline Battle Royale match lifecycle: spawning, kills, remaining enemies,
    /// shrinking Chrono Zone, pause/resume, victory/defeat persistence, and clean match restarts.
    /// </summary>
    public sealed class MatchManager : MonoBehaviour
    {
        public static MatchManager Instance { get; private set; }

        [Header("Match Settings")]
        [SerializeField] private int botCount = 11;
        [SerializeField] private float initialZoneRadius = 56f;
        [SerializeField] private float minZoneRadius = 10f;
        [SerializeField] private float zoneShrinkDuration = 210f;
        [SerializeField] private Vector3 playerSpawnPosition = new Vector3(0f, 0.2f, -24f);

        [Header("Scene References")]
        [SerializeField] private BotSpawner botSpawner;
        [SerializeField] private ChronoZoneController zoneController;
        [SerializeField] private ThirdPersonController playerController;
        [SerializeField] private DamageableActor playerActor;
        [SerializeField] private WeaponController playerWeapon;
        [SerializeField] private ChronoPowerController chronoController;

        public MatchLogic Logic { get; private set; }
        public bool IsPaused => Logic != null && Logic.Phase == MatchPhase.Paused;

        public event Action<int, int> OnCountsChanged; // kills, remaining
        public event Action<MatchPhase> OnPhaseChanged;
        public event Action<string> OnFeedMessage;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;

            Logic = new MatchLogic(botCount, initialZoneRadius, minZoneRadius, zoneShrinkDuration);
            Logic.OnCountsChanged += (kills, alive) => OnCountsChanged?.Invoke(kills, alive);
            Logic.OnPhaseChanged += HandlePhaseChanged;
        }

        private void Start()
        {
            AutoBindReferences();
            if (playerActor != null)
            {
                playerActor.OnActorDied += HandlePlayerDied;
            }

            StartNewMatch();
        }

        public void ConfigureReferences(
            BotSpawner spawner,
            ChronoZoneController zone,
            ThirdPersonController player,
            DamageableActor pActor,
            WeaponController weapon,
            ChronoPowerController chrono)
        {
            botSpawner = spawner;
            zoneController = zone;
            playerController = player;
            playerActor = pActor;
            playerWeapon = weapon;
            chronoController = chrono;
        }

        public void StartNewMatch()
        {
            Time.timeScale = 1f;
            botSpawner?.DespawnAllActiveBots();
            playerController?.ResetToSpawn(playerSpawnPosition);
            playerActor?.ResetActor();
            playerWeapon?.ResetWeapon();
            chronoController?.ResetChrono();

            Logic.StartMatch(botCount);
            if (botSpawner != null)
            {
                int actual = botSpawner.SpawnWave(botCount);
                Debug.Log("[MatchManager] Spawned " + actual + " AI Chrono-Bots.");
            }
            zoneController?.UpdateZoneVisual(Logic.CurrentZoneRadius);
            OnFeedMessage?.Invoke("MATCH STARTED — ELIMINATE " + botCount + " BOTS");
        }

        public void TogglePause()
        {
            if (Logic == null || Logic.IsFinished) return;
            SetPaused(!IsPaused);
        }

        public void SetPaused(bool paused)
        {
            Logic.SetPaused(paused);
            Time.timeScale = paused ? 0f : 1f;
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }

        public void RestartScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void NotifyBotEliminated(bool killedByPlayer, string botId)
        {
            Logic.RegisterBotEliminated(killedByPlayer);
            if (killedByPlayer)
            {
                OnFeedMessage?.Invoke("ELIMINATED " + botId + " (+1 KILL)");
            }
            else
            {
                OnFeedMessage?.Invoke(botId + " ELIMINATED BY RIVAL BOT");
            }
        }

        private void Update()
        {
            if (Logic == null || Logic.Phase != MatchPhase.Active) return;

#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
                return;
            }
#endif

            Logic.Tick(Time.deltaTime);

            if (zoneController != null)
            {
                zoneController.UpdateZoneVisual(Logic.CurrentZoneRadius);
                zoneController.TickZoneDamage(
                    Logic.CurrentZoneRadius,
                    Logic.ZoneDamagePerSecond,
                    playerController != null ? playerController.transform : null);
            }
        }

        private void HandlePlayerDied(DamageableActor deadActor, string attackerId)
        {
            Logic.RegisterPlayerEliminated();
        }

        private void HandlePhaseChanged(MatchPhase phase)
        {
            if (phase == MatchPhase.Victory)
            {
                Time.timeScale = 0f;
                SaveData save = LocalSaveSystem.Current;
                save.RecordMatchResult(Logic.PlayerKills, Logic.ElapsedSeconds, won: true);
                LocalSaveSystem.Save(save);
                ProceduralAudioManager.Instance?.PlayVictory();
            }
            else if (phase == MatchPhase.Defeat)
            {
                Time.timeScale = 0f;
                SaveData save = LocalSaveSystem.Current;
                save.RecordMatchResult(Logic.PlayerKills, Logic.ElapsedSeconds, won: false);
                LocalSaveSystem.Save(save);
                ProceduralAudioManager.Instance?.PlayDefeat();
            }

            OnPhaseChanged?.Invoke(phase);
        }

        private void AutoBindReferences()
        {
            if (botSpawner == null) botSpawner = FindObjectOfType<BotSpawner>();
            if (zoneController == null) zoneController = FindObjectOfType<ChronoZoneController>();
            if (playerController == null) playerController = FindObjectOfType<ThirdPersonController>();
            if (playerActor == null && playerController != null) playerActor = playerController.GetComponent<DamageableActor>();
            if (playerWeapon == null && playerController != null) playerWeapon = playerController.GetComponent<WeaponController>();
            if (chronoController == null && playerController != null) chronoController = playerController.GetComponent<ChronoPowerController>();
        }
    }
}
