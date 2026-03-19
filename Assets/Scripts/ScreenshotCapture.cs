using UnityEngine;
using System.Collections;
using System.IO;
using TagGame.World;
using TagGame.Core;

/// <summary>
/// When launched with --screenshot-mode command line arg, auto-creates itself
/// and captures zoomed-out screenshots of all 3 maps, then exits.
/// Lives outside assembly definitions so it can reference all assemblies.
/// </summary>
public class ScreenshotCapture : MonoBehaviour
{
    private const float WorldWidth = 6000f;
    private const float WorldHeight = 2500f;
    private bool _calibrationMode = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        // Check for screenshot mode via command line args
        string[] args = System.Environment.GetCommandLineArgs();
        bool screenshotMode = false;
        bool calibrationMode = false;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--screenshot-mode")
                screenshotMode = true;
            if (args[i] == "--calibration-mode")
            {
                screenshotMode = true;
                calibrationMode = true;
            }
        }

        // Also check for a trigger file next to the executable/project
        string triggerPath = Path.Combine(Application.dataPath, "..", "capture_trigger.txt");
        if (File.Exists(triggerPath))
        {
            screenshotMode = true;
        }

        if (screenshotMode)
        {
            var go = new GameObject("ScreenshotCapture");
            DontDestroyOnLoad(go);
            var sc = go.AddComponent<ScreenshotCapture>();
            sc._calibrationMode = calibrationMode;
        }
    }

    private void Start()
    {
        // Delete trigger file if it exists
        string triggerPath = Path.Combine(Application.dataPath, "..", "capture_trigger.txt");
        if (File.Exists(triggerPath))
            File.Delete(triggerPath);

        StartCoroutine(CaptureAllMaps());
    }

    private IEnumerator CaptureAllMaps()
    {
        string outputDir = Path.Combine(Application.dataPath, "..", "Screenshots");
        if (!Directory.Exists(outputDir))
            Directory.CreateDirectory(outputDir);

        string[] levelNames = { "level_1_nature", "level_2_winter", "level_3_desert" };

        // Disable any existing game manager to prevent interference
        var gm = FindFirstObjectByType<TagGame.UI.GameManager>();
        if (gm != null) gm.enabled = false;

        // Disable all existing cameras
        foreach (var existingCam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            existingCam.enabled = false;

        // Destroy all existing renderers
        foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            Destroy(sr.gameObject);
        foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            Destroy(mr.gameObject);

        yield return null;

        // Create our camera
        var camGO = new GameObject("ScreenshotCamera");
        var cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = -10f;
        cam.farClipPlane = 100f;

        // Focus on the playable area (inside boundary walls) with some wall margin
        // Wall inner edges: left ~1105, right ~4888, ceiling ~70, floor ~2414
        // Add margin to show some wall for context (matching PyGame reference framing)
        float playLeft = 700f;
        float playRight = 5300f;
        float playTop = -50f;
        float playBottom = 2600f;
        float playW = playRight - playLeft;
        float playH = playBottom - playTop;

        // GameToWorld: x stays same, y gets negated
        float centerX = (playLeft + playRight) / 2f;
        float centerY = -(playTop + playBottom) / 2f;
        cam.transform.position = new Vector3(centerX, centerY, -5f);

        // Fit the playable area with some padding
        float aspectRatio = 1920f / 1080f;
        float playAspect = playW / playH;
        if (playAspect > aspectRatio)
            cam.orthographicSize = (playW / aspectRatio) / 2f;
        else
            cam.orthographicSize = playH / 2f;
        cam.orthographicSize *= 1.02f; // tiny padding

        for (int i = 0; i < 3; i++)
        {
            // Clear any previous map
            var existingRenderers = FindObjectsByType<MapRenderer>(FindObjectsSortMode.None);
            foreach (var mr in existingRenderers)
            {
                mr.Cleanup();
                Destroy(mr.gameObject);
            }

            yield return null;

            // Create and render the map
            var mapGO = new GameObject("MapRenderer");
            var mapRenderer = mapGO.AddComponent<MapRenderer>();
            var mapDef = MapDatabase.GetMap(i);
            mapRenderer.RenderMap(mapDef);

            // Add calibration grid overlay if in calibration mode
            if (_calibrationMode)
                RenderCalibrationGrid();

            // Wait for rendering
            yield return null;
            yield return null;

            // Capture via RenderTexture
            string filename = $"screenshot_{levelNames[i]}.png";
            string fullPath = Path.Combine(outputDir, filename);

            int w = 1920;
            int h = 1080;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Debug.Log($"[ScreenshotCapture] Saved {filename}");

            cam.targetTexture = null;
            Destroy(rt);
            Destroy(tex);

            mapRenderer.Cleanup();
            if (_calibrationMode)
                CleanupCalibrationGrid();
            Destroy(mapGO);
            yield return null;
        }

        Debug.Log($"[ScreenshotCapture] All screenshots saved to: {outputDir}");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>
    /// Renders a coordinate grid overlay for calibration purposes.
    /// Shows grid lines every 500 game units with coordinate labels.
    /// </summary>
    private void RenderCalibrationGrid()
    {
        var gridParent = new GameObject("CalibrationGrid");

        // Create a simple white pixel texture for lines
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        var lineSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

        Color gridColor = new Color(1f, 0f, 0f, 0.3f);
        Color labelColor = new Color(1f, 1f, 1f, 0.8f);

        float gridStep = 500f;
        float lineThickness = 3f;

        // Vertical lines
        for (float x = 0; x <= 6000f; x += gridStep)
        {
            var line = new GameObject($"VLine_{x}");
            line.transform.SetParent(gridParent.transform);
            line.transform.position = new Vector3(x, -WorldHeight / 2f, 0);
            var sr = line.AddComponent<SpriteRenderer>();
            sr.sprite = lineSprite;
            sr.color = gridColor;
            sr.sortingOrder = 999;
            line.transform.localScale = new Vector3(lineThickness, WorldHeight, 1);
        }

        // Horizontal lines
        for (float y = 0; y <= 2500f; y += gridStep)
        {
            var line = new GameObject($"HLine_{y}");
            line.transform.SetParent(gridParent.transform);
            line.transform.position = new Vector3(WorldWidth / 2f, -y, 0);
            var sr = line.AddComponent<SpriteRenderer>();
            sr.sprite = lineSprite;
            sr.color = gridColor;
            sr.sortingOrder = 999;
            line.transform.localScale = new Vector3(WorldWidth, lineThickness, 1);
        }

        // Coordinate labels at grid intersections using TextMesh
        for (float x = 0; x <= 6000f; x += gridStep)
        {
            for (float y = 0; y <= 2500f; y += gridStep)
            {
                var label = new GameObject($"Label_{x}_{y}");
                label.transform.SetParent(gridParent.transform);
                label.transform.position = new Vector3(x + 10f, -y + 10f, -1f);
                var tm = label.AddComponent<TextMesh>();
                tm.text = $"{x},{y}";
                tm.fontSize = 200;
                tm.characterSize = 0.5f;
                tm.color = labelColor;
                tm.anchor = TextAnchor.LowerLeft;
                var mr = label.GetComponent<MeshRenderer>();
                mr.sortingOrder = 1000;
            }
        }
    }

    private void CleanupCalibrationGrid()
    {
        var grid = GameObject.Find("CalibrationGrid");
        if (grid != null) Destroy(grid);
    }
}
