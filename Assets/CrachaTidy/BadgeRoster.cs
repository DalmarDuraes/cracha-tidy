using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CrachaTidy
{
    [Serializable]
    public sealed class BadgeRosterData
    {
        public int version = 1;
        public BadgeIdentity[] badges;
        public BadgeIdentity[] reserves;
    }

    public sealed class BadgeRoster
    {
        public const int CeoId = 500;
        public const int PlayerPileId = 121;
        public const int CeoPileId = 131;
        public const string CeoName = "Helena Vale";
        public const int CeoPortrait = 302151;
        public const string DefaultPlayerTitle = "Badge Records Assistant";
        private readonly BadgeRosterData data;
        private readonly ProductionRoster production;
        private readonly Dictionary<int, BadgeIdentity> overrides = new();
        private readonly Dictionary<string, int> names = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> portraits = new(StringComparer.Ordinal);
        public bool Confirmed { get; private set; }
        public int Count => production != null ? production.Count : data.badges.Length;

        public BadgeRoster(BadgeRosterData data)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            foreach (BadgeIdentity badge in data.badges)
            {
                if (badge.kind == BadgeKind.Player)
                    continue;
                names.Add(NameKey(badge.fullName), badge.badgeId);
                portraits.Add(badge.portraitKey, badge.badgeId);
            }
        }

        private BadgeRoster(ProductionRoster production) => this.production = production;

        public static BadgeRoster Load()
        {
            string resource = "Office Badge Roster";
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-badgeRosterSize" && (args[i + 1] == "10000" || args[i + 1] == "100000"))
                {
                    resource += " " + args[i + 1];
                    break;
                }
            }
            if (Resources.Load<TextAsset>(resource) is { } baked)
            {
                if (!bakedRosters.TryGetValue(baked, out var table))
                    bakedRosters.Add(baked, table = new ProductionRoster(baked.bytes));
                return new BadgeRoster(table);
            }
            var asset = Resources.Load<TextAsset>("Prototype Badge Roster");
            return new BadgeRoster(JsonUtility.FromJson<BadgeRosterData>(asset.text));
        }

        private static readonly Dictionary<TextAsset, ProductionRoster> bakedRosters = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearReadOnlyTables() => bakedRosters.Clear();

        public BadgeIdentity Get(int id) => overrides.TryGetValue(id, out var badge) ? badge :
            production != null ? production.Get(id) : data.badges[id - 1];

        public IReadOnlyList<int> CardsAt(int location)
        {
            if (production != null)
                return production.CardsAt(location);
            var badges = Array.FindAll(data.badges, badge => badge.containerId == location);
            Array.Sort(badges, (left, right) => left.placementOrder.CompareTo(right.placementOrder));
            return Array.ConvertAll(badges, badge => badge.badgeId);
        }

        public bool TryConfirm(string name, int portrait, string jobTitle, out string error)
        {
            error = null;
            if (Confirmed)
                return false;
            name = CleanName(name);
            jobTitle = CleanName(jobTitle);
            if (jobTitle.Length == 0)
                jobTitle = DefaultPlayerTitle;
            string portraitKey = portrait >= 1 && portrait <= PortraitArt.RecipeCount
                ? PortraitArt.Fingerprint(portrait) : null;
            if (name.Length < 2 || name.Length > 40 || !Array.Exists(name.ToCharArray(), char.IsLetter))
                error = "Enter a name between 2 and 40 characters.";
            else if (NameKey(name) == NameKey(CeoName))
                error = "That name belongs to the CEO. Choose another name.";
            else if (jobTitle.Length > 48 || !Array.Exists(jobTitle.ToCharArray(), char.IsLetter))
                error = "Enter a job title with letters and no more than 48 characters.";
            else if (IsExecutiveTitle(jobTitle))
                error = "CEO and Chief Executive Officer are reserved titles. Choose another job title.";
            else if (portraitKey == null)
                error = "Choose a valid portrait.";
            else if (portraitKey == Get(CeoId).portraitKey)
                error = "That portrait belongs to the CEO. Change one portrait option.";
            if (error != null)
                return false;

            int nameMatch = production != null ? production.MatchName(name) :
                names.TryGetValue(NameKey(name), out int matchedName) ? matchedName : 0;
            if (nameMatch != 0)
            {
                var badge = Get(nameMatch);
                badge.fullName = ReserveAt(0).fullName;
                overrides[nameMatch] = badge;
            }

            int portraitMatch = production != null ? production.MatchPortrait(portrait) :
                portraits.TryGetValue(portraitKey, out int matchedPortrait) ? matchedPortrait : 0;
            if (portraitMatch != 0)
            {
                var badge = Get(portraitMatch);
                var replacement = ReserveAt(0);
                badge.portraitId = replacement.portraitId;
                badge.portraitKey = replacement.portraitKey;
                overrides[portraitMatch] = badge;
            }

            var player = Get(PrototypeArchive.PlayerBadgeId);
            player.fullName = name;
            player.jobTitle = jobTitle;
            player.portraitId = portrait;
            player.portraitKey = portraitKey;
            overrides[player.badgeId] = player;
            Confirmed = true;
            return true;
        }

        private BadgeIdentity ReserveAt(int index) => production != null ? ProductionRoster.Reserve(index) : data.reserves[index];

        private static bool IsExecutiveTitle(string title)
        {
            string normalized = title.Normalize(NormalizationForm.FormKC).ToUpperInvariant();
            string compact = Regex.Replace(normalized, @"[^\p{L}\p{N}]", "");
            return compact.Contains("CHIEFEXECUTIVEOFFICER") ||
                Regex.IsMatch(normalized, @"(?<![\p{L}\p{N}])C[\s.\-_/]*E[\s.\-_/]*O(?![\p{L}\p{N}])");
        }

        private static string CleanName(string value)
        {
            return string.Join(" ", (value ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
                .Normalize(NormalizationForm.FormC);
        }

        public static string NameKey(string value) => CleanName(value).ToUpperInvariant();
    }
}
