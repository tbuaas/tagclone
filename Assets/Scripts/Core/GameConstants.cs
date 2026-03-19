using UnityEngine;

namespace TagGame.Core
{
    /// <summary>
    /// All game constants ported exactly from the PyGame version.
    /// These values define game feel and MUST match the original.
    /// </summary>
    public static class GameConstants
    {
        // Display
        public const int SCREEN_WIDTH = 1280;
        public const int SCREEN_HEIGHT = 720;
        public const int FPS = 60;
        public const string GAME_TITLE = "Tag!";

        // Physics (from Construct 3 objectbank - actual game values)
        public const float GRAVITY = 2000f;
        public const float JUMP_VELOCITY = -1000f;
        public const float MOVE_SPEED = 600f;
        public const float MAX_FALL_SPEED = 1000f;
        public const float ACCELERATION = 2000f;
        public const float DECELERATION = 2000f;
        public const float PLAYER_WIDTH = 50f;
        public const float PLAYER_HEIGHT = 65f;
        public const float TRAMPOLINE_VELOCITY = -1800f;

        // Variable jump: release early for 40% of max height
        public const float MIN_JUMP_VELOCITY_FACTOR = 0.4f;

        // Collision tolerance
        public const float LANDING_TOLERANCE = 4f;
        public const float STEP_UP_HEIGHT = 16f;

        // Game world
        public const float WORLD_WIDTH = 6000f;
        public const float WORLD_HEIGHT = 2500f;

        // Play area boundaries (inner edges of walls — all maps share these)
        // Left wall: center=331, rotated 90°, h=1547 → right edge = 331 + 1547/2 ≈ 1105
        // Right wall: center=5720, rotated 270°, h=1665 → left edge = 5720 - 1665/2 ≈ 4888
        public const float PLAY_AREA_LEFT = 1105f;
        public const float PLAY_AREA_RIGHT = 4888f;

        // Tag mechanics
        public const float TAG_COOLDOWN = 1.5f;
        public const float TAG_RADIUS = 70f;
        public const float SHIELD_DURATION = 3.0f;
        public const float SHIELD_PICKUP_RANGE = 40f;
        public const float SHIELD_EXPIRE_TIME = 30f;
        public const int MAX_SHIELD_ITEMS = 3;
        public const float SHIELD_SPAWN_MIN = 12f;
        public const float SHIELD_SPAWN_MAX = 20f;

        // Timer options
        public static readonly int[] TIMER_OPTIONS = { 60, 120, 180, 240 };
        public const int DEFAULT_TIMER = 120;

        // Players
        public const int MIN_PLAYERS = 2;
        public const int MAX_PLAYERS = 10;

        // Camera
        public const float CAMERA_PADDING = 400f;
        public const float CAMERA_ZOOM_LERP = 3.0f;
        public const float CAMERA_POSITION_LERP = 4.0f;
        public const float CAMERA_MAX_ZOOM_MULTIPLIER = 1.2f;

        // Teleporter
        public const float TELEPORT_PLAYER_COOLDOWN = 1.0f;
        public const float TELEPORT_MAP_COOLDOWN = 5.0f;

        // Input
        public const float GAMEPAD_DEADZONE = 0.3f;

        // Animation
        public const float ANIM_SPEED_RUN = 48f;
        public const float ANIM_SPEED_JUMP = 24f;
        public const float ANIM_SPEED_FALL = 24f;
        public const float ANIM_SPEED_IDLE = 24f;

        // Dust particles
        public const float DUST_SPAWN_INTERVAL = 0.05f;
        public const float DUST_MIN_VX = 100f;
        public const float DUST_LIFE_MIN = 0.25f;
        public const float DUST_LIFE_MAX = 0.5f;
        public const float DUST_SIZE_MIN = 4f;
        public const float DUST_SIZE_MAX = 8f;

        // Player colors (RGB, matching PyGame constants exactly)
        public static readonly Color[] PLAYER_COLORS = {
            new Color(220f/255f, 50f/255f, 50f/255f),     // Red
            new Color(50f/255f, 100f/255f, 220f/255f),     // Blue
            new Color(220f/255f, 200f/255f, 50f/255f),     // Yellow
            new Color(50f/255f, 180f/255f, 80f/255f),      // Green
            new Color(230f/255f, 130f/255f, 30f/255f),     // Orange
            new Color(160f/255f, 50f/255f, 200f/255f),     // Purple
            new Color(50f/255f, 200f/255f, 220f/255f),     // Cyan
            new Color(230f/255f, 100f/255f, 180f/255f),    // Pink
            new Color(140f/255f, 230f/255f, 40f/255f),     // Lime
            new Color(0f/255f, 160f/255f, 160f/255f),      // Teal
        };

        public static readonly string[] PLAYER_COLOR_NAMES = {
            "Red", "Blue", "Yellow", "Green", "Orange",
            "Purple", "Cyan", "Pink", "Lime", "Teal"
        };

        // Tint colors used to generate extra skins from blue base (RGB values)
        public static readonly Color[] EXTRA_SKIN_TINT_COLORS = {
            new Color(230f/255f, 130f/255f, 30f/255f),     // Orange
            new Color(160f/255f, 50f/255f, 200f/255f),     // Purple
            new Color(50f/255f, 200f/255f, 220f/255f),     // Cyan
            new Color(230f/255f, 100f/255f, 180f/255f),    // Pink
            new Color(140f/255f, 230f/255f, 40f/255f),     // Lime
            new Color(0f/255f, 160f/255f, 160f/255f),      // Teal
        };

        // Base skin names that have actual sprite sheets
        public static readonly string[] BASE_SKIN_NAMES = { "red", "blue", "yellow", "green" };

        // All skin names including generated ones
        public static readonly string[] ALL_SKIN_NAMES = {
            "red", "blue", "yellow", "green",
            "orange", "purple", "cyan", "pink", "lime", "teal"
        };
    }
}
