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
        internal string ResourceKey { get; private set; }
        internal string ContentHash { get; private set; }
        internal int Version => production != null ? ProductionRoster.Format : data.version;
        private static readonly Dictionary<TextAsset, string> rosterHashes = new();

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
                return Identify(new BadgeRoster(table), baked, resource);
            }
            var asset = Resources.Load<TextAsset>("Prototype Badge Roster");
            return Identify(new BadgeRoster(JsonUtility.FromJson<BadgeRosterData>(asset.text)), asset, asset.name);
        }

        private static BadgeRoster Identify(BadgeRoster roster, TextAsset asset, string resource)
        {
            if (!rosterHashes.TryGetValue(asset, out string hash))
            {
                using var sha = System.Security.Cryptography.SHA256.Create();
                rosterHashes.Add(asset, hash = BitConverter.ToString(sha.ComputeHash(asset.bytes)));
            }
            roster.ResourceKey = resource;
            roster.ContentHash = hash;
            return roster;
        }

        private static readonly Dictionary<TextAsset, ProductionRoster> bakedRosters = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearReadOnlyTables()
        {
            bakedRosters.Clear();
            rosterHashes.Clear();
        }

        internal SavedBadgeOverride[] CaptureOverrides()
        {
            var changes = new List<SavedBadgeOverride>();
            foreach (var pair in overrides)
            {
                if (pair.Key == PrototypeArchive.PlayerBadgeId)
                    continue;
                var original = BaseBadge(pair.Key);
                var current = pair.Value;
                changes.Add(new SavedBadgeOverride
                {
                    badgeId = pair.Key,
                    fullName = current.fullName == original.fullName ? null : current.fullName,
                    portraitRecipe = current.portraitId == original.portraitId ? 0 : current.portraitId,
                    nameReserveNumber = current.fullName == original.fullName ? 0 : 1,
                    portraitReserveNumber = current.portraitId == original.portraitId ? 0 : 1
                });
            }
            return changes.ToArray();
        }

        internal bool ValidateProfile(SavedPlayer player, SavedBadgeOverride[] changes)
        {
            if (!player.profileConfirmed || Confirmed)
                return false;
            // Validate against a fresh overlay so a failed load leaves the live roster untouched.
            var probe = production != null ? new BadgeRoster(production) : new BadgeRoster(data);
            if (!probe.TryConfirm(player.fullName, player.portraitRecipe, player.jobTitle, out _))
                return false;
            var profile = probe.Get(PrototypeArchive.PlayerBadgeId);
            if (profile.fullName != player.fullName || profile.jobTitle != player.jobTitle)
                return false;
            var expected = probe.CaptureOverrides();
            if (expected.Length != changes.Length)
                return false;
            foreach (var change in expected)
                if (!Array.Exists(changes, saved => saved.badgeId == change.badgeId &&
                    (saved.fullName ?? "") == (change.fullName ?? "") && saved.portraitRecipe == change.portraitRecipe &&
                    saved.nameReserveNumber == change.nameReserveNumber && saved.portraitReserveNumber == change.portraitReserveNumber))
                    return false;
            return true;
        }

        internal void RestoreProfile(SavedPlayer player, SavedBadgeOverride[] changes)
        {
            var identity = BaseBadge(PrototypeArchive.PlayerBadgeId);
            identity.fullName = player.fullName;
            identity.jobTitle = player.jobTitle;
            identity.portraitId = player.portraitRecipe;
            identity.portraitKey = PortraitArt.Fingerprint(player.portraitRecipe);
            overrides[identity.badgeId] = identity;
            foreach (var change in changes)
            {
                var employee = BaseBadge(change.badgeId);
                if (change.nameReserveNumber != 0)
                    employee.fullName = change.fullName;
                if (change.portraitReserveNumber != 0)
                {
                    employee.portraitId = change.portraitRecipe;
                    employee.portraitKey = PortraitArt.Fingerprint(change.portraitRecipe);
                }
                overrides[employee.badgeId] = employee;
            }
            Confirmed = true;
        }

        private BadgeIdentity BaseBadge(int id) => production != null ? production.Get(id) : data.badges[id - 1];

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
