using UnityEngine;
using TagGame.Core;
using TagGame.Player;
using TagGame.World;

namespace TagGame.UI
{
    /// <summary>
    /// Renders all game UI using Unity's IMGUI (OnGUI) system.
    /// Attach to the GameManager GameObject.
    /// Reads state from GameManager.Instance to draw the appropriate screen.
    /// </summary>
    public class UIRenderer : MonoBehaviour
    {
        // Cached textures for color swatches and backgrounds
        private Texture2D whiteTexture;
        private Texture2D[] playerColorTextures;
        private Texture2D highlightTexture;
        private Texture2D panelTexture;
        private Texture2D darkOverlayTexture;
        private Texture2D itBackgroundTexture;
        private Texture2D shieldIndicatorTexture;
        private Texture2D highlightBorderTexture;
        private Texture2D highlightAccentTexture;
        private Texture2D goldRowTexture;

        // Cached GUIStyles (initialized once)
        private GUIStyle titleStyle;
        private GUIStyle headingStyle;
        private GUIStyle bodyStyle;
        private GUIStyle smallStyle;
        private GUIStyle selectedStyle;
        private GUIStyle centeredBodyStyle;
        private GUIStyle centeredSmallStyle;
        private GUIStyle hudTimerStyle;
        private GUIStyle hudLabelStyle;
        private GUIStyle hudSmallStyle;
        private bool stylesInitialized;

        // Layout constants
        private const float PANEL_ALPHA = 0.85f;
        private const float OVERLAY_ALPHA = 0.7f;
        private const float SWATCH_SIZE = 20f;
        private const float ITEM_HEIGHT = 40f;
        private const float SECTION_GAP = 10f;

        private static readonly Color HIGHLIGHT_COLOR = new Color(1f, 0.84f, 0f); // Gold
        private static readonly Color PANEL_COLOR = new Color(0.1f, 0.1f, 0.15f, PANEL_ALPHA);
        private static readonly Color IT_BG_COLOR = new Color(0.8f, 0.15f, 0.15f, 0.9f);
        private static readonly Color SHIELD_COLOR = new Color(0.3f, 0.5f, 1f);

        private void Awake()
        {
            CreateTextures();
        }

        private void OnDestroy()
        {
            DestroyTextures();
        }

        private void CreateTextures()
        {
            whiteTexture = MakeSolidTexture(Color.white);
            highlightTexture = MakeSolidTexture(HIGHLIGHT_COLOR);
            panelTexture = MakeSolidTexture(PANEL_COLOR);
            darkOverlayTexture = MakeSolidTexture(new Color(0f, 0f, 0f, OVERLAY_ALPHA));
            itBackgroundTexture = MakeSolidTexture(IT_BG_COLOR);
            shieldIndicatorTexture = MakeSolidTexture(SHIELD_COLOR);

            highlightBorderTexture = MakeSolidTexture(
                new Color(HIGHLIGHT_COLOR.r, HIGHLIGHT_COLOR.g, HIGHLIGHT_COLOR.b, 0.25f));
            highlightAccentTexture = MakeSolidTexture(
                new Color(HIGHLIGHT_COLOR.r, HIGHLIGHT_COLOR.g, HIGHLIGHT_COLOR.b, 0.8f));
            goldRowTexture = MakeSolidTexture(new Color(1f, 0.84f, 0f, 0.15f));

            playerColorTextures = new Texture2D[GameConstants.PLAYER_COLORS.Length];
            for (int i = 0; i < GameConstants.PLAYER_COLORS.Length; i++)
                playerColorTextures[i] = MakeSolidTexture(GameConstants.PLAYER_COLORS[i]);
        }

        private void DestroyTextures()
        {
            DestroyTex(whiteTexture);
            DestroyTex(highlightTexture);
            DestroyTex(panelTexture);
            DestroyTex(darkOverlayTexture);
            DestroyTex(itBackgroundTexture);
            DestroyTex(shieldIndicatorTexture);
            DestroyTex(highlightBorderTexture);
            DestroyTex(highlightAccentTexture);
            DestroyTex(goldRowTexture);
            if (playerColorTextures != null)
                foreach (var t in playerColorTextures) DestroyTex(t);
        }

        private static void DestroyTex(Texture2D tex)
        {
            if (tex != null) Destroy(tex);
        }

        private static Texture2D MakeSolidTexture(Color color)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            var pixels = new Color[] { color, color, color, color };
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private void InitStyles()
        {
            if (stylesInitialized) return;
            stylesInitialized = true;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 48,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            headingStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 32,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = Color.white }
            };

            centeredBodyStyle = new GUIStyle(bodyStyle)
            {
                alignment = TextAnchor.MiddleCenter
            };

            smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.7f, 0.7f, 0.7f) }
            };

            centeredSmallStyle = new GUIStyle(smallStyle)
            {
                alignment = TextAnchor.MiddleCenter
            };

            selectedStyle = new GUIStyle(bodyStyle)
            {
                fontStyle = FontStyle.Bold,
                normal = { textColor = HIGHLIGHT_COLOR }
            };

            hudTimerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 36,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            hudLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = Color.white }
            };

            hudSmallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = Color.white }
            };
        }

        private void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            InitStyles();

            switch (gm.CurrentState)
            {
                case GameState.Menu:
                    DrawMenu(gm);
                    break;
                case GameState.LevelSelect:
                    DrawLevelSelect(gm);
                    break;
                case GameState.Settings:
                    DrawSettings(gm);
                    break;
                case GameState.Playing:
                    DrawHUD(gm);
                    break;
                case GameState.Paused:
                    DrawHUD(gm);
                    DrawPause(gm);
                    break;
                case GameState.Win:
                    DrawWin(gm);
                    break;
            }
        }

        // ─────────────────────────────────────────────
        //  MENU SCREEN
        // ─────────────────────────────────────────────
        private void DrawMenu(GameManager gm)
        {
            float sw = Screen.width;
            float sh = Screen.height;
            float panelW = 400f;
            float panelH = 340f;
            float panelX = (sw - panelW) * 0.5f;
            float panelY = (sh - panelH) * 0.5f - 20f;

            DrawPanel(panelX, panelY, panelW, panelH);

            // Title
            GUI.Label(new Rect(0, panelY + 20f, sw, 60f), "TAG!", titleStyle);

            // Menu items
            string[] items = { "Play", "Settings", "Quit" };
            float itemsY = panelY + 100f;

            for (int i = 0; i < items.Length; i++)
            {
                float iy = itemsY + i * (ITEM_HEIGHT + SECTION_GAP);
                bool selected = gm.MenuSelection == i;
                DrawMenuItem(panelX + 20f, iy, panelW - 40f, ITEM_HEIGHT, items[i], selected);
            }

            // Controller hint
            GUI.Label(
                new Rect(0, panelY + panelH - 50f, sw, 24f),
                "A/Enter: Select    B/Esc: Quit",
                centeredSmallStyle
            );

            // Gamepad count
            int gpCount = gm.InputMgr != null ? gm.InputMgr.ConnectedGamepadCount : 0;
            GUI.Label(
                new Rect(0, panelY + panelH - 28f, sw, 20f),
                $"Gamepads connected: {gpCount}",
                centeredSmallStyle
            );
        }

        // ─────────────────────────────────────────────
        //  LEVEL SELECT SCREEN
        // ─────────────────────────────────────────────
        private void DrawLevelSelect(GameManager gm)
        {
            float sw = Screen.width;
            float sh = Screen.height;
            float panelW = 520f;
            float panelH = sh - 60f;
            float panelX = (sw - panelW) * 0.5f;
            float panelY = 30f;

            DrawPanel(panelX, panelY, panelW, panelH);

            float cx = panelX + 20f;
            float cw = panelW - 40f;
            float y = panelY + 15f;

            // Title
            GUI.Label(new Rect(0, y, sw, 44f), "GAME SETUP", headingStyle);
            y += 52f;

            var settings = gm.Settings;
            int sec = gm.LevelSelectSection;

            // Section 0: Players
            DrawMenuItem(cx, y, cw, ITEM_HEIGHT,
                $"\u25C0  Players: {settings.numPlayers}  \u25B6", sec == 0);
            y += ITEM_HEIGHT + SECTION_GAP;

            // Section 1: Map
            string mapName = MapDatabase.GetMap(settings.mapIndex).name;
            DrawMenuItem(cx, y, cw, ITEM_HEIGHT,
                $"\u25C0  Map: {mapName}  \u25B6", sec == 1);
            y += ITEM_HEIGHT + SECTION_GAP + 4f;

            // Section 2: Player list
            bool playerListSelected = sec == 2;
            float listStartY = y;

            var listLabelStyle = playerListSelected
                ? new GUIStyle(selectedStyle) { fontSize = 20 }
                : new GUIStyle(bodyStyle) { fontSize = 20 };
            GUI.Label(new Rect(cx, y, cw, 28f), "Players:", listLabelStyle);
            y += 30f;

            if (playerListSelected)
                DrawHighlightBox(cx - 4f, listStartY - 4f, cw + 8f,
                    30f + settings.numPlayers * 26f + 8f);

            for (int i = 0; i < settings.numPlayers; i++)
            {
                float rowY = y + i * 26f;
                // Color swatch
                DrawColorSwatch(cx + 8f, rowY + 3f, SWATCH_SIZE, SWATCH_SIZE, i);

                // Player info
                string controlDesc = gm.InputMgr != null
                    ? gm.InputMgr.GetControlDescription(i)
                    : $"Player {i + 1}";
                string playerText = $"P{i + 1} {GameConstants.PLAYER_COLOR_NAMES[i]}  -  {controlDesc}";

                var rowStyle = new GUIStyle(smallStyle) { normal = { textColor = Color.white } };
                GUI.Label(new Rect(cx + 36f, rowY, cw - 44f, 24f), playerText, rowStyle);
            }
            y += settings.numPlayers * 26f + SECTION_GAP + 4f;

            // Section 3: START
            DrawMenuItem(cx, y, cw, ITEM_HEIGHT, "START", sec == 3);
            y += ITEM_HEIGHT + SECTION_GAP;

            // Section 4: BACK
            DrawMenuItem(cx, y, cw, ITEM_HEIGHT, "BACK", sec == 4);

            // Hint at bottom
            GUI.Label(
                new Rect(0, panelY + panelH - 30f, sw, 22f),
                "\u2190/\u2192: Adjust    \u2191/\u2193: Navigate    A/Enter: Confirm    B/Esc: Back",
                centeredSmallStyle
            );
        }

        // ─────────────────────────────────────────────
        //  SETTINGS SCREEN
        // ─────────────────────────────────────────────
        private void DrawSettings(GameManager gm)
        {
            float sw = Screen.width;
            float sh = Screen.height;
            float panelW = 440f;
            float panelH = 320f;
            float panelX = (sw - panelW) * 0.5f;
            float panelY = (sh - panelH) * 0.5f;

            DrawPanel(panelX, panelY, panelW, panelH);

            float cx = panelX + 20f;
            float cw = panelW - 40f;
            float y = panelY + 15f;

            GUI.Label(new Rect(0, y, sw, 44f), "SETTINGS", headingStyle);
            y += 56f;

            var settings = gm.Settings;
            int sel = gm.SettingsSelection;

            // Item 0: Timer
            DrawMenuItem(cx, y, cw, ITEM_HEIGHT,
                $"\u25C0  Timer: {settings.timer}s  \u25B6", sel == 0);
            y += ITEM_HEIGHT + SECTION_GAP;

            // Item 1: Buffs
            DrawMenuItem(cx, y, cw, ITEM_HEIGHT,
                $"Buffs: {(settings.buffsEnabled ? "ON" : "OFF")}", sel == 1);
            y += ITEM_HEIGHT + SECTION_GAP;

            // Item 2: Audio
            DrawMenuItem(cx, y, cw, ITEM_HEIGHT,
                $"Audio: {(settings.audioEnabled ? "ON" : "OFF")}", sel == 2);
            y += ITEM_HEIGHT + SECTION_GAP;

            // Item 3: Back
            DrawMenuItem(cx, y, cw, ITEM_HEIGHT, "BACK", sel == 3);

            GUI.Label(
                new Rect(0, panelY + panelH - 30f, sw, 22f),
                "\u2190/\u2192: Change    A/Enter: Toggle    B/Esc: Back",
                centeredSmallStyle
            );
        }

        // ─────────────────────────────────────────────
        //  PLAYING HUD
        // ─────────────────────────────────────────────
        private void DrawHUD(GameManager gm)
        {
            float sw = Screen.width;
            var players = gm.Players;
            if (players == null) return;

            // Timer at top center
            int totalSec = Mathf.CeilToInt(gm.TimerRemaining);
            int min = totalSec / 60;
            int sec = totalSec % 60;
            string timerText = $"{min:D2}:{sec:D2}";

            // Timer background
            float timerW = 140f;
            float timerH = 48f;
            float timerX = (sw - timerW) * 0.5f;
            DrawPanel(timerX, 6f, timerW, timerH);
            GUI.Label(new Rect(timerX, 8f, timerW, timerH), timerText, hudTimerStyle);

            // Player panels around screen edges
            int count = players.Count;
            float panelW = 170f;
            float panelH2 = 62f;
            float margin = 8f;

            for (int i = 0; i < count; i++)
            {
                float px, py;
                ComputePlayerPanelPosition(i, count, sw, Screen.height,
                    panelW, panelH2, margin, out px, out py);
                DrawPlayerPanel(px, py, panelW, panelH2, players[i]);
            }

            // Pause hint
            GUI.Label(
                new Rect(0, Screen.height - 24f, sw, 20f),
                "Press Start / Esc to pause",
                centeredSmallStyle
            );
        }

        private void ComputePlayerPanelPosition(int index, int count,
            float sw, float sh, float pw, float ph, float margin,
            out float x, out float y)
        {
            // Distribute panels: left column, right column, bottom-left, bottom-right
            int half = (count + 1) / 2;

            if (index < half)
            {
                // Left side, stacked vertically
                x = margin;
                y = 60f + index * (ph + margin);
            }
            else
            {
                // Right side, stacked vertically
                x = sw - pw - margin;
                y = 60f + (index - half) * (ph + margin);
            }
        }

        private void DrawPlayerPanel(float x, float y, float w, float h, PlayerController player)
        {
            int idx = player.Index;
            bool isIt = player.IsIt;

            // Background
            GUI.DrawTexture(new Rect(x, y, w, h), isIt ? itBackgroundTexture : panelTexture);

            float cx = x + 6f;
            float cy = y + 4f;

            // Color swatch + player number
            DrawColorSwatch(cx, cy + 2f, 16f, 16f, idx);

            string nameLabel = $"P{idx + 1} {GameConstants.PLAYER_COLOR_NAMES[idx]}";
            GUI.Label(new Rect(cx + 22f, cy, w - 30f, 20f), nameLabel, hudLabelStyle);

            // IT indicator
            if (isIt)
            {
                var itStyle = new GUIStyle(hudLabelStyle)
                {
                    alignment = TextAnchor.MiddleRight,
                    normal = { textColor = new Color(1f, 1f, 0.6f) }
                };
                GUI.Label(new Rect(x, cy, w - 8f, 20f), "IT!", itStyle);
            }

            // IT time
            cy += 20f;
            GUI.Label(new Rect(cx + 2f, cy, w - 12f, 18f),
                $"IT Time: {player.ItTime:F1}s", hudSmallStyle);

            // Shield indicator
            if (player.HasShield)
            {
                cy += 18f;
                GUI.DrawTexture(new Rect(cx + 2f, cy + 2f, 12f, 12f), shieldIndicatorTexture);
                var shieldStyle = new GUIStyle(hudSmallStyle)
                {
                    normal = { textColor = SHIELD_COLOR }
                };
                GUI.Label(new Rect(cx + 18f, cy, w - 28f, 16f), "SHIELD", shieldStyle);
            }
        }

        // ─────────────────────────────────────────────
        //  PAUSE SCREEN
        // ─────────────────────────────────────────────
        private void DrawPause(GameManager gm)
        {
            float sw = Screen.width;
            float sh = Screen.height;

            // Dark overlay
            GUI.DrawTexture(new Rect(0, 0, sw, sh), darkOverlayTexture);

            float panelW = 360f;
            float panelH = 220f;
            float panelX = (sw - panelW) * 0.5f;
            float panelY = (sh - panelH) * 0.5f;

            DrawPanel(panelX, panelY, panelW, panelH);

            float y = panelY + 20f;
            GUI.Label(new Rect(0, y, sw, 52f), "PAUSED", titleStyle);
            y += 64f;

            float cx = panelX + 40f;
            float cw = panelW - 80f;

            string[] items = { "Resume", "Quit to Menu" };
            for (int i = 0; i < items.Length; i++)
            {
                float iy = y + i * (ITEM_HEIGHT + SECTION_GAP);
                DrawMenuItem(cx, iy, cw, ITEM_HEIGHT, items[i], gm.PauseSelection == i);
            }
        }

        // ─────────────────────────────────────────────
        //  WIN SCREEN
        // ─────────────────────────────────────────────
        private void DrawWin(GameManager gm)
        {
            float sw = Screen.width;
            float sh = Screen.height;

            var ranked = gm.RankedPlayers;
            int rankCount = ranked != null ? ranked.Count : 0;

            float panelW = 480f;
            float panelH = 180f + rankCount * 36f + 100f;
            panelH = Mathf.Min(panelH, sh - 40f);
            float panelX = (sw - panelW) * 0.5f;
            float panelY = (sh - panelH) * 0.5f;

            DrawPanel(panelX, panelY, panelW, panelH);

            float cx = panelX + 24f;
            float cw = panelW - 48f;
            float y = panelY + 16f;

            // Title
            GUI.Label(new Rect(0, y, sw, 56f), "GAME OVER!", titleStyle);
            y += 64f;

            // Ranked list
            for (int i = 0; i < rankCount; i++)
            {
                var p = ranked[i];
                int idx = p.Index;
                float ry = y + i * 36f;

                // Highlight row for #1
                if (i == 0)
                {
                    GUI.DrawTexture(new Rect(cx - 4f, ry, cw + 8f, 32f), goldRowTexture);
                }

                // Position
                string trophy = i == 0 ? "\u2605 " : "  ";
                string posText = $"{trophy}#{i + 1}";

                var posStyle = new GUIStyle(bodyStyle)
                {
                    fontSize = 22,
                    normal = { textColor = i == 0 ? HIGHLIGHT_COLOR : Color.white }
                };
                GUI.Label(new Rect(cx, ry, 64f, 32f), posText, posStyle);

                // Color swatch
                DrawColorSwatch(cx + 68f, ry + 6f, SWATCH_SIZE, SWATCH_SIZE, idx);

                // Name
                GUI.Label(new Rect(cx + 96f, ry, 120f, 32f),
                    GameConstants.PLAYER_COLOR_NAMES[idx], posStyle);

                // IT time
                var timeStyle = new GUIStyle(posStyle) { alignment = TextAnchor.MiddleRight };
                GUI.Label(new Rect(cx + cw - 140f, ry, 136f, 32f),
                    $"{p.ItTime:F1}s", timeStyle);
            }

            y += rankCount * 36f + 16f;

            // Options
            string[] options = { "Play Again", "Main Menu" };
            for (int i = 0; i < options.Length; i++)
            {
                float iy = y + i * (ITEM_HEIGHT + SECTION_GAP);
                DrawMenuItem(cx, iy, cw, ITEM_HEIGHT, options[i], gm.WinSelection == i);
            }
        }

        // ─────────────────────────────────────────────
        //  SHARED DRAWING HELPERS
        // ─────────────────────────────────────────────

        private void DrawPanel(float x, float y, float w, float h)
        {
            GUI.DrawTexture(new Rect(x, y, w, h), panelTexture);
        }

        private void DrawMenuItem(float x, float y, float w, float h, string text, bool selected)
        {
            if (selected)
            {
                DrawHighlightBox(x, y, w, h);
                var style = new GUIStyle(selectedStyle) { alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(x, y, w, h), text, style);
            }
            else
            {
                GUI.Label(new Rect(x, y, w, h), text, centeredBodyStyle);
            }
        }

        private void DrawHighlightBox(float x, float y, float w, float h)
        {
            GUI.DrawTexture(new Rect(x, y, w, h), highlightBorderTexture);
            GUI.DrawTexture(new Rect(x, y, 3f, h), highlightAccentTexture);
        }

        private void DrawColorSwatch(float x, float y, float w, float h, int playerIndex)
        {
            if (playerIndex >= 0 && playerIndex < playerColorTextures.Length)
            {
                GUI.DrawTexture(new Rect(x, y, w, h), playerColorTextures[playerIndex]);
            }
        }

    }
}
