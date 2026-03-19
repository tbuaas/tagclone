using UnityEngine;
using System.Collections.Generic;
using TagGame.Core;
using TagGame.Utility;

namespace TagGame.World
{
    /// <summary>
    /// Renders the entire game world from a MapDefinition.
    /// Creates GameObjects for platforms, trampolines, teleporters, decorations,
    /// and shield items. Matches PyGame rendering as closely as possible.
    /// </summary>
    public class MapRenderer : MonoBehaviour
    {
        // Sorting orders
        private const int SortBackground = -100;
        private const int SortPlatformShadow = 9;
        private const int SortPlatformBody = 10;
        private const int SortPlatformTop = 11;
        private const int SortPlatformAccent = 12;
        private const int SortDecoration = 5; // Behind platforms (PyGame draws decorations first)
        private const int SortDecorationDetail = 6;
        private const int SortTrampoline = 25;
        private const int SortTeleporter = 28;
        private const int SortItem = 30;

        private const float PassthroughAlpha = 0.55f;
        private const float ShieldBobSpeed = 2f;
        private const float ShieldBobAmplitude = 8f;
        private const float TeleporterRotationSpeed = 45f;
        private const float WallThreshold = 80f; // ph > 80 = wall/ground

        private MapDefinition _currentMap;
        private BackgroundRenderer _background;
        private Transform _worldRoot;

        [SerializeField] private Sprite trampolineSprite;

        private Sprite _whiteSprite;
        private Sprite _circleSprite;

        private readonly List<GameObject> _allCreatedObjects = new List<GameObject>();
        private readonly List<ShieldItemVisual> _shieldVisuals = new List<ShieldItemVisual>();
        private readonly List<Transform> _teleporterTransforms = new List<Transform>();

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

        public void RenderMap(MapDefinition map)
        {
            Cleanup();
            _currentMap = map;

            var rootGO = new GameObject("WorldRoot");
            rootGO.transform.SetParent(transform);
            _worldRoot = rootGO.transform;
            _allCreatedObjects.Add(rootGO);

            // Background
            var bgGO = new GameObject("Background");
            bgGO.transform.SetParent(_worldRoot);
            _background = bgGO.AddComponent<BackgroundRenderer>();
            _background.Initialize(map.theme, map.width, map.height);

            // Render in PyGame order: decorations first (behind), then platforms on top
            RenderBackgroundSilhouettes(map);
            RenderDecorations(map);
            RenderJSOriginalDecorations(map);
            RenderPlatforms(map);
            RenderTrampolines(map);
            RenderTeleporters(map);
        }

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
        //  BACKGROUND SILHOUETTES - procedural mountain/cloud/building shapes
        // =====================================================================

        private const int SortSilhouetteBack = -50;
        private const int SortSilhouetteMid = -40;
        private const int SortSilhouetteFront = -30;

        private void RenderBackgroundSilhouettes(MapDefinition map)
        {
            var container = new GameObject("BackgroundSilhouettes");
            container.transform.SetParent(_worldRoot);
            _allCreatedObjects.Add(container);

            switch (map.name?.ToLowerInvariant())
            {
                case "nature":
                    RenderNatureSilhouettes(container.transform, map.theme);
                    break;
                case "winter":
                    RenderWinterSilhouettes(container.transform, map.theme);
                    break;
                case "desert":
                    RenderDesertSilhouettes(container.transform, map.theme);
                    break;
            }
        }

        private void RenderNatureSilhouettes(Transform parent, MapTheme theme)
        {
            // Nature: blue building/ruin silhouettes behind platforms
            // Reference shows wide architectural ruins (temple-like) with flat tops,
            // column supports, and horizontal connecting bars (lintels).
            Color silColor = new Color(
                theme.skyTop.r * 0.7f + theme.platformColor.r * 0.3f,
                theme.skyTop.g * 0.7f + theme.platformColor.g * 0.3f,
                theme.skyTop.b * 0.7f + theme.platformColor.b * 0.3f,
                0.25f);

            Color silColorLight = silColor;
            silColorLight.a = 0.15f;

            // Back layer: rolling hills (large overlapping circles)
            float[][] backHills = new float[][] {
                new float[] { 1400f, 2100f, 550f },
                new float[] { 2300f, 2200f, 650f },
                new float[] { 3200f, 2000f, 700f },
                new float[] { 4100f, 2100f, 600f },
                new float[] { 4800f, 2200f, 500f },
            };
            foreach (var h in backHills)
                CreateSilhouetteCircle(parent, h[0], h[1], h[2], silColorLight, SortSilhouetteBack);

            // Mid layer: wide ruin structures with columns and lintels
            // Ruin group 1 (left-center): wide base with columns
            CreateSilhouetteRect(parent, 1500f, 1400f, 350f, 800f, silColor, SortSilhouetteMid); // wide base
            CreateSilhouetteRect(parent, 1520f, 1100f, 60f, 350f, silColor, SortSilhouetteMid); // column
            CreateSilhouetteRect(parent, 1650f, 1150f, 60f, 300f, silColor, SortSilhouetteMid); // column
            CreateSilhouetteRect(parent, 1780f, 1080f, 60f, 370f, silColor, SortSilhouetteMid); // column
            CreateSilhouetteRect(parent, 1500f, 1080f, 350f, 50f, silColor, SortSilhouetteMid); // lintel across top

            // Ruin group 2 (center): taller with more columns
            CreateSilhouetteRect(parent, 2500f, 1300f, 450f, 900f, silColor, SortSilhouetteMid); // wide base
            CreateSilhouetteRect(parent, 2530f, 950f, 60f, 400f, silColor, SortSilhouetteMid); // column
            CreateSilhouetteRect(parent, 2680f, 1000f, 60f, 350f, silColor, SortSilhouetteMid); // column
            CreateSilhouetteRect(parent, 2830f, 970f, 60f, 380f, silColor, SortSilhouetteMid); // column
            CreateSilhouetteRect(parent, 2500f, 930f, 400f, 55f, silColor, SortSilhouetteMid); // lintel

            // Ruin group 3 (right-center)
            CreateSilhouetteRect(parent, 3700f, 1250f, 380f, 650f, silColor, SortSilhouetteMid); // wide base
            CreateSilhouetteRect(parent, 3720f, 900f, 60f, 400f, silColor, SortSilhouetteMid); // column
            CreateSilhouetteRect(parent, 3860f, 950f, 60f, 350f, silColor, SortSilhouetteMid); // column
            CreateSilhouetteRect(parent, 4000f, 920f, 60f, 380f, silColor, SortSilhouetteMid); // column
            CreateSilhouetteRect(parent, 3700f, 880f, 380f, 50f, silColor, SortSilhouetteMid); // lintel

            // Front layer: more solid hill shapes
            Color silFront = silColor;
            silFront.a = 0.20f;
            CreateSilhouetteCircle(parent, 1800f, 2300f, 450f, silFront, SortSilhouetteFront);
            CreateSilhouetteCircle(parent, 3000f, 2350f, 550f, silFront, SortSilhouetteFront);
            CreateSilhouetteCircle(parent, 4300f, 2300f, 480f, silFront, SortSilhouetteFront);
        }

        private void RenderWinterSilhouettes(Transform parent, MapTheme theme)
        {
            // Winter: mesh-based rolling hills for precise control over the silhouette profile.
            // Two layers: back (lighter) and front (darker) for depth, matching reference.
            // Reference mountain color ~RGB(146, 156, 237) against sky RGB(173, 179, 255).

            Color backMtnColor = new Color(
                theme.skyTop.r * 0.90f,
                theme.skyTop.g * 0.92f,
                theme.skyTop.b * 0.96f,
                1f);

            Color frontMtnColor = new Color(
                theme.skyTop.r * 0.845f,
                theme.skyTop.g * 0.872f,
                theme.skyTop.b * 0.929f,
                1f);

            // Back layer control points: { gameX, peakGameY }
            // peakGameY ~950-1200, creating undulating profile visible at screen y≈37-47%
            float[][] backProfile = new float[][] {
                new float[] { 500f, 1300f },
                new float[] { 1200f, 1050f },  // left peak
                new float[] { 1700f, 1200f },  // dip
                new float[] { 2200f, 950f },   // HIGH peak
                new float[] { 2700f, 1150f },  // dip
                new float[] { 3200f, 1100f },  // gentle rise
                new float[] { 3700f, 950f },   // HIGH peak
                new float[] { 4200f, 1100f },  // dip
                new float[] { 4700f, 1000f },  // right peak
                new float[] { 5500f, 1300f },
            };
            CreateMountainMesh(parent, backProfile, backMtnColor, SortSilhouetteBack, 3000f);

            // Front layer: darker, peaks at gameY ~1150-1450
            float[][] frontProfile = new float[][] {
                new float[] { 500f, 1500f },
                new float[] { 1100f, 1300f },
                new float[] { 1500f, 1200f },  // left peak
                new float[] { 2000f, 1350f },  // valley
                new float[] { 2500f, 1150f },  // HIGH peak
                new float[] { 3000f, 1400f },  // deep valley
                new float[] { 3500f, 1200f },  // peak
                new float[] { 4000f, 1350f },  // valley
                new float[] { 4500f, 1200f },  // peak
                new float[] { 5000f, 1300f },
                new float[] { 5500f, 1500f },
            };
            CreateMountainMesh(parent, frontProfile, frontMtnColor, SortSilhouetteMid, 3000f);

            // Cloud clusters: soft white, floating freely at various heights.
            // Reference shows clouds dispersed throughout the level, NOT sitting on platforms.
            Color cloudColor = new Color(1f, 1f, 1f, 0.30f);

            float[][] clouds = new float[][] {
                new float[] { 1300f, 1200f, 140f },   // upper-left
                new float[] { 2000f, 1050f, 130f },   // upper-center-left
                new float[] { 3200f, 1100f, 150f },   // upper-center
                new float[] { 4500f, 1150f, 130f },   // upper-right
                new float[] { 1600f, 1650f, 120f },   // mid-left
                new float[] { 2700f, 1550f, 135f },   // mid-center
                new float[] { 3700f, 1500f, 125f },   // mid-center-right
                new float[] { 4200f, 1750f, 120f },   // mid-right
                new float[] { 1200f, 2100f, 110f },   // lower-left
                new float[] { 3000f, 1900f, 115f },   // lower-center
                new float[] { 4600f, 2050f, 125f },   // lower-right
            };
            foreach (var c in clouds)
            {
                float cx = c[0], cy = c[1], cs = c[2];
                CreateSilhouetteCircle(parent, cx - cs * 0.5f, cy + cs * 0.05f, cs * 0.42f, cloudColor, SortSilhouetteFront);
                CreateSilhouetteCircle(parent, cx - cs * 0.15f, cy - cs * 0.12f, cs * 0.52f, cloudColor, SortSilhouetteFront);
                CreateSilhouetteCircle(parent, cx + cs * 0.2f, cy - cs * 0.08f, cs * 0.55f, cloudColor, SortSilhouetteFront);
                CreateSilhouetteCircle(parent, cx + cs * 0.45f, cy + cs * 0.05f, cs * 0.40f, cloudColor, SortSilhouetteFront);
                CreateSilhouetteCircle(parent, cx, cy, cs * 0.45f, cloudColor, SortSilhouetteFront);
            }
        }

        private void RenderDesertSilhouettes(Transform parent, MapTheme theme)
        {
            // Desert reference: very subtle smooth rounded hill domes as a gentle horizon.
            // Use LARGE radii with centers well below visible area so only gentle top arcs show.
            Color mountainColor = new Color(
                theme.treeFoliage.r * 0.55f + theme.skyTop.r * 0.45f,
                theme.treeFoliage.g * 0.55f + theme.skyTop.g * 0.45f,
                theme.treeFoliage.b * 0.35f + theme.skyTop.b * 0.65f,
                0.12f);

            Color mountainColorFront = mountainColor;
            mountainColorFront.a = 0.08f;

            // Back layer: huge circles with centers near floor, only top arcs visible
            float[][] backHills = new float[][] {
                new float[] { 1400f, 2300f, 800f },
                new float[] { 2200f, 2250f, 850f },
                new float[] { 3000f, 2280f, 820f },
                new float[] { 3800f, 2230f, 870f },
                new float[] { 4500f, 2280f, 810f },
            };
            foreach (var h in backHills)
                CreateSilhouetteCircle(parent, h[0], h[1], h[2], mountainColor, SortSilhouetteBack);

            // Front layer: similar large circles, even more subtle
            float[][] frontHills = new float[][] {
                new float[] { 1800f, 2350f, 750f },
                new float[] { 2600f, 2320f, 780f },
                new float[] { 3400f, 2340f, 760f },
                new float[] { 4200f, 2310f, 770f },
            };
            foreach (var h in frontHills)
                CreateSilhouetteCircle(parent, h[0], h[1], h[2], mountainColorFront, SortSilhouetteFront);
        }

        /// <summary>
        /// Creates a filled mountain silhouette mesh from control points using Catmull-Rom interpolation.
        /// Control points define the top edge profile; the mesh extends down to bottomY.
        /// </summary>
        private void CreateMountainMesh(Transform parent, float[][] controlPoints, Color color, int sortingOrder, float bottomY)
        {
            // Interpolate control points with Catmull-Rom for smooth curves
            var profilePoints = new System.Collections.Generic.List<Vector2>();
            int segments = 20; // segments between each pair of control points

            for (int i = 0; i < controlPoints.Length - 1; i++)
            {
                float x0 = i > 0 ? controlPoints[i - 1][0] : controlPoints[i][0] * 2f - controlPoints[i + 1][0];
                float y0 = i > 0 ? controlPoints[i - 1][1] : controlPoints[i][1];
                float x1 = controlPoints[i][0];
                float y1 = controlPoints[i][1];
                float x2 = controlPoints[i + 1][0];
                float y2 = controlPoints[i + 1][1];
                float x3 = i + 2 < controlPoints.Length ? controlPoints[i + 2][0] : controlPoints[i + 1][0] * 2f - controlPoints[i][0];
                float y3 = i + 2 < controlPoints.Length ? controlPoints[i + 2][1] : controlPoints[i + 1][1];

                for (int s = 0; s < segments; s++)
                {
                    float t = s / (float)segments;
                    float px = CatmullRom(x0, x1, x2, x3, t);
                    float py = CatmullRom(y0, y1, y2, y3, t);
                    profilePoints.Add(new Vector2(px, py));
                }
            }
            // Add last point
            profilePoints.Add(new Vector2(controlPoints[controlPoints.Length - 1][0], controlPoints[controlPoints.Length - 1][1]));

            // Build mesh: triangle strip from profile down to bottomY
            int n = profilePoints.Count;
            var vertices = new Vector3[n * 2];
            var triangles = new int[(n - 1) * 6];
            var colors = new Color[n * 2];

            for (int i = 0; i < n; i++)
            {
                Vector3 top = SpriteUtility.GameToWorld(profilePoints[i].x, profilePoints[i].y);
                Vector3 bot = SpriteUtility.GameToWorld(profilePoints[i].x, bottomY);
                vertices[i * 2] = top;
                vertices[i * 2 + 1] = bot;
                colors[i * 2] = color;
                colors[i * 2 + 1] = color;
            }

            for (int i = 0; i < n - 1; i++)
            {
                int vi = i * 2;
                int ti = i * 6;
                triangles[ti] = vi;
                triangles[ti + 1] = vi + 2;
                triangles[ti + 2] = vi + 1;
                triangles[ti + 3] = vi + 1;
                triangles[ti + 4] = vi + 2;
                triangles[ti + 5] = vi + 3;
            }

            var mesh = new Mesh();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.colors = colors;
            mesh.RecalculateNormals();

            var go = new GameObject("MountainMesh");
            go.transform.SetParent(parent);
            go.transform.localPosition = Vector3.zero;
            var mf = go.AddComponent<MeshFilter>();
            mf.mesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.material = new Material(Shader.Find("Sprites/Default"));
            mr.sortingOrder = sortingOrder;
        }

        private static float CatmullRom(float p0, float p1, float p2, float p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                2f * p1 +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3
            );
        }

        private void CreateSilhouetteCircle(Transform parent, float gx, float gy,
            float radius, Color color, int sortingOrder)
        {
            var go = new GameObject("SilCircle");
            go.transform.SetParent(parent);
            go.transform.position = SpriteUtility.GameToWorld(gx, gy);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _circleSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            float scale = (radius * 2f) / 64f;
            go.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void CreateSilhouetteTriangle(Transform parent, float baseX, float baseY,
            float width, float height, Color color, int sortingOrder)
        {
            // Triangle sprite has pivot at bottom-center, pointing up
            // baseX, baseY = bottom center in game coords (Y-down)
            var triSprite = SpriteUtility.CreateTriangleSprite(40, 60);
            var go = new GameObject("SilTriangle");
            go.transform.SetParent(parent);
            // In game coords: baseY is the bottom of the mountain, peak is at baseY - height
            // GameToWorld flips Y, so the triangle base goes at baseY and it points upward
            go.transform.position = SpriteUtility.GameToWorld(baseX, baseY);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = triSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            // Scale: sprite is 40px wide, 60px tall at PPU=1
            go.transform.localScale = new Vector3(width / 40f, height / 60f, 1f);
        }

        private void CreateSilhouetteRect(Transform parent, float gx, float gy,
            float w, float h, Color color, int sortingOrder)
        {
            var go = new GameObject("SilRect");
            go.transform.SetParent(parent);
            // Position at center of rect (gx,gy is top-left in game coords)
            go.transform.position = SpriteUtility.GameToWorld(gx + w / 2f, gy + h / 2f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _whiteSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            go.transform.localScale = new Vector3(w, h, 1f);
        }

        // =====================================================================
        //  JS-ORIGINAL DECORATIONS - features from the Construct 3 original
        //  that are not present in the PyGame port (pyramids, sphinx, candy
        //  canes, Christmas lights, dinosaur fossils, platform edge patterns)
        // =====================================================================

        private const int SortJSDecoration = 7; // Between decorations and platforms
        private const int SortJSDecorationFront = 13; // In front of platforms
        private const int SortWallDecoration = 14; // On top of wall surfaces (must be > SortPlatformAccent)

        private void RenderJSOriginalDecorations(MapDefinition map)
        {
            var container = new GameObject("JSDecorations");
            container.transform.SetParent(_worldRoot);
            _allCreatedObjects.Add(container);

            switch (map.name?.ToLowerInvariant())
            {
                case "nature":
                    RenderNatureJSDecorations(container.transform, map);
                    break;
                case "winter":
                    RenderWinterJSDecorations(container.transform, map);
                    break;
                case "desert":
                    RenderDesertJSDecorations(container.transform, map);
                    break;
            }

            // Platform edge patterns for all levels
            RenderPlatformEdgePatterns(container.transform, map);
        }

        // ----- NATURE: Dinosaur fossils on walls, green fence at bottom -----

        private void RenderNatureJSDecorations(Transform parent, MapDefinition map)
        {
            var theme = map.theme;

            // Dinosaur fossil silhouettes on the pink walls
            // Left wall visible area: x≈597 to 1105 (width ≈508px)
            // Right wall visible area: x≈4888 to 5403 (width ≈515px)
            // Fossils must stay WITHIN wall boundaries
            RenderDinoFossil(parent, 600f, 100f, 480f, 700f, false, theme);
            RenderDinoFossil(parent, 620f, 1200f, 460f, 650f, false, theme);
            // Right wall: mirrored
            RenderDinoFossil(parent, 4900f, 100f, 480f, 700f, true, theme);
            RenderDinoFossil(parent, 4920f, 1200f, 460f, 650f, true, theme);

            // Green grass mounds at the very bottom of play area
            // Reference shows wide, low, overlapping semicircular green shapes
            Color fenceColor = new Color(
                theme.platformTopColor.r * 0.75f,
                theme.platformTopColor.g * 1f,
                theme.platformTopColor.b * 0.65f,
                0.80f);
            Color fenceLighter = new Color(
                Mathf.Min(1f, fenceColor.r * 1.1f),
                Mathf.Min(1f, fenceColor.g * 1.1f),
                fenceColor.b * 0.95f,
                0.75f);
            float fenceY = 2400f; // At the floor level
            // Large overlapping semicircle grass mounds
            float[] moundPositions = new float[] {
                1200f, 1450f, 1700f, 1950f, 2200f, 2500f, 2800f,
                3100f, 3400f, 3700f, 3950f, 4200f, 4500f, 4750f
            };
            for (int i = 0; i < moundPositions.Length; i++)
            {
                float mx = moundPositions[i];
                // Vary size slightly for organic feel
                float moundR = 45f + Mathf.Sin(i * 1.7f) * 12f;
                // Main mound circle (bottom half visible above floor)
                CreateCircleWorld(parent, mx, fenceY - moundR * 0.3f, moundR,
                    fenceColor, SortJSDecoration);
                // Lighter highlight on top portion
                CreateCircleWorld(parent, mx + 10f, fenceY - moundR * 0.5f, moundR * 0.6f,
                    fenceLighter, SortJSDecoration + 1);
            }
        }

        private void RenderDinoFossil(Transform parent, float gx, float gy,
            float w, float h, bool flipX, MapTheme theme)
        {
            // T-Rex skeleton silhouette - visible darker shade of wall color
            Color fossilColor = new Color(
                theme.wallColor.r * 0.60f,
                theme.wallColor.g * 0.35f,
                theme.wallColor.b * 0.42f,
                0.82f);

            float dir = flipX ? -1f : 1f;
            float cx = gx + w / 2f;
            float cy = gy + h / 2f;
            float bone = w * 0.065f; // Extra thick bones for visibility at zoomed-out scale

            // === SKULL (rectangular, not circular) ===
            float skullW = w * 0.18f;
            float skullH = w * 0.10f;
            float skullX = cx + dir * w * 0.32f;
            float skullY = cy - h * 0.35f;
            // Main skull block
            CreateRect(parent,
                flipX ? skullX - skullW : skullX,
                skullY, skullW, skullH, fossilColor, SortWallDecoration);
            // Eye socket (hole)
            float eyeR = skullH * 0.25f;
            CreateCircleWorld(parent,
                skullX + dir * skullW * 0.55f,
                skullY + skullH * 0.3f, eyeR,
                new Color(fossilColor.r * 1.3f, fossilColor.g * 1.3f, fossilColor.b * 1.3f, 0.3f),
                SortWallDecoration + 1);
            // Snout extension
            CreateRect(parent,
                flipX ? skullX - skullW * 0.4f - skullW : skullX + skullW,
                skullY + skullH * 0.2f, skullW * 0.4f, skullH * 0.5f, fossilColor, SortWallDecoration);
            // Jaw (below skull)
            CreateRect(parent,
                flipX ? skullX - skullW * 0.8f : skullX + skullW * 0.2f,
                skullY + skullH, skullW * 0.6f, bone * 1.5f, fossilColor, SortWallDecoration);
            // Teeth
            for (int t = 0; t < 4; t++)
            {
                float tx = skullX + dir * (skullW * 0.25f + t * skullW * 0.15f);
                CreateRect(parent, tx - bone * 0.4f, skullY + skullH - bone, bone * 0.8f, bone * 2f, fossilColor, SortWallDecoration);
            }

            // === NECK (diagonal connection) ===
            float neckEndX = cx + dir * w * 0.15f;
            float neckEndY = cy - h * 0.18f;
            int neckSegs = 5;
            for (int i = 0; i < neckSegs; i++)
            {
                float t1 = (float)i / neckSegs;
                float t2 = (float)(i + 1) / neckSegs;
                float nx = Mathf.Lerp(skullX, neckEndX, (t1 + t2) / 2f);
                float ny = Mathf.Lerp(skullY + skullH * 0.5f, neckEndY, (t1 + t2) / 2f);
                float segW = bone * 2.5f;
                float segH = Mathf.Abs(Mathf.Lerp(skullY + skullH * 0.5f, neckEndY, t2) -
                    Mathf.Lerp(skullY + skullH * 0.5f, neckEndY, t1)) + bone;
                CreateRect(parent, nx - segW / 2f, ny - segH / 2f, segW, segH, fossilColor, SortWallDecoration);
            }

            // === SPINE (thick horizontal backbone) ===
            float spineY = cy - h * 0.12f;
            float spineStartX = cx + dir * w * 0.15f;
            float spineEndX = cx - dir * w * 0.32f;
            float spineLen = Mathf.Abs(spineEndX - spineStartX);
            CreateRect(parent, Mathf.Min(spineStartX, spineEndX), spineY - bone,
                spineLen, bone * 2.5f, fossilColor, SortWallDecoration);

            // === RIBS (hanging down from spine, slightly curved) ===
            int ribCount = 8;
            for (int i = 0; i < ribCount; i++)
            {
                float ribT = (float)(i + 0.5f) / ribCount;
                float ribTopX = Mathf.Lerp(spineStartX, spineEndX, ribT);
                float ribLen = h * (0.10f + i * 0.012f);
                // Upper rib segment (vertical)
                CreateRect(parent, ribTopX - bone * 0.8f, spineY + bone,
                    bone * 1.6f, ribLen * 0.55f, fossilColor, SortWallDecoration);
                // Lower rib segment (angled outward slightly)
                float ribBottomX = ribTopX + dir * bone * 2f;
                CreateRect(parent, ribBottomX - bone * 0.6f, spineY + bone + ribLen * 0.5f,
                    bone * 1.2f, ribLen * 0.5f, fossilColor, SortWallDecoration);
            }

            // === TAIL (tapering segments curving down and back) ===
            float tailX = Mathf.Lerp(spineStartX, spineEndX, 1f); // End of spine
            float tailY = spineY;
            for (int i = 0; i < 10; i++)
            {
                float segX = tailX - dir * i * w * 0.04f;
                float segY = tailY + i * h * 0.025f + i * i * h * 0.003f;
                float segThick = bone * (2.2f - i * 0.15f);
                float segLen = w * 0.05f;
                CreateRect(parent, Mathf.Min(segX, segX - dir * segLen), segY - segThick / 2f,
                    segLen, Mathf.Max(segThick, bone * 0.5f), fossilColor, SortWallDecoration);
            }

            // === HIP BONE (pelvis - wider area near back legs) ===
            float hipX = Mathf.Lerp(spineStartX, spineEndX, 0.7f);
            CreateRect(parent, hipX - bone * 3f, spineY - bone * 0.5f,
                bone * 6f, bone * 4f, fossilColor, SortWallDecoration);

            // === FRONT LEGS (smaller, T-Rex style) ===
            float flegX = cx + dir * w * 0.1f;
            float flegY = spineY + bone * 2f;
            // Upper arm
            CreateRect(parent, flegX - bone, flegY, bone * 2f, h * 0.08f, fossilColor, SortWallDecoration);
            // Lower arm
            CreateRect(parent, flegX - bone * 0.7f, flegY + h * 0.07f, bone * 1.4f, h * 0.06f, fossilColor, SortWallDecoration);
            // Tiny claws
            CreateRect(parent, flegX - bone * 2f, flegY + h * 0.12f, bone * 3f, bone, fossilColor, SortWallDecoration);

            // === BACK LEGS (large, powerful) ===
            float blegX = Mathf.Lerp(spineStartX, spineEndX, 0.65f);
            float blegY = spineY + bone * 3f;
            // Thigh
            CreateRect(parent, blegX - bone * 1.5f, blegY, bone * 3f, h * 0.14f, fossilColor, SortWallDecoration);
            // Shin
            CreateRect(parent, blegX - bone, blegY + h * 0.13f, bone * 2f, h * 0.12f, fossilColor, SortWallDecoration);
            // Foot
            CreateRect(parent, blegX - bone * 3f, blegY + h * 0.24f, bone * 6f, bone * 1.5f, fossilColor, SortWallDecoration);
            // Toes
            for (int t = 0; t < 3; t++)
            {
                float toeX = blegX - bone * 2.5f + t * bone * 2f;
                CreateRect(parent, toeX, blegY + h * 0.25f, bone, bone * 2f, fossilColor, SortWallDecoration);
            }
        }

        // ----- WINTER: Candy canes, Christmas lights -----

        private void RenderWinterJSDecorations(Transform parent, MapDefinition map)
        {
            var theme = map.theme;

            // Candy canes - medium prominence, thin sticks matching reference
            RenderCandyCane(parent, 1150f, 2057f, 250f, theme);
            RenderCandyCane(parent, 3800f, 1580f, 220f, theme);

            // Christmas lights - thin string lights draped between platform edges
            // Reference shows thin dark wire with small colored dots
            Color[] lightColors = new Color[] {
                new Color(1f, 0.15f, 0.15f, 1f),   // red
                new Color(0.1f, 0.75f, 0.15f, 1f),  // green
                new Color(1f, 0.85f, 0.0f, 1f),     // yellow
                new Color(0.15f, 0.3f, 1f, 1f),     // blue
            };

            // Drape lights between platform edge pairs across the level
            // Upper row: connecting upper platforms
            RenderChristmasLights(parent, 1250f, 1130f, 1809f, 1285f, lightColors);  // plat(1250)→plat(2024)
            RenderChristmasLights(parent, 3893f, 1225f, 4605f, 1328f, lightColors);  // plat(3654)→plat(4372)
            // Mid row: connecting mid platforms
            RenderChristmasLights(parent, 1469f, 1465f, 2531f, 1564f, lightColors);  // plat(1294)→plat(2977)
            RenderChristmasLights(parent, 3422f, 1564f, 3690f, 1698f, lightColors);  // plat(2977)→plat(3930)
            RenderChristmasLights(parent, 4170f, 1698f, 4890f, 1578f, lightColors);  // plat(3930)→plat(4700)
            // Lower row: connecting lower platforms
            RenderChristmasLights(parent, 1437f, 2058f, 2125f, 1895f, lightColors);  // plat(1172)→plat(2370)
        }

        private void RenderCandyCane(Transform parent, float gx, float gy, float height, MapTheme theme)
        {
            Color red = new Color(0.9f, 0.15f, 0.15f, 1f);
            Color white = new Color(1f, 1f, 1f, 0.95f);
            float stickW = height * 0.07f; // Thin elegant stick

            // Vertical stick with red/white diagonal stripes
            int stripes = 12;
            float stripeH = height / stripes;
            for (int i = 0; i < stripes; i++)
            {
                Color c = (i % 2 == 0) ? red : white;
                CreateRect(parent, gx - stickW / 2f, gy - height + i * stripeH, stickW, stripeH + 1f, c, SortJSDecorationFront);
            }

            // 3D effect: lighter edge highlight
            Color highlight = new Color(1f, 0.7f, 0.7f, 0.3f);
            CreateRect(parent, gx - stickW / 2f - 1f, gy - height, 2f, height, highlight, SortJSDecorationFront - 1);

            // Curved top (hook) - proportional to height
            float hookR = height * 0.10f;
            float hookCX = gx + hookR;
            float hookCY = gy - height;
            // Arc: more segments for smoother curve
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI * (1f - (float)i / 10f);
                float px = hookCX + Mathf.Cos(angle) * hookR;
                float py = hookCY - Mathf.Sin(angle) * hookR;
                Color c = (i % 2 == 0) ? red : white;
                CreateCircleWorld(parent, px, py, stickW * 0.55f, c, SortJSDecorationFront);
            }
        }

        private void RenderChristmasLights(Transform parent, float x1, float y1,
            float x2, float y2, Color[] colors)
        {
            // Thin string lights with small colorful bulbs (matching reference style)
            int segments = 16;
            Color wireColor = new Color(0.12f, 0.10f, 0.08f, 0.85f);
            float wireThickness = 3f;  // Thin wire
            float bulbRadius = 6f;     // Small bulbs

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float x = Mathf.Lerp(x1, x2, t);
                // Catenary sag: parabolic curve, max droop at center
                float sag = 4f * t * (1f - t);
                float droopAmount = Mathf.Abs(x2 - x1) * 0.15f;
                float y = Mathf.Lerp(y1, y2, t) + sag * droopAmount;

                // Wire segment (thick line)
                if (i < segments)
                {
                    float nextT = (float)(i + 1) / segments;
                    float nextX = Mathf.Lerp(x1, x2, nextT);
                    float nextSag = 4f * nextT * (1f - nextT);
                    float nextY = Mathf.Lerp(y1, y2, nextT) + nextSag * droopAmount;
                    float segLen = Vector2.Distance(new Vector2(x, y), new Vector2(nextX, nextY));
                    float segAngle = Mathf.Atan2(nextY - y, nextX - x);

                    var wireGO = new GameObject("Wire");
                    wireGO.transform.SetParent(parent);
                    wireGO.transform.position = SpriteUtility.GameToWorld((x + nextX) / 2f, (y + nextY) / 2f);
                    var wireSR = wireGO.AddComponent<SpriteRenderer>();
                    wireSR.sprite = _whiteSprite;
                    wireSR.color = wireColor;
                    wireSR.sortingOrder = SortJSDecoration;
                    wireGO.transform.localScale = new Vector3(segLen, wireThickness, 1f);
                    wireGO.transform.rotation = Quaternion.Euler(0, 0, -segAngle * Mathf.Rad2Deg);
                }

                // Colored bulb every 2 segments - larger and more visible
                if (i > 0 && i < segments && i % 2 == 0)
                {
                    Color bulbColor = colors[(i / 2) % colors.Length];
                    CreateCircleWorld(parent, x, y, bulbRadius, bulbColor, SortJSDecorationFront);
                    // Inner glow/highlight
                    Color glowColor = new Color(
                        Mathf.Min(1f, bulbColor.r + 0.3f),
                        Mathf.Min(1f, bulbColor.g + 0.3f),
                        Mathf.Min(1f, bulbColor.b + 0.3f),
                        0.5f);
                    CreateCircleWorld(parent, x - 2f, y - 2f, bulbRadius * 0.4f, glowColor, SortJSDecorationFront + 1);
                }
            }
        }

        // ----- DESERT: Pyramid and Sphinx -----

        private void RenderDesertJSDecorations(Transform parent, MapDefinition map)
        {
            var theme = map.theme;

            // Pyramid - in the lower-middle-right area (prominent)
            RenderPyramid(parent, 3200f, 2150f, 400f, 280f, theme);

            // Sphinx - much larger and prominent, on a tall pedestal
            RenderSphinx(parent, 1600f, 1950f, 380f, 450f, theme);
        }

        private void RenderPyramid(Transform parent, float gx, float gy,
            float width, float height, MapTheme theme)
        {
            // Sandy/golden pyramid color
            Color pyramidColor = new Color(
                theme.platformColor.r * 0.95f,
                theme.platformColor.g * 0.9f,
                theme.platformColor.b * 0.75f,
                0.9f);
            Color lineColor = new Color(
                pyramidColor.r * 0.8f,
                pyramidColor.g * 0.75f,
                pyramidColor.b * 0.6f,
                0.7f);

            // Main triangle body
            var triSprite = SpriteUtility.CreateTriangleSprite(40, 60);
            var triGO = new GameObject("Pyramid");
            triGO.transform.SetParent(parent);
            triGO.transform.position = SpriteUtility.GameToWorld(gx, gy);
            var triSR = triGO.AddComponent<SpriteRenderer>();
            triSR.sprite = triSprite;
            triSR.color = pyramidColor;
            triSR.sortingOrder = SortJSDecoration;
            triGO.transform.localScale = new Vector3(width / 40f, height / 60f, 1f);

            // Horizontal stone block lines
            int lines = 6;
            for (int i = 1; i < lines; i++)
            {
                float t = (float)i / lines;
                float lineY = gy - height * (1f - t);
                float lineW = width * t;
                CreateRect(parent, gx - lineW / 2f, lineY, lineW, 2f, lineColor, SortJSDecoration + 1);
            }

            // Base line
            CreateRect(parent, gx - width / 2f, gy - 2f, width, 4f, lineColor, SortJSDecoration + 1);
        }

        private void RenderSphinx(Transform parent, float gx, float gy,
            float width, float height, MapTheme theme)
        {
            // Large sphinx with tall pedestal column - reference shows prominent structure
            Color bodyColor = new Color(0.83f, 0.65f, 0.45f, 0.92f); // #D4A574
            Color darkColor = new Color(0.72f, 0.55f, 0.35f, 0.85f);
            Color headdressColor = new Color(1f, 0.55f, 0.26f, 0.9f); // #FF8C42
            Color faceColor = new Color(0.9f, 0.75f, 0.58f, 0.9f);

            // === TALL PEDESTAL/COLUMN ===
            float pedestalW = width * 0.18f;
            float pedestalH = height * 0.45f;
            float pedestalX = gx;
            float pedestalY = gy - pedestalH;
            CreateRect(parent, pedestalX - pedestalW / 2f, pedestalY, pedestalW, pedestalH, bodyColor, SortJSDecoration);
            // Pedestal base (wider)
            float baseW = pedestalW * 1.6f;
            float baseH = height * 0.05f;
            CreateRect(parent, pedestalX - baseW / 2f, gy - baseH, baseW, baseH, darkColor, SortJSDecoration);

            // === BODY (horizontal rectangle on top of pedestal) ===
            float bodyW = width * 0.65f;
            float bodyH = height * 0.18f;
            float bodyTopY = pedestalY;
            float bodyY = bodyTopY - bodyH;
            CreateRect(parent, gx - bodyW * 0.35f, bodyY, bodyW, bodyH, bodyColor, SortJSDecoration);
            // Body shadow/detail line
            CreateRect(parent, gx - bodyW * 0.35f, bodyY + bodyH * 0.6f, bodyW, 3f, darkColor, SortJSDecoration + 1);

            // === FRONT PAWS (extending forward from body) ===
            float pawW = width * 0.22f;
            float pawH = height * 0.08f;
            float pawX = gx - bodyW * 0.35f - pawW * 0.3f;
            CreateRect(parent, pawX, bodyY + bodyH - pawH, pawW, pawH, bodyColor, SortJSDecoration);
            // Paw detail lines
            CreateRect(parent, pawX + pawW * 0.3f, bodyY + bodyH - pawH, 2f, pawH, darkColor, SortJSDecoration + 1);
            CreateRect(parent, pawX + pawW * 0.6f, bodyY + bodyH - pawH, 2f, pawH, darkColor, SortJSDecoration + 1);

            // === HEAD (large, prominent) ===
            float headW = width * 0.22f;
            float headH = height * 0.22f;
            float headX = gx + bodyW * 0.1f;
            float headY = bodyY - headH;
            CreateRect(parent, headX - headW / 2f, headY, headW, headH, faceColor, SortJSDecoration);

            // === HEADDRESS (distinctive Egyptian nemes headcloth) ===
            // Top crown piece (wider than head)
            float crownW = headW * 1.4f;
            float crownH = headH * 0.35f;
            CreateRect(parent, headX - crownW / 2f, headY - crownH * 0.5f, crownW, crownH, headdressColor, SortJSDecoration);
            // Side flaps hanging down
            float flapW = headW * 0.2f;
            float flapH = headH * 0.8f;
            CreateRect(parent, headX - crownW / 2f - flapW * 0.3f, headY, flapW, flapH, headdressColor, SortJSDecoration);
            CreateRect(parent, headX + crownW / 2f - flapW * 0.7f, headY, flapW, flapH, headdressColor, SortJSDecoration);
            // Headdress stripes
            for (int i = 0; i < 4; i++)
            {
                float stripeY = headY + i * headH * 0.18f;
                CreateRect(parent, headX - crownW / 2f, stripeY, crownW, 2f, darkColor, SortJSDecoration + 1);
            }

            // === FACE DETAILS ===
            // Eyes
            float eyeW = headW * 0.12f;
            float eyeH = headH * 0.06f;
            float eyeY = headY + headH * 0.3f;
            CreateRect(parent, headX - headW * 0.25f, eyeY, eyeW, eyeH, darkColor, SortJSDecoration + 1);
            CreateRect(parent, headX + headW * 0.12f, eyeY, eyeW, eyeH, darkColor, SortJSDecoration + 1);
            // Nose
            float noseW = headW * 0.06f;
            float noseH = headH * 0.1f;
            CreateRect(parent, headX - noseW / 2f, eyeY + headH * 0.15f, noseW, noseH, darkColor, SortJSDecoration + 1);
            // Mouth
            CreateRect(parent, headX - headW * 0.15f, eyeY + headH * 0.3f, headW * 0.3f, 2f, darkColor, SortJSDecoration + 1);
        }

        // ----- PLATFORM EDGE PATTERNS (level-specific decorative borders) -----

        // Visible play area bounds (between the rotated walls)
        private const float VisibleLeftX = 1105f;
        private const float VisibleRightX = 4888f;

        private void RenderPlatformEdgePatterns(Transform parent, MapDefinition map)
        {
            string levelName = map.name?.ToLowerInvariant();

            // Collect eligible platforms (non-wall, non-tiny) — INCLUDING tilted
            var platforms = new List<(PlatformData p, bool passthrough)>();
            if (map.solidPlatforms != null)
            {
                foreach (var p in map.solidPlatforms)
                {
                    if (p.h <= WallThreshold && p.w >= 60f)
                        platforms.Add((p, false));
                }
            }
            if (map.passthroughPlatforms != null)
            {
                foreach (var p in map.passthroughPlatforms)
                {
                    if (p.w >= 60f)
                        platforms.Add((p, true));
                }
            }

            switch (levelName)
            {
                case "nature":
                    RenderNatureEdges(parent, platforms, map.theme);
                    break;
                case "winter":
                    RenderWinterEdges(parent, platforms, map.theme, map);
                    break;
                case "desert":
                    RenderDesertEdges(parent, platforms, map.theme);
                    break;
            }
        }

        /// <summary>
        /// Compute the visible local x-range for a platform, clipping to the play area.
        /// For tilted platforms, returns the full width (no clipping needed — they're within bounds).
        /// </summary>
        private void GetVisibleLocalRange(PlatformData p, out float clipLeft, out float clipRight)
        {
            float halfW = p.w / 2f;
            if (Mathf.Abs(p.angle) > 0.01f)
            {
                // Tilted platforms: use full range (usually well within play area)
                clipLeft = -halfW;
                clipRight = halfW;
            }
            else
            {
                // Horizontal: clip to visible play area
                clipLeft = Mathf.Max(-halfW, VisibleLeftX - p.x);
                clipRight = Mathf.Min(halfW, VisibleRightX - p.x);
            }
        }

        private void RenderNatureEdges(Transform parent,
            List<(PlatformData p, bool passthrough)> platforms, MapTheme theme)
        {
            Color greenBase = new Color(
                theme.platformTopColor.r, theme.platformTopColor.g,
                theme.platformTopColor.b, 0.85f);
            Color pinkBase = new Color(
                theme.platformShadow.r, theme.platformShadow.g,
                theme.platformShadow.b, 0.75f);

            foreach (var (p, passthrough) in platforms)
            {
                GetVisibleLocalRange(p, out float clipL, out float clipR);
                if (clipR - clipL < 30f) continue; // Not enough visible

                float alphaMul = passthrough ? 0.5f : 1f;
                Color green = greenBase; green.a *= alphaMul;
                Color pink = pinkBase; pink.a *= alphaMul;

                // Container at platform center with platform rotation
                var container = new GameObject("NEdges");
                container.transform.SetParent(parent);
                container.transform.position = SpriteUtility.GameToWorld(p.x, p.y);
                if (Mathf.Abs(p.angle) > 0.01f)
                    container.transform.rotation = Quaternion.Euler(0f, 0f, -p.angle);

                float halfH = p.h / 2f;

                // Green semi-circle bumps along TOP edge — small tight bumps forming a thin decorative strip
                float bumpR = passthrough ? 5f : 8f;
                for (float lx = clipL + bumpR; lx < clipR - bumpR; lx += bumpR * 1.4f)
                {
                    CreateCircle(container.transform, lx, halfH + bumpR * 0.15f,
                        bumpR, green, SortJSDecorationFront);
                }

                // Pink triangle teeth along BOTTOM edge — small tight zigzag strip
                float toothSz = passthrough ? 5f : 8f;
                for (float lx = clipL; lx < clipR - toothSz; lx += toothSz * 1.2f)
                {
                    CreateLocalTooth(container.transform, lx + toothSz / 2f, -halfH,
                        toothSz, true, pink, SortJSDecorationFront);
                }
            }
        }

        private void RenderWinterEdges(Transform parent,
            List<(PlatformData p, bool passthrough)> platforms, MapTheme theme, MapDefinition map)
        {
            Color blockBase = new Color(
                theme.platformTopColor.r, theme.platformTopColor.g,
                theme.platformTopColor.b, 0.55f);

            foreach (var (p, passthrough) in platforms)
            {
                GetVisibleLocalRange(p, out float clipL, out float clipR);
                if (clipR - clipL < 30f) continue;

                Color c = blockBase;
                c.a = passthrough ? 0.3f : 0.55f;

                var container = new GameObject("WEdges");
                container.transform.SetParent(parent);
                container.transform.position = SpriteUtility.GameToWorld(p.x, p.y);
                if (Mathf.Abs(p.angle) > 0.01f)
                    container.transform.rotation = Quaternion.Euler(0f, 0f, -p.angle);

                float halfH = p.h / 2f;
                float blockW = 16f;
                float blockH = 6f;
                for (float lx = clipL + 4f; lx < clipR - blockW; lx += blockW * 1.5f)
                {
                    CreateLocalRect(container.transform, lx + blockW / 2f, halfH + blockH / 2f,
                        blockW, blockH, c, SortJSDecorationFront);
                }
            }

            // White dashed outline on walls (uses game coordinates directly)
            if (map.solidPlatforms != null)
            {
                Color dashColor = new Color(1f, 1f, 1f, 0.35f);
                float dashLen = 22f;
                float dashGap = 16f;
                float dashThick = 3f;

                foreach (var p in map.solidPlatforms)
                {
                    if (p.h <= WallThreshold) continue;

                    float wLeftX = p.x - p.w / 2f;
                    float wTopY = p.y - p.h / 2f;
                    float wRightX = p.x + p.w / 2f;
                    float wBottomY = p.y + p.h / 2f;

                    for (float y = wTopY; y < wBottomY - dashLen; y += dashLen + dashGap)
                    {
                        CreateRect(parent, wLeftX + 2f, y, dashThick, dashLen, dashColor, SortJSDecorationFront);
                        CreateRect(parent, wRightX - dashThick - 2f, y, dashThick, dashLen, dashColor, SortJSDecorationFront);
                    }
                    for (float x = wLeftX; x < wRightX - dashLen; x += dashLen + dashGap)
                    {
                        CreateRect(parent, x, wTopY + 2f, dashLen, dashThick, dashColor, SortJSDecorationFront);
                        CreateRect(parent, x, wBottomY - dashThick - 2f, dashLen, dashThick, dashColor, SortJSDecorationFront);
                    }
                }
            }
        }

        private void RenderDesertEdges(Transform parent,
            List<(PlatformData p, bool passthrough)> platforms, MapTheme theme)
        {
            Color edgeBase = new Color(
                theme.platformShadow.r, theme.platformShadow.g,
                theme.platformShadow.b, 0.55f);

            foreach (var (p, passthrough) in platforms)
            {
                GetVisibleLocalRange(p, out float clipL, out float clipR);
                if (clipR - clipL < 30f) continue;

                Color c = edgeBase;
                c.a *= passthrough ? 0.5f : 1f;
                float toothSz = passthrough ? 10f : 14f;

                var container = new GameObject("DEdges");
                container.transform.SetParent(parent);
                container.transform.position = SpriteUtility.GameToWorld(p.x, p.y);
                if (Mathf.Abs(p.angle) > 0.01f)
                    container.transform.rotation = Quaternion.Euler(0f, 0f, -p.angle);

                float halfH = p.h / 2f;

                // Bottom edge teeth (pointing down)
                for (float lx = clipL; lx < clipR - toothSz; lx += toothSz * 2f)
                {
                    CreateLocalTooth(container.transform, lx + toothSz / 2f, -halfH,
                        toothSz, true, c, SortJSDecorationFront);
                }

                // Top edge teeth (pointing up)
                for (float lx = clipL; lx < clipR - toothSz; lx += toothSz * 2f)
                {
                    CreateLocalTooth(container.transform, lx + toothSz / 2f, halfH,
                        toothSz, false, c, SortJSDecorationFront);
                }
            }
        }

        // ----- Local-coordinate helpers for rotated containers -----

        private void CreateLocalRect(Transform parent, float centerLX, float centerLY,
            float w, float h, Color color, int sortingOrder)
        {
            var go = new GameObject("LRect");
            go.transform.SetParent(parent);
            go.transform.localPosition = new Vector3(centerLX, centerLY, 0f);
            go.transform.localRotation = Quaternion.identity;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _whiteSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            go.transform.localScale = new Vector3(w, h, 1f);
        }

        private void CreateLocalTooth(Transform parent, float centerLX, float centerLY,
            float size, bool pointDown, Color color, int sortingOrder)
        {
            var tri = SpriteUtility.CreateTriangleSprite(8, 8);
            var go = new GameObject("LTooth");
            go.transform.SetParent(parent);
            go.transform.localPosition = new Vector3(centerLX, centerLY, 0f);
            go.transform.localRotation = Quaternion.identity;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = tri;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            float yScale = pointDown ? -size / 8f : size / 8f;
            go.transform.localScale = new Vector3(size / 8f, yScale, 1f);
        }

        // ----- Shared helpers for JS decorations -----

        private void CreateRect(Transform parent, float gx, float gy, float w, float h,
            Color color, int sortingOrder)
        {
            var go = new GameObject("JSRect");
            go.transform.SetParent(parent);
            go.transform.position = SpriteUtility.GameToWorld(gx + w / 2f, gy + h / 2f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _whiteSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            go.transform.localScale = new Vector3(w, h, 1f);
        }

        private void CreateCircleWorld(Transform parent, float gx, float gy, float radius,
            Color color, int sortingOrder)
        {
            var go = new GameObject("JSCircle");
            go.transform.SetParent(parent);
            go.transform.position = SpriteUtility.GameToWorld(gx, gy);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _circleSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            float scale = (radius * 2f) / 64f;
            go.transform.localScale = new Vector3(scale, scale, 1f);
        }

        // =====================================================================
        //  PLATFORMS - with shadow, highlight, and accent matching PyGame
        // =====================================================================

        private void RenderPlatforms(MapDefinition map)
        {
            if (map.solidPlatforms != null)
            {
                foreach (var p in map.solidPlatforms)
                {
                    if (p.h > WallThreshold)
                        CreateWallVisual(p, map.theme);
                    else
                        CreateSolidPlatformVisual(p, map.theme);
                }
            }

            if (map.passthroughPlatforms != null)
            {
                foreach (var p in map.passthroughPlatforms)
                    CreatePassthroughPlatformVisual(p, map.theme);
            }

            // Tilted platforms not already in solidPlatforms
            if (map.tiltedPlatforms != null && map.solidPlatforms != null)
            {
                var solidSet = new HashSet<(float, float, float, float)>();
                foreach (var s in map.solidPlatforms)
                    solidSet.Add((s.x, s.y, s.w, s.h));

                foreach (var t in map.tiltedPlatforms)
                {
                    if (!solidSet.Contains((t.x, t.y, t.w, t.h)))
                    {
                        if (t.passthrough)
                            CreatePassthroughPlatformVisual(t, map.theme);
                        else
                            CreateSolidPlatformVisual(t, map.theme);
                    }
                }
            }
        }

        private void CreateSolidPlatformVisual(PlatformData platform, MapTheme theme)
        {
            bool isTilted = Mathf.Abs(platform.angle) > 0.01f;

            var container = new GameObject("SolidPlatform");
            container.transform.SetParent(_worldRoot);
            container.transform.position = SpriteUtility.GameToWorld(platform.x, platform.y);
            if (isTilted)
                container.transform.rotation = Quaternion.Euler(0f, 0f, -platform.angle);

            // Shadow layer (offset +2, +2 in game coords = +2, -2 in Unity)
            var shadow = CreateSpriteObject("Shadow", container.transform,
                new Vector3(2f, -2f, 0f),
                new Vector2(platform.w, platform.h), SortPlatformShadow);
            shadow.GetComponent<SpriteRenderer>().color = theme.platformShadow;

            // Main body
            var body = CreateSpriteObject("Body", container.transform, Vector3.zero,
                new Vector2(platform.w, platform.h), SortPlatformBody);
            body.GetComponent<SpriteRenderer>().color = theme.platformColor;

            // Green/highlight top strip (height = max(ph/4, 2))
            float topH = Mathf.Max(platform.h / 4f, 2f);
            float topLocalY = platform.h / 2f - topH / 2f;
            var topStrip = CreateSpriteObject("TopStrip", container.transform,
                new Vector3(0f, topLocalY, 0f),
                new Vector2(platform.w - 2f, topH), SortPlatformTop);
            topStrip.GetComponent<SpriteRenderer>().color = theme.platformTopColor;

            // Bottom accent line (height = max(ph/10, 1))
            if (platform.h > 3f)
            {
                float accentH = Mathf.Max(platform.h / 10f, 1f);
                float accentY = -platform.h / 2f + accentH / 2f + 2f;
                var accent = CreateSpriteObject("Accent", container.transform,
                    new Vector3(0f, accentY, 0f),
                    new Vector2(platform.w - 4f, accentH), SortPlatformAccent);
                accent.GetComponent<SpriteRenderer>().color = theme.platformShadow;
            }

            _allCreatedObjects.Add(container);
        }

        private void CreatePassthroughPlatformVisual(PlatformData platform, MapTheme theme)
        {
            bool isTilted = Mathf.Abs(platform.angle) > 0.01f;

            var container = new GameObject("PassthroughPlatform");
            container.transform.SetParent(_worldRoot);
            container.transform.position = SpriteUtility.GameToWorld(platform.x, platform.y);
            if (isTilted)
                container.transform.rotation = Quaternion.Euler(0f, 0f, -platform.angle);

            // Semi-transparent body
            Color bodyColor = theme.passthroughColor;
            bodyColor.a = PassthroughAlpha;

            var body = CreateSpriteObject("Body", container.transform, Vector3.zero,
                new Vector2(platform.w, platform.h), SortPlatformBody);
            body.GetComponent<SpriteRenderer>().color = bodyColor;

            // Top line (highlight)
            float topH = Mathf.Max(platform.h / 4f, 1f);
            float topY = platform.h / 2f - topH / 2f;
            var top = CreateSpriteObject("TopLine", container.transform,
                new Vector3(0f, topY, 0f),
                new Vector2(platform.w - 2f, topH), SortPlatformTop);
            Color topColor = theme.platformTopColor;
            topColor.a = 0.86f; // ~220/255
            top.GetComponent<SpriteRenderer>().color = topColor;

            // Bottom line (shadow)
            float botH = Mathf.Max(topH / 2f, 1f);
            float botY = -platform.h / 2f + botH / 2f;
            var bot = CreateSpriteObject("BotLine", container.transform,
                new Vector3(0f, botY, 0f),
                new Vector2(platform.w - 2f, botH), SortPlatformAccent);
            Color botColor = theme.platformShadow;
            botColor.a = 0.7f; // ~180/255
            bot.GetComponent<SpriteRenderer>().color = botColor;

            _allCreatedObjects.Add(container);
        }

        private void CreateWallVisual(PlatformData platform, MapTheme theme)
        {
            bool isTilted = Mathf.Abs(platform.angle) > 0.01f;

            var container = new GameObject("Wall");
            container.transform.SetParent(_worldRoot);
            container.transform.position = SpriteUtility.GameToWorld(platform.x, platform.y);
            if (isTilted)
                container.transform.rotation = Quaternion.Euler(0f, 0f, -platform.angle);

            // Main wall body
            var body = CreateSpriteObject("Body", container.transform, Vector3.zero,
                new Vector2(platform.w, platform.h), SortPlatformBody);
            body.GetComponent<SpriteRenderer>().color = theme.wallColor;

            // Grass/ground strip on top
            float grassH = Mathf.Max(Mathf.Min(8f * (platform.h / 100f), platform.h), 2f);
            float grassY = platform.h / 2f - grassH / 2f;
            var grass = CreateSpriteObject("GrassTop", container.transform,
                new Vector3(0f, grassY, 0f),
                new Vector2(platform.w, grassH), SortPlatformTop);
            grass.GetComponent<SpriteRenderer>().color = theme.groundColor;

            _allCreatedObjects.Add(container);
        }

        // =====================================================================
        //  TRAMPOLINES - base + red bouncy top + springs
        // =====================================================================

        private void RenderTrampolines(MapDefinition map)
        {
            if (map.trampolines == null) return;

            foreach (var tramp in map.trampolines)
            {
                var go = new GameObject("Trampoline");
                go.transform.SetParent(_worldRoot);
                go.transform.position = SpriteUtility.GameToWorld(tramp.x, tramp.y);

                // Gray base (bottom half)
                float baseW = tramp.w - 10f;
                float baseH = tramp.h / 2f;
                var baseObj = CreateSpriteObject("Base", go.transform,
                    new Vector3(0f, -baseH / 2f, 0f),
                    new Vector2(baseW, baseH), SortTrampoline);
                baseObj.GetComponent<SpriteRenderer>().color = new Color(80f/255f, 80f/255f, 80f/255f);

                // Red bouncy top (top third)
                float topH = Mathf.Max(tramp.h / 3f, 2f);
                var topObj = CreateSpriteObject("BouncyTop", go.transform,
                    new Vector3(0f, tramp.h / 2f - topH / 2f, 0f),
                    new Vector2(tramp.w, topH), SortTrampoline + 1);
                topObj.GetComponent<SpriteRenderer>().color = new Color(220f/255f, 50f/255f, 50f/255f);

                // Highlight on top
                float hlH = Mathf.Max(tramp.h / 6f, 1f);
                var highlight = CreateSpriteObject("Highlight", go.transform,
                    new Vector3(0f, tramp.h / 2f - hlH / 2f, 0f),
                    new Vector2(tramp.w - 4f, hlH), SortTrampoline + 2);
                highlight.GetComponent<SpriteRenderer>().color = new Color(1f, 120f/255f, 120f/255f);

                // Springs (vertical lines)
                float springSpacing = 15f;
                float springStartX = -tramp.w / 2f + 8f;
                float springEndX = tramp.w / 2f - 8f;
                float springBot = -baseH;
                float springTop = tramp.h / 2f - topH;
                for (float sx = springStartX; sx < springEndX; sx += springSpacing)
                {
                    var spring = CreateSpriteObject("Spring", go.transform,
                        new Vector3(sx, (springBot + springTop) / 2f, 0f),
                        new Vector2(2f, springTop - springBot), SortTrampoline);
                    spring.GetComponent<SpriteRenderer>().color = new Color(180f/255f, 180f/255f, 180f/255f);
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

            // Outer glow (soft blue haze)
            var glow = new GameObject("Glow");
            glow.transform.SetParent(go.transform);
            glow.transform.localPosition = Vector3.zero;
            var glowSr = glow.AddComponent<SpriteRenderer>();
            glowSr.sprite = _circleSprite;
            Color glowColor = new Color(0.2f, 0.4f, 1f, 0.15f);
            glowSr.color = glowColor;
            glowSr.sortingOrder = SortTeleporter - 2;
            float glowScale = (diameter * 2.5f) / 64f;
            glow.transform.localScale = new Vector3(glowScale, glowScale, 1f);

            // Concentric rings: blue outer → green → yellow → red center
            // Matches reference: bright red center, yellow/green/blue outer rings
            var rings = new (Color c, float radiusFrac)[]
            {
                (new Color(0.15f, 0.35f, 1f), 1.0f),    // Blue (outermost)
                (new Color(0.1f, 0.85f, 0.3f), 0.75f),   // Green
                (new Color(1f, 0.85f, 0f), 0.50f),        // Yellow
                (new Color(1f, 0.15f, 0.1f), 0.30f),      // Red (center)
            };

            for (int i = 0; i < rings.Length; i++)
            {
                var ring = new GameObject($"Ring_{i}");
                ring.transform.SetParent(go.transform);
                ring.transform.localPosition = Vector3.zero;
                var ringSr = ring.AddComponent<SpriteRenderer>();
                ringSr.sprite = _circleSprite;
                ringSr.color = rings[i].c;
                ringSr.sortingOrder = SortTeleporter - 1 + i;
                float ringR = diameter / 2f * rings[i].radiusFrac;
                float ringScale = (ringR * 2f) / 64f;
                ring.transform.localScale = new Vector3(ringScale, ringScale, 1f);
            }

            _teleporterTransforms.Add(go.transform);
            _allCreatedObjects.Add(go);
        }

        // =====================================================================
        //  DECORATIONS - full PyGame-accurate rendering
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
                        go = CreateTreeDecoration(dec, map.theme);
                        break;
                    case "pine":
                        go = CreatePineDecoration(dec, map.theme);
                        break;
                    case "winter_tree":
                        go = CreateWinterTreeDecoration(dec, map.theme);
                        break;
                    case "snowman":
                        go = CreateSnowmanDecoration(dec, map.theme);
                        break;
                    case "cactus":
                        go = CreateCactusDecoration(dec, map.theme);
                        break;
                    case "palm":
                        go = CreatePalmDecoration(dec, map.theme);
                        break;
                    case "flower":
                        go = CreateFlowerDecoration(dec, map.theme);
                        break;
                    case "box":
                    case "crate":
                        go = CreateBoxDecoration(dec, map.theme);
                        break;
                    case "snow":
                        go = CreateSnowPuffDecoration(dec, map.theme);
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

        /// <summary>
        /// Nature tree: magenta trunk + 4 overlapping green circles for foliage + highlight
        /// </summary>
        private GameObject CreateTreeDecoration(DecorationData dec, MapTheme theme)
        {
            var go = new GameObject("Tree");
            go.transform.position = SpriteUtility.GameToWorld(dec.x, dec.y);
            float z = dec.scale;

            // Trunk: rect 16*z wide, 60*z tall, centered at (0, dy-50*z -> dy+10*z)
            // In Unity coords: trunk bottom at dec.y, top at dec.y - 50*z
            // GameToWorld flips Y, so "up" in Unity = toward -gameY
            float trunkW = 16f * z;
            float trunkH = 60f * z;
            var trunk = CreateSpriteObject("Trunk", go.transform,
                new Vector3(0f, trunkH / 2f - 10f * z, 0f),
                new Vector2(trunkW, trunkH), SortDecoration);
            trunk.GetComponent<SpriteRenderer>().color = theme.treeTrunk;

            // Foliage: 4 overlapping circles
            // PyGame coords (relative to dec pos, Y-down):
            // (-20, -65, r=22), (0, -75, r=28), (20, -65, r=22), (0, -55, r=20)
            // In Unity (Y-up): negate Y offsets
            var circles = new (float ox, float oy, float r)[]
            {
                (-20f * z, 65f * z, 22f * z),
                (0f,       75f * z, 28f * z),
                (20f * z,  65f * z, 22f * z),
                (0f,       55f * z, 20f * z),
            };

            for (int i = 0; i < circles.Length; i++)
            {
                var c = circles[i];
                var foliage = new GameObject($"Foliage_{i}");
                foliage.transform.SetParent(go.transform);
                foliage.transform.localPosition = new Vector3(c.ox, c.oy, 0f);
                var sr = foliage.AddComponent<SpriteRenderer>();
                sr.sprite = _circleSprite;
                sr.color = theme.treeFoliage;
                sr.sortingOrder = SortDecoration + 1;
                float s = (c.r * 2f) / 64f;
                foliage.transform.localScale = new Vector3(s, s, 1f);
            }

            // Highlight circle at top
            var hl = new GameObject("Highlight");
            hl.transform.SetParent(go.transform);
            hl.transform.localPosition = new Vector3(-5f * z, 80f * z, 0f);
            var hlSr = hl.AddComponent<SpriteRenderer>();
            hlSr.sprite = _circleSprite;
            hlSr.color = theme.platformTopColor;
            hlSr.sortingOrder = SortDecoration + 2;
            float hlScale = (12f * z * 2f) / 64f;
            hl.transform.localScale = new Vector3(hlScale, hlScale, 1f);

            return go;
        }

        /// <summary>
        /// Pine tree: trunk + 4 stacked triangular foliage tiers + snow dots
        /// </summary>
        private GameObject CreatePineDecoration(DecorationData dec, MapTheme theme)
        {
            var go = new GameObject("Pine");
            go.transform.position = SpriteUtility.GameToWorld(dec.x, dec.y);
            float z = dec.scale;

            // Trunk
            float trunkW = 12f * z;
            float trunkH = 40f * z;
            var trunk = CreateSpriteObject("Trunk", go.transform,
                new Vector3(0f, 15f * z, 0f),
                new Vector2(trunkW, trunkH), SortDecoration);
            trunk.GetComponent<SpriteRenderer>().color = theme.treeTrunk;

            // 4 foliage tiers (triangles, narrowing toward top)
            // PyGame: (width, y_off) = (40,-35), (34,-55), (26,-70), (18,-82)
            // Triangle base at dy+(y_off+20)*z, apex at dy+y_off*z
            // In Unity (Y-up): negate
            var tiers = new (float w, float yOff)[]
            {
                (40f, -35f), (34f, -55f), (26f, -70f), (18f, -82f)
            };

            for (int i = 0; i < tiers.Length; i++)
            {
                var t = tiers[i];
                float tierH = 20f * z; // height of each tier
                float baseY = -(t.yOff + 20f) * z; // Unity Y (negated)
                float apexY = -t.yOff * z;
                float centerY = (baseY + apexY) / 2f;

                int tw = Mathf.RoundToInt(t.w * z);
                int th = Mathf.RoundToInt(tierH);

                var foliage = new GameObject($"Tier_{i}");
                foliage.transform.SetParent(go.transform);
                foliage.transform.localPosition = new Vector3(0f, centerY - tierH / 2f + tierH, 0f);
                var sr = foliage.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteUtility.CreateTriangleSprite(Mathf.Max(tw, 4), Mathf.Max(th, 4));
                sr.color = theme.treeFoliage;
                sr.sortingOrder = SortDecoration + 1 + i;

                // Snow dot at apex
                var snow = new GameObject($"Snow_{i}");
                snow.transform.SetParent(go.transform);
                snow.transform.localPosition = new Vector3(0f, apexY, 0f);
                var snowSr = snow.AddComponent<SpriteRenderer>();
                snowSr.sprite = _circleSprite;
                snowSr.color = new Color(240f/255f, 245f/255f, 1f);
                snowSr.sortingOrder = SortDecoration + 5;
                float snowScale = (4f * z * 2f) / 64f;
                snow.transform.localScale = new Vector3(snowScale, snowScale, 1f);
            }

            return go;
        }

        /// <summary>
        /// Winter tree: thick blue/purple pillar trunk + large fluffy white rounded canopy.
        /// Matches C3 Animation 2 frames 0-2 (rounded winter trees, NOT triangular pines).
        /// </summary>
        private GameObject CreateWinterTreeDecoration(DecorationData dec, MapTheme theme)
        {
            var go = new GameObject("WinterTree");
            go.transform.position = SpriteUtility.GameToWorld(dec.x, dec.y);
            float z = dec.scale;

            // Thick pillar trunk (blue/purple)
            float trunkW = 28f * z;
            float trunkH = 75f * z;
            var trunk = CreateSpriteObject("Trunk", go.transform,
                new Vector3(0f, trunkH / 2f, 0f),
                new Vector2(trunkW, trunkH), SortDecoration);
            trunk.GetComponent<SpriteRenderer>().color = theme.treeTrunk;

            // Large rounded canopy (overlapping circles for fluffy cloud-like shape)
            Color canopyColor = new Color(
                theme.decorColor.r,
                theme.decorColor.g,
                theme.decorColor.b,
                0.90f);

            float canopyBaseY = trunkH + 5f * z; // just above trunk top (Unity Y-up)
            float r = 42f * z; // main circle radius

            // Bottom-left canopy lobe
            CreateCircle(go.transform, -r * 0.5f, canopyBaseY + r * 0.2f, r * 0.75f, canopyColor, SortDecoration + 1);
            // Bottom-right canopy lobe
            CreateCircle(go.transform, r * 0.5f, canopyBaseY + r * 0.2f, r * 0.75f, canopyColor, SortDecoration + 1);
            // Center-main canopy (largest)
            CreateCircle(go.transform, 0f, canopyBaseY + r * 0.5f, r, canopyColor, SortDecoration + 1);
            // Top canopy lobe
            CreateCircle(go.transform, 0f, canopyBaseY + r * 1.0f, r * 0.7f, canopyColor, SortDecoration + 2);
            // Slight highlight on top
            Color hlColor = new Color(1f, 1f, 1f, 0.25f);
            CreateCircle(go.transform, -r * 0.15f, canopyBaseY + r * 1.1f, r * 0.35f, hlColor, SortDecoration + 3);

            return go;
        }

        /// <summary>
        /// Snowman: 3 stacked white balls + eyes + carrot nose + scarf + hat
        /// </summary>
        private GameObject CreateSnowmanDecoration(DecorationData dec, MapTheme theme)
        {
            var go = new GameObject("Snowman");
            go.transform.position = SpriteUtility.GameToWorld(dec.x, dec.y);
            float z = dec.scale;

            // Bottom ball: (dx, dy-5*z), r=18*z
            CreateCircle(go.transform, 0f, 5f * z, 18f * z,
                new Color(240f/255f, 245f/255f, 1f), SortDecoration);

            // Middle ball: (dx, dy-30*z), r=14*z
            CreateCircle(go.transform, 0f, 30f * z, 14f * z,
                new Color(245f/255f, 248f/255f, 1f), SortDecoration + 1);

            // Top ball (head): (dx, dy-50*z), r=10*z
            CreateCircle(go.transform, 0f, 50f * z, 10f * z,
                new Color(250f/255f, 252f/255f, 1f), SortDecoration + 2);

            // Eyes: 2 small black dots
            CreateCircle(go.transform, -4f * z, 53f * z, 2f * z,
                new Color(20f/255f, 20f/255f, 20f/255f), SortDecoration + 3);
            CreateCircle(go.transform, 4f * z, 53f * z, 2f * z,
                new Color(20f/255f, 20f/255f, 20f/255f), SortDecoration + 3);

            // Carrot nose (small orange triangle)
            var nose = new GameObject("Nose");
            nose.transform.SetParent(go.transform);
            nose.transform.localPosition = new Vector3(4f * z, 47f * z, 0f);
            var noseSr = nose.AddComponent<SpriteRenderer>();
            noseSr.sprite = SpriteUtility.CreateTriangleSprite(8, 4);
            noseSr.color = new Color(1f, 140f/255f, 50f/255f);
            noseSr.sortingOrder = SortDecoration + 3;
            nose.transform.localRotation = Quaternion.Euler(0, 0, -90f);
            float noseScale = z;
            nose.transform.localScale = new Vector3(noseScale, noseScale, 1f);

            // Scarf
            var scarf = CreateSpriteObject("Scarf", go.transform,
                new Vector3(0f, 37f * z, 0f),
                new Vector2(24f * z, 5f * z), SortDecoration + 3);
            scarf.GetComponent<SpriteRenderer>().color = new Color(40f/255f, 40f/255f, 40f/255f);

            // Hat (brim + top)
            var hatBrim = CreateSpriteObject("HatBrim", go.transform,
                new Vector3(0f, 60f * z, 0f),
                new Vector2(20f * z, 3f * z), SortDecoration + 3);
            hatBrim.GetComponent<SpriteRenderer>().color = new Color(40f/255f, 40f/255f, 40f/255f);

            var hatTop = CreateSpriteObject("HatTop", go.transform,
                new Vector3(0f, 70f * z, 0f),
                new Vector2(16f * z, 16f * z), SortDecoration + 3);
            hatTop.GetComponent<SpriteRenderer>().color = new Color(40f/255f, 40f/255f, 40f/255f);

            return go;
        }

        /// <summary>
        /// Cactus: main body + left arm (horizontal + vertical joint) + right arm
        /// </summary>
        private GameObject CreateCactusDecoration(DecorationData dec, MapTheme theme)
        {
            var go = new GameObject("Cactus");
            go.transform.position = SpriteUtility.GameToWorld(dec.x, dec.y);
            float z = dec.scale;
            Color col = theme.decorColor;

            // Main stem: 16*z wide, 50*z tall
            float bodyW = 16f * z;
            float bodyH = 50f * z;
            var stem = CreateSpriteObject("Stem", go.transform,
                new Vector3(0f, bodyH / 2f - 10f * z, 0f),
                new Vector2(bodyW, bodyH), SortDecoration);
            stem.GetComponent<SpriteRenderer>().color = col;

            // Left arm horizontal: at (-22, -30) -> (-22, 30*z in Unity)
            var leftH = CreateSpriteObject("LeftArmH", go.transform,
                new Vector3(-14f * z, 30f * z, 0f),
                new Vector2(16f * z, 8f * z), SortDecoration);
            leftH.GetComponent<SpriteRenderer>().color = col;

            // Left arm vertical joint
            var leftV = CreateSpriteObject("LeftArmV", go.transform,
                new Vector3(-18f * z, 35f * z, 0f),
                new Vector2(8f * z, 20f * z), SortDecoration);
            leftV.GetComponent<SpriteRenderer>().color = col;

            // Right arm horizontal
            var rightH = CreateSpriteObject("RightArmH", go.transform,
                new Vector3(16f * z, 20f * z, 0f),
                new Vector2(16f * z, 8f * z), SortDecoration);
            rightH.GetComponent<SpriteRenderer>().color = col;

            // Right arm vertical joint
            var rightV = CreateSpriteObject("RightArmV", go.transform,
                new Vector3(22f * z, 24f * z, 0f),
                new Vector2(8f * z, 16f * z), SortDecoration);
            rightV.GetComponent<SpriteRenderer>().color = col;

            return go;
        }

        /// <summary>
        /// Palm tree: sine-curved trunk segments + radiating fronds with tip circles
        /// </summary>
        private GameObject CreatePalmDecoration(DecorationData dec, MapTheme theme)
        {
            var go = new GameObject("Palm");
            go.transform.position = SpriteUtility.GameToWorld(dec.x, dec.y);
            float z = dec.scale;

            // Trunk: 8 stacked segments with sine wave offset
            for (int i = 0; i < 8; i++)
            {
                float txOff = Mathf.Sin(i * 0.3f) * 4f * z;
                // PyGame: rect at (dx-6*z+offset, dy-70*z+i*8*z, 12*z, 10*z)
                // Y offset: -((-70*z + i*8*z)) = (70-i*8)*z in Unity
                float segY = (70f - i * 8f) * z;
                var seg = CreateSpriteObject($"TrunkSeg_{i}", go.transform,
                    new Vector3(txOff, segY, 0f),
                    new Vector2(12f * z, 10f * z), SortDecoration);
                seg.GetComponent<SpriteRenderer>().color = theme.treeTrunk;
            }

            // Fronds: 5 lines from top, angles -60 to +60 in 30° steps
            float frondOriginY = 72f * z; // top of trunk in Unity coords
            for (int angle = -60; angle <= 60; angle += 30)
            {
                float rad = Mathf.Deg2Rad * (angle - 90);
                float endX = Mathf.Cos(rad) * 40f * z;
                float endY = -Mathf.Sin(rad) * 30f * z; // negate because PyGame Y-down

                // Draw frond as a thin rotated rectangle
                float midX = endX / 2f;
                float midY = frondOriginY + endY / 2f;
                float length = Mathf.Sqrt(endX * endX + endY * endY);
                float frondAngle = Mathf.Atan2(endY, endX) * Mathf.Rad2Deg;

                var frond = CreateSpriteObject($"Frond_{angle}", go.transform,
                    new Vector3(midX, midY, 0f),
                    new Vector2(length, 4f * z), SortDecoration + 1);
                frond.GetComponent<SpriteRenderer>().color = theme.treeFoliage;
                frond.transform.localRotation = Quaternion.Euler(0, 0, frondAngle);

                // Tip circle
                var tip = new GameObject($"FrondTip_{angle}");
                tip.transform.SetParent(go.transform);
                tip.transform.localPosition = new Vector3(endX, frondOriginY + endY, 0f);
                var tipSr = tip.AddComponent<SpriteRenderer>();
                tipSr.sprite = _circleSprite;
                tipSr.color = theme.treeFoliage;
                tipSr.sortingOrder = SortDecoration + 2;
                float tipScale = (6f * z * 2f) / 64f;
                tip.transform.localScale = new Vector3(tipScale, tipScale, 1f);
            }

            return go;
        }

        /// <summary>
        /// Flower: green stem + colored petal circle + yellow center
        /// </summary>
        private GameObject CreateFlowerDecoration(DecorationData dec, MapTheme theme)
        {
            var go = new GameObject("Flower");
            go.transform.position = SpriteUtility.GameToWorld(dec.x, dec.y);
            float z = dec.scale;

            // Petal color based on position (matches PyGame)
            Color[] petalColors = {
                new Color(1f, 150f/255f, 200f/255f),
                new Color(1f, 200f/255f, 100f/255f),
                new Color(200f/255f, 150f/255f, 1f),
                new Color(1f, 130f/255f, 130f/255f)
            };
            Color petalColor = petalColors[((int)dec.x) % petalColors.Length];

            // Stem (thin green line)
            float stemH = 12f * z;
            var stem = CreateSpriteObject("Stem", go.transform,
                new Vector3(0f, stemH / 2f, 0f),
                new Vector2(2f * z, stemH), SortDecoration);
            stem.GetComponent<SpriteRenderer>().color = new Color(80f/255f, 150f/255f, 60f/255f);

            // Petal (colored circle)
            CreateCircle(go.transform, 0f, 14f * z, 5f * z, petalColor, SortDecoration + 1);

            // Yellow center
            CreateCircle(go.transform, 0f, 14f * z, 2f * z,
                new Color(1f, 1f, 100f/255f), SortDecoration + 2);

            return go;
        }

        /// <summary>
        /// Box/Crate: outer rect + inner rect + diagonal X + border
        /// </summary>
        private GameObject CreateBoxDecoration(DecorationData dec, MapTheme theme)
        {
            var go = new GameObject("Box");
            go.transform.position = SpriteUtility.GameToWorld(dec.x, dec.y);
            float z = dec.scale;
            float bw = 64f * z;
            float bh = 64f * z;

            // Outer box
            var outer = CreateSpriteObject("Outer", go.transform,
                Vector3.zero,
                new Vector2(bw, bh), SortDecoration);
            outer.GetComponent<SpriteRenderer>().color = new Color(220f/255f, 160f/255f, 40f/255f);

            // Inner box (inset 4*z on each side)
            var inner = CreateSpriteObject("Inner", go.transform,
                Vector3.zero,
                new Vector2(bw - 8f * z, bh - 8f * z), SortDecoration + 1);
            inner.GetComponent<SpriteRenderer>().color = new Color(240f/255f, 180f/255f, 60f/255f);

            // Diagonal lines (X pattern) - using thin rotated rectangles
            Color lineColor = new Color(200f/255f, 140f/255f, 30f/255f);
            float diagLen = Mathf.Sqrt((bw - 12f * z) * (bw - 12f * z) + (bh - 12f * z) * (bh - 12f * z));

            var diag1 = CreateSpriteObject("Diag1", go.transform,
                Vector3.zero,
                new Vector2(diagLen, 2f * z), SortDecoration + 2);
            diag1.GetComponent<SpriteRenderer>().color = lineColor;
            diag1.transform.localRotation = Quaternion.Euler(0, 0, 45f);

            var diag2 = CreateSpriteObject("Diag2", go.transform,
                Vector3.zero,
                new Vector2(diagLen, 2f * z), SortDecoration + 2);
            diag2.GetComponent<SpriteRenderer>().color = lineColor;
            diag2.transform.localRotation = Quaternion.Euler(0, 0, -45f);

            // Border outline (slightly darker, using 4 edge rects)
            Color borderColor = new Color(180f/255f, 120f/255f, 20f/255f);
            float bw2 = 2f * z;
            CreateSpriteObject("BorderTop", go.transform, new Vector3(0, bh/2f - bw2/2f, 0),
                new Vector2(bw, bw2), SortDecoration + 3).GetComponent<SpriteRenderer>().color = borderColor;
            CreateSpriteObject("BorderBot", go.transform, new Vector3(0, -bh/2f + bw2/2f, 0),
                new Vector2(bw, bw2), SortDecoration + 3).GetComponent<SpriteRenderer>().color = borderColor;
            CreateSpriteObject("BorderL", go.transform, new Vector3(-bw/2f + bw2/2f, 0, 0),
                new Vector2(bw2, bh), SortDecoration + 3).GetComponent<SpriteRenderer>().color = borderColor;
            CreateSpriteObject("BorderR", go.transform, new Vector3(bw/2f - bw2/2f, 0, 0),
                new Vector2(bw2, bh), SortDecoration + 3).GetComponent<SpriteRenderer>().color = borderColor;

            return go;
        }

        /// <summary>
        /// Snow puff: two overlapping white circles
        /// </summary>
        private GameObject CreateSnowPuffDecoration(DecorationData dec, MapTheme theme)
        {
            var go = new GameObject("SnowPuff");
            go.transform.position = SpriteUtility.GameToWorld(dec.x, dec.y);
            float z = dec.scale;

            CreateCircle(go.transform, 0f, 0f, 8f * z,
                new Color(230f/255f, 235f/255f, 250f/255f), SortDecoration);
            CreateCircle(go.transform, 5f * z, z, 6f * z,
                new Color(240f/255f, 245f/255f, 1f), SortDecoration + 1);

            return go;
        }

        private GameObject CreateGenericDecoration(DecorationData dec)
        {
            var go = new GameObject($"Decoration_{dec.type}");
            go.transform.position = SpriteUtility.GameToWorld(dec.x, dec.y);
            float size = 20f * dec.scale;
            var body = CreateSpriteObject("Body", go.transform,
                new Vector3(0f, size / 2f, 0f),
                new Vector2(size, size), SortDecoration);
            body.GetComponent<SpriteRenderer>().color = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            return go;
        }

        // =====================================================================
        //  SHIELD ITEMS
        // =====================================================================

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
            glowSr.color = new Color(80f/255f, 180f/255f, 1f, 60f/255f);
            glowSr.sortingOrder = SortItem - 1;
            float glowScale = (12f * 1.8f * 2f) / 64f;
            glow.transform.localScale = new Vector3(glowScale, glowScale, 1f);

            // Shield orb
            var orb = new GameObject("Orb");
            orb.transform.SetParent(go.transform);
            orb.transform.localPosition = Vector3.zero;
            var orbSr = orb.AddComponent<SpriteRenderer>();
            orbSr.sprite = _circleSprite;
            orbSr.color = new Color(100f/255f, 200f/255f, 1f);
            orbSr.sortingOrder = SortItem;
            float orbScale = (12f * 2f) / 64f;
            orb.transform.localScale = new Vector3(orbScale, orbScale, 1f);

            // Inner highlight
            var inner = new GameObject("Inner");
            inner.transform.SetParent(go.transform);
            inner.transform.localPosition = Vector3.zero;
            var innerSr = inner.AddComponent<SpriteRenderer>();
            innerSr.sprite = _circleSprite;
            innerSr.color = new Color(200f/255f, 240f/255f, 1f);
            innerSr.sortingOrder = SortItem + 1;
            float innerScale = ((12f - 2f) * 2f) / 64f;
            inner.transform.localScale = new Vector3(innerScale, innerScale, 1f);

            _shieldVisuals.Add(new ShieldItemVisual
            {
                go = go,
                basePosition = worldPos,
                id = id
            });
            _allCreatedObjects.Add(go);
        }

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

        private void CreateCircle(Transform parent, float localX, float localY,
            float radius, Color color, int sortingOrder)
        {
            var go = new GameObject("Circle");
            go.transform.SetParent(parent);
            go.transform.localPosition = new Vector3(localX, localY, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _circleSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            float scale = (radius * 2f) / 64f;
            go.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void OnDestroy()
        {
            Cleanup();
        }
    }
}
