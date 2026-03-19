using UnityEngine;
using System.Collections.Generic;

namespace TagGame.World
{
    [System.Serializable]
    public struct PlatformData
    {
        public float x, y, w, h;
        public float angle;
        public bool passthrough;

        public PlatformData(float x, float y, float w, float h, float angle = 0f, bool passthrough = false)
        {
            this.x = x;
            this.y = y;
            this.w = w;
            this.h = h;
            this.angle = angle;
            this.passthrough = passthrough;
        }
    }

    [System.Serializable]
    public struct TrampolineData
    {
        public float x, y;
        public float w, h;

        public TrampolineData(float x, float y, float w = 108f, float h = 56f)
        {
            this.x = x;
            this.y = y;
            this.w = w;
            this.h = h;
        }
    }

    [System.Serializable]
    public struct TeleporterData
    {
        public float x1, y1, x2, y2;
        public float size;

        public TeleporterData(float x1, float y1, float x2, float y2, float size = 64f)
        {
            this.x1 = x1;
            this.y1 = y1;
            this.x2 = x2;
            this.y2 = y2;
            this.size = size;
        }
    }

    [System.Serializable]
    public struct DecorationData
    {
        public float x, y;
        public string type;
        public float scale;

        public DecorationData(float x, float y, string type, float scale = 2.5f)
        {
            this.x = x;
            this.y = y;
            this.type = type;
            this.scale = scale;
        }
    }

    [System.Serializable]
    public struct MapTheme
    {
        public Color skyTop;
        public Color skyBottom;
        public Color platformColor;
        public Color platformTopColor;
        public Color platformShadow;
        public Color groundColor;
        public Color passthroughColor;
        public Color wallColor;
        public Color treeTrunk;
        public Color treeFoliage;
        public Color decorColor;

        public MapTheme(Color skyTop, Color skyBottom, Color platformColor,
            Color platformTopColor, Color platformShadow, Color groundColor,
            Color passthroughColor, Color wallColor, Color treeTrunk,
            Color treeFoliage, Color decorColor)
        {
            this.skyTop = skyTop;
            this.skyBottom = skyBottom;
            this.platformColor = platformColor;
            this.platformTopColor = platformTopColor;
            this.platformShadow = platformShadow;
            this.groundColor = groundColor;
            this.passthroughColor = passthroughColor;
            this.wallColor = wallColor;
            this.treeTrunk = treeTrunk;
            this.treeFoliage = treeFoliage;
            this.decorColor = decorColor;
        }
    }

    [System.Serializable]
    public class MapDefinition
    {
        public string name;
        public float width;
        public float height;
        public PlatformData[] solidPlatforms;
        public PlatformData[] passthroughPlatforms;
        public PlatformData[] tiltedPlatforms;
        public TrampolineData[] trampolines;
        public TeleporterData[] teleporters;
        public Vector2[] spawnPoints;
        public DecorationData[] decorations;
        public MapTheme theme;
        public float[] teleporterCooldowns;

        public MapDefinition()
        {
            width = 6000f;
            height = 2500f;
        }

        public void InitializeCooldowns()
        {
            teleporterCooldowns = new float[teleporters != null ? teleporters.Length : 0];
        }

        /// <summary>Get AABB bounds for a non-tilted platform.</summary>
        public static Rect GetPlatformBounds(PlatformData p)
        {
            return new Rect(p.x - p.w / 2f, p.y - p.h / 2f, p.w, p.h);
        }
    }

    public static class MapDatabase
    {
        public const int MapCount = 3;

        public static MapDefinition GetMap(int index)
        {
            switch (index)
            {
                case 0: return CreateNatureMap();
                case 1: return CreateWinterMap();
                case 2: return CreateDesertMap();
                default: return CreateNatureMap();
            }
        }

        private static Color RGB(float r, float g, float b)
        {
            return new Color(r / 255f, g / 255f, b / 255f);
        }

        // =====================================================================
        // MAP 1 - Nature / Forest
        // =====================================================================
        private static MapDefinition CreateNatureMap()
        {
            var map = new MapDefinition
            {
                name = "Nature",
                theme = new MapTheme(
                    skyTop:          RGB(60, 160, 255),
                    skyBottom:       RGB(120, 210, 255),
                    platformColor:   RGB(80, 120, 200),
                    platformTopColor:RGB(60, 200, 80),
                    platformShadow:  RGB(220, 60, 110),
                    groundColor:     RGB(220, 50, 100),
                    passthroughColor:RGB(80, 120, 200),
                    wallColor:       RGB(230, 50, 100),
                    treeTrunk:       RGB(200, 50, 120),
                    treeFoliage:     RGB(40, 200, 80),
                    decorColor:      RGB(60, 200, 80)
                ),

                solidPlatforms = new PlatformData[]
                {
                    // Boundaries
                    new PlatformData(3022.1f, 35.1f, 3841.0f, 70f, 0f),       // ceiling
                    new PlatformData(3000f, 2936f, 3841.0f, 1045f, 0f),        // floor
                    new PlatformData(331f, 1710.5f, 3502.0f, 1547f, 90f),      // left wall
                    new PlatformData(5720f, 1707f, 3487.0f, 1665f, 270f),      // right wall
                    // Tilted
                    new PlatformData(4434.1f, 1206.8f, 146.0f, 33f, 30f),
                    new PlatformData(2653.0f, 2149.8f, 561.9f, 33f, 30f),
                    // Flat solid (all within wall boundaries x=[1105,4888])
                    new PlatformData(1400.3f, 1729.0f, 346.0f, 33f, 0f),
                    new PlatformData(2183.6f, 1665.7f, 315.0f, 33f, 0f),
                    new PlatformData(2883.0f, 1546.0f, 346.0f, 33f, 0f),
                    new PlatformData(2045.0f, 1296.0f, 269.0f, 33f, 0f),
                    new PlatformData(3627.3f, 1167.0f, 511.0f, 33f, 0f),
                    new PlatformData(4577.9f, 1169.0f, 490.0f, 33f, 0f),
                    new PlatformData(4016.3f, 1662.0f, 243.0f, 33f, 0f),
                    new PlatformData(4634.4f, 1603.0f, 335.0f, 33f, 0f),
                    new PlatformData(4700.0f, 1355.0f, 380.0f, 33f, 0f),      // was (5240.5,1355,331) - moved inside walls
                    new PlatformData(3325.2f, 2046.0f, 505.0f, 33f, 0f),
                    new PlatformData(1169.3f, 2028.0f, 421.0f, 33f, 0f),
                    new PlatformData(1500.0f, 2309.0f, 800.0f, 33f, 0f),      // was (700,2309,1175) - widened: left=1100, right=1900
                    new PlatformData(2016.8f, 2391.0f, 558.0f, 33f, 0f),
                    new PlatformData(3834.6f, 2391.0f, 516.0f, 33f, 0f),
                    new PlatformData(4803.4f, 2066.0f, 299.0f, 33f, 0f),
                    new PlatformData(4600.0f, 2391.0f, 560.0f, 33f, 0f),      // was (5184.3,2391,601) - widened: left=4320, right=4880
                    new PlatformData(1570.1f, 1092.0f, 362.0f, 33f, 0f),
                    new PlatformData(1300.0f, 1338.0f, 400.0f, 33f, 0f),      // was (737.8,1338,433) - widened: left=1100, right=1500
                },

                tiltedPlatforms = new PlatformData[]
                {
                    new PlatformData(4434.1f, 1206.8f, 146.0f, 33f, 30f),
                    new PlatformData(2653.0f, 2149.8f, 561.9f, 33f, 30f),
                },

                passthroughPlatforms = new PlatformData[]
                {
                    // All within wall boundaries x=[1105,4888]
                    new PlatformData(1696.2f, 2197.0f, 201.0f, 16f, 0f, true),
                    new PlatformData(2650.5f, 2228.0f, 173.0f, 16f, 0f, true),
                    new PlatformData(3090.2f, 2248.0f, 157.0f, 16f, 0f, true),
                    new PlatformData(4242.3f, 2188.0f, 209.0f, 16f, 0f, true),
                    new PlatformData(4634.4f, 2248.0f, 201.0f, 16f, 0f, true),
                    new PlatformData(3515.5f, 1839.0f, 129.0f, 16f, 0f, true),
                    new PlatformData(4229.1f, 1431.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(3023.9f, 1375.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(2525.1f, 1851.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(1745.0f, 1476.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(4810.0f, 1476.0f, 153.0f, 16f, 0f, true),  // was 4995.1 - moved inside
                    new PlatformData(1180.0f, 1563.0f, 145.0f, 16f, 0f, true),  // was 1085.2 - moved inside
                    new PlatformData(1930.9f, 1939.0f, 145.0f, 16f, 0f, true),
                    new PlatformData(2799.9f, 1792.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(4408.4f, 1865.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(4780.0f, 1649.0f, 137.0f, 16f, 0f, true),  // was 5399.9 - moved inside
                    new PlatformData(4820.0f, 1822.0f, 137.0f, 16f, 0f, true),  // was 5015.7 - moved inside
                    new PlatformData(4127.3f, 2078.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(3661.2f, 2283.0f, 169.0f, 16f, 0f, true),
                    new PlatformData(1180.0f, 1852.0f, 137.0f, 16f, 0f, true),  // was 989.3 - moved inside
                    // Removed (774.3, 1112) - was entirely behind left wall
                },

                trampolines = new TrampolineData[]
                {
                    new TrampolineData(4790f, 2358.6f),
                },

                teleporters = new TeleporterData[]
                {
                    new TeleporterData(3395f, 1093f, 4327f, 1109f),
                },

                spawnPoints = new Vector2[]
                {
                    new Vector2(1300f, 2240f),    // was 750 - adjusted for moved platform
                    new Vector2(1200f, 1960f),
                    new Vector2(1600f, 1660f),
                    new Vector2(2100f, 1600f),
                    new Vector2(2550f, 1480f),
                    new Vector2(3050f, 1480f),
                    new Vector2(3600f, 1100f),
                    new Vector2(4100f, 1600f),
                    new Vector2(4600f, 1530f),
                    new Vector2(4700f, 1290f),    // was 5200 - adjusted for moved platform
                },

                decorations = new DecorationData[]
                {
                    // Trees on 6 platforms
                    new DecorationData(1400f, 1712f, "tree"),
                    new DecorationData(2900f, 1529f, "tree"),
                    new DecorationData(3650f, 1150f, "tree"),
                    new DecorationData(4600f, 1152f, "tree"),
                    new DecorationData(4700f, 1338f, "tree"),      // was 5240 - moved with platform
                    new DecorationData(1570f, 1075f, "tree"),
                    // Flowers on 8 platforms
                    new DecorationData(2200f, 1649f, "flower"),
                    new DecorationData(2045f, 1279f, "flower"),
                    new DecorationData(4016f, 1645f, "flower"),
                    new DecorationData(4650f, 1586f, "flower"),
                    new DecorationData(3325f, 2029f, "flower"),
                    new DecorationData(1169f, 2011f, "flower"),
                    new DecorationData(1300f, 1321f, "flower"),    // was 750 - on widened platform
                    new DecorationData(4803f, 2049f, "flower"),
                    // Crates
                    new DecorationData(4457f, 1678f, "crate"),
                    new DecorationData(4521f, 1677f, "crate"),
                    new DecorationData(4521f, 1613f, "crate"),
                },
            };

            return map;
        }

        // =====================================================================
        // MAP 2 - Winter / Snow
        // =====================================================================
        private static MapDefinition CreateWinterMap()
        {
            var map = new MapDefinition
            {
                name = "Winter",
                theme = new MapTheme(
                    skyTop:          RGB(173, 179, 255),
                    skyBottom:       RGB(188, 192, 255),
                    platformColor:   RGB(210, 215, 255),
                    platformTopColor:RGB(235, 240, 255),
                    platformShadow:  RGB(150, 156, 235),
                    groundColor:     RGB(163, 169, 255),
                    passthroughColor:RGB(210, 215, 255),
                    wallColor:       RGB(163, 169, 255),
                    treeTrunk:       RGB(110, 105, 170),
                    treeFoliage:     RGB(185, 192, 245),
                    decorColor:      RGB(230, 237, 255)
                ),

                solidPlatforms = new PlatformData[]
                {
                    // Boundaries
                    new PlatformData(3022.1f, 35.1f, 3841.0f, 70f, 0f),       // ceiling
                    new PlatformData(3000f, 2936f, 3841.0f, 1045f, 0f),        // floor
                    new PlatformData(331f, 1710.5f, 3502.0f, 1547f, 90f),      // left wall
                    new PlatformData(5720f, 1707f, 3487.0f, 1665f, 270f),      // right wall
                    // Flat solid (all within wall boundaries x=[1105,4888])
                    new PlatformData(2976.5f, 1579.0f, 890.1f, 33f, 0f),
                    new PlatformData(4684.3f, 1999.0f, 406.1f, 33f, 0f),
                    new PlatformData(3930.0f, 1713.0f, 480.0f, 33f, 0f),
                    new PlatformData(1690.8f, 1738.0f, 395.0f, 33f, 0f),
                    new PlatformData(2370.0f, 1910.0f, 490.0f, 33f, 0f),
                    new PlatformData(1172.3f, 2073.0f, 530.0f, 33f, 0f),
                    new PlatformData(1350.0f, 2309.0f, 490.0f, 33f, 0f),      // was (700,2309,1000) - moved inside walls
                    new PlatformData(1939.1f, 2391.0f, 610.0f, 33f, 0f),
                    new PlatformData(3834.6f, 2391.0f, 516.0f, 33f, 0f),
                    new PlatformData(4650.0f, 2391.0f, 470.0f, 33f, 0f),      // was (5184.3,2391,601) - moved inside walls
                    new PlatformData(4750.0f, 2213.0f, 280.0f, 33f, 0f),      // was (4804,2213,306) - trimmed to wall
                    new PlatformData(4371.5f, 1343.0f, 467.0f, 33f, 0f),
                    new PlatformData(4700.0f, 1593.0f, 380.0f, 33f, 0f),      // was (5208.5,1593,441) - moved inside walls
                    new PlatformData(2024.3f, 1300.0f, 430.0f, 33f, 0f),
                    new PlatformData(1293.9f, 1480.0f, 350.0f, 33f, 0f),
                    new PlatformData(3653.7f, 1240.0f, 478.0f, 33f, 0f),
                    new PlatformData(1250.0f, 1145.0f, 300.0f, 33f, 0f),      // was (862,1145,410) - moved inside walls
                    new PlatformData(4750.0f, 1145.0f, 280.0f, 33f, 0f),      // was (4983,1145,350) - moved inside walls
                    new PlatformData(2833.0f, 2230.0f, 400.0f, 33f, 0f),
                    new PlatformData(3490.0f, 2090.0f, 350.0f, 33f, 0f),
                    // Tilted stairs
                    new PlatformData(1555.4f, 2185.8f, 200.0f, 33f, 25f),
                    new PlatformData(1430.4f, 2259.8f, 200.0f, 33f, 25f),
                    new PlatformData(4333.0f, 2316.8f, 200.0f, 33f, -20f),
                    new PlatformData(4167.0f, 2248.8f, 200.0f, 33f, -20f),
                    new PlatformData(4001.0f, 2180.8f, 200.0f, 33f, -20f),
                },

                tiltedPlatforms = new PlatformData[]
                {
                    new PlatformData(1555.4f, 2185.8f, 200.0f, 33f, 25f),
                    new PlatformData(1430.4f, 2259.8f, 200.0f, 33f, 25f),
                    new PlatformData(4333.0f, 2316.8f, 200.0f, 33f, -20f),
                    new PlatformData(4167.0f, 2248.8f, 200.0f, 33f, -20f),
                    new PlatformData(4001.0f, 2180.8f, 200.0f, 33f, -20f),
                },

                passthroughPlatforms = new PlatformData[]
                {
                    // All within wall boundaries x=[1105,4888]
                    new PlatformData(1696.2f, 2197.0f, 201.0f, 16f, 0f, true),
                    new PlatformData(2650.5f, 2228.0f, 173.0f, 16f, 0f, true),
                    new PlatformData(3090.2f, 2248.0f, 157.0f, 16f, 0f, true),
                    new PlatformData(4634.4f, 2248.0f, 201.0f, 16f, 0f, true),
                    new PlatformData(3515.5f, 1839.0f, 129.0f, 16f, 0f, true),
                    new PlatformData(4229.1f, 1431.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(3023.9f, 1375.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(2525.1f, 1851.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(1745.0f, 1476.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(4810.0f, 1476.0f, 153.0f, 16f, 0f, true),  // was 4995.1 - moved inside
                    new PlatformData(1180.0f, 1563.0f, 145.0f, 16f, 0f, true),  // was 1085.2 - moved inside
                    new PlatformData(1930.9f, 1939.0f, 145.0f, 16f, 0f, true),
                    new PlatformData(2799.9f, 1792.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(4408.4f, 1865.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(4780.0f, 1649.0f, 137.0f, 16f, 0f, true),  // was 5399.9 - moved inside
                    new PlatformData(4780.0f, 1822.0f, 137.0f, 16f, 0f, true),  // was 5015.7 - moved inside
                    new PlatformData(4127.3f, 2078.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(3661.2f, 2283.0f, 169.0f, 16f, 0f, true),
                    new PlatformData(1180.0f, 1852.0f, 137.0f, 16f, 0f, true),  // was 989.3 - moved inside
                    new PlatformData(1500.0f, 2075.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(2160.0f, 2125.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(4780.0f, 2175.0f, 137.0f, 16f, 0f, true),  // was 5350.0 - moved inside
                    // Removed (774.3, 1112) - was entirely behind left wall
                },

                trampolines = new TrampolineData[]
                {
                    new TrampolineData(1200.0f, 2358.3f),      // was 1104.5 - moved inside left wall
                    new TrampolineData(4750.0f, 1927.3f),      // was 4780.8 - stays within walls
                },

                teleporters = new TeleporterData[]
                {
                    // Reachable positions: bottom near floor, top-right near high platform
                    new TeleporterData(4700f, 1100f, 2850f, 2370f),
                },

                spawnPoints = new Vector2[]
                {
                    new Vector2(1350f, 2240f),    // was 750 - adjusted for moved platform
                    new Vector2(1200f, 2000f),
                    new Vector2(1700f, 1670f),
                    new Vector2(2100f, 1240f),
                    new Vector2(2600f, 1510f),
                    new Vector2(3050f, 1510f),
                    new Vector2(3700f, 1170f),
                    new Vector2(4400f, 1280f),
                    new Vector2(4750f, 1080f),    // was 4900 - adjusted for moved platform
                    new Vector2(4700f, 1520f),    // was 5200 - adjusted for moved platform
                },

                decorations = new DecorationData[]
                {
                    // Snowmen on platforms (scale 1.5 to match reference proportions)
                    new DecorationData(2976f, 1562f, "snowman", 1.5f),
                    new DecorationData(1690f, 1721f, "snowman", 1.5f),
                    new DecorationData(4684f, 1982f, "snowman", 1.5f),
                    new DecorationData(1350f, 2292f, "snowman", 1.5f),     // was 750 - moved with platform
                    // Winter trees: thick blue trunk + white rounded canopy (NOT triangular pines)
                    new DecorationData(3930f, 1696f, "winter_tree", 1.8f),
                    new DecorationData(2370f, 1893f, "winter_tree", 1.8f),
                    new DecorationData(1172f, 2056f, "winter_tree", 1.8f),
                    new DecorationData(4371f, 1326f, "winter_tree", 1.8f),
                    new DecorationData(4700f, 1576f, "winter_tree", 1.8f), // was 5208 - moved with platform
                    new DecorationData(1250f, 1128f, "winter_tree", 1.8f), // was 862 - moved with platform
                },
            };

            return map;
        }

        // =====================================================================
        // MAP 3 - Desert / Sand
        // =====================================================================
        private static MapDefinition CreateDesertMap()
        {
            var map = new MapDefinition
            {
                name = "Desert",
                theme = new MapTheme(
                    skyTop:          RGB(50, 210, 160),
                    skyBottom:       RGB(240, 170, 140),
                    platformColor:   RGB(230, 170, 60),
                    platformTopColor:RGB(240, 190, 80),
                    platformShadow:  RGB(190, 130, 40),
                    groundColor:     RGB(200, 150, 50),
                    passthroughColor:RGB(230, 170, 60),
                    wallColor:       RGB(230, 170, 60),
                    treeTrunk:       RGB(140, 100, 50),
                    treeFoliage:     RGB(40, 160, 130),
                    decorColor:      RGB(40, 160, 130)
                ),

                solidPlatforms = new PlatformData[]
                {
                    // Boundaries
                    new PlatformData(3022.1f, 35.1f, 3841.0f, 70f, 0f),       // ceiling
                    new PlatformData(3000f, 2936f, 3841.0f, 1045f, 0f),        // floor
                    new PlatformData(331f, 1710.5f, 3502.0f, 1547f, 90f),      // left wall
                    new PlatformData(5720f, 1707f, 3487.0f, 1665f, 270f),      // right wall
                    // Tilted
                    new PlatformData(4062.4f, 2227.7f, 418.4f, 33f, 17.8f),
                    new PlatformData(1826.0f, 1577.6f, 438.2f, 33f, 23.1f),
                    new PlatformData(4860.9f, 1497.6f, 319.0f, 33f, -15.5f),
                    // Vertical barriers
                    new PlatformData(1912.3f, 2028.1f, 214.1f, 33f, 90f),
                    new PlatformData(1920.6f, 2026.5f, 214.1f, 33f, 270f),
                    // Flat solid (all within wall boundaries x=[1105,4888])
                    new PlatformData(1430.0f, 1820.0f, 380.0f, 33f, 0f),
                    new PlatformData(2470.0f, 1730.0f, 410.0f, 33f, 0f),
                    new PlatformData(3240.0f, 1620.0f, 460.0f, 33f, 0f),
                    new PlatformData(2010.0f, 1350.0f, 350.0f, 33f, 0f),
                    new PlatformData(3750.0f, 1400.0f, 440.0f, 33f, 0f),
                    new PlatformData(4540.0f, 1260.0f, 400.0f, 33f, 0f),
                    new PlatformData(4700.0f, 1540.0f, 380.0f, 33f, 0f),      // was (5210,1540,380) - moved inside walls
                    new PlatformData(1500.0f, 2309.0f, 800.0f, 33f, 0f),      // was (700,2309,1050) - widened: left=1100, right=1900
                    new PlatformData(2050.0f, 2391.0f, 580.0f, 33f, 0f),
                    new PlatformData(3100.0f, 2200.0f, 500.0f, 33f, 0f),
                    new PlatformData(3850.0f, 2391.0f, 520.0f, 33f, 0f),
                    new PlatformData(4600.0f, 2391.0f, 560.0f, 33f, 0f),      // was (5180,2391,610) - widened: left=4320, right=4880
                    new PlatformData(1300.0f, 1140.0f, 400.0f, 33f, 0f),      // was (1150,1140,430) - widened: left=1100, right=1500
                    new PlatformData(2800.0f, 1200.0f, 400.0f, 33f, 0f),
                    new PlatformData(4200.0f, 2100.0f, 350.0f, 33f, 0f),
                    new PlatformData(4700.0f, 1830.0f, 300.0f, 33f, 0f),
                    new PlatformData(1250.0f, 1550.0f, 300.0f, 33f, 0f),      // was (870,1550,350) - widened: left=1100, right=1400
                },

                tiltedPlatforms = new PlatformData[]
                {
                    new PlatformData(4062.4f, 2227.7f, 418.4f, 33f, 17.8f),
                    new PlatformData(1826.0f, 1577.6f, 438.2f, 33f, 23.1f),
                    new PlatformData(4860.9f, 1497.6f, 319.0f, 33f, -15.5f),
                    new PlatformData(1912.3f, 2028.1f, 214.1f, 33f, 90f),
                    new PlatformData(1920.6f, 2026.5f, 214.1f, 33f, 270f),
                },

                passthroughPlatforms = new PlatformData[]
                {
                    // All within wall boundaries x=[1105,4888]
                    new PlatformData(1696.2f, 2197.0f, 201.0f, 16f, 0f, true),
                    new PlatformData(2650.5f, 2228.0f, 173.0f, 16f, 0f, true),
                    new PlatformData(3090.2f, 2010.0f, 157.0f, 16f, 0f, true),
                    new PlatformData(4634.4f, 2248.0f, 201.0f, 16f, 0f, true),
                    new PlatformData(3515.5f, 1839.0f, 129.0f, 16f, 0f, true),
                    new PlatformData(4229.1f, 1650.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(3023.9f, 1420.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(2525.1f, 1920.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(1745.0f, 1476.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(4810.0f, 1700.0f, 153.0f, 16f, 0f, true),  // was 4995.1 - moved inside
                    new PlatformData(1180.0f, 1350.0f, 145.0f, 16f, 0f, true),  // was 1085.2 - moved inside
                    new PlatformData(1930.9f, 1939.0f, 145.0f, 16f, 0f, true),
                    new PlatformData(2799.9f, 1490.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(4408.4f, 1580.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(4780.0f, 1870.0f, 137.0f, 16f, 0f, true),  // was 5399.9 - moved inside
                    new PlatformData(4820.0f, 2050.0f, 137.0f, 16f, 0f, true),  // was 5015.7 - moved inside
                    new PlatformData(4127.3f, 1870.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(3661.2f, 2283.0f, 169.0f, 16f, 0f, true),
                    new PlatformData(1180.0f, 1852.0f, 137.0f, 16f, 0f, true),  // was 989.3 - moved inside
                    // Removed (774.3, 1330) - was entirely behind left wall
                    new PlatformData(2200.0f, 2150.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(3550.0f, 1230.0f, 137.0f, 16f, 0f, true),
                    new PlatformData(4820.0f, 1350.0f, 137.0f, 16f, 0f, true),  // was 5350.0 - moved inside
                },

                trampolines = new TrampolineData[]
                {
                    new TrampolineData(1688.4f, 2080.3f),
                },

                teleporters = new TeleporterData[]
                {
                    new TeleporterData(3565f, 1293f, 1142f, 1720f),
                },

                spawnPoints = new Vector2[]
                {
                    new Vector2(1300f, 2240f),    // was 750 - adjusted for moved platform
                    new Vector2(1200f, 1750f),
                    new Vector2(1600f, 1510f),
                    new Vector2(2100f, 1280f),
                    new Vector2(2800f, 1130f),
                    new Vector2(3250f, 1550f),
                    new Vector2(3750f, 1330f),
                    new Vector2(4500f, 1190f),
                    new Vector2(4700f, 1470f),    // was 5000 - adjusted for moved platform
                    new Vector2(4800f, 1320f),    // was 5400 - adjusted for moved platform
                },

                decorations = new DecorationData[]
                {
                    // Cacti on 5 platforms
                    new DecorationData(1430f, 1803f, "cactus"),
                    new DecorationData(2470f, 1713f, "cactus"),
                    new DecorationData(3240f, 1603f, "cactus"),
                    new DecorationData(4540f, 1243f, "cactus"),
                    new DecorationData(4700f, 1523f, "cactus"),    // was 5210 - moved with platform
                    // Palms on 4 platforms
                    new DecorationData(2010f, 1333f, "palm"),
                    new DecorationData(3750f, 1383f, "palm"),
                    new DecorationData(1300f, 1123f, "palm"),      // was 1150 - on widened platform
                    new DecorationData(2800f, 1183f, "palm"),
                },
            };

            return map;
        }
    }
}
