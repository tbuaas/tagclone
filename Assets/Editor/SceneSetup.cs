using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor utility to create and configure the main game scene.
/// Run from Tools > Setup Game Scene.
/// </summary>
public class SceneSetup
{
    [MenuItem("Tools/Setup Game Scene")]
    public static void SetupScene()
    {
        // Create a new scene
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Create Main Camera
        var cameraObj = new GameObject("Main Camera");
        var camera = cameraObj.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 360f;
        camera.backgroundColor = new Color(0.1f, 0.1f, 0.15f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.transform.position = new Vector3(640f, -360f, -10f);
        cameraObj.tag = "MainCamera";
        cameraObj.AddComponent<AudioListener>();

        // Create GameManager object with all required components
        var gmObj = new GameObject("GameManager");
        gmObj.AddComponent<TagGame.UI.GameManager>();
        gmObj.AddComponent<TagGame.UI.UIRenderer>();
        gmObj.AddComponent<TagGame.UI.GameRenderer>();

        // Save scene
        string scenePath = "Assets/Scenes/MainScene.unity";
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(
            System.IO.Path.Combine(Application.dataPath, "..", scenePath)));
        EditorSceneManager.SaveScene(scene, scenePath);

        // Set as default scene in build settings
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(scenePath, true)
        };

        Debug.Log("Game scene created and saved to " + scenePath);
    }
}
