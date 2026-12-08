using System;
using System.Collections.Generic;
using System.IO;
using CrachaTidy;
using UnityEditor;
using UnityEngine;

public static class BadgeRosterBuilder
{
    private const string RosterPath = "Assets/CrachaTidy/Resources/Prototype Badge Roster.json";
    private static readonly string[] Given = { "Rita", "Marta", "Nina", "Sara", "Clara", "Eva", "Lia", "Íris", "Joana", "Inês",
        "André", "Bruno", "Caio", "Davi", "Hugo", "Ivo", "Leo", "Nuno", "Otávio", "Rui" };
    private static readonly string[] Family = { "Azevedo", "Barros", "Campos", "Duarte", "Esteves", "Faria", "Gomes", "Henriques",
        "Lima", "Matos", "Nunes", "Pires", "Reis", "Santos", "Teixeira", "Vieira", "Alves", "Castro", "Freitas", "Lopes", "Machado",
        "Neves", "Ramos", "Soares", "Tavares" };
    private static readonly string[] Titles = { "Records Technician", "Facilities Coordinator", "Finance Analyst",
        "IT Support Specialist", "Logistics Assistant", "Customer Support Advisor", "Office Coordinator",
        "Graphic Designer", "Payroll Assistant", "Inventory Clerk", "Procurement Analyst", "Systems Administrator" };

    [MenuItem("Crachá Tidy/Bake Prototype Roster")]
    public static void Bake()
    {
        var data = new BadgeRosterData { version = 4, badges = new BadgeIdentity[PrototypeArchive.BadgeCount], reserves = new BadgeIdentity[8] };
        var names = new HashSet<string>(StringComparer.Ordinal);
        var pixels = new HashSet<string>(StringComparer.Ordinal);
        int candidate = 0;
        int nameIndex = 0;
        var placements = new Dictionary<int, List<int>>();
        pixels.Add(PortraitArt.Fingerprint(BadgeRoster.CeoPortrait));
        for (int id = 1; id <= data.badges.Length; id++)
        {
            BadgeIdentity badge;
            if (id == PrototypeArchive.PlayerBadgeId)
                badge = new BadgeIdentity { kind = BadgeKind.Player, fullName = "Alex Costa", jobTitle = BadgeRoster.DefaultPlayerTitle, titleId = 1001 };
            else if (id == BadgeRoster.CeoId)
                badge = new BadgeIdentity { kind = BadgeKind.Ceo, fullName = BadgeRoster.CeoName, portraitId = BadgeRoster.CeoPortrait,
                    titleId = 1002, jobTitle = "Chief Executive Officer" };
            else
            {
                int name = nameIndex++;
                int title = (id * 7 + id / 19) % Titles.Length;
                badge = new BadgeIdentity { fullName = $"{Given[name % Given.Length]} {Family[name / Given.Length]}",
                    portraitId = NextPortrait(), jobTitle = Titles[title], titleId = title + 1 };
            }
            badge.badgeId = id;
            if (badge.portraitId != 0)
                badge.portraitKey = PortraitArt.Fingerprint(badge.portraitId);
            int drawer = OfficeLayout.CandidateDrawer(id);
            badge.containerId = OfficeLayout.ChooseLocation(id, Slot(drawer).Count);
            Slot(badge.containerId).Add(id);
            data.badges[id - 1] = badge;
            if (badge.kind != BadgeKind.Player && !names.Add(BadgeRoster.NameKey(badge.fullName)))
                throw new InvalidOperationException($"Duplicate roster name: {badge.fullName}");
        }

        PlaceSpecial(BadgeRoster.PlayerPileId, PrototypeArchive.PlayerBadgeId, 5);
        PlaceSpecial(BadgeRoster.CeoPileId, BadgeRoster.CeoId, 6);
        foreach (var location in placements.Values)
            for (int i = 0; i < location.Count; i++)
                data.badges[location[i] - 1].placementOrder = i;

        string[] reserveNames = { "Ana Varela", "Renata Peixoto", "Sofia Brandão", "Teresa Moura", "Marcos Cunha",
            "Lucas Amaral", "Paulo Nogueira", "Daniel Correia" };
        for (int i = 0; i < data.reserves.Length; i++)
        {
            if (!names.Add(BadgeRoster.NameKey(reserveNames[i])))
                throw new InvalidOperationException($"Duplicate reserve name: {reserveNames[i]}");
            int portrait = NextPortrait();
            data.reserves[i] = new BadgeIdentity { fullName = reserveNames[i], portraitId = portrait,
                portraitKey = PortraitArt.Fingerprint(portrait) };
        }

        Directory.CreateDirectory(Path.GetDirectoryName(RosterPath));
        File.WriteAllText(RosterPath, JsonUtility.ToJson(data, true) + "\n");
        AssetDatabase.ImportAsset(RosterPath, ImportAssetOptions.ForceSynchronousImport);

        List<int> Slot(int id)
        {
            if (!placements.TryGetValue(id, out var ids))
                placements.Add(id, ids = new List<int>());
            return ids;
        }

        void PlaceSpecial(int location, int id, int index)
        {
            var ids = Slot(location);
            ids.Remove(id);
            ids.Insert(Mathf.Min(index, ids.Count), id);
        }

        int NextPortrait()
        {
            while (candidate < PortraitArt.BaseRecipeCount)
            {
                int recipe = (int)((candidate++ * 9973L + 109) % PortraitArt.BaseRecipeCount) + 1;
                if (pixels.Add(PortraitArt.Fingerprint(recipe)))
                    return recipe;
            }
            throw new InvalidOperationException("The portrait pool is exhausted.");
        }

    }
}
