using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BulkArchiveShelfBuilder
{
    [MenuItem("Crachá Tidy/Place Jumbo Badge Carton")]
    public static void PlaceJumbo()
    {
        const string scenePath = "Assets/CrachaTidy/Prototype Room.unity";
        Scene scene = SceneManager.GetActiveScene();
        if (Application.isBatchMode && scene.path != scenePath)
            scene = EditorSceneManager.OpenScene(scenePath);
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            scene.path != scenePath)
            throw new InvalidOperationException("Open Prototype Room in Edit Mode.");
        if (GameObject.Find("Jumbo Badge Supply") != null)
            return;
        PrototypeRoomBuilder.BakeJumboCarton();
        var jumbo = AssetDatabase.LoadAssetAtPath<GameObject>(PrototypeRoomBuilder.JumboCartonPrefab)
            .GetComponent<PackedBadgeCarton>();
        var source = Array.Find(Object.FindObjectsByType<PrototypePile>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            pile => pile.PileId == 130);
        var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/CrachaTidy/Prototype Materials/Oak.mat");
        if (source == null || wood == null || jumbo.Capacity < 10000)
            throw new InvalidOperationException("Jumbo storage needs archive source 130, shelf material, and at least 10,000 slots.");

        Vector3 position = new(23.55f, 0f, 3.22f);
        float height = .45f + jumbo.ShellHeight;
        Physics.SyncTransforms();
        if (Physics.CheckBox(position + Vector3.up * (height * .5f + .018f),
            new Vector3((jumbo.ShellSize.x + .22f) * .5f, height * .5f, (jumbo.ShellSize.y + .12f) * .5f),
            Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            throw new InvalidOperationException("Jumbo shelf position is obstructed.");
        BadgeSupplyShelf.Replace(source, new[] { jumbo }, wood, .45f, .55f, "Jumbo Badge Supply", (_, _) => { },
            (template, slot) =>
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(template.gameObject, slot);
                instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                return instance.GetComponent<PackedBadgeCarton>();
            }, position, 3);
        var carton = GameObject.Find("Jumbo Badge Supply").GetComponentInChildren<BadgeSupplyShelf>().Carton;
        PrefabUtility.RecordPrefabInstancePropertyModifications(carton);
        PrefabUtility.RecordPrefabInstancePropertyModifications(carton.gameObject);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the jumbo carton scene placement.");
    }

    [MenuItem("Crachá Tidy/Bake Bulk Archive Shelves")]
    public static void Bake()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            scene.path != "Assets/CrachaTidy/Prototype Room.unity")
            throw new InvalidOperationException("Open Prototype Room in Edit Mode.");
        if (GameObject.Find("Bulk Archive Shelf 01") != null)
        {
            Debug.Log("The bulk archive shelves are already baked.");
            return;
        }
        var source = Array.Find(Object.FindObjectsByType<PrototypePile>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            pile => pile.PileId == 120);
        var deep = AssetDatabase.LoadAssetAtPath<GameObject>(PrototypeRoomBuilder.DeepCartonPrefab)?.GetComponent<PackedBadgeCarton>();
        var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/CrachaTidy/Prototype Materials/Oak.mat");
        if (source == null || deep == null || deep.Capacity < 1024 || wood == null)
            throw new InvalidOperationException("The bulk bank requires archive source 120 and a 1,024-badge deep carton prefab.");
        Physics.SyncTransforms();
        var positions = new Vector3[5];
        for (int rack = 0; rack < positions.Length; rack++)
        {
            positions[rack] = new Vector3(13.60f + .78f * rack, 0f, 3.38f);
            if (Physics.CheckBox(positions[rack] + Vector3.up * .63f,
                new Vector3(Mathf.Max(.28f, (deep.ShellSize.x + .22f) * .5f), .62f,
                    Mathf.Max(.24f, (deep.ShellSize.y + .12f) * .5f)),
                Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                throw new InvalidOperationException($"Bulk shelf {rack + 1} needs more clearance.");
        }
        for (int rack = 0; rack < positions.Length; rack++)
            BadgeSupplyShelf.Replace(source, new[] { deep, deep }, wood, .45f, .38f,
                $"Bulk Archive Shelf {rack + 1:00}", (_, _) => { },
                (template, slot) =>
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(template.gameObject, slot);
                    instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    return instance.GetComponent<PackedBadgeCarton>();
                }, positions[rack], 3 + rack * 2);
        foreach (var carton in Object.FindObjectsByType<PackedBadgeCarton>(FindObjectsSortMode.None))
            if (carton.IsShelfSupply)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(carton);
                PrefabUtility.RecordPrefabInstancePropertyModifications(carton.gameObject);
            }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the bulk bank.");
        Debug.Log($"Baked {positions.Length} bulk shelves with {positions.Length * 2 * deep.Capacity:N0} badge slots.");
    }
}
