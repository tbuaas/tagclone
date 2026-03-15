using UnityEngine;
using System.Collections.Generic;

namespace TagGame.Player
{
    /// <summary>
    /// Loads player sprite sheets and assembles animation frame arrays.
    /// Extracts individual frames from 3×3 grids, applies the PyGame crop box,
    /// and builds run/jump/fall/idle animations from specific sheet+frame indices.
    ///
    /// Attach to the same GameObject as a SpriteRenderer.
    ///
    /// Textures are loaded via Resources.Load from "Sprites/Players/{skin}_skin-sheet{0-5}".
    /// They must be in Assets/Resources/Sprites/Players/ with Read/Write enabled
    /// (handled automatically by SpriteImportSettings if placed in Assets/Sprites/Players/).
    /// Alternatively, pass pre-loaded Texture2D[] via the overloaded Initialize method.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerAnimator : MonoBehaviour
    {
        // Sprite sheet grid layout
        private const int CELL_SIZE = 512;
        private const int GRID_COLS = 3;
        private const int GRID_ROWS = 3;
        private const int FRAMES_PER_SHEET = GRID_COLS * GRID_ROWS; // 9
        private const int SHEET_COUNT = 6;

        // PyGame crop box applied to each 512×512 cell
        private const int CROP_LEFT = 20;
        private const int CROP_TOP = 30;
        private const int CROP_WIDTH = 440;
        private const int CROP_HEIGHT = 455;

        // Pixels-per-unit matches the texture import setting (1 pixel = 1 Unity unit)
        private const float SPRITE_PPU = 1f;

        /// <summary>Natural sprite width in Unity units (crop width / PPU).</summary>
        public const float NaturalWidth = CROP_WIDTH / SPRITE_PPU;

        /// <summary>Natural sprite height in Unity units (crop height / PPU).</summary>
        public const float NaturalHeight = CROP_HEIGHT / SPRITE_PPU;

        private SpriteRenderer spriteRenderer;

        // Extracted frames indexed by [sheetIndex][frameIndex]
        private Sprite[][] sheetFrames;

        // Assembled animation arrays keyed by animation name
        private Dictionary<string, Sprite[]> animations;

        public bool IsInitialized { get; private set; }
        public SpriteRenderer SpriteRenderer => spriteRenderer;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        /// <summary>
        /// Initialize by loading textures from Resources for the given skin name.
        /// Skin names: "red", "blue", "yellow", "green" (base skins),
        /// or any generated skin name with matching sheet files.
        /// </summary>
        public bool Initialize(string skinName)
        {
            var textures = new Texture2D[SHEET_COUNT];
            for (int i = 0; i < SHEET_COUNT; i++)
            {
                string path = $"Sprites/Players/{skinName}_skin-sheet{i}";
                textures[i] = Resources.Load<Texture2D>(path);
                if (textures[i] == null)
                {
                    Debug.LogError(
                        $"PlayerAnimator: Failed to load texture at Resources/{path}. " +
                        "Ensure textures are in Assets/Resources/Sprites/Players/ with Read/Write enabled.");
                    return false;
                }
            }
            return Initialize(textures);
        }

        /// <summary>
        /// Initialize from pre-loaded textures. Array must contain exactly 6 sheets (sheet0–sheet5).
        /// </summary>
        public bool Initialize(Texture2D[] sheets)
        {
            if (sheets == null || sheets.Length != SHEET_COUNT)
            {
                Debug.LogError($"PlayerAnimator: Requires exactly {SHEET_COUNT} sprite sheet textures.");
                return false;
            }

            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();

            sheetFrames = new Sprite[SHEET_COUNT][];
            for (int s = 0; s < SHEET_COUNT; s++)
            {
                sheetFrames[s] = ExtractFrames(sheets[s], s);
                if (sheetFrames[s] == null)
                    return false;
            }

            AssembleAnimations();
            IsInitialized = true;
            return true;
        }

        /// <summary>
        /// Extract 9 cropped sprites from a 3×3 sprite sheet texture.
        /// Converts from PyGame's top-left origin to Unity's bottom-left origin.
        /// </summary>
        private Sprite[] ExtractFrames(Texture2D texture, int sheetIndex)
        {
            if (!texture.isReadable)
            {
                Debug.LogError(
                    $"PlayerAnimator: Texture '{texture.name}' is not readable. " +
                    "Enable Read/Write in texture import settings.");
                return null;
            }

            int texHeight = texture.height;
            var frames = new Sprite[FRAMES_PER_SHEET];

            for (int i = 0; i < FRAMES_PER_SHEET; i++)
            {
                int col = i % GRID_COLS;
                int row = i / GRID_COLS;

                // Cell origin in Unity texture coords (bottom-left origin)
                float cellX = col * CELL_SIZE;
                float cellY = texHeight - (row + 1) * CELL_SIZE;

                // Convert PyGame crop (top-left origin) to Unity crop (bottom-left origin)
                float cropX = cellX + CROP_LEFT;
                float cropY = cellY + (CELL_SIZE - CROP_TOP - CROP_HEIGHT);

                var rect = new Rect(cropX, cropY, CROP_WIDTH, CROP_HEIGHT);
                var pivot = new Vector2(0.5f, 0f); // bottom-center

                frames[i] = Sprite.Create(texture, rect, pivot, SPRITE_PPU);
                frames[i].name = $"sheet{sheetIndex}_frame{i}";
            }

            return frames;
        }

        /// <summary>
        /// Build the 4 animation arrays from specific sheet+frame index sequences.
        /// Frame assembly matches the original PyGame source exactly.
        /// </summary>
        private void AssembleAnimations()
        {
            animations = new Dictionary<string, Sprite[]>(4);

            // run (24 frames @ 48fps): sheet5[0-8] + sheet4[0-8] + sheet3[0-5]
            var run = new Sprite[24];
            for (int i = 0; i < 9; i++) run[i] = sheetFrames[5][i];
            for (int i = 0; i < 9; i++) run[9 + i] = sheetFrames[4][i];
            for (int i = 0; i < 6; i++) run[18 + i] = sheetFrames[3][i];
            animations["run"] = run;

            // jump (12 frames @ 24fps): sheet3[6-8] + sheet2[0-8]
            var jump = new Sprite[12];
            for (int i = 0; i < 3; i++) jump[i] = sheetFrames[3][6 + i];
            for (int i = 0; i < 9; i++) jump[3 + i] = sheetFrames[2][i];
            animations["jump"] = jump;

            // fall (12 frames @ 24fps): sheet1[0-8] + sheet0[0-2]
            var fall = new Sprite[12];
            for (int i = 0; i < 9; i++) fall[i] = sheetFrames[1][i];
            for (int i = 0; i < 3; i++) fall[9 + i] = sheetFrames[0][i];
            animations["fall"] = fall;

            // idle (12 frames @ 24fps): sheet3[6] + sheet0[3-8] + sheet0[7-3] (bounce back)
            var idle = new Sprite[12];
            idle[0] = sheetFrames[3][6];
            for (int i = 0; i < 6; i++) idle[1 + i] = sheetFrames[0][3 + i];   // 3,4,5,6,7,8
            for (int i = 0; i < 5; i++) idle[7 + i] = sheetFrames[0][7 - i];   // 7,6,5,4,3
            animations["idle"] = idle;
        }

        /// <summary>Get the sprite for a specific animation name and frame index.</summary>
        public Sprite GetFrame(string animationName, int frameIndex)
        {
            if (!IsInitialized || animations == null)
                return null;
            if (!animations.TryGetValue(animationName, out var frames))
                return null;
            if (frameIndex < 0 || frameIndex >= frames.Length)
                return null;
            return frames[frameIndex];
        }

        /// <summary>Get total frame count for an animation.</summary>
        public int GetFrameCount(string animationName)
        {
            if (!IsInitialized || animations == null)
                return 0;
            return animations.TryGetValue(animationName, out var frames) ? frames.Length : 0;
        }

        /// <summary>
        /// Update the SpriteRenderer with the correct animation frame and facing direction.
        /// Call once per frame from PlayerVisual.
        /// </summary>
        public void UpdateSprite(string animationName, int frameIndex, bool facingRight)
        {
            if (!IsInitialized) return;

            var frame = GetFrame(animationName, frameIndex);
            if (frame != null)
                spriteRenderer.sprite = frame;

            spriteRenderer.flipX = !facingRight;
        }

        /// <summary>
        /// Apply a color tint (used for generated skins, player indices 4–9).
        /// Sets SpriteRenderer.color which multiplies with the sprite texture.
        /// </summary>
        public void SetTintColor(Color tint)
        {
            if (spriteRenderer != null)
                spriteRenderer.color = tint;
        }

        /// <summary>Reset tint to white (no tinting).</summary>
        public void ClearTint()
        {
            if (spriteRenderer != null)
                spriteRenderer.color = Color.white;
        }
    }
}
