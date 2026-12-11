using System;
using System.IO;
using CrachaTidy;
using UnityEditor;
using UnityEngine;

public sealed class BadgeSaveTools : EditorWindow
{
    [MenuItem("Crachá Tidy/Save Tools")]
    private static void Open() => GetWindow<BadgeSaveTools>("Badge Save Tools");

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Checkpoint folder", EditorStyles.boldLabel);
        EditorGUILayout.SelectableLabel(BadgeCheckpointFiles.DirectoryPath, EditorStyles.textField,
            GUILayout.Height(EditorGUIUtility.singleLineHeight));

        string[] paths = { BadgeCheckpointFiles.Current, BadgeCheckpointFiles.Backup, BadgeCheckpointFiles.Temporary };
        bool hasFiles = Array.Exists(paths, File.Exists);
        if (!hasFiles)
            EditorGUILayout.HelpBox("No game checkpoints found.", MessageType.Info);
        else if (EditorApplication.isPlayingOrWillChangePlaymode)
            EditorGUILayout.HelpBox("Exit Play Mode to reset the game's checkpoints.", MessageType.Info);

        using (new EditorGUI.DisabledScope(!hasFiles || EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("Delete All Saves") &&
                EditorUtility.DisplayDialog("Delete game saves?",
                    "Delete this game's current checkpoint, backup, and temporary save?", "Delete Saves", "Cancel"))
            {
                try
                {
                    foreach (string path in paths)
                        File.Delete(path);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    EditorUtility.DisplayDialog("Save deletion incomplete", ex.Message, "OK");
                }
            }
        }
    }
}
