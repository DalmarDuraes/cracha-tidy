using UnityEditor;
using UnityEngine;

public sealed class SkillTreeCheats : EditorWindow
{
    [MenuItem("Crachá Tidy/Developer/Skill Tree Cheats")]
    private static void Open() => GetWindow<SkillTreeCheats>("Skill Tree Cheats");

    private void OnGUI()
    {
        var archive = EditorApplication.isPlaying ? Object.FindFirstObjectByType<PrototypeArchive>() : null;
        EditorGUILayout.HelpBox(archive == null
            ? "Start Play Mode in Prototype Room to use this cheat."
            : archive.EditorSkillsMaxed
                ? "All skills are at max rank. Saving is paused for this Play Mode session."
                : "Max every skill without spending credits. This pauses saving for this Play Mode session.",
            MessageType.Info);

        using (new EditorGUI.DisabledScope(archive == null || archive.EditorSkillsMaxed))
            if (GUILayout.Button("Unlock All Skills") &&
                EditorUtility.DisplayDialog("Unlock all skills?",
                    "This sets every skill to its maximum rank and pauses saving until you leave Play Mode.",
                    "Unlock All Skills", "Cancel"))
                archive.MaxSkillsForEditorPlaytest();
    }
}
