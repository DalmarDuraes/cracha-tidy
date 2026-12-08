using System;
using System.Collections.Generic;
using System.IO;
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

        Directory.CreateDirectory(DirectoryPath);
        BakeTier(10000, "Office Badge Roster 10000");
        BakeTier(100000, "Office Badge Roster 100000");
        BakeTier(ProductionRoster.Total, "Office Badge Roster");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    private static void BakeTier(int total, string filename)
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
