using System.Collections.Generic;
using UnityEngine;
using TagGame.Core;
using TagGame.Player;
using TagGame.World;
using TagGame.Camera;
using TagGame.Input;

namespace TagGame.UI
{
    /// <summary>
    /// Main game manager. Handles state machine, game loop, player management.
    /// Orchestrates all game systems.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        // State machine
        public GameState CurrentState { get; private set; } = GameState.Menu;
        public GameSettings Settings { get; private set; } = new GameSettings();

        // Game systems
        private InputManager inputManager;
        private GameCamera gameCamera;

        // Game state
        private List<PlayerController> players = new List<PlayerController>();
        private MapDefinition currentMap;
        private float timerRemaining;
        private float itemSpawnTimer;
        private List<ShieldItem> shieldItems = new List<ShieldItem>();

        // UI state
        private int menuSelection;
        private int levelSelectSection;
        private int settingsSelection;
        private int pauseSelection;
        private int winSelection;

        // Win results
        private List<PlayerController> rankedPlayers;

        // Audio
        private Dictionary<string, AudioClip> audioClips = new Dictionary<string, AudioClip>();
        private AudioSource audioSource;

        public List<PlayerController> Players => players;
        public MapDefinition CurrentMap => currentMap;
        public float TimerRemaining => timerRemaining;
        public List<ShieldItem> ShieldItems => shieldItems;
        public int MenuSelection => menuSelection;
        public int LevelSelectSection => levelSelectSection;
        public int SettingsSelection => settingsSelection;
        public int PauseSelection => pauseSelection;
        public int WinSelection => winSelection;
        public List<PlayerController> RankedPlayers => rankedPlayers;
        public InputManager InputMgr => inputManager;
        public GameCamera Camera => gameCamera;

        [System.Serializable]
        public class ShieldItem
        {
            public float x, y;
            public float timer;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            inputManager = new InputManager();
            gameCamera = gameObject.AddComponent<GameCamera>();
            audioSource = gameObject.AddComponent<AudioSource>();

            LoadAudioClips();
        }

        private void LoadAudioClips()
        {
            string[] clipNames = { "jump", "click", "start", "swap", "teleport" };
            foreach (var name in clipNames)
            {
                var clip = Resources.Load<AudioClip>($"Audio/{name}");
                if (clip != null)
                    audioClips[name] = clip;
            }
        }

        public void PlaySound(string name, float volume = 0.5f)
        {
            if (!Settings.audioEnabled) return;
            if (audioClips.TryGetValue(name, out var clip))
            {
                audioSource.PlayOneShot(clip, volume);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            dt = Mathf.Min(dt, 0.05f); // Cap delta time

            switch (CurrentState)
            {
                case GameState.Menu:
                    UpdateMenu(dt);
                    break;
                case GameState.LevelSelect:
                    UpdateLevelSelect(dt);
                    break;
                case GameState.Settings:
                    UpdateSettings(dt);
                    break;
                case GameState.Playing:
                    UpdatePlaying(dt);
                    break;
                case GameState.Paused:
                    UpdatePaused(dt);
                    break;
                case GameState.Win:
                    UpdateWin(dt);
                    break;
            }
        }

        // --- Menu State ---
        private void UpdateMenu(float dt)
        {
            var input = inputManager.GetMenuInput();

            if (input.up) menuSelection = ((menuSelection - 1) + 3) % 3;
            if (input.down) menuSelection = (menuSelection + 1) % 3;
            if (input.confirm)
            {
                switch (menuSelection)
                {
                    case 0: // Play
                        levelSelectSection = 0;
                        ChangeState(GameState.LevelSelect);
                        break;
                    case 1: // Settings
                        settingsSelection = 0;
                        ChangeState(GameState.Settings);
                        break;
                    case 2: // Quit
#if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying = false;
#else
                        Application.Quit();
#endif
                        break;
                }
            }
            if (input.back)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }

        // --- Level Select State ---
        private void UpdateLevelSelect(float dt)
        {
            var input = inputManager.GetMenuInput();

            if (input.up) levelSelectSection = Mathf.Max(0, levelSelectSection - 1);
            if (input.down) levelSelectSection = Mathf.Min(4, levelSelectSection + 1);

            if (input.left)
            {
                if (levelSelectSection == 0)
                    Settings.SetNumPlayers(Settings.numPlayers - 1);
                else if (levelSelectSection == 1)
                    Settings.SetMapIndex(Settings.mapIndex - 1);
            }
            if (input.right)
            {
                if (levelSelectSection == 0)
                    Settings.SetNumPlayers(Settings.numPlayers + 1);
                else if (levelSelectSection == 1)
                    Settings.SetMapIndex(Settings.mapIndex + 1);
            }

            if (input.confirm)
            {
                if (levelSelectSection == 3) // Start
                    StartGame();
                else if (levelSelectSection == 4) // Back
                    ChangeState(GameState.Menu);
            }
            if (input.back) ChangeState(GameState.Menu);
        }

        // --- Settings State ---
        private void UpdateSettings(float dt)
        {
            var input = inputManager.GetMenuInput();

            if (input.up) settingsSelection = ((settingsSelection - 1) + 4) % 4;
            if (input.down) settingsSelection = (settingsSelection + 1) % 4;

            if (input.left || input.right)
            {
                int dir = input.right ? 1 : -1;
                switch (settingsSelection)
                {
                    case 0: Settings.CycleTimer(dir); break;
                    case 1: Settings.buffsEnabled = !Settings.buffsEnabled; break;
                    case 2: Settings.audioEnabled = !Settings.audioEnabled; break;
                }
            }

            if (input.confirm)
            {
                if (settingsSelection == 3) // Back
                    ChangeState(GameState.Menu);
                else
                {
                    // Toggle current item
                    switch (settingsSelection)
                    {
                        case 1: Settings.buffsEnabled = !Settings.buffsEnabled; break;
                        case 2: Settings.audioEnabled = !Settings.audioEnabled; break;
                    }
                }
            }
            if (input.back) ChangeState(GameState.Menu);
        }

        // --- Playing State ---
        private void UpdatePlaying(float dt)
        {
            // Check for pause
            if (inputManager.GetPausePressed())
            {
                pauseSelection = 0;
                ChangeState(GameState.Paused);
                return;
            }

            // Update timer
            timerRemaining -= dt;
            if (timerRemaining <= 0)
            {
                timerRemaining = 0;
                EndGame();
                return;
            }

            // Update teleporter cooldowns
            if (currentMap.teleporterCooldowns != null)
            {
                for (int i = 0; i < currentMap.teleporterCooldowns.Length; i++)
                {
                    if (currentMap.teleporterCooldowns[i] > 0)
                        currentMap.teleporterCooldowns[i] = Mathf.Max(0, currentMap.teleporterCooldowns[i] - dt);
                }
            }

            // Update players
            for (int i = 0; i < players.Count; i++)
            {
                var player = players[i];
                var input = inputManager.GetPlayerInput(player.Index);
                player.Update(dt, input,
                    currentMap.solidPlatforms,
                    currentMap.passthroughPlatforms,
                    currentMap.tiltedPlatforms,
                    currentMap.trampolines,
                    currentMap.teleporters,
                    currentMap.teleporterCooldowns);

                // Set map teleporter cooldown
                if (player.LastTeleportPair >= 0)
                {
                    int idx = player.LastTeleportPair;
                    if (idx < currentMap.teleporterCooldowns.Length)
                    {
                        currentMap.teleporterCooldowns[idx] = GameConstants.TELEPORT_MAP_COOLDOWN;
                        PlaySound("teleport", 0.4f);
                    }
                }

                // Keep in bounds
                if (player.X < 0) player.X = 0;
                if (player.X > currentMap.width - player.Width)
                    player.X = currentMap.width - player.Width;
                if (player.Y > currentMap.height)
                {
                    // Respawn
                    var sp = currentMap.spawnPoints[player.Index % currentMap.spawnPoints.Length];
                    player.Respawn(sp.x, sp.y);
                }
            }

            // Check tagging
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (!p.IsIt) continue;

                for (int j = 0; j < players.Count; j++)
                {
                    if (i == j) continue;
                    if (p.CanTag(players[j]))
                    {
                        p.Tag(players[j]);
                        PlaySound("swap", 0.5f);
                        break;
                    }
                }
            }

            // Shield item spawning
            if (Settings.buffsEnabled)
            {
                itemSpawnTimer -= dt;
                if (itemSpawnTimer <= 0 && shieldItems.Count < GameConstants.MAX_SHIELD_ITEMS)
                {
                    itemSpawnTimer = Random.Range(GameConstants.SHIELD_SPAWN_MIN, GameConstants.SHIELD_SPAWN_MAX);
                    SpawnShieldItem();
                }

                // Update and check shield pickups
                for (int i = shieldItems.Count - 1; i >= 0; i--)
                {
                    var item = shieldItems[i];
                    item.timer -= dt;
                    if (item.timer <= 0)
                    {
                        shieldItems.RemoveAt(i);
                        continue;
                    }

                    // Check player pickup
                    bool picked = false;
                    for (int j = 0; j < players.Count; j++)
                    {
                        var p = players[j];
                        float dx = (p.X + p.Width / 2f) - item.x;
                        float dy = (p.Y + p.Height / 2f) - item.y;
                        float distSq = dx * dx + dy * dy;
                        float rangeSq = GameConstants.SHIELD_PICKUP_RANGE * GameConstants.SHIELD_PICKUP_RANGE;

                        if (distSq < rangeSq && p.ShieldTimer <= 0)
                        {
                            p.ActivateShield();
                            picked = true;
                            break;
                        }
                    }

                    if (picked) shieldItems.RemoveAt(i);
                }
            }

            // Update camera
            UpdateGameCamera(dt);
        }

        private void SpawnShieldItem()
        {
            if (currentMap.solidPlatforms == null) return;

            // Find good platforms (non-tilted, not too large, above ground)
            var good = new List<PlatformData>();
            foreach (var plat in currentMap.solidPlatforms)
            {
                if (plat.angle != 0) continue;
                if (plat.h >= 100) continue;
                if (plat.y < 100) continue;
                if (plat.passthrough) continue;
                good.Add(plat);
            }

            if (good.Count == 0) return;

            var chosen = good[Random.Range(0, good.Count)];
            float ix = chosen.x - chosen.w / 2f + Random.value * chosen.w;
            float iy = chosen.y - chosen.h / 2f - 20;

            shieldItems.Add(new ShieldItem { x = ix, y = iy, timer = GameConstants.SHIELD_EXPIRE_TIME });
        }

        private void UpdateGameCamera(float dt)
        {
            var positions = new Vector2[players.Count];
            var sizes = new Vector2[players.Count];
            for (int i = 0; i < players.Count; i++)
            {
                positions[i] = new Vector2(players[i].X, players[i].Y);
                sizes[i] = new Vector2(players[i].Width, players[i].Height);
            }
            gameCamera.UpdateCamera(positions, sizes, dt);
        }

        // --- Paused State ---
        private void UpdatePaused(float dt)
        {
            var input = inputManager.GetMenuInput();

            if (input.up) pauseSelection = ((pauseSelection - 1) + 2) % 2;
            if (input.down) pauseSelection = (pauseSelection + 1) % 2;

            if (input.confirm)
            {
                if (pauseSelection == 0) ChangeState(GameState.Playing); // Resume
                else ChangeState(GameState.Menu); // Quit to menu
            }

            if (input.back) ChangeState(GameState.Playing); // Resume
        }

        // --- Win State ---
        private void UpdateWin(float dt)
        {
            var input = inputManager.GetMenuInput();

            if (input.up) winSelection = ((winSelection - 1) + 2) % 2;
            if (input.down) winSelection = (winSelection + 1) % 2;

            if (input.confirm)
            {
                if (winSelection == 0) StartGame(); // Play again
                else ChangeState(GameState.Menu);
            }

            if (input.back) ChangeState(GameState.Menu);
        }

        // --- Game Flow ---
        public void StartGame()
        {
            currentMap = MapDatabase.GetMap(Settings.mapIndex);
            currentMap.InitializeCooldowns();
            gameCamera.Initialize(currentMap.width, currentMap.height);
            timerRemaining = Settings.timer;
            itemSpawnTimer = 10f;
            shieldItems.Clear();

            // Create players
            players.Clear();
            int numPlayers = Settings.numPlayers;
            for (int i = 0; i < numPlayers; i++)
            {
                var sp = currentMap.spawnPoints[i % currentMap.spawnPoints.Length];
                var player = new PlayerController(i, sp.x, sp.y, currentMap.teleporters.Length);
                players.Add(player);
            }

            // Randomly pick who is "it"
            int itIdx = Random.Range(0, players.Count);
            players[itIdx].IsIt = true;

            ChangeState(GameState.Playing);
            PlaySound("start", 0.5f);
        }

        private void EndGame()
        {
            // Rank players by IT time (ascending - least time wins)
            rankedPlayers = new List<PlayerController>(players);
            rankedPlayers.Sort((a, b) => a.ItTime.CompareTo(b.ItTime));

            winSelection = 0;
            ChangeState(GameState.Win);
        }

        public void ChangeState(GameState newState)
        {
            CurrentState = newState;
        }
    }
}
