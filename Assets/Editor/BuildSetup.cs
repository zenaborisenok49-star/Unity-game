using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class BuildSetup
{
    public static void PrepareScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("GameManager");
        go.AddComponent<GameManager>();

        System.IO.Directory.CreateDirectory("Assets/Scenes");
        string scenePath = "Assets/Scenes/Main.unity";
        EditorSceneManager.SaveScene(scene, scenePath);

        EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(scenePath, true)
        };
    }
}
