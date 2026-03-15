using NUnit.Framework;
using TagGame.Core;
using TagGame.Player;
using TagGame.World;
using TagGame.Input;
using UnityEngine;

namespace TagGame.Tests.EditMode
{
    /// <summary>
    /// Tests for player physics - exact port verification.
    /// </summary>
    public class PhysicsTests
    {
        private PlayerController CreatePlayer(float x = 100, float y = 100)
        {
            return new PlayerController(0, x, y);
        }

        private PlatformData[] CreateFloor(float y = 500, float width = 6000)
        {
            return new PlatformData[] {
                new PlatformData(width / 2, y + 16.5f, width, 33)
            };
        }

        private PlatformData[] EmptyPlatforms() => new PlatformData[0];
        private TrampolineData[] EmptyTrampolines() => new TrampolineData[0];
        private TeleporterData[] EmptyTeleporters() => new TeleporterData[0];
        private float[] EmptyCooldowns() => new float[0];

        [Test]
        public void Constants_MatchOriginalValues()
        {
            Assert.AreEqual(2000f, GameConstants.GRAVITY);
            Assert.AreEqual(-1000f, GameConstants.JUMP_VELOCITY);
            Assert.AreEqual(600f, GameConstants.MOVE_SPEED);
            Assert.AreEqual(1000f, GameConstants.MAX_FALL_SPEED);
            Assert.AreEqual(2000f, GameConstants.ACCELERATION);
            Assert.AreEqual(2000f, GameConstants.DECELERATION);
            Assert.AreEqual(50f, GameConstants.PLAYER_WIDTH);
            Assert.AreEqual(65f, GameConstants.PLAYER_HEIGHT);
            Assert.AreEqual(-1800f, GameConstants.TRAMPOLINE_VELOCITY);
            Assert.AreEqual(6000f, GameConstants.WORLD_WIDTH);
            Assert.AreEqual(2500f, GameConstants.WORLD_HEIGHT);
        }

        [Test]
        public void Player_InitialState()
        {
            var player = CreatePlayer(100, 200);
            Assert.AreEqual(0, player.Index);
            Assert.AreEqual(100, player.X);
            // Y should be spawn - height (player spawns above platform)
            Assert.AreEqual(200 - GameConstants.PLAYER_HEIGHT, player.Y);
            Assert.AreEqual(0, player.VX);
            Assert.AreEqual(0, player.VY);
            Assert.IsFalse(player.IsIt);
            Assert.AreEqual(0, player.ItTime);
            Assert.IsFalse(player.HasShield);
            Assert.IsTrue(player.Alive);
        }

        [Test]
        public void Gravity_AppliedCorrectly()
        {
            var player = CreatePlayer(100, 100);
            float dt = 1f / 60f;
            var input = new PlayerInput();

            player.Update(dt, input, EmptyPlatforms(), EmptyPlatforms(),
                EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());

            // After 1 frame, VY should increase by gravity * dt
            float expectedVY = GameConstants.GRAVITY * dt;
            Assert.AreEqual(expectedVY, player.VY, 1f);
        }

        [Test]
        public void MaxFallSpeed_Capped()
        {
            var player = CreatePlayer(100, 100);
            float dt = 1f / 60f;
            var input = new PlayerInput();

            // Run many frames to reach terminal velocity
            for (int i = 0; i < 120; i++)
            {
                player.Update(dt, input, EmptyPlatforms(), EmptyPlatforms(),
                    EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());
            }

            Assert.LessOrEqual(player.VY, GameConstants.MAX_FALL_SPEED);
        }

        [Test]
        public void HorizontalMovement_Accelerates()
        {
            var player = CreatePlayer(100, 100);
            float dt = 1f / 60f;
            var input = new PlayerInput { right = true };

            // After one frame, player should have positive VX
            player.Update(dt, input, EmptyPlatforms(), EmptyPlatforms(),
                EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());

            Assert.Greater(player.VX, 0);
            Assert.LessOrEqual(player.VX, GameConstants.MOVE_SPEED);
        }

        [Test]
        public void HorizontalMovement_MaxSpeedCapped()
        {
            var player = CreatePlayer(100, 100);
            float dt = 1f / 60f;
            var input = new PlayerInput { right = true };

            // Run many frames to reach max speed
            for (int i = 0; i < 120; i++)
            {
                player.Update(dt, input, EmptyPlatforms(), EmptyPlatforms(),
                    EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());
            }

            Assert.AreEqual(GameConstants.MOVE_SPEED, player.VX, 1f);
        }

        [Test]
        public void Deceleration_StopsPlayer()
        {
            var player = CreatePlayer(100, 100);
            float dt = 1f / 60f;

            // Accelerate right
            var moveRight = new PlayerInput { right = true };
            for (int i = 0; i < 30; i++)
            {
                player.Update(dt, moveRight, EmptyPlatforms(), EmptyPlatforms(),
                    EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());
            }
            float speedBefore = player.VX;
            Assert.Greater(speedBefore, 0);

            // Release and decelerate
            var noInput = new PlayerInput();
            for (int i = 0; i < 60; i++)
            {
                player.Update(dt, noInput, EmptyPlatforms(), EmptyPlatforms(),
                    EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());
            }

            Assert.AreEqual(0, player.VX, 1f);
        }

        [Test]
        public void Landing_OnSolidPlatform()
        {
            var player = CreatePlayer(3000, 400);
            float dt = 1f / 60f;
            var input = new PlayerInput();

            // Floor at y=500
            var platforms = CreateFloor(500);

            // Let player fall
            for (int i = 0; i < 120; i++)
            {
                player.Update(dt, input, platforms, EmptyPlatforms(),
                    EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());

                if (player.OnGround) break;
            }

            Assert.IsTrue(player.OnGround);
            Assert.AreEqual(0, player.VY, 0.1f);
        }

        [Test]
        public void Jump_FromGround()
        {
            var player = CreatePlayer(3000, 400);
            float dt = 1f / 60f;
            var platforms = CreateFloor(500);

            // Land first
            var noInput = new PlayerInput();
            for (int i = 0; i < 120; i++)
            {
                player.Update(dt, noInput, platforms, EmptyPlatforms(),
                    EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());
                if (player.OnGround) break;
            }
            Assert.IsTrue(player.OnGround, "Player should be on ground before jump");

            // Jump
            var jumpInput = new PlayerInput { jumpPressed = true, jumpHeld = true };
            player.Update(dt, jumpInput, platforms, EmptyPlatforms(),
                EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());

            Assert.Less(player.VY, 0, "VY should be negative (upward) after jump");
            Assert.AreEqual(GameConstants.JUMP_VELOCITY, player.VY, 50f);
        }

        [Test]
        public void VariableJumpHeight_ReleaseEarly()
        {
            var player = CreatePlayer(3000, 400);
            float dt = 1f / 60f;
            var platforms = CreateFloor(500);

            // Land first
            var noInput = new PlayerInput();
            for (int i = 0; i < 120; i++)
            {
                player.Update(dt, noInput, platforms, EmptyPlatforms(),
                    EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());
                if (player.OnGround) break;
            }

            // Jump and immediately release
            var jumpInput = new PlayerInput { jumpPressed = true, jumpHeld = true };
            player.Update(dt, jumpInput, platforms, EmptyPlatforms(),
                EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());

            // Release jump
            var releaseInput = new PlayerInput { jumpPressed = false, jumpHeld = false };
            player.Update(dt, releaseInput, platforms, EmptyPlatforms(),
                EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());

            // VY should be clamped to 40% of jump velocity
            float minVY = GameConstants.JUMP_VELOCITY * GameConstants.MIN_JUMP_VELOCITY_FACTOR;
            Assert.GreaterOrEqual(player.VY, minVY, "VY should be clamped for short jump");
        }

        [Test]
        public void PassthroughPlatform_CanJumpThrough()
        {
            // Player below a passthrough platform, jumping up
            var player = CreatePlayer(3000, 600);
            float dt = 1f / 60f;

            // Solid floor below
            var solid = CreateFloor(700);
            // Passthrough platform above
            var passthrough = new PlatformData[] {
                new PlatformData(3000, 500, 200, 16, 0, true)
            };

            // Land on solid floor first
            var noInput = new PlayerInput();
            for (int i = 0; i < 120; i++)
            {
                player.Update(dt, noInput, solid, passthrough,
                    EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());
                if (player.OnGround) break;
            }

            // Jump through passthrough platform
            var jumpInput = new PlayerInput { jumpPressed = true, jumpHeld = true };
            player.Update(dt, jumpInput, solid, passthrough,
                EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());

            // Continue jumping - should pass through
            for (int i = 0; i < 10; i++)
            {
                var holdInput = new PlayerInput { jumpHeld = true };
                float yBefore = player.Y;
                player.Update(dt, holdInput, solid, passthrough,
                    EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());
                // Player should be able to rise above the passthrough platform
            }

            // VY should still be negative (going up)
            Assert.Less(player.VY, 0, "Should still be moving up through passthrough platform");
        }

        [Test]
        public void FacingDirection_UpdatesWithMovement()
        {
            var player = CreatePlayer(100, 100);
            float dt = 1f / 60f;

            // Move right
            var rightInput = new PlayerInput { right = true };
            for (int i = 0; i < 5; i++)
            {
                player.Update(dt, rightInput, EmptyPlatforms(), EmptyPlatforms(),
                    EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());
            }
            Assert.IsTrue(player.FacingRight);

            // Move left
            var leftInput = new PlayerInput { left = true };
            for (int i = 0; i < 30; i++)
            {
                player.Update(dt, leftInput, EmptyPlatforms(), EmptyPlatforms(),
                    EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());
            }
            Assert.IsFalse(player.FacingRight);
        }

        [Test]
        public void AnimationState_Updates()
        {
            var player = CreatePlayer(100, 100);
            float dt = 1f / 60f;

            // In air with positive VY = "fall"
            var noInput = new PlayerInput();
            for (int i = 0; i < 5; i++)
            {
                player.Update(dt, noInput, EmptyPlatforms(), EmptyPlatforms(),
                    EmptyPlatforms(), EmptyTrampolines(), EmptyTeleporters(), EmptyCooldowns());
            }
            Assert.AreEqual("fall", player.CurrentAnimation);
        }

        [Test]
        public void PlayerColors_CorrectCount()
        {
            Assert.AreEqual(10, GameConstants.PLAYER_COLORS.Length);
            Assert.AreEqual(10, GameConstants.PLAYER_COLOR_NAMES.Length);
        }

        [Test]
        public void PlayerColorAssignment_ByIndex()
        {
            for (int i = 0; i < 10; i++)
            {
                var player = new PlayerController(i, 0, 0);
                Assert.AreEqual(GameConstants.PLAYER_COLOR_NAMES[i], player.ColorName);
            }
        }
    }
}
