using UnityEngine;
using System.Collections.Generic;
using TagGame.Core;
using TagGame.Utility;

namespace TagGame.World
{
    /// <summary>
    /// Renders the entire game world from a MapDefinition.
    /// Creates GameObjects for platforms, trampolines, teleporters, decorations,
    /// and shield items. Handles coordinate conversion from game space (Y-down)
    /// to Unity world space (Y-up).
    ///
    /// Attach to a dedicated "World" GameObject in the scene.
    /// </summary>
    public class MapRenderer : MonoBehaviour
    {
        // Sorting orders - higher draws on top
        private const int SortBackground = -100;
        private const int SortPlatformBody = 10;
        private const int SortPlatformTop = 11;
        private const int SortDecoration = 20;
        private const int SortItem = 30;
        private const int SortTrampoline = 25;
        private const int SortTeleporter = 28;

        private const float PlatformTopThickness = 6f;
        private const float PassthroughAlpha = 0.55f;
        private const float ShieldBobSpeed = 2f;
        private const float ShieldBobAmplitude = 8f;
        private const float TeleporterRotationSpeed = 45f;

        // References
        private MapDefinition _currentMap;
        private BackgroundRenderer _background;
        private Transform _worldRoot;

        // Serialized sprite references (assign in Inspector, or loaded at runtime)
        [Tooltip("Trampoline sprite. If not assigned, falls back to a colored rectangle.")]
        [SerializeField] private Sprite trampolineSprite;

        // Cached sprite assets
        private Sprite _whiteSprite;
        private Sprite _circleSprite;

        // Tracked object lists for cleanup and animation
        private readonly List<GameObject> _allCreatedObjects = new List<GameObject>();
        private readonly List<ShieldItemVisual> _shieldVisuals = new List<ShieldItemVisual>();
        private readonly List<Transform> _teleporterTransforms = new List<Transform>();

        // Shield item data for runtime spawning/despawning
        private struct ShieldItemVisual
        {
            public GameObject go;
            public Vector3 basePosition;
            public int id;
        }

        private void Awake()
        {
            _whiteSprite = SpriteUtility.GetWhitePixelSprite();
            _circleSprite = SpriteUtility.CreateCircleSprite(64);
        }

        /// <summary>
        /// Build the entire visual representation of a map.
        /// Call when starting a new game round.
        /// </summary>
        public void RenderMap(MapDefinition map)
        {
            Cleanup();
            _currentMap = map;

            // Create a root transform for all world objects
            var rootGO = new GameObject("WorldRoot");
            rootGO.transform.SetParent(transform);
            _worldRoot = rootGO.transform;
            _allCreatedObjects.Add(rootGO);

            // Background
            var bgGO = new GameObject("Background");
            bgGO.transform.SetParent(_worldRoot);
            _background = bgGO.AddComponent<BackgroundRenderer>();
            _background.Initialize(map.theme, map.width, map.height);

            // Render all world elements
            RenderPlatforms(map);
            RenderTrampolines(map);
            RenderTeleporters(map);
            RenderDecorations(map);
        }

        /// <summary>
        /// Destroy all rendered world objects. Call when leaving play state.
        /// </summary>
        public void Cleanup()
        {
            _shieldVisuals.Clear();
            _teleporterTransforms.Clear();

            foreach (var obj in _allCreatedObjects)
            {
                if (obj != null) Destroy(obj);
            }
            _allCreatedObjects.Clear();

            _currentMap = null;
            _background = null;
            _worldRoot = null;
        }

        private void Update()
        {
            if (_currentMap == null) return;
            AnimateShieldItems();
            AnimateTeleporters();
        }

        // =====================================================================
        //  PLATFORMS
        // =====================================================================

        private void RenderPlatforms(MapDefinition map)
        {
            if (map.solidPlatforms != null)
            {
                foreach (var p in map.solidPlatforms)
                    CreatePlatformVisual(p, map.theme, false);
            }

            if (map.passthroughPlatforms != null)
            {
                foreach (var p in map.passthroughPlatforms)
                    CreatePlatformVisual(p, map.theme, true);
            }

            // Tilted platforms are also in solidPlatforms with an angle,
            // but they may be listed separately in tiltedPlatforms for physics.
            // We only render from solidPlatforms to avoid duplicates.
            // If tiltedPlatforms contains platforms NOT in solidPlatforms, render those too.
            if (map.tiltedPlatforms != null && map.solidPlatforms != null)
            {
                var solidSet = new HashSet<(float, float, float, float)>();
                foreach (var s in map.solidPlatforms)
                    solidSet.Add((s.x, s.y, s.w, s.h));

                foreach (var t in map.tiltedPlatforms)
                {
                    if (!solidSet.Contains((t.x, t.y, t.w, t.h)))
                        CreatePlatformVisual(t, map.theme, false);
                }
            }
            else if (map.tiltedPlatforms != null)
            {
                foreach (var t in map.tiltedPlatforms)
                    CreatePlatformVisual(t, map.theme, false);
            }
        }

        private void CreatePlatformVisual(PlatformData platform, MapTheme theme, bool passthrough)
        {
            bool isTilted = Mathf.Abs(platform.angle) > 0.01f;

            var container = new GameObject(passthrough ? "PassthroughPlatform" : "Platform");
            container.transform.SetParent(_worldRoot);
            container.transform.position = SpriteUtility.GameToWorld(platform.x, platform.y);

            if (isTilted)
            {
                // In game space, positive angle rotates clockwise (Y-down).
                // In Unity (Y-up), we negate the angle to maintain the same visual rotation.
                container.transform.rotation = Quaternion.Euler(0f, 0f, -platform.angle);
            }

            // Main platform body
            var body = CreateSpriteObject("Body", container.transform, Vector3.zero,
                new Vector2(platform.w, platform.h), SortPlatformBody);

            Color bodyColor = passthrough ? theme.passthroughColor : theme.platformColor;
            if (passthrough)
            {
                bodyColor.a = PassthroughAlpha;
            }
            body.GetComponent<SpriteRenderer>().color = bodyColor;

            // Green/colored strip on top of the platform
            float topStripY = -(platform.h / 2f) + (PlatformTopThickness / 2f);
            // In the container's local space, "top" in game coords is lower Y (Y-down).
            // But the container is already Y-flipped by GameToWorld. Within the container,
            // local Y-up is Unity's up. The top of the platform body is at local +h/2.
            float topLocalY = platform.h / 2f - PlatformTopThickness / 2f;

            var topStrip = CreateSpriteObject("TopStrip", container.transform,
                new Vector3(0f, topLocalY, 0f),
                new Vector2(platform.w, PlatformTopThickness), SortPlatformTop);

            Color topColor = passthrough ? theme.passthroughColor : theme.platformTopColor;
            if (passthrough)
            {
                topColor.a = PassthroughAlpha;
                // Slightly brighter for passthrough top
                topColor = Color.Lerp(topColor, Color.white, 0.15f);
                topColor.a = PassthroughAlpha;
            }
            topStrip.GetComponent<SpriteRenderer>().color = topColor;

            _allCreatedObjects.Add(container);
        }

        // =====================================================================
        //  TRAMPOLINES
        // =====================================================================

        private void RenderTrampolines(MapDefinition map)
        {
            if (map.trampolines == null) return;

            foreach (var tramp in map.trampolines)
            {
                var go = new GameObject("Trampoline");
                go.transform.SetParent(_worldRoot);
                go.transform.position = SpriteUtility.GameToWorld(tramp.x, tramp.y);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = SortTrampoline;

                if (trampolineSprite != null)
                {
                    sr.sprite = trampolineSprite;
                    // Scale to match expected w/h. Sprite PPU may differ.
                    float spriteW = sr.sprite.bounds.size.x;
                    float spriteH = sr.sprite.bounds.size.y;
                    go.transform.localScale = new Vector3(
                        tramp.w / spriteW,
                        tramp.h / spriteH,
                        1f);
                }
                else
                {
                    // Fallback: colored rectangle
                    sr.sprite = _whiteSprite;
                    sr.color = new Color(1f, 0.4f, 0.1f); // orange
                    go.transform.localScale = new Vector3(tramp.w, tramp.h, 1f);
                }

                _allCreatedObjects.Add(go);
            }
        }

        // =====================================================================
        //  TELEPORTERS
        // =====================================================================

        private void RenderTeleporters(MapDefinition map)
        {
            if (map.teleporters == null) return;

            // Distinct colors for each teleporter pair
            Color[] pairColors = new Color[]
            {
                new Color(0.6f, 0.2f, 1f),   // purple
                new Color(0.2f, 0.8f, 1f),   // cyan
                new Color(1f, 0.6f, 0.2f),   // orange
                new Color(0.2f, 1f, 0.4f),   // green
            };

            for (int i = 0; i < map.teleporters.Length; i++)
            {
                var tp = map.teleporters[i];
                Color col = pairColors[i % pairColors.Length];
                float diameter = tp.size;

                CreateTeleporterVisual(tp.x1, tp.y1, diameter, col, $"Teleporter_{i}_A");
                CreateTeleporterVisual(tp.x2, tp.y2, diameter, col, $"Teleporter_{i}_B");
            }
        }

        private void CreateTeleporterVisual(float gx, float gy, float diameter, Color color, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_worldRoot);
            go.transform.position = SpriteUtility.GameToWorld(gx, gy);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _circleSprite;
            sr.color = color;
            sr.sortingOrder = SortTeleporter;

            // Circle sprite is 64px with PPU=1 => 64 units wide. Scale to desired diameter.
            float scale = diameter / 64f;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            // Outer glow ring
            var ring = new GameObject("Ring");
            ring.transform.SetParent(go.transform);
            ring.transform.localPosition = Vector3.zero;
            ring.transform.localScale = Vector3.one * 1.3f;

            var ringSr = ring.AddComponent<SpriteRenderer>();
            ringSr.sprite = _circleSprite;
            Color ringColor = color;
            ringColor.a = 0.3f;
            ringSr.color = ringColor;
            ringSr.sortingOrder = SortTeleporter - 1;

            _teleporterTransforms.Add(go.transform);
            _allCreatedObjects.Add(go);
        }

        // =====================================================================
        //  DECORATIONS
        // =====================================================================

        private void RenderDecorations(MapDefinition map)
        {
            if (map.decorations == null) return;

            foreach (var dec in map.decorations)
            {
                GameObject go = null;

                switch (dec.type?.ToLowerInvariant())
                {
                    case "tree":
                    case "pine":
                        go = CreateTreeDecoration(dec);
                        break;
                    case "snowman":
                        go = CreateSnowmanDecoration(dec);
                        break;
                    case "cactus":
                        go = CreateCactusDecoration(dec);
                        break;
                    default:
                        go = CreateGenericDecoration(dec);
                        break;
                }

                if (go != null)
                {
                    go.transform.SetParent(_worldRoot);
                    _allCreatedObjects.Add(go);
                }
            }
        }

        private GameObject CreateTreeDecoration(DecorationData dec)
        {
            var go = new GameObject("Tree");
            go.transform.position = SpriteUtility.GameToWorld(dec.x, dec.y);

            // Trunk
            float trunkW = 12f * dec.scale;
            float trunkH = 40f * dec.scale;
            var trunk = CreateSpriteObject("Trunk", go.transform,
                new Vector3(0f, trunkH / 2f, 0f),
                new Vector2(trunkW, trunkH), SortDecoration);
            trunk.GetComponent<SpriteRenderer>().color = new Color(0.45f, 0.3f, 0.15f);

            // Foliage (triangle)
            float foliageW = 50f * dec.scale;
            float foliageH = 70f * dec.scale;
            var foliage = new GameObject("Foliage");
            foliage.transform.SetParent(go.transform);
            foliage.transform.localPosition = new Vector3(0f, trunkH, 0f);

            var sr = foliage.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteUtility.CreateTriangleSprite(
                Mathf.RoundToInt(foliageW), Mathf.RoundToInt(foliageH));
            sr.color = new Color(0.2f, 0.65f, 0.25f);
            sr.sortingOrder = SortDecoration + 1;

            return go;
        }

        private GameObject CreateSnowmanDecoration(DecorationData dec)
        {
            var go = new GameObject("Snowman");
            go.transform.position = SpriteUtility.GameToWorld(dec.x, dec.y);

            float baseSize = 28f * dec.scale;
            float headSize = 18f * dec.scale;

            // Body (lower circle)
            var body = new GameObject("Body");
            body.transform.SetParent(go.transform);
            body.transform.localPosition = new Vector3(0f, baseSize / 2f, 0f);
            var bodySr = body.AddComponent<SpriteRenderer>();
            bodySr.sprite = _circleSprite;
            bodySr.color = new Color(0.95f, 0.95f, 1f);
            bodySr.sortingOrder = SortDecoration;
            body.transform.localScale = Vector3.one * (baseSize / 64f);

            // Head (upper circle)
            var head = new GameObject("Head");
            head.transform.SetParent(go.transform);
            head.transform.localPosition = new Vector3(0f, baseSize + headSize / 2f, 0f);
            var headSr = head.AddComponent<SpriteRenderer>();
            headSr.sprite = _circleSprite;
            headSr.color = new Color(0.95f, 0.95f, 1f);
            headSr.sortingOrder = SortDecoration + 1;
            head.transform.localScale = Vector3.one * (headSize / 64f);

            return go;
        }

        private GameObject CreateCactusDecoration(DecorationData dec)
        {
            var go = new GameObject("Cactus");
            go.transform.position = SpriteUtility.GameToWorld(dec.x, dec.y);

            float bodyW = 16f * dec.scale;
            float bodyH = 50f * dec.scale;

            // Main stem
            var stem = CreateSpriteObject("Stem", go.transform,
                new Vector3(0f, bodyH / 2f, 0f),
                new Vector2(bodyW, bodyH), SortDecoration);
            stem.GetComponent<SpriteRenderer>().color = new Color(0.3f, 0.7f, 0.2f);

            // Left arm
            float armW = 10f * dec.scale;
            float armH = 20f * dec.scale;
            var leftArm = CreateSpriteObject("LeftArm", go.transform,
                new Vector3(-bodyW, bodyH * 0.6f, 0f),
                new Vector2(armW, armH), SortDecoration);
            leftArm.GetComponent<SpriteRenderer>().color = new Color(0.3f, 0.7f, 0.2f);

            // Right arm
            var rightArm = CreateSpriteObject("RightArm", go.transform,
                new Vector3(bodyW, bodyH * 0.45f, 0f),
                new Vector2(armW, armH), SortDecoration);
            rightArm.GetComponent<SpriteRenderer>().color = new Color(0.3f, 0.7f, 0.2f);

            return go;
        }

        private GameObject CreateGenericDecoration(DecorationData dec)
        {
            var go = new GameObject($"Decoration_{dec.type}");
            go.transform.position = SpriteUtility.GameToWorld(dec.x, dec.y);

            float size = 30f * dec.scale;
            var body = CreateSpriteObject("Body", go.transform,
                new Vector3(0f, size / 2f, 0f),
                new Vector2(size, size), SortDecoration);
            body.GetComponent<SpriteRenderer>().color = new Color(0.6f, 0.6f, 0.6f, 0.5f);

            return go;
        }

        // =====================================================================
        //  SHIELD ITEMS
        // =====================================================================

        /// <summary>
        /// Add a shield item visual at the given game coordinates.
        /// Called by the game manager when a shield spawns.
        /// </summary>
        public void AddShieldItem(int id, float gameX, float gameY)
        {
            var go = new GameObject($"ShieldItem_{id}");
            go.transform.SetParent(_worldRoot);
            Vector3 worldPos = SpriteUtility.GameToWorld(gameX, gameY);
            go.transform.position = worldPos;

            // Outer glow
            var glow = new GameObject("Glow");
            glow.transform.SetParent(go.transform);
            glow.transform.localPosition = Vector3.zero;
            var glowSr = glow.AddComponent<SpriteRenderer>();
            glowSr.sprite = _circleSprite;
            glowSr.color = new Color(0.3f, 0.5f, 1f, 0.3f);
            glowSr.sortingOrder = SortItem - 1;
            float glowScale = GameConstants.SHIELD_PICKUP_RANGE * 2f / 64f;
            glow.transform.localScale = new Vector3(glowScale, glowScale, 1f);

            // Core orb
            var core = new GameObject("Core");
            core.transform.SetParent(go.transform);
            core.transform.localPosition = Vector3.zero;
            var coreSr = core.AddComponent<SpriteRenderer>();
            coreSr.sprite = _circleSprite;
            coreSr.color = new Color(0.4f, 0.7f, 1f, 0.9f);
            coreSr.sortingOrder = SortItem;
            float coreScale = 20f / 64f;
            core.transform.localScale = new Vector3(coreScale, coreScale, 1f);

            _shieldVisuals.Add(new ShieldItemVisual
            {
                go = go,
                basePosition = worldPos,
                id = id
            });
            _allCreatedObjects.Add(go);
        }

        /// <summary>
        /// Remove a shield item visual by its ID.
        /// Called when a player picks up a shield.
        /// </summary>
        public void RemoveShieldItem(int id)
        {
            for (int i = _shieldVisuals.Count - 1; i >= 0; i--)
            {
                if (_shieldVisuals[i].id == id)
                {
                    if (_shieldVisuals[i].go != null)
                    {
                        _allCreatedObjects.Remove(_shieldVisuals[i].go);
                        Destroy(_shieldVisuals[i].go);
                    }
                    _shieldVisuals.RemoveAt(i);
                    break;
                }
            }
        }

        // =====================================================================
        //  ANIMATION
        // =====================================================================

        private void AnimateShieldItems()
        {
            float bobOffset = Mathf.Sin(Time.time * ShieldBobSpeed) * ShieldBobAmplitude;

            for (int i = 0; i < _shieldVisuals.Count; i++)
            {
                var sv = _shieldVisuals[i];
                if (sv.go == null) continue;

                sv.go.transform.position = sv.basePosition + new Vector3(0f, bobOffset, 0f);
            }
        }

        private void AnimateTeleporters()
        {
            float rotAmount = TeleporterRotationSpeed * Time.deltaTime;

            foreach (var t in _teleporterTransforms)
            {
                if (t == null) continue;
                t.Rotate(0f, 0f, rotAmount);
            }
        }

        // =====================================================================
        //  HELPERS
        // =====================================================================

        /// <summary>
        /// Create a sprite object with a white pixel sprite, scaled to the given size.
        /// </summary>
        private GameObject CreateSpriteObject(string name, Transform parent,
            Vector3 localPos, Vector2 size, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _whiteSprite;
            sr.sortingOrder = sortingOrder;

            return go;
        }

        private void OnDestroy()
        {
            Cleanup();
        }
    }
}
