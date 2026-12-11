using System.Collections.Generic;
using System.Linq;
using CrachaTidy;
using UnityEditor;
using UnityEngine;

public sealed class SpecialBadgeLocator : EditorWindow
{
    private readonly List<(string Label, string Location, Object Target)> results = new();
    private double nextRefresh;

    private void OnInspectorUpdate()
    {
        if (EditorApplication.timeSinceStartup < nextRefresh)
            return;
        nextRefresh = EditorApplication.timeSinceStartup + .5;
        Refresh();
        Repaint();
    }

    [MenuItem("Crachá Tidy/Developer/Locate Special Badges")]
    private static void Open() => GetWindow<SpecialBadgeLocator>("Special Badge Locator").Refresh();

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(EditorApplication.isPlaying
            ? "Follows each live badge as you pick it up or drop it."
            : "Shows the starting locations in the active scene.", MessageType.Info);
        if (GUILayout.Button("Refresh locations"))
            Refresh();
        for (int i = 0; i < results.Count; i++)
        {
            var result = results[i];
            EditorGUILayout.LabelField(result.Label, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(result.Location, EditorStyles.wordWrappedLabel);
            using (new EditorGUI.DisabledScope(result.Target == null))
                if (GUILayout.Button("Select in Hierarchy"))
                {
                    Refresh();
                    if (i < results.Count && results[i].Target != null)
                    {
                        Selection.activeObject = results[i].Target;
                        EditorGUIUtility.PingObject(results[i].Target);
                    }
                }
            EditorGUILayout.Space();
        }
    }

    private void Refresh()
    {
        results.Clear();
        var archive = Object.FindFirstObjectByType<PrototypeArchive>();
        if (archive == null)
        {
            results.Add(("Prototype Room", "Open the Prototype Room scene first.", null));
            return;
        }
        BadgeRoster roster = archive.Roster ?? BadgeRoster.Load();
        Locate("Player badge", PrototypeArchive.PlayerBadgeId);
        Locate("CEO badge", BadgeRoster.CeoId);

        void Locate(string label, int badgeId)
        {
            var identity = roster.Get(badgeId);
            if (EditorApplication.isPlaying)
            {
                var live = archive.FindLiveSpecialBadge(badgeId);
                if (live != null)
                {
                    var carton = live.GetComponentInParent<PackedBadgeCarton>();
                    string where = carton != null ? carton.name :
                        Camera.main != null && live.transform.IsChildOf(Camera.main.transform) ? "Player hand" :
                        live.transform.parent != null ? live.transform.parent.name : "Loose badge";
                    results.Add(($"{label} · {identity.fullName}", $"{where} at {live.transform.position:F2}", live.gameObject));
                    return;
                }
            }
            int source = identity.containerId;
            bool shelvesEnabled = new SerializedObject(archive).FindProperty("replacePilesWithShelves").boolValue;
            var tiers = shelvesEnabled
                ? Object.FindObjectsByType<BadgeSupplyShelf>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(shelf => shelf.RosterSource == source).OrderBy(shelf => shelf.TierIndex).ToArray()
                : System.Array.Empty<BadgeSupplyShelf>();
            var ids = roster.CardsAt(source);
            int index = identity.placementOrder;
            int count = Mathf.Min(tiers.Length, ids.Count);
            for (int i = 0; i < count; i++)
            {
                int first = (ids.Count * i + count - 1) / count;
                int end = (ids.Count * (i + 1) + count - 1) / count;
                if (index < first || index >= end)
                    continue;
                var carton = tiers[i].Carton;
                int slot = index - first;
                int row = slot % carton.Capacity / carton.Layers / carton.Columns + 1;
                int column = slot % carton.Capacity / carton.Layers % carton.Columns + 1;
                int depth = slot % carton.Layers + 1;
                var saved = EditorApplication.isPlaying ? carton.Capture() : null;
                string placement = saved?.placement switch
                {
                    CartonPlacement.Carried => "held by the player",
                    CartonPlacement.Floor => $"on the floor at {carton.transform.position:F2}",
                    _ => "on its shelf"
                };
                results.Add(($"{label} · {identity.fullName}",
                    $"{carton.name}, {placement}. Batch {slot / carton.Capacity + 1}, row {row}, column {column}, badge {depth} from the top.",
                    carton.gameObject));
                return;
            }
            var pile = Object.FindObjectsByType<PrototypePile>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(item => item.PileId == source);
            results.Add(($"{label} · {identity.fullName}",
                $"{(pile != null ? pile.name : $"Roster source {source}")}, position {index + 1} in the source.",
                pile != null ? pile.gameObject : null));
        }
    }
}
