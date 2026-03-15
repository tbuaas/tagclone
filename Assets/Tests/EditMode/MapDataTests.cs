using NUnit.Framework;
using TagGame.Core;
using TagGame.World;

namespace TagGame.Tests.EditMode
{
    /// <summary>
    /// Tests for map data validation.
    /// </summary>
    public class MapDataTests
    {
        [Test]
        public void MapDatabase_ReturnsThreeMaps()
        {
            for (int i = 0; i < 3; i++)
            {
                var map = MapDatabase.GetMap(i);
                Assert.IsNotNull(map, $"Map {i} should not be null");
            }
        }

        [Test]
        public void MapDatabase_OutOfRange_ReturnsFirstMap()
        {
            var map = MapDatabase.GetMap(5);
            Assert.IsNotNull(map);
            Assert.AreEqual(MapDatabase.GetMap(0).name, map.name);
        }

        [Test]
        public void AllMaps_HaveCorrectWorldSize()
        {
            for (int i = 0; i < 3; i++)
            {
                var map = MapDatabase.GetMap(i);
                Assert.AreEqual(6000f, map.width, $"Map {i} width");
                Assert.AreEqual(2500f, map.height, $"Map {i} height");
            }
        }

        [Test]
        public void AllMaps_HaveTenSpawnPoints()
        {
            for (int i = 0; i < 3; i++)
            {
                var map = MapDatabase.GetMap(i);
                Assert.AreEqual(10, map.spawnPoints.Length, $"Map {i} spawn points");
            }
        }

        [Test]
        public void AllMaps_HavePlatforms()
        {
            for (int i = 0; i < 3; i++)
            {
                var map = MapDatabase.GetMap(i);
                Assert.Greater(map.solidPlatforms.Length, 0, $"Map {i} solid platforms");
                Assert.Greater(map.passthroughPlatforms.Length, 0, $"Map {i} passthrough platforms");
            }
        }

        [Test]
        public void AllMaps_HaveTeleporters()
        {
            for (int i = 0; i < 3; i++)
            {
                var map = MapDatabase.GetMap(i);
                Assert.Greater(map.teleporters.Length, 0, $"Map {i} teleporters");
            }
        }

        [Test]
        public void AllMaps_HaveTrampolines()
        {
            for (int i = 0; i < 3; i++)
            {
                var map = MapDatabase.GetMap(i);
                Assert.Greater(map.trampolines.Length, 0, $"Map {i} trampolines");
            }
        }

        [Test]
        public void AllMaps_HaveDecorations()
        {
            for (int i = 0; i < 3; i++)
            {
                var map = MapDatabase.GetMap(i);
                Assert.Greater(map.decorations.Length, 0, $"Map {i} decorations");
            }
        }

        [Test]
        public void SpawnPoints_AreWithinWorldBounds()
        {
            for (int m = 0; m < 3; m++)
            {
                var map = MapDatabase.GetMap(m);
                for (int i = 0; i < map.spawnPoints.Length; i++)
                {
                    var sp = map.spawnPoints[i];
                    Assert.GreaterOrEqual(sp.x, 0, $"Map {m} spawn {i} x >= 0");
                    Assert.LessOrEqual(sp.x, map.width, $"Map {m} spawn {i} x <= width");
                    Assert.GreaterOrEqual(sp.y, 0, $"Map {m} spawn {i} y >= 0");
                    Assert.LessOrEqual(sp.y, map.height, $"Map {m} spawn {i} y <= height");
                }
            }
        }

        [Test]
        public void Map1_NatureTheme_HasCorrectSkyColor()
        {
            var map = MapDatabase.GetMap(0);
            // Sky top should be blue (60, 160, 255) = (0.235, 0.627, 1.0)
            Assert.AreEqual(60f / 255f, map.theme.skyTop.r, 0.01f);
            Assert.AreEqual(160f / 255f, map.theme.skyTop.g, 0.01f);
            Assert.AreEqual(255f / 255f, map.theme.skyTop.b, 0.01f);
        }

        [Test]
        public void InitializeCooldowns_CreatesCorrectArraySize()
        {
            var map = MapDatabase.GetMap(0);
            map.InitializeCooldowns();
            Assert.AreEqual(map.teleporters.Length, map.teleporterCooldowns.Length);
        }

        [Test]
        public void GameSettings_ClampNumPlayers()
        {
            var settings = new GameSettings();
            settings.SetNumPlayers(1);
            Assert.AreEqual(GameConstants.MIN_PLAYERS, settings.numPlayers);

            settings.SetNumPlayers(20);
            Assert.AreEqual(GameConstants.MAX_PLAYERS, settings.numPlayers);

            settings.SetNumPlayers(5);
            Assert.AreEqual(5, settings.numPlayers);
        }

        [Test]
        public void GameSettings_CycleTimer()
        {
            var settings = new GameSettings();
            settings.timer = 120;

            settings.CycleTimer(1);
            Assert.AreEqual(180, settings.timer);

            settings.CycleTimer(1);
            Assert.AreEqual(240, settings.timer);

            settings.CycleTimer(1);
            Assert.AreEqual(60, settings.timer); // Wraps around
        }
    }
}
