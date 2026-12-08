using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PhaseFiveBuild
{
    private const string ScenePath = "Assets/CrachaTidy/Prototype Room.unity";
    private const string Output = "Builds/Phase5/WhereIsMyIdBadge.exe";

    [MenuItem("Crachá Tidy/Bake Office Occlusion")]
    public static void BakeOcclusion()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException("Open Prototype Room to bake its occlusion.");
        const string volumeName = "Office Occlusion View Volume";
        if (GameObject.Find(volumeName) == null)
        {
            var area = new GameObject(volumeName).AddComponent<OcclusionArea>();
            area.transform.position = new UnityEngine.Vector3(16, 1.5f, 0);
            area.size = new UnityEngine.Vector3(42, 4, 26);
            var settings = new SerializedObject(area);
            if (settings.FindProperty("m_IsViewVolume") is { } viewVolume)
            {
                viewVolume.boolValue = true;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (!StaticOcclusionCulling.Compute())
            throw new InvalidOperationException("Unity did not complete the occlusion bake.");
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Crachá Tidy/Build Phase 5 Profile Player")]
    public static void BuildPlayer()
    {
        EnsureOutlineMaterial();
        Directory.CreateDirectory(Path.GetDirectoryName(Output));
        bool previous = PlayerSettings.enableFrameTimingStats;
        try
        {
            PlayerSettings.enableFrameTimingStats = true;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Phase 5 standalone build {report.summary.result}.");
        }
        finally
        {
            PlayerSettings.enableFrameTimingStats = previous;
        }
    }

    private static void EnsureOutlineMaterial()
    {
        const string path = "Assets/CrachaTidy/Resources/Badge Outline.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
            return;
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            throw new InvalidOperationException("URP Unlit is required for the badge outline.");
        AssetDatabase.CreateAsset(new Material(shader), path);
        AssetDatabase.SaveAssets();
    }
}
