using NUnit.Framework;
using TagGame.Core;
using TagGame.Player;
using TagGame.World;

namespace TagGame.Tests.EditMode
{
    /// <summary>
    /// Tests for tag mechanics, shields, and cooldowns.
    /// </summary>
    public class TagSystemTests
    {
        [Test]
        public void TagRadius_CorrectValue()
        {
            Assert.AreEqual(70f, GameConstants.TAG_RADIUS);
        }

        [Test]
        public void TagCooldown_CorrectValue()
        {
            Assert.AreEqual(1.5f, GameConstants.TAG_COOLDOWN);
        }

        [Test]
        public void CanTag_WhenItAndInRange()
        {
            var it = new PlayerController(0, 100, 100);
            it.IsIt = true;
            var other = new PlayerController(1, 120, 100);

            Assert.IsTrue(it.CanTag(other));
        }

        [Test]
        public void CanTag_NotWhenNotIt()
        {
            var notIt = new PlayerController(0, 100, 100);
            notIt.IsIt = false;
            var other = new PlayerController(1, 120, 100);

            Assert.IsFalse(notIt.CanTag(other));
        }

        [Test]
        public void CanTag_NotWhenOnCooldown()
        {
            var it = new PlayerController(0, 100, 100);
            it.IsIt = true;
            it.TagCooldown = 1.0f;
            var other = new PlayerController(1, 120, 100);

            Assert.IsFalse(it.CanTag(other));
        }

        [Test]
        public void CanTag_NotWhenOutOfRange()
        {
            var it = new PlayerController(0, 100, 100);
            it.IsIt = true;
            var other = new PlayerController(1, 500, 100); // Far away

            Assert.IsFalse(it.CanTag(other));
        }

        [Test]
        public void CanTag_NotWhenTargetHasShield()
        {
            var it = new PlayerController(0, 100, 100);
            it.IsIt = true;
            var other = new PlayerController(1, 120, 100);
            other.ActivateShield();

            Assert.IsFalse(it.CanTag(other));
        }

        [Test]
        public void Tag_TransfersItStatus()
        {
            var it = new PlayerController(0, 100, 100);
            it.IsIt = true;
            var other = new PlayerController(1, 120, 100);

            it.Tag(other);

            Assert.IsFalse(it.IsIt);
            Assert.IsTrue(other.IsIt);
        }

        [Test]
        public void Tag_SetsCooldownOnTarget()
        {
            var it = new PlayerController(0, 100, 100);
            it.IsIt = true;
            var other = new PlayerController(1, 120, 100);

            it.Tag(other);

            Assert.AreEqual(GameConstants.TAG_COOLDOWN, other.TagCooldown);
        }

        [Test]
        public void Shield_ActivatesCorrectDuration()
        {
            var player = new PlayerController(0, 100, 100);
            Assert.IsFalse(player.HasShield);

            player.ActivateShield();

            Assert.IsTrue(player.HasShield);
            Assert.AreEqual(GameConstants.SHIELD_DURATION, player.ShieldTimer);
        }

        [Test]
        public void ItTime_IncreasesWhenIt()
        {
            var player = new PlayerController(0, 100, 100);
            player.IsIt = true;
            float dt = 1f / 60f;

            var input = new TagGame.Input.PlayerInput();
            player.Update(dt, input,
                new PlatformData[0], new PlatformData[0], new PlatformData[0],
                new TrampolineData[0], new TeleporterData[0], new float[0]);

            Assert.Greater(player.ItTime, 0);
            Assert.AreEqual(dt, player.ItTime, 0.001f);
        }

        [Test]
        public void ItTime_DoesNotIncreaseWhenNotIt()
        {
            var player = new PlayerController(0, 100, 100);
            player.IsIt = false;
            float dt = 1f / 60f;

            var input = new TagGame.Input.PlayerInput();
            player.Update(dt, input,
                new PlatformData[0], new PlatformData[0], new PlatformData[0],
                new TrampolineData[0], new TeleporterData[0], new float[0]);

            Assert.AreEqual(0, player.ItTime);
        }

        [Test]
        public void CanTag_NotSelf()
        {
            var player = new PlayerController(0, 100, 100);
            player.IsIt = true;

            Assert.IsFalse(player.CanTag(player));
        }
    }
}
