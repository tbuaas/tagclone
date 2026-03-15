using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TagGame.Core;
using TagGame.UI;
using TagGame.World;
using TagGame.Player;

namespace TagGame.Tests.PlayMode
{
    /// <summary>
    /// PlayMode integration tests verifying the game state machine and systems work together.
    /// </summary>
    public class GameFlowTests
    {
        private GameObject gmObj;
        private GameManager gm;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Destroy any leftover singleton
            if (GameManager.Instance != null)
                Object.Destroy(GameManager.Instance.gameObject);

            gmObj = new GameObject("TestGM");
            gm = gmObj.AddComponent<GameManager>();
            yield return null; // Allow Awake to run
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (gmObj != null)
                Object.Destroy(gmObj);
            yield return null; // Allow Destroy to process
        }

        // ---------------------------------------------------------------
        // 1. GameManager starts in Menu state
        // ---------------------------------------------------------------
        [UnityTest]
        public IEnumerator GameManager_StartsInMenuState()
        {
            Assert.AreEqual(GameState.Menu, gm.CurrentState);
            yield return null;
        }

        // ---------------------------------------------------------------
        // 2. GameManager can start a game
        // ---------------------------------------------------------------
        [UnityTest]
        public IEnumerator GameManager_CanStartGame()
        {
            gm.StartGame();
            yield return null;

            Assert.AreEqual(GameState.Playing, gm.CurrentState);
            Assert.IsNotNull(gm.Players);
            Assert.Greater(gm.Players.Count, 0);
            Assert.IsNotNull(gm.CurrentMap);
            yield return null;
        }

        // ---------------------------------------------------------------
        // 3. Player count matches settings
        // ---------------------------------------------------------------
        [UnityTest]
        public IEnumerator GameManager_PlayerCountMatchesSettings()
        {
            gm.Settings.SetNumPlayers(5);
            gm.StartGame();
            yield return null;

            Assert.AreEqual(5, gm.Players.Count);
            yield return null;
        }

        // ---------------------------------------------------------------
        // 4. Exactly one player is "it" after start
        // ---------------------------------------------------------------
        [UnityTest]
        public IEnumerator GameManager_OnePlayerIsIt()
        {
            gm.Settings.SetNumPlayers(4);
            gm.StartGame();
            yield return null;

            int itCount = gm.Players.Count(p => p.IsIt);
            Assert.AreEqual(1, itCount, "Exactly one player should be 'it'");
            yield return null;
        }

        // ---------------------------------------------------------------
        // 5. Timer decreases while playing
        // ---------------------------------------------------------------
        [UnityTest]
        public IEnumerator GameManager_TimerDecreases()
        {
            gm.StartGame();
            yield return null;

            float initialTimer = gm.TimerRemaining;
            yield return new WaitForSeconds(0.5f);

            Assert.Less(gm.TimerRemaining, initialTimer,
                "Timer should decrease while playing");
            yield return null;
        }

        // ---------------------------------------------------------------
        // 6. Game ends when timer expires
        // ---------------------------------------------------------------
        [UnityTest]
        public IEnumerator GameManager_GameEndsWhenTimerExpires()
        {
            // Use reflection to set a very short timer since Settings.timer
            // is applied via StartGame -> timerRemaining = Settings.timer
            gm.Settings.timer = 1;
            gm.StartGame();
            yield return null;

            Assert.AreEqual(GameState.Playing, gm.CurrentState);

            // Wait for the timer to expire (1s + buffer)
            yield return new WaitForSeconds(1.5f);

            Assert.AreEqual(GameState.Win, gm.CurrentState,
                "Game should transition to Win when timer expires");
            Assert.IsNotNull(gm.RankedPlayers);
            Assert.Greater(gm.RankedPlayers.Count, 0);
            yield return null;
        }

        // ---------------------------------------------------------------
        // 7. Pause and resume
        // ---------------------------------------------------------------
        [UnityTest]
        public IEnumerator GameManager_PauseAndResume()
        {
            gm.StartGame();
            yield return null;

            Assert.AreEqual(GameState.Playing, gm.CurrentState);

            // Simulate pause via ChangeState (since we can't easily simulate input)
            gm.ChangeState(GameState.Paused);
            yield return null;

            Assert.AreEqual(GameState.Paused, gm.CurrentState);

            // Resume
            gm.ChangeState(GameState.Playing);
            yield return null;

            Assert.AreEqual(GameState.Playing, gm.CurrentState);
            yield return null;
        }

        // ---------------------------------------------------------------
        // 8. Map initialization
        // ---------------------------------------------------------------
        [UnityTest]
        public IEnumerator GameManager_MapInitialization()
        {
            gm.StartGame();
            yield return null;

            Assert.IsNotNull(gm.CurrentMap, "CurrentMap should not be null after StartGame");
            Assert.IsNotNull(gm.CurrentMap.solidPlatforms, "Map should have solid platforms");
            Assert.Greater(gm.CurrentMap.solidPlatforms.Length, 0,
                "Map should have at least one solid platform");
            Assert.IsNotNull(gm.CurrentMap.spawnPoints, "Map should have spawn points");
            Assert.Greater(gm.CurrentMap.spawnPoints.Length, 0,
                "Map should have at least one spawn point");
            yield return null;
        }

        // ---------------------------------------------------------------
        // 9. PlayerController gravity integration
        // ---------------------------------------------------------------
        [UnityTest]
        public IEnumerator PlayerController_GravityIntegration()
        {
            // Get a map so we have platforms to test with
            var map = MapDatabase.GetMap(0);
            map.InitializeCooldowns();

            // Create a player well above the first solid platform
            float startY = 0f; // Top of the world
            var player = new PlayerController(0, 100f, startY, map.teleporters.Length);

            float initialY = player.Y;

            // Run 60 frames of physics with no input
            var emptyInput = new TagGame.Input.PlayerInput();
            for (int i = 0; i < 60; i++)
            {
                player.Update(1f / 60f, emptyInput,
                    map.solidPlatforms,
                    map.passthroughPlatforms,
                    map.tiltedPlatforms,
                    map.trampolines,
                    map.teleporters,
                    map.teleporterCooldowns);
                yield return null;
            }

            // In Y-down coordinate space, gravity makes Y increase
            Assert.Greater(player.Y, initialY,
                "Player should have fallen due to gravity (Y should increase in game coords)");
            yield return null;
        }

        // ---------------------------------------------------------------
        // 10. Tag transfer between two players
        // ---------------------------------------------------------------
        [UnityTest]
        public IEnumerator PlayerController_TagTransfer()
        {
            // Place two players overlapping (well within TAG_RADIUS of 70)
            var p1 = new PlayerController(0, 100f, 100f);
            var p2 = new PlayerController(1, 100f, 100f);

            // p1 is "it", no cooldown
            p1.IsIt = true;
            p1.TagCooldown = 0f;
            p2.IsIt = false;

            yield return null;

            // Verify can tag
            Assert.IsTrue(p1.CanTag(p2), "p1 should be able to tag p2 when overlapping");

            // Perform the tag
            p1.Tag(p2);

            Assert.IsFalse(p1.IsIt, "p1 should no longer be 'it' after tagging");
            Assert.IsTrue(p2.IsIt, "p2 should now be 'it' after being tagged");
            Assert.Greater(p2.TagCooldown, 0f,
                "Tagged player should have a cooldown");

            yield return null;
        }
    }
}
