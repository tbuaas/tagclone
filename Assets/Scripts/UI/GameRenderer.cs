using System.Collections.Generic;
using UnityEngine;
using TagGame.Core;
using TagGame.Player;
using TagGame.World;

namespace TagGame.UI
{
    /// <summary>
    /// Bridges GameManager logic with the visual layer.
    /// Creates and manages PlayerVisual instances, MapRenderer, and coordinates
    /// between the logical game state and Unity's rendering.
    /// Attach to the same GameObject as GameManager.
    /// </summary>
    public class GameRenderer : MonoBehaviour
    {
        private GameManager gm;
        private MapRenderer mapRenderer;
        private List<PlayerVisual> playerVisuals = new List<PlayerVisual>();
        private UnityEngine.Camera mainCamera;
        private GameState lastRenderedState = GameState.Menu;

        // Track shield items so we can diff adds/removes
        private HashSet<int> activeShieldIds = new HashSet<int>();

        private void Awake()
        {
            gm = GetComponent<GameManager>();
        }

        private void Start()
        {
            // Setup main camera
            mainCamera = UnityEngine.Camera.main;
            if (mainCamera == null)
            {
                var camObj = new GameObject("MainCamera");
                mainCamera = camObj.AddComponent<UnityEngine.Camera>();
                camObj.tag = "MainCamera";
            }
            mainCamera.orthographic = true;
            mainCamera.backgroundColor = new Color(0.1f, 0.1f, 0.15f);
            mainCamera.orthographicSize = GameConstants.SCREEN_HEIGHT / 2f;
            mainCamera.transform.position = new Vector3(
                GameConstants.SCREEN_WIDTH / 2f,
                -GameConstants.SCREEN_HEIGHT / 2f,
                -10f
            );

            // Create MapRenderer on a child object
            var worldObj = new GameObject("WorldRoot");
            mapRenderer = worldObj.AddComponent<MapRenderer>();
        }

        private void LateUpdate()
        {
            if (gm == null) return;

            var state = gm.CurrentState;

            // Detect state changes
            if (state != lastRenderedState)
            {
                OnStateChanged(lastRenderedState, state);
                lastRenderedState = state;
            }

            if (state == GameState.Playing || state == GameState.Paused)
            {
                UpdatePlayingVisuals();
            }
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            if (to == GameState.Playing && from != GameState.Paused)
            {
                SetupGameVisuals();
            }
            else if (to == GameState.Menu)
            {
                if (from == GameState.Playing || from == GameState.Paused)
                {
                    CleanupGameVisuals();
                }
            }
        }

        private void SetupGameVisuals()
        {
            CleanupGameVisuals();

            // Render the map
            if (gm.CurrentMap != null)
            {
                mapRenderer.RenderMap(gm.CurrentMap);
            }

            // Create player visuals
            foreach (var player in gm.Players)
            {
                var playerObj = new GameObject($"Player_{player.Index}_{player.ColorName}");
                var visual = playerObj.AddComponent<PlayerVisual>();
                visual.Initialize(player);
                playerVisuals.Add(visual);
            }
        }

        private void CleanupGameVisuals()
        {
            foreach (var pv in playerVisuals)
            {
                if (pv != null)
                    Destroy(pv.gameObject);
            }
            playerVisuals.Clear();
            activeShieldIds.Clear();

            if (mapRenderer != null)
                mapRenderer.Cleanup();
        }

        private void UpdatePlayingVisuals()
        {
            // Update camera based on GameCamera logic
            var cam = gm.Camera;
            if (cam != null && mainCamera != null)
            {
                float viewWidth = (float)Screen.width / cam.Zoom;
                float viewHeight = (float)Screen.height / cam.Zoom;

                mainCamera.orthographicSize = viewHeight / 2f;
                mainCamera.transform.position = new Vector3(
                    cam.X + viewWidth / 2f,
                    -(cam.Y + viewHeight / 2f),
                    -10f
                );
            }

            // Sync shield item visuals with game state
            if (mapRenderer != null && gm.ShieldItems != null)
            {
                SyncShieldItems(gm.ShieldItems);
            }
        }

        private void SyncShieldItems(List<GameManager.ShieldItem> items)
        {
            // Build set of current item hashes
            var currentIds = new HashSet<int>();
            for (int i = 0; i < items.Count; i++)
            {
                int id = items[i].GetHashCode();
                currentIds.Add(id);
                if (!activeShieldIds.Contains(id))
                {
                    mapRenderer.AddShieldItem(id, items[i].x, items[i].y);
                    activeShieldIds.Add(id);
                }
            }

            // Remove items no longer in list
            var toRemove = new List<int>();
            foreach (var id in activeShieldIds)
            {
                if (!currentIds.Contains(id))
                    toRemove.Add(id);
            }
            foreach (var id in toRemove)
            {
                mapRenderer.RemoveShieldItem(id);
                activeShieldIds.Remove(id);
            }
        }

        public List<PlayerVisual> GetPlayerVisuals() => playerVisuals;
    }
}
