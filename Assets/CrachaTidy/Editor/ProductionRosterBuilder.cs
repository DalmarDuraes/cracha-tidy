using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using CrachaTidy;
using UnityEditor;
using UnityEngine;

public static class ProductionRosterBuilder
{
    private const string DirectoryPath = "Assets/CrachaTidy/Resources";

    [MenuItem("Crachá Tidy/Bake Production Badge Rosters")]
    public static void Bake()
    {
        ProductionNames.Validate();
        if (ProductionNames.Capacity <= ProductionRoster.Total + ProductionRoster.ReserveCount)
            throw new InvalidOperationException("The name pool cannot cover the roster and reserves.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/CrachaTidy/Prototype Room.unity" || scene.isDirty)
            throw new InvalidOperationException("Save Prototype Room before baking its carton roster assignments.");
        var cartons = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<PackedBadgeCarton>(true))
            .Where(carton => !carton.IsShelfSupply).OrderBy(carton => carton.SourceId).ToArray();
        var assignments = new Dictionary<int, int[]>();
        foreach (var carton in cartons)
        {
            if (carton.SourceId is not (OfficeLayout.SpawnCartonId or OfficeLayout.SmallCartonId or
                OfficeLayout.MediumCartonId or OfficeLayout.DeepCartonId) || !assignments.TryAdd(carton.SourceId, null))
                throw new InvalidOperationException($"Invalid or duplicate carton source {carton.SourceId}: {carton.name}.");
        }

        Directory.CreateDirectory(DirectoryPath);
        BakeTier(10000, "Office Badge Roster 10000", cartons, assignments);
        BakeTier(100000, "Office Badge Roster 100000", cartons, assignments);
        BakeTier(ProductionRoster.Total, "Office Badge Roster", cartons, assignments);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    private static void BakeTier(int total, string filename, PackedBadgeCarton[] cartons, Dictionary<int, int[]> assignments)
    {
        var slots = new List<int>[ProductionRoster.LocationCount];
        var packed = new int[total];
        for (int i = 0; i < slots.Length; i++)
            slots[i] = new List<int>();

        for (int id = 1; id <= total; id++)
        {
            int drawer = OfficeLayout.CandidateDrawer(id);
            int location = OfficeLayout.ChooseLocation(id, slots[drawer].Count);
            if (OfficeLayout.RoomForLocation(location) < 0)
                throw new InvalidOperationException($"Badge {id}: no room for placement {location}.");
            slots[location].Add(id);
        }

        PlaceSpecial(BadgeRoster.PlayerPileId, PrototypeArchive.PlayerBadgeId, 5);
        PlaceSpecial(BadgeRoster.CeoPileId, BadgeRoster.CeoId, 6);
        int[] intakeDonors = { 100, 101, 110, 111 };
        int[] archiveDonors = { 120, 130, 110, 111 };
        foreach (var carton in cartons)
        {
            int[] donors = carton.SourceId == OfficeLayout.DeepCartonId ? archiveDonors : intakeDonors;
            int[] selected = assignments[carton.SourceId];
            if (selected == null)
            {
                selected = slots[donors[0]].Concat(slots[donors[1]]).OrderBy(id => id)
                    .Concat(slots[donors[2]].Concat(slots[donors[3]]).OrderBy(id => id))
                    .Take(carton.Capacity).ToArray();
                if (selected.Length != carton.Capacity)
                    throw new InvalidOperationException($"Donor piles cannot fill {carton.name} with {carton.Capacity} badges.");
                assignments[carton.SourceId] = selected;
            }
            var transferred = new HashSet<int>(selected);
            int removed = 0;
            foreach (int donor in donors)
                removed += slots[donor].RemoveAll(transferred.Contains);
            if (removed != selected.Length)
                throw new InvalidOperationException($"Unable to transfer each badge in carton {carton.SourceId} exactly once.");
            slots[carton.SourceId].AddRange(selected);
        }
        for (int source = 0; source < slots.Length; source++)
        {
            var ids = slots[source];
            for (int order = 0; order < ids.Count; order++)
            {
                int id = ids[order];
                int title = (id * 7 + id / 19) % ProductionRoster.Titles.Length;
                packed[id - 1] = ProductionRoster.Pack(source, title, order);
            }
        }

        string path = $"{DirectoryPath}/{filename}.bytes";
        using (var output = new BinaryWriter(File.Create(path)))
        {
            output.Write(ProductionRoster.Magic);
            output.Write(ProductionRoster.Format);
            output.Write(total);
            for (int id = 1; id <= total; id++)
            {
                output.Write(ProductionRoster.NameForRank(id - 1));
                output.Write(id == BadgeRoster.CeoId ? BadgeRoster.CeoPortrait :
                    id == PrototypeArchive.PlayerBadgeId ? 0 : ProductionRoster.RecipeForRank(id - 1));
                output.Write(packed[id - 1]);
            }
            int offset = 0;
            foreach (var ids in slots)
            {
                output.Write(offset);
                offset += ids.Count;
            }
            output.Write(offset);
            foreach (var ids in slots)
                foreach (int id in ids)
                    output.Write(id);
        }

        var roster = new ProductionRoster(File.ReadAllBytes(path));
        var seen = new System.Collections.BitArray(total);
        int seenCount = 0;
        for (int at = 0; at < slots.Length; at++)
        {
            var ids = roster.CardsAt(at);
            for (int i = 0; i < ids.Count; i++)
            {
                int id = ids[i] - 1;
                if (seen[id] || (int)((uint)packed[id] >> 24) != at || (packed[id] & ProductionRoster.OrderMask) != i)
                    throw new InvalidOperationException("A badge placement was lost, duplicated, or reordered.");
                seen[id] = true;
                seenCount++;
            }
        }
        if (seenCount != total)
            throw new InvalidOperationException("The roster was not indexed exactly once.");
        using var sha = SHA256.Create();
        using var file = File.OpenRead(path);
        Debug.Log($"Baked {total:N0} badges, {ProductionNames.Capacity:N0} unique name combinations, SHA-256 {BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "")}.");

        void PlaceSpecial(int source, int id, int layerIndex)
        {
            slots[source].Remove(id);
            slots[source].Insert(Mathf.Min(layerIndex, slots[source].Count), id);
        }
    }
}
