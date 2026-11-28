using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Sets up the lecture scene in one step (menu: Pong ANN / 1. Sahneyi Kur):
/// tags (tops, backwall, ball), layers 8 = ball and 9 = backwall, MoveBall on the ball with the Blip/Blop sounds,
/// and a Brain object with the Brain script, paddle and ball assigned.
/// </summary>
public static class PongSceneBuilder
{
    public const string ScenePath = "Assets/Pong/Scenes/Pong.unity";
    const string BuildPath = "Builds/PongANN/PongANN.exe";

    [MenuItem("Pong ANN/1. Sahneyi Kur")]
    public static void Build()
    {
        SetupTagsAndLayers();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject ball = GameObject.Find("Ball");
        GameObject paddle = GameObject.Find("Paddle");
        ball.layer = 8;

        Brain brain = Object.FindAnyObjectByType<Brain>();
        if (brain == null) brain = new GameObject("Brain").AddComponent<Brain>();
        brain.paddle = paddle;
        brain.ball = ball;
        if (brain.GetComponent<PongExperiment>() == null) brain.gameObject.AddComponent<PongExperiment>().brain = brain;

        MoveBall move = ball.GetComponent<MoveBall>();
        if (move == null) move = ball.AddComponent<MoveBall>();
        AudioSource[] sources = ball.GetComponents<AudioSource>();
        move.blip = sources.First(s => s.clip != null && s.clip.name == "blip");
        move.blop = sources.First(s => s.clip != null && s.clip.name == "blop");
        move.brain = brain;

        EditorUtility.SetDirty(brain);
        EditorUtility.SetDirty(move);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        if (File.Exists("Assets/Scenes/SampleScene.unity")) AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");
        Debug.Log("PONG: scene ready -> " + ScenePath);
    }

    static void SetupTagsAndLayers()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");
        foreach (string tag in new[] { "tops", "backwall", "ball" })
        {
            bool exists = false;
            for (int i = 0; i < tags.arraySize; i++) exists |= tags.GetArrayElementAtIndex(i).stringValue == tag;
            if (!exists)
            {
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            }
        }
        SerializedProperty layers = tagManager.FindProperty("layers");
        layers.GetArrayElementAtIndex(8).stringValue = "ball";
        layers.GetArrayElementAtIndex(9).stringValue = "backwall";
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem("Pong ANN/2. Windows Build Al")]
    public static bool BuildPlayer()
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = BuildPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        Debug.Log("PONG_BUILD_RESULT " + report.summary.result);
        return report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
    }

    public static void BuildAllBatch()
    {
        int code = 0;
        try { Build(); if (!BuildPlayer()) code = 1; }
        catch (System.Exception e) { Debug.LogException(e); code = 1; }
        EditorApplication.Exit(code);
    }
}
