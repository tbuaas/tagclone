using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Diagnostics;
using TagGame.World;
using TagGame.Utility;

/// <summary>
/// Editor tool that captures zoomed-out screenshots of all 3 levels
/// for visual comparison with the PyGame originals.
///
/// Usage:
///   1. Menu: Tools > Tag Game > Capture Level Screenshots (editor mode, direct render)
///   2. Menu: Tools > Tag Game > Build and Capture Screenshots (build, run, capture)
///   3. Auto-trigger: Creates trigger file, enters play mode, captures, exits
/// </summary>
[InitializeOnLoad]
public static class LevelScreenshotCapture
{
    private const int OutputWidth = 1920;
    private const int OutputHeight = 1080;
    private const float WorldWidth = 6000f;
    private const float WorldHeight = 2500f;

    private static string OutputDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
    private static string TriggerFile => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "capture_trigger.txt"));
    private static string BuildDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build"));

    private static bool _pendingPlayMode = false;

    static LevelScreenshotCapture()
    {
        EditorApplication.update += OnEditorUpdate;
    }

    private static void OnEditorUpdate()
    {
        // Poll for trigger file - works even when Unity regains focus
        if (!EditorApplication.isPlaying && !EditorApplication.isCompiling && File.Exists(TriggerFile))
        {
            _pendingPlayMode = true;
            File.Delete(TriggerFile);

            // Ensure ScreenshotCapture component exists in scene, then enter play mode
            EnsureScreenshotCaptureInScene();

            // Create a new trigger file inside the project for the runtime component
            string runtimeTrigger = Path.Combine(Application.dataPath, "..", "capture_trigger.txt");
            File.WriteAllText(runtimeTrigger, "capture");

            EditorApplication.isPlaying = true;
        }
    }

    private static void EnsureScreenshotCaptureInScene()
    {
        // Open the main scene if not already open
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.name != "MainScene")
        {
            string scenePath = "Assets/Scenes/MainScene.unity";
            if (File.Exists(Path.Combine(Application.dataPath, "..", scenePath)))
            {
                EditorSceneManager.OpenScene(scenePath);
            }
        }

        // Check if ScreenshotCapture already exists
        var existing = Object.FindFirstObjectByType<ScreenshotCapture>();
        if (existing == null)
        {
            var go = new GameObject("ScreenshotCapture");
            go.AddComponent<ScreenshotCapture>();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }
    }

    [MenuItem("Tools/Tag Game/Capture Level Screenshots (Editor)")]
    public static void CaptureAllEditor()
    {
        if (!Directory.Exists(OutputDir))
            Directory.CreateDirectory(OutputDir);

        for (int i = 0; i < 3; i++)
        {
            CaptureLevel(i);
        }

        UnityEngine.Debug.Log($"[ScreenshotCapture] All screenshots saved to: {OutputDir}");
        AssetDatabase.Refresh();
    }

    [MenuItem("Tools/Tag Game/Capture Level Screenshots (Play Mode)")]
    public static void CaptureViaPlayMode()
    {
        // Write trigger file and let the update loop handle it
        File.WriteAllText(TriggerFile, "capture");
        UnityEngine.Debug.Log("[ScreenshotCapture] Trigger file created. Will enter play mode on next editor update.");
    }

    [MenuItem("Tools/Tag Game/Build and Capture Screenshots")]
    public static void BuildAndCapture()
    {
        if (!Directory.Exists(BuildDir))
            Directory.CreateDirectory(BuildDir);

        string exePath = Path.Combine(BuildDir, "TagGame.exe");

        // Build
        var scenes = new[] { "Assets/Scenes/MainScene.unity" };
        var buildResult = BuildPipeline.BuildPlayer(scenes, exePath,
            BuildTarget.StandaloneWindows64, BuildOptions.None);

        if (buildResult.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            UnityEngine.Debug.LogError($"Build failed: {buildResult.summary.totalErrors} errors");
            return;
        }

        UnityEngine.Debug.Log("[ScreenshotCapture] Build succeeded. Running in screenshot mode...");

        // Ensure Screenshots dir exists
        if (!Directory.Exists(OutputDir))
            Directory.CreateDirectory(OutputDir);

        // Run the built game with --screenshot-mode
        var process = new Process();
        process.StartInfo.FileName = exePath;
        process.StartInfo.Arguments = "--screenshot-mode";
        process.StartInfo.WorkingDirectory = BuildDir;
        process.Start();
        process.WaitForExit(30000); // 30 second timeout

        if (process.HasExited)
        {
            UnityEngine.Debug.Log($"[ScreenshotCapture] Game exited with code {process.ExitCode}");
        }
        else
        {
            process.Kill();
            UnityEngine.Debug.LogWarning("[ScreenshotCapture] Game didn't exit in time, killed.");
        }

        // Check for screenshots
        if (Directory.Exists(OutputDir))
        {
            var files = Directory.GetFiles(OutputDir, "*.png");
            UnityEngine.Debug.Log($"[ScreenshotCapture] Found {files.Length} screenshots in {OutputDir}");
        }

        AssetDatabase.Refresh();
    }

    public static void CaptureAllBatchMode()
    {
        if (!Directory.Exists(OutputDir))
            Directory.CreateDirectory(OutputDir);

        for (int i = 0; i < 3; i++)
        {
            CaptureLevel(i);
        }

        UnityEngine.Debug.Log($"[ScreenshotCapture] All screenshots saved to: {OutputDir}");
    }

    private static void CaptureLevel(int mapIndex)
    {
        // Create a temporary camera
        var camGO = new GameObject("ScreenshotCamera");
        camGO.hideFlags = HideFlags.HideAndDontSave;
        var cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = -10f;
        cam.farClipPlane = 100f;
        cam.cullingMask = ~0;

        // Position camera to show entire world
        float centerX = WorldWidth / 2f;
        float centerY = -WorldHeight / 2f;
        camGO.transform.position = new Vector3(centerX, centerY, -5f);

        // Orthographic size to fit entire world with padding
        float aspectRatio = (float)OutputWidth / OutputHeight;
        float worldAspect = WorldWidth / WorldHeight;
        if (worldAspect > aspectRatio)
            cam.orthographicSize = (WorldWidth / aspectRatio) / 2f;
        else
            cam.orthographicSize = WorldHeight / 2f;
        cam.orthographicSize *= 1.05f;

        // Create the map renderer
        var mapGO = new GameObject("MapRenderer_Temp");
        mapGO.hideFlags = HideFlags.HideAndDontSave;
        var mapRenderer = mapGO.AddComponent<MapRenderer>();

        // Force Awake
        var awakeMethod = typeof(MapRenderer).GetMethod("Awake",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (awakeMethod != null)
            awakeMethod.Invoke(mapRenderer, null);

        var mapDef = MapDatabase.GetMap(mapIndex);
        mapRenderer.RenderMap(mapDef);

        // Render to texture
        var rt = new RenderTexture(OutputWidth, OutputHeight, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        cam.targetTexture = rt;
        cam.Render();

        var prevRT = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(OutputWidth, OutputHeight, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, OutputWidth, OutputHeight), 0, 0);
        tex.Apply();
        RenderTexture.active = prevRT;

        string[] levelNames = { "level_1_nature", "level_2_winter", "level_3_desert" };
        string filename = $"screenshot_{levelNames[mapIndex]}.png";
        string path = Path.Combine(OutputDir, filename);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Debug.Log($"[ScreenshotCapture] Captured {filename}: {OutputWidth}x{OutputHeight}");

        // Cleanup
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        mapRenderer.Cleanup();
        Object.DestroyImmediate(mapGO);
        Object.DestroyImmediate(camGO);
    }
}
