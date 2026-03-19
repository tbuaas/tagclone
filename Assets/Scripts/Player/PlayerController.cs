using UnityEngine;
using TagGame.Core;
using TagGame.World;

namespace TagGame.Player
{
    /// <summary>
    /// Player physics and state. Exact port of PyGame Player class.
    /// Uses custom collision (no Rigidbody2D) to match original game feel precisely.
    /// </summary>
    public class PlayerController
    {
        // Identity
        public int Index { get; private set; }
        public Color PlayerColor => GameConstants.PLAYER_COLORS[Index % GameConstants.PLAYER_COLORS.Length];
        public string ColorName => GameConstants.PLAYER_COLOR_NAMES[Index % GameConstants.PLAYER_COLOR_NAMES.Length];

        // Position and size
        public float X { get; set; }
        public float Y { get; set; }
        public float Width => GameConstants.PLAYER_WIDTH;
        public float Height => GameConstants.PLAYER_HEIGHT;

        // Velocity
        public float VX { get; set; }
        public float VY { get; set; }

        // State
        public bool OnGround { get; private set; }
        public bool FacingRight { get; set; } = true;
        public bool Alive { get; set; } = true;

        // Tag state
        public bool IsIt { get; set; }
        public float ItTime { get; set; }
        public float TagCooldown { get; set; }

        // Shield
        public float ShieldTimer { get; set; }
        public bool HasShield => ShieldTimer > 0;

        // Jump state
        private bool jumpConsumed;
        private bool wasJumpHeld;

        // Teleport cooldowns per pair index
        private float[] teleportCooldowns;
        public int LastTeleportPair { get; private set; } = -1;

        // Previous frame state for collision
        private float prevBottom;

        // Animation state
        public string CurrentAnimation { get; private set; } = "idle";
        public float AnimTimer { get; set; }
        public int AnimFrame { get; set; }

        // Dust particles
        public float DustTimer { get; set; }

        public PlayerController(int index, float spawnX, float spawnY, int maxTeleporterPairs = 4)
        {
            Index = index;
            X = spawnX;
            Y = spawnY - GameConstants.PLAYER_HEIGHT;
            teleportCooldowns = new float[maxTeleporterPairs];
        }

        /// <summary>
        /// Update player physics for one frame. Exact port of PyGame Player.update().
        /// </summary>
        public void Update(float dt, Input.PlayerInput input,
            PlatformData[] solidPlatforms, PlatformData[] passthroughPlatforms,
            PlatformData[] tiltedPlatforms, TrampolineData[] trampolines,
            TeleporterData[] teleporters, float[] teleporterCooldowns)
        {
            if (!Alive) return;

            LastTeleportPair = -1;
            prevBottom = Y + Height;

            // Update timers
            TagCooldown = Mathf.Max(0, TagCooldown - dt);
            ShieldTimer = Mathf.Max(0, ShieldTimer - dt);
            for (int i = 0; i < teleportCooldowns.Length; i++)
                teleportCooldowns[i] = Mathf.Max(0, teleportCooldowns[i] - dt);

            if (IsIt)
                ItTime += dt;

            // --- Horizontal movement ---
            ApplyHorizontalMovement(dt, input);

            // --- Apply gravity ---
            VY += GameConstants.GRAVITY * dt;
            if (VY > GameConstants.MAX_FALL_SPEED)
                VY = GameConstants.MAX_FALL_SPEED;

            // --- Jump ---
            HandleJump(input);

            // --- Horizontal collision ---
            X += VX * dt;
            ResolveHorizontalCollisions(solidPlatforms);

            // --- Clamp to play area boundaries (walls are rotated, skip AABB) ---
            if (X < GameConstants.PLAY_AREA_LEFT)
            {
                X = GameConstants.PLAY_AREA_LEFT;
                if (VX < 0) VX = 0;
            }
            if (X + Width > GameConstants.PLAY_AREA_RIGHT)
            {
                X = GameConstants.PLAY_AREA_RIGHT - Width;
                if (VX > 0) VX = 0;
            }

            // --- Vertical collision ---
            float prevY = Y;
            Y += VY * dt;
            ResolveVerticalCollisions(solidPlatforms, passthroughPlatforms);

            // --- Tilted platform collision ---
            ResolveTiltedCollisions(tiltedPlatforms);

            // --- Trampoline collision ---
            CheckTrampolines(trampolines);

            // --- Teleporter collision ---
            CheckTeleporters(teleporters, teleporterCooldowns);

            // --- Update facing direction ---
            if (VX > 10) FacingRight = true;
            else if (VX < -10) FacingRight = false;

            // --- Update animation ---
            UpdateAnimation(dt);
        }

        private void ApplyHorizontalMovement(float dt, Input.PlayerInput input)
        {
            if (input.left)
            {
                VX -= GameConstants.ACCELERATION * dt;
                if (VX < -GameConstants.MOVE_SPEED)
                    VX = -GameConstants.MOVE_SPEED;
            }
            else if (input.right)
            {
                VX += GameConstants.ACCELERATION * dt;
                if (VX > GameConstants.MOVE_SPEED)
                    VX = GameConstants.MOVE_SPEED;
            }
            else
            {
                // Decelerate
                if (VX > 0)
                {
                    VX -= GameConstants.DECELERATION * dt;
                    if (VX < 0) VX = 0;
                }
                else if (VX < 0)
                {
                    VX += GameConstants.DECELERATION * dt;
                    if (VX > 0) VX = 0;
                }
            }
        }

        private void HandleJump(Input.PlayerInput input)
        {
            // Jump on press (edge detection) when on ground
            if (input.jumpPressed && OnGround && !jumpConsumed)
            {
                VY = GameConstants.JUMP_VELOCITY;
                OnGround = false;
                jumpConsumed = true;
            }

            // Variable jump height: release early for shorter jump
            if (!input.jumpHeld && VY < 0)
            {
                float minVY = GameConstants.JUMP_VELOCITY * GameConstants.MIN_JUMP_VELOCITY_FACTOR;
                if (VY < minVY)
                    VY = minVY;
            }

            // Reset jump consumed when key released or landed
            if (!input.jumpHeld)
                jumpConsumed = false;
            if (OnGround && !input.jumpHeld)
                jumpConsumed = false;

            wasJumpHeld = input.jumpHeld;
        }

        private void ResolveHorizontalCollisions(PlatformData[] platforms)
        {
            foreach (var plat in platforms)
            {
                if (plat.angle != 0) continue; // Skip tilted platforms for AABB check
                if (plat.passthrough) continue;

                float pLeft = plat.x - plat.w / 2f;
                float pRight = plat.x + plat.w / 2f;
                float pTop = plat.y - plat.h / 2f;
                float pBottom = plat.y + plat.h / 2f;

                float pWidth = X + Width;
                if (X < pRight && pWidth > pLeft &&
                    Y < pBottom && Y + Height > pTop)
                {
                    // Step-up: can climb up to 16 pixels
                    float overlap = Y + Height - pTop;
                    if (overlap > 0 && overlap <= GameConstants.STEP_UP_HEIGHT && VY >= 0)
                    {
                        Y = pTop - Height;
                        VY = 0;
                        OnGround = true;
                        continue;
                    }

                    // Push out horizontally
                    if (VX > 0)
                    {
                        X = pLeft - Width;
                        VX = 0;
                    }
                    else if (VX < 0)
                    {
                        X = pRight;
                        VX = 0;
                    }
                }
            }
        }

        private void ResolveVerticalCollisions(PlatformData[] solidPlatforms, PlatformData[] passthroughPlatforms)
        {
            bool landedThisFrame = false;

            // Solid platforms
            foreach (var plat in solidPlatforms)
            {
                if (plat.angle != 0) continue;

                float pLeft = plat.x - plat.w / 2f;
                float pRight = plat.x + plat.w / 2f;
                float pTop = plat.y - plat.h / 2f;
                float pBottom = plat.y + plat.h / 2f;

                if (X + Width > pLeft && X < pRight)
                {
                    // Landing on top (falling down)
                    if (VY >= 0 && Y + Height > pTop && prevBottom <= pTop + GameConstants.LANDING_TOLERANCE)
                    {
                        Y = pTop - Height;
                        VY = 0;
                        landedThisFrame = true;
                    }
                    // Hit ceiling (jumping up)
                    else if (VY < 0 && Y < pBottom && Y + Height > pTop)
                    {
                        if (Y > pTop) // Player's top is inside platform
                        {
                            Y = pBottom;
                            VY = 0;
                        }
                    }
                }
            }

            // Passthrough platforms (can only land on top)
            foreach (var plat in passthroughPlatforms)
            {
                float pLeft = plat.x - plat.w / 2f;
                float pRight = plat.x + plat.w / 2f;
                float pTop = plat.y - plat.h / 2f;

                if (X + Width > pLeft && X < pRight)
                {
                    if (VY >= 0 && Y + Height > pTop && prevBottom <= pTop + GameConstants.LANDING_TOLERANCE)
                    {
                        Y = pTop - Height;
                        VY = 0;
                        landedThisFrame = true;
                    }
                }
            }

            OnGround = landedThisFrame;
        }

        private void ResolveTiltedCollisions(PlatformData[] tiltedPlatforms)
        {
            foreach (var plat in tiltedPlatforms)
            {
                if (plat.angle == 0) continue;

                // Calculate tilted platform surface
                float halfW = plat.w / 2f;
                float angleRad = plat.angle * Mathf.Deg2Rad;
                float cosA = Mathf.Cos(angleRad);
                float sinA = Mathf.Sin(angleRad);

                // Platform endpoints
                float x1 = plat.x - halfW * cosA;
                float y1 = plat.y - halfW * sinA;
                float x2 = plat.x + halfW * cosA;
                float y2 = plat.y + halfW * sinA;

                // Ensure x1 < x2
                if (x1 > x2)
                {
                    (x1, x2) = (x2, x1);
                    (y1, y2) = (y2, y1);
                }

                float playerCenterX = X + Width / 2f;

                // Check if player is within horizontal range
                if (playerCenterX < x1 || playerCenterX > x2)
                    continue;

                // Interpolate surface Y at player's center X
                float t = (playerCenterX - x1) / (x2 - x1);
                float surfaceY = y1 + t * (y2 - y1);

                float playerBottom = Y + Height;
                float thickness = plat.h;

                // Landing on tilted surface (falling)
                if (VY >= 0 && playerBottom > surfaceY - thickness / 2f &&
                    prevBottom <= surfaceY + GameConstants.LANDING_TOLERANCE)
                {
                    Y = surfaceY - thickness / 2f - Height;
                    VY = 0;
                    OnGround = true;
                }
                // Hit from below (jumping)
                else if (VY < 0 && Y < surfaceY + thickness / 2f &&
                         playerBottom > surfaceY - thickness / 2f)
                {
                    if (!plat.passthrough)
                    {
                        Y = surfaceY + thickness / 2f;
                        VY = 0;
                    }
                }
            }
        }

        private void CheckTrampolines(TrampolineData[] trampolines)
        {
            foreach (var tramp in trampolines)
            {
                float tLeft = tramp.x - tramp.w / 2f;
                float tRight = tramp.x + tramp.w / 2f;
                float tTop = tramp.y - tramp.h / 2f;

                if (X + Width > tLeft && X < tRight &&
                    Y + Height > tTop && Y + Height < tTop + 20 &&
                    VY >= 0)
                {
                    VY = GameConstants.TRAMPOLINE_VELOCITY;
                    OnGround = false;
                }
            }
        }

        private void CheckTeleporters(TeleporterData[] teleporters, float[] mapCooldowns)
        {
            for (int i = 0; i < teleporters.Length; i++)
            {
                if (i < teleportCooldowns.Length && teleportCooldowns[i] > 0)
                    continue;
                if (i < mapCooldowns.Length && mapCooldowns[i] > 0)
                    continue;

                var tp = teleporters[i];
                float playerCX = X + Width / 2f;
                float playerCY = Y + Height / 2f;

                // Check portal 1
                float dx1 = playerCX - tp.x1;
                float dy1 = playerCY - tp.y1;
                if (dx1 * dx1 + dy1 * dy1 < tp.size * tp.size / 4f)
                {
                    // Teleport to portal 2
                    X = tp.x2 - Width / 2f;
                    Y = tp.y2 - Height - 10;
                    VY = Mathf.Min(VY, 0);
                    if (i < teleportCooldowns.Length)
                        teleportCooldowns[i] = GameConstants.TELEPORT_PLAYER_COOLDOWN;
                    LastTeleportPair = i;
                    return;
                }

                // Check portal 2
                float dx2 = playerCX - tp.x2;
                float dy2 = playerCY - tp.y2;
                if (dx2 * dx2 + dy2 * dy2 < tp.size * tp.size / 4f)
                {
                    X = tp.x1 - Width / 2f;
                    Y = tp.y1 - Height - 10;
                    VY = Mathf.Min(VY, 0);
                    if (i < teleportCooldowns.Length)
                        teleportCooldowns[i] = GameConstants.TELEPORT_PLAYER_COOLDOWN;
                    LastTeleportPair = i;
                    return;
                }
            }
        }

        private void UpdateAnimation(float dt)
        {
            string newAnim;
            float speed;

            if (!OnGround && VY < 0)
            {
                newAnim = "jump";
                speed = GameConstants.ANIM_SPEED_JUMP;
            }
            else if (!OnGround && VY >= 0)
            {
                newAnim = "fall";
                speed = GameConstants.ANIM_SPEED_FALL;
            }
            else if (Mathf.Abs(VX) > 10)
            {
                newAnim = "run";
                speed = GameConstants.ANIM_SPEED_RUN;
            }
            else
            {
                newAnim = "idle";
                speed = GameConstants.ANIM_SPEED_IDLE;
            }

            if (newAnim != CurrentAnimation)
            {
                CurrentAnimation = newAnim;
                AnimFrame = 0;
                AnimTimer = 0;
            }

            AnimTimer += dt;
            float frameTime = 1f / speed;
            if (AnimTimer >= frameTime)
            {
                AnimTimer -= frameTime;
                AnimFrame++;

                int maxFrames = GetAnimFrameCount(CurrentAnimation);
                bool loops = CurrentAnimation == "run" || CurrentAnimation == "idle";
                if (AnimFrame >= maxFrames)
                {
                    AnimFrame = loops ? 0 : maxFrames - 1;
                }
            }
        }

        private int GetAnimFrameCount(string anim)
        {
            return anim switch
            {
                "run" => 24,
                "idle" => 12,
                "jump" => 12,
                "fall" => 12,
                _ => 1
            };
        }

        // --- Tag System ---

        public bool CanTag(PlayerController other)
        {
            if (!IsIt || TagCooldown > 0) return false;
            if (other.HasShield) return false;
            if (other == this) return false;

            float cx = X + Width / 2f;
            float cy = Y + Height / 2f;
            float ox = other.X + other.Width / 2f;
            float oy = other.Y + other.Height / 2f;

            float dx = cx - ox;
            float dy = cy - oy;
            return (dx * dx + dy * dy) < GameConstants.TAG_RADIUS * GameConstants.TAG_RADIUS;
        }

        public void Tag(PlayerController other)
        {
            IsIt = false;
            other.IsIt = true;
            other.TagCooldown = GameConstants.TAG_COOLDOWN;
        }

        public void ActivateShield()
        {
            ShieldTimer = GameConstants.SHIELD_DURATION;
        }

        /// <summary>
        /// Respawn at given position.
        /// </summary>
        public void Respawn(float spawnX, float spawnY)
        {
            X = spawnX;
            Y = spawnY - Height;
            VY = 0;
            VX = 0;
        }
    }
}
