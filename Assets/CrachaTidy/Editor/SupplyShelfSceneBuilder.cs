using System;
using CrachaTidy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class SupplyShelfSceneBuilder
{
    [MenuItem("Crachá Tidy/Place Supply Shelves In Scene")]
    public static void Place()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            scene.path != "Assets/CrachaTidy/Prototype Room.unity")
            throw new InvalidOperationException("Open and save Prototype Room in Edit Mode first.");
        if (Object.FindFirstObjectByType<BadgeSupplyShelf>(FindObjectsInactive.Include) != null)
        {
            Debug.Log("Supply shelves are already placed in this scene.");
            return;
        }
        var archive = new SerializedObject(Object.FindFirstObjectByType<PrototypeArchive>());
        float height = archive.FindProperty("supplyShelfHeight").floatValue;
        float spacing = archive.FindProperty("supplyShelfTierSpacing").floatValue;
        var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/CrachaTidy/Prototype Materials/Oak.mat");
        var sizes = new[] { PrototypeRoomBuilder.SmallCartonPrefab, PrototypeRoomBuilder.MediumCartonPrefab,
            PrototypeRoomBuilder.CartonPrefab, PrototypeRoomBuilder.DeepCartonPrefab };
        var templates = Array.ConvertAll(sizes, path => AssetDatabase.LoadAssetAtPath<GameObject>(path)?.GetComponent<PackedBadgeCarton>());
        if (Array.Exists(templates, item => item == null))
            throw new InvalidOperationException("Bake the packed carton prefabs first.");

        foreach (var pile in Object.FindObjectsByType<PrototypePile>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var shelfSizes = new PackedBadgeCarton[3];
            for (int tier = 0; tier < shelfSizes.Length; tier++)
                shelfSizes[tier] = templates[(pile.PileId + tier) % templates.Length];
            string label = pile.PileId switch
            {
                BadgeRoster.PlayerPileId => "Current employee issue",
                BadgeRoster.CeoPileId => "Executive credentials",
                _ => $"Badge supply {pile.PileId}"
            };
            BadgeSupplyShelf.Replace(pile, shelfSizes, wood, height, spacing, label, (_, _) => { },
                (template, slot) =>
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(template.gameObject, slot);
                    instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    return instance.GetComponent<PackedBadgeCarton>();
                });
        }
        foreach (var carton in Object.FindObjectsByType<PackedBadgeCarton>(FindObjectsSortMode.None))
            if (carton.IsShelfSupply)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(carton);
                PrefabUtility.RecordPrefabInstancePropertyModifications(carton.gameObject);
            }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the placed supply shelves.");
    }
}
