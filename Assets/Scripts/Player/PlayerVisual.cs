using UnityEngine;
using TagGame.Core;

namespace TagGame.Player
{
    /// <summary>
    /// Manages the full visual representation of a player character.
    ///
    /// Structure created at initialization:
    ///   PlayerRoot (this component, handles positioning)
    ///   ├── Sprite    (PlayerAnimator + SpriteRenderer, scaled to match game pixel size)
    ///   ├── ItGlow    (SpriteRenderer, pulsing red circle when player is "it")
    ///   ├── ShieldBubble (SpriteRenderer, blue circle when shielded)
    ///   └── PlayerLabel  (TextMesh, shows player number above character)
    ///
    /// The root transform uses game-pixel coordinates with Y flipped for Unity.
    /// Child objects are positioned in game-pixel-space relative to the player's bottom-center.
    /// </summary>
    public class PlayerVisual : MonoBehaviour
    {
        // Sprite child
        private PlayerAnimator animator;
        private SpriteRenderer mainSprite;

        // Effect children
        private GameObject glowObject;
        private SpriteRenderer glowRenderer;
        private GameObject shieldObject;
        private SpriteRenderer shieldRenderer;
        private GameObject labelObject;
        private TextMesh labelText;

        // State
        private PlayerController controller;
        private Color baseColor = Color.white;
        private float itPulseTimer;
        private bool isInitialized;

        public PlayerController Controller => controller;
        public PlayerAnimator Animator => animator;
        public bool IsInitialized => isInitialized;

        /// <summary>
        /// Initialize the visual for a player. Creates child GameObjects for the sprite,
        /// effects, and label, then loads the correct skin and applies tinting if needed.
        /// </summary>
        public void Initialize(PlayerController controller)
        {
            this.controller = controller;

            CreateSpriteChild();
            InitializeAnimator();
            CreateItGlow();
            CreateShieldBubble();
            CreatePlayerLabel();

            isInitialized = true;
        }

        private void CreateSpriteChild()
        {
            var spriteObj = new GameObject("Sprite");
            spriteObj.transform.SetParent(transform, false);

            mainSprite = spriteObj.AddComponent<SpriteRenderer>();
            animator = spriteObj.AddComponent<PlayerAnimator>();

            // Scale from natural crop size (440×455) to game pixel size (50×65)
            float scaleX = GameConstants.PLAYER_WIDTH / PlayerAnimator.NaturalWidth;
            float scaleY = GameConstants.PLAYER_HEIGHT / PlayerAnimator.NaturalHeight;
            spriteObj.transform.localScale = new Vector3(scaleX, scaleY, 1f);

            mainSprite.sortingOrder = 10 - controller.Index;
        }

        private void InitializeAnimator()
        {
            int index = controller.Index;
            // All 10 skins have their own pre-generated sprite sheets
            string skinName = GameConstants.ALL_SKIN_NAMES[index % GameConstants.ALL_SKIN_NAMES.Length];

            if (!animator.Initialize(skinName))
            {
                // Fallback: try blue base with runtime tinting
                Debug.LogWarning($"PlayerVisual: Failed to load skin '{skinName}', falling back to blue");
                animator.Initialize("blue");
                if (index >= GameConstants.BASE_SKIN_NAMES.Length)
                {
                    int tintIndex = index - GameConstants.BASE_SKIN_NAMES.Length;
                    if (tintIndex >= 0 && tintIndex < GameConstants.EXTRA_SKIN_TINT_COLORS.Length)
                    {
                        animator.SetTintColor(GameConstants.EXTRA_SKIN_TINT_COLORS[tintIndex]);
                        baseColor = GameConstants.EXTRA_SKIN_TINT_COLORS[tintIndex];
                    }
                }
            }
        }

        private void CreateItGlow()
        {
            glowObject = new GameObject("ItGlow");
            glowObject.transform.SetParent(transform, false);

            glowRenderer = glowObject.AddComponent<SpriteRenderer>();
            glowRenderer.sprite = CreateCircleSprite(64);
            glowRenderer.color = new Color(1f, 0.2f, 0.2f, 0.4f);
            glowRenderer.sortingOrder = mainSprite.sortingOrder - 1;

            // Size the glow to match the tag radius, centered on the player
            float glowDiameter = GameConstants.TAG_RADIUS * 2f;
            float glowSpriteSize = 64f; // circle sprite is 64×64 pixels at PPU=1
            float glowScale = glowDiameter / glowSpriteSize;
            glowObject.transform.localPosition = new Vector3(0f, GameConstants.PLAYER_HEIGHT * 0.5f, 0f);
            glowObject.transform.localScale = new Vector3(glowScale, glowScale, 1f);
            glowObject.SetActive(false);
        }

        private void CreateShieldBubble()
        {
            shieldObject = new GameObject("ShieldBubble");
            shieldObject.transform.SetParent(transform, false);

            shieldRenderer = shieldObject.AddComponent<SpriteRenderer>();
            shieldRenderer.sprite = CreateCircleSprite(64);
            shieldRenderer.color = new Color(0.3f, 0.5f, 1f, 0.35f);
            shieldRenderer.sortingOrder = mainSprite.sortingOrder + 1;

            // Slightly larger than the player, elliptical to match proportions
            float shieldW = GameConstants.PLAYER_WIDTH + 20f;
            float shieldH = GameConstants.PLAYER_HEIGHT + 20f;
            float spriteSize = 64f;
            shieldObject.transform.localPosition = new Vector3(0f, GameConstants.PLAYER_HEIGHT * 0.5f, 0f);
            shieldObject.transform.localScale = new Vector3(shieldW / spriteSize, shieldH / spriteSize, 1f);
            shieldObject.SetActive(false);
        }

        private void CreatePlayerLabel()
        {
            labelObject = new GameObject("PlayerLabel");
            labelObject.transform.SetParent(transform, false);

            labelText = labelObject.AddComponent<TextMesh>();
            labelText.text = (controller.Index + 1).ToString();
            labelText.fontSize = 48;
            labelText.characterSize = 1f;
            labelText.anchor = TextAnchor.MiddleCenter;
            labelText.alignment = TextAlignment.Center;
            labelText.color = Color.white;

            // Position above the player sprite
            labelObject.transform.localPosition = new Vector3(0f, GameConstants.PLAYER_HEIGHT + 15f, 0f);
        }

        /// <summary>
        /// Create a procedural soft-edged circle sprite for glow/shield effects.
        /// </summary>
        private static Sprite CreateCircleSprite(int diameter)
        {
            var tex = new Texture2D(diameter, diameter, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float radius = diameter * 0.5f;
            float radiusSq = radius * radius;
            var pixels = new Color32[diameter * diameter];

            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float dx = x - radius + 0.5f;
                    float dy = y - radius + 0.5f;
                    float distSq = dx * dx + dy * dy;

                    if (distSq <= radiusSq)
                    {
                        float edge = Mathf.Clamp01((radius - Mathf.Sqrt(distSq)) * 2f);
                        pixels[y * diameter + x] = new Color32(255, 255, 255, (byte)(edge * 255));
                    }
                    else
                    {
                        pixels[y * diameter + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            return Sprite.Create(
                tex,
                new Rect(0, 0, diameter, diameter),
                new Vector2(0.5f, 0.5f),
                1f // PPU=1, matching game pixel coordinate system
            );
        }

        private void LateUpdate()
        {
            if (!isInitialized) return;
            UpdateVisual();
        }

        /// <summary>
        /// Update all visual state from the PlayerController.
        /// Called automatically in LateUpdate, or manually if needed.
        /// </summary>
        public void UpdateVisual()
        {
            if (!isInitialized || controller == null) return;

            UpdatePosition();
            UpdateAnimation();
            UpdateItGlow();
            UpdateShield();
        }

        private void UpdatePosition()
        {
            // Game coordinates use top-left origin with Y increasing downward.
            // Unity uses Y increasing upward. Sprite pivot is bottom-center.
            // Player bottom-center in game coords: (X + Width/2, Y + Height)
            // Mapped to Unity: (X + Width/2, -(Y + Height))
            transform.position = new Vector3(
                controller.X + GameConstants.PLAYER_WIDTH * 0.5f,
                -(controller.Y + GameConstants.PLAYER_HEIGHT),
                0f
            );
        }

        private void UpdateAnimation()
        {
            animator.UpdateSprite(
                controller.CurrentAnimation,
                controller.AnimFrame,
                controller.FacingRight
            );
        }

        private void UpdateItGlow()
        {
            bool isIt = controller.IsIt;
            glowObject.SetActive(isIt);

            if (isIt)
            {
                itPulseTimer += Time.deltaTime * 4f;
                float pulse = (Mathf.Sin(itPulseTimer) + 1f) * 0.5f;

                // Pulse glow alpha
                glowRenderer.color = new Color(1f, 0.2f, 0.2f, 0.25f + pulse * 0.3f);

                // Tint the main sprite toward red when IT
                Color itTint = Color.Lerp(baseColor, new Color(1f, 0.5f, 0.5f, 1f), 0.3f + pulse * 0.2f);
                mainSprite.color = itTint;

                // Bring IT player to front
                mainSprite.sortingOrder = 20;
            }
            else
            {
                itPulseTimer = 0f;
                mainSprite.color = baseColor;
                mainSprite.sortingOrder = 10 - controller.Index;
            }
        }

        private void UpdateShield()
        {
            bool shielded = controller.HasShield;
            shieldObject.SetActive(shielded);

            if (shielded)
            {
                float pulse = (Mathf.Sin(Time.time * 3f) + 1f) * 0.5f;
                shieldRenderer.color = new Color(0.3f, 0.5f, 1f, 0.2f + pulse * 0.2f);
            }
        }

        /// <summary>
        /// Convert a game-pixel position (Y-down) to Unity world position (Y-up).
        /// </summary>
        public static Vector3 GameToWorldPosition(float gameX, float gameY)
        {
            return new Vector3(gameX, -gameY, 0f);
        }

        /// <summary>
        /// Convert a game-pixel size to Unity world size (magnitude only, no axis flip).
        /// </summary>
        public static Vector2 GameToWorldSize(float gameW, float gameH)
        {
            return new Vector2(gameW, gameH);
        }
    }
}
