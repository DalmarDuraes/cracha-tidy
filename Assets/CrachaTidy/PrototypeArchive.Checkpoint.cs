using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using CrachaTidy;
using UnityEngine;

public sealed partial class PrototypeArchive
{
    private readonly Dictionary<int, PrototypeBadge> looseBadges = new();
    private readonly Dictionary<int, PrototypeBadge> liveBadges = new();
    private CartonAutoFeeder feeder;
    private string layoutHash;
    private bool recoveringBackup;

    private static readonly string[] SkillIds = { "larger_hand", "desk_sweeper", "batch_scan", "carton_auto_feeder" };

    internal void TrackLooseBadge(PrototypeBadge badge) => looseBadges[badge.Identity.badgeId] = badge;

#if UNITY_EDITOR
    internal PrototypeBadge FindLiveSpecialBadge(int id)
    {
        if (looseBadges.TryGetValue(id, out var loose) && loose != null && loose.gameObject.activeInHierarchy)
            return loose;
        return liveBadges.TryGetValue(id, out var live) && live != null && live.gameObject.activeInHierarchy
            ? live : null;
    }
#endif

    internal void SaveCheckpoint(PrototypePlayer player)
    {
        var save = new BadgeCheckpoint
        {
            schemaVersion = BadgeCheckpoint.CurrentSchema,
            rosterKey = Roster.ResourceKey,
            rosterVersion = Roster.Version,
            rosterSha256 = Roster.ContentHash,
            layoutSha256 = LayoutHash(),
            player = player.CaptureCheckpointPlayer(Roster.Get(PlayerBadgeId)),
            officeCredits = credits,
            skills = skillRanks.Select(pair => new SavedSkillRank { nodeId = SkillIds[(int)pair.Key], rank = pair.Value }).ToArray(),
            returned = EncodeReturns(),
            overrides = Roster.CaptureOverrides(),
            drawers = containers.Values.Select(drawer => drawer.Capture()).Where(state => state != null).ToArray(),
            piles = piles.Values.Select(pile => pile.Capture()).Where(state => state != null).ToArray(),
            cartons = cartons.Values.Select(carton => carton.Capture()).Where(state => state != null).ToArray(),
            looseBadges = looseBadges.Values.Select(badge => new SavedLooseBadge
            {
                badgeId = badge.Identity.badgeId,
                supportingBadgeId = badge.DropSupport != null ? badge.DropSupport.Identity.badgeId : 0,
                position = badge.transform.position,
                rotation = badge.transform.rotation
            }).ToArray(),
            progress = new SavedShiftProgress
            {
                exitUnlocked = Escaped, executiveDoorUnlocked = MuseumOpen, shiftComplete = ShiftComplete,
                museumSolved = museum != null && museum.Solved, brassFrameUnlocked = BrassUnlocked,
                feederPaused = feeder != null && feeder.Paused
            }
        };
        BadgeCheckpointStore.Write(save, recoveringBackup);
        recoveringBackup = false;
    }

    internal bool TryContinue(PrototypePlayer player, out string message)
    {
        string primaryError = null;
        foreach (string path in new[] { BadgeCheckpointFiles.Current, BadgeCheckpointFiles.Backup })
        {
            if (!File.Exists(path))
                continue;
            BadgeCheckpoint save;
            BitArray accepted;
            try
            {
                save = BadgeCheckpointStore.Read(path);
                accepted = ValidateCheckpoint(save);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
            {
                primaryError ??= ex.Message;
                continue;
            }
            RestoreCheckpoint(save, accepted, player);
            recoveringBackup = path == BadgeCheckpointFiles.Backup;
            message = recoveringBackup ? "Recovered the previous checkpoint." : "Shift resumed.";
            return true;
        }
        message = "No compatible checkpoint could be loaded." + (primaryError == null ? "" : $" {primaryError}");
        return false;
    }

    private ReturnedBadgeSet EncodeReturns()
    {
        // A decimal JSON ID costs at most eight bytes including its separator.
        int byteCount = (Roster.Count + 7) / 8;
        if ((long)LifetimeReturns * 8 < (byteCount + 2) / 3 * 4)
        {
            var ids = new List<int>(LifetimeReturns);
            for (int id = 1; id < returned.Length; id++)
                if (returned[id])
                    ids.Add(id);
            return new ReturnedBadgeSet { badgeIds = ids.ToArray() };
        }
        var bytes = new byte[byteCount];
        for (int id = 1; id < returned.Length; id++)
            if (returned[id])
                bytes[(id - 1) / 8] |= (byte)(1 << ((id - 1) % 8));
        string encoded = Convert.ToBase64String(bytes);
        var sparse = new StringBuilder();
        var candidates = new List<int>();
        for (int id = 1; id < returned.Length && sparse.Length < encoded.Length; id++)
        {
            if (!returned[id])
                continue;
            candidates.Add(id);
            sparse.Append(id).Append(',');
        }
        return candidates.Count == LifetimeReturns && sparse.Length < encoded.Length
            ? new ReturnedBadgeSet { badgeIds = candidates.ToArray() }
            : new ReturnedBadgeSet { encoding = ReturnEncoding.Bitset, base64Bits = encoded };
    }

    private string LayoutHash()
    {
        if (layoutHash != null)
            return layoutHash;
        var layout = new StringBuilder(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
#if UNITY_EDITOR
        if (relocatedSpecialBadges.Count > 0)
            layout.Append("|editor-special-badges-at-spawn");
#endif
        foreach (var pair in containers.OrderBy(pair => pair.Key))
            layout.Append($"|d:{pair.Key}:{pair.Value.SaveLayout}");
        foreach (var pair in piles.OrderBy(pair => pair.Key))
            layout.Append($"|p:{pair.Key}:{pair.Value.SlotCount}");
        foreach (var pair in cartons.OrderBy(pair => pair.Key))
            layout.Append($"|c:{pair.Key}:{pair.Value.SaveLayout}");
        using var sha = SHA256.Create();
        return layoutHash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(layout.ToString())));
    }

    private BitArray ValidateCheckpoint(BadgeCheckpoint save)
    {
        Require(save.schemaVersion == BadgeCheckpoint.CurrentSchema, "Unsupported save version.");
        Require(save.rosterKey == Roster.ResourceKey && save.rosterVersion == Roster.Version &&
                save.rosterSha256 == Roster.ContentHash && save.layoutSha256 == LayoutHash(),
            "This checkpoint belongs to a different office or roster.");
        Require(save.player != null && save.progress != null && save.returned != null &&
            save.skills != null && save.drawers != null && save.cartons != null && save.piles != null &&
            save.looseBadges != null && save.overrides != null, "Checkpoint is incomplete.");
        Require(Roster.ValidateProfile(save.player, save.overrides), "Saved badge profile is invalid.");
        var ranks = new Dictionary<BadgeSkill, int>();
        foreach (var rank in save.skills)
        {
            int index = Array.IndexOf(SkillIds, rank.nodeId);
            Require(index >= 0 && rank.rank > 0 && rank.rank <= MaxSkillRank((BadgeSkill)index) &&
                    ranks.TryAdd((BadgeSkill)index, rank.rank), "Invalid skill rank.");
        }
        Require((!ranks.ContainsKey(BadgeSkill.DeskSweeper) || ranks.ContainsKey(BadgeSkill.LargerHand)) &&
                (!ranks.ContainsKey(BadgeSkill.CartonAutoFeeder) || ranks.ContainsKey(BadgeSkill.BatchScan)),
            "A saved skill is missing a prerequisite.");
        var hand = save.player.handBadgeIds;
        Require(hand != null && hand.Length <= PrototypePlayer.HandCapacity +
            (ranks.TryGetValue(BadgeSkill.LargerHand, out int bonus) ? bonus : 0) &&
            (hand.Length == 0 ? save.player.activeHandIndex == -1 :
                (uint)save.player.activeHandIndex < (uint)hand.Length) &&
            Finite(save.player.position) && float.IsFinite(save.player.yawDegrees) && float.IsFinite(save.player.pitchDegrees),
            "Invalid player pose or hand.");
        Require(save.progress.brassFrameUnlocked == save.progress.museumSolved &&
            (!save.progress.museumSolved || save.progress.executiveDoorUnlocked), "Invalid museum progress.");

        var accepted = DecodeReturns(save.returned);
        int acceptedCount = 0;
        var owned = new BitArray(accepted);
        for (int id = 1; id <= Roster.Count; id++)
            if (accepted[id])
                acceptedCount++;
        Require(save.officeCredits >= 0 && save.officeCredits <= acceptedCount, "Invalid Office Credits balance.");
        int ownedCount = acceptedCount;
        var supportIds = new HashSet<int>();
        var looseById = new Dictionary<int, SavedLooseBadge>();
        foreach (var badge in save.looseBadges)
        {
            Require(badge != null && Finite(badge.position) && ValidRotation(badge.rotation) &&
                (badge.parentSourceId == 0 || cartons.ContainsKey(badge.parentSourceId)), "Invalid loose badge pose.");
            Claim(badge.badgeId);
            looseById.Add(badge.badgeId, badge);
            if (badge.supportingBadgeId != 0)
                Require(supportIds.Add(badge.supportingBadgeId), "A badge has multiple cards directly above it.");
        }
        foreach (int id in hand)
            Claim(id);

        var foundSupports = new HashSet<int>();
        foreach (int id in looseById.Keys)
            Support(id);
        foreach (var badge in save.looseBadges)
        {
            int id = badge.supportingBadgeId, steps = 0;
            while (id != 0 && looseById.TryGetValue(id, out var lower))
            {
                Require(id != badge.badgeId && ++steps <= looseById.Count, "Invalid badge stack links.");
                id = lower.supportingBadgeId;
            }
        }

        var savedDrawers = Index(save.drawers, drawer => drawer.sourceId, containers);
        foreach (var pair in containers)
        {
            var ids = Roster.CardsAt(pair.Key);
            var changed = new Dictionary<int, int[]>();
            if (savedDrawers.TryGetValue(pair.Key, out var drawer))
            {
                Require(drawer.changedStacks != null, "Drawer stacks are missing.");
                foreach (var stack in drawer.changedStacks)
                    Require((uint)stack.stackIndex < (uint)pair.Value.StackCount && stack.remainingBadgeIds != null &&
                        stack.remainingBadgeIds.Length <= PrototypeContainer.MaxStack + 1 &&
                        changed.TryAdd(stack.stackIndex, stack.remainingBadgeIds), "Invalid drawer stack.");
            }
            for (int stack = 0; stack < pair.Value.StackCount; stack++)
            {
                if (changed.TryGetValue(stack, out var cards))
                {
                    foreach (int id in cards)
                    {
                        Require(id > 0 && id <= Roster.Count && Roster.Get(id).containerId == pair.Key, "Invalid badge assigned to drawer.");
                        Claim(id);
                    }
                    if (cards.Length > 0)
                        Support(cards[0]);
                }
                else
                {
                    for (int i = stack; i < ids.Count; i += pair.Value.StackCount)
                        Claim(ids[i]);
                    if (stack < ids.Count)
                        Support(ids[stack]);
                }
            }
        }

        var savedPiles = Index(save.piles, pile => pile.sourceId, piles);
        foreach (var pair in piles)
        {
            var ids = Roster.CardsAt(pair.Key);
            int cursor = 0;
            if (savedPiles.TryGetValue(pair.Key, out var pile))
            {
                cursor = pile.nextRosterIndex;
                Require((uint)cursor <= (uint)ids.Count && pile.exposedTops != null &&
                    pile.exposedTops.Length <= pair.Value.SlotCount, "Invalid pile progress.");
                var positions = new HashSet<int>();
                foreach (var top in pile.exposedTops)
                {
                    Require((uint)top.slotIndex < (uint)pair.Value.SlotCount && positions.Add(top.slotIndex) &&
                        Finite(top.position) && ValidRotation(top.rotation) &&
                        ContainsPrefix(ids, cursor, top.badgeId), "Invalid exposed pile badge.");
                    Claim(top.badgeId);
                    Support(top.badgeId);
                }
            }
            else if (pair.Value.IsOpenBox)
            {
                cursor = Mathf.Min(ids.Count, pair.Value.SlotCount);
                for (int i = 0; i < cursor; i++)
                {
                    Claim(ids[i]);
                    Support(ids[i]);
                }
            }
            for (int i = cursor; i < ids.Count; i++)
                Claim(ids[i]);
        }

        var savedCartons = Index(save.cartons, carton => carton.sourceId, cartons);
        int carried = 0;
        foreach (var pair in cartons)
        {
            var ids = CartonCardsAt(pair.Key);
            var carton = pair.Value;
            var depths = new Dictionary<int, int>();
            int batchStart = 0;
            if (savedCartons.TryGetValue(pair.Key, out var state))
            {
                Require(Enum.IsDefined(typeof(CartonPlacement), state.placement) && Finite(state.position) &&
                    ValidRotation(state.rotation) && state.changedStacks != null, "Invalid carton state.");
                batchStart = state.batchOffset;
                Require(batchStart == 0 || (carton.IsShelfSupply && batchStart > 0 && batchStart < ids.Count &&
                    batchStart % carton.Capacity == 0), "Invalid supply shelf batch.");
                if (state.placement == CartonPlacement.Carried)
                    Require(++carried == 1 && hand.Length == 0 && !state.isOpen, "Invalid carried carton.");
                if (state.placement == CartonPlacement.Shelf)
                    Require(!state.isOpen && !string.IsNullOrEmpty(state.shelfSlotId) &&
                        state.shelfSlotId == carton.ShelfSlotId, "Invalid carton shelf.");
                foreach (var depth in state.changedStacks)
                    Require(state.placement != CartonPlacement.Shelf && (uint)depth.stackIndex < (uint)(carton.Rows * carton.Columns) &&
                        depth.removedFromTop > 0 && depth.removedFromTop <= Mathf.Min(carton.Layers,
                            ids.Count - batchStart - depth.stackIndex * carton.Layers) &&
                        depths.TryAdd(depth.stackIndex, depth.removedFromTop), "Invalid carton stack depth.");
            }
            int batchEnd = Mathf.Min(ids.Count, batchStart + carton.Capacity);
            for (int stack = 0; stack < carton.Rows * carton.Columns && ids.Count > 0; stack++)
            {
                int depth = depths.TryGetValue(stack, out var removed) ? removed : 0;
                int first = batchStart + stack * carton.Layers + depth;
                int end = Mathf.Min(batchEnd, batchStart + (stack + 1) * carton.Layers);
                if (first < end && (state != null ? state.isOpen : carton.IsOpen))
                    Support(ids[first]);
                for (int i = first; i < end; i++)
                    Claim(ids[i]);
            }
            for (int i = batchEnd; i < ids.Count; i++)
                Claim(ids[i]);
        }
        foreach (var badge in startingBadges)
        {
            int id = badge.Identity.badgeId;
            if (!owned[id])
            {
                Claim(id);
                Support(id);
            }
        }
        if (museum != null && !owned[0])
            Support(PrototypeMuseum.FirstBadgeId);
        Require(ownedCount == Roster.Count && supportIds.SetEquals(foundSupports), "Badge ownership or stack support is inconsistent.");
        return accepted;

        void Claim(int id)
        {
            int index = id == PrototypeMuseum.FirstBadgeId && museum != null ? 0 : id;
            Require(index >= 0 && index <= Roster.Count && (index != 0 || id == PrototypeMuseum.FirstBadgeId) &&
                !owned[index], "A badge is invalid or has more than one owner.");
            owned[index] = true;
            if (index != 0)
                ownedCount++;
        }
        void Support(int id)
        {
            if (supportIds.Contains(id))
                foundSupports.Add(id);
        }
    }

    private BitArray DecodeReturns(ReturnedBadgeSet set)
    {
        var result = new BitArray(Roster.Count + 1);
        if (set.encoding == ReturnEncoding.SortedBadgeIds)
        {
            int previous = 0;
            Require(set.badgeIds != null, "Missing returned badge IDs.");
            foreach (int id in set.badgeIds)
            {
                Require(id > previous && id <= Roster.Count, "Invalid returned badge IDs.");
                result[id] = true;
                previous = id;
            }
        }
        else
        {
            Require(set.encoding == ReturnEncoding.Bitset && !string.IsNullOrEmpty(set.base64Bits), "Invalid return encoding.");
            byte[] bytes;
            try { bytes = Convert.FromBase64String(set.base64Bits); }
            catch (FormatException) { throw new InvalidDataException("Invalid return bitset."); }
            Require(bytes.Length == (Roster.Count + 7) / 8, "Invalid return bitset length.");
            for (int i = 0; i < Roster.Count; i++)
                result[i + 1] = (bytes[i / 8] & (1 << (i % 8))) != 0;
        }
        Require(!result[PlayerBadgeId] && !result[BadgeRoster.CeoId], "A protected badge was returned.");
        return result;
    }

    private void RestoreCheckpoint(BadgeCheckpoint save, BitArray accepted, PrototypePlayer player)
    {
#if UNITY_EDITOR
        foreach (int id in relocatedSpecialBadges)
            if (looseBadges.Remove(id, out var fixture))
                RecycleBadge(fixture);
#endif
        Roster.RestoreProfile(save.player, save.overrides);
        returned = accepted;
        LifetimeReturns = 0;
        foreach (bool value in accepted)
            if (value)
                LifetimeReturns++;
        credits = save.officeCredits;
        foreach (var skill in save.skills)
            skillRanks.Add((BadgeSkill)Array.IndexOf(SkillIds, skill.nodeId), skill.rank);
        Escaped = save.progress.exitUnlocked;
        MuseumOpen = save.progress.executiveDoorUnlocked;
        ShiftComplete = Escaped && save.progress.shiftComplete;
        exitDoor.position = exitClosedPosition + (Escaped ? ExitTravel : Vector3.zero);
        museumDoor.position = museumClosedPosition + (MuseumOpen ? MuseumTravel : Vector3.zero);
        museum?.RestoreSolved(save.progress.museumSolved);
        if (feeder != null)
            feeder.Paused = save.progress.feederPaused;

        ApplyRoster();
        var removedFromInitial = new HashSet<int>(save.player.handBadgeIds);
        foreach (var badge in save.looseBadges)
            removedFromInitial.Add(badge.badgeId);
        foreach (var badge in startingBadges)
        {
            int id = badge.Identity.badgeId;
            if (removedFromInitial.Contains(id) || returned[id])
                badge.gameObject.SetActive(false);
            else
                liveBadges[id] = badge;
        }
        if (museum != null && removedFromInitial.Contains(PrototypeMuseum.FirstBadgeId))
            museum.Exhibit.gameObject.SetActive(false);
        // Keep the museum's exhibit instance when it is handed or placed again.
        foreach (var drawer in save.drawers)
            containers[drawer.sourceId].Restore(drawer);
        foreach (var pile in save.piles)
            piles[pile.sourceId].Restore(pile);
        PackedBadgeCarton carried = null;
        foreach (var carton in save.cartons)
        {
            var source = cartons[carton.sourceId];
            source.Restore(carton);
            if (carton.placement == CartonPlacement.Carried)
                carried = source;
        }
        var supports = new HashSet<int>(save.looseBadges.Select(badge => badge.supportingBadgeId));
        RebuildShelfBatches();
        foreach (var drawer in containers.Values)
            drawer.MaterializeSupports(supports);
        foreach (var carton in cartons.Values)
            carton.MaterializeSupports(supports);
        foreach (var record in save.looseBadges)
        {
            Transform parent = record.parentSourceId == 0 ? null : cartons[record.parentSourceId].transform;
            var card = SpawnRestoredBadge(record.badgeId, parent, parent == null ? record.position : parent.TransformPoint(record.position));
            card.transform.rotation = parent == null ? record.rotation : parent.rotation * record.rotation;
            TrackLooseBadge(card);
        }
        foreach (var record in save.looseBadges)
            if (record.supportingBadgeId != 0)
            {
                var card = looseBadges[record.badgeId];
                card.StackOn(liveBadges[record.supportingBadgeId], record.position);
            }
        player.RestoreCheckpointPlayer(save.player, carried);
        Physics.SyncTransforms();
    }

    internal PrototypeBadge SpawnRestoredBadge(int id, Transform parent, Vector3 position)
    {
        if (id != PrototypeMuseum.FirstBadgeId || museum == null)
            return SpawnBadge(id, parent, position);
        var card = museum.Exhibit;
        card.transform.SetParent(parent, true);
        card.transform.SetPositionAndRotation(position, Quaternion.Euler(90, 0, 0));
        card.gameObject.SetActive(true);
        liveBadges[id] = card;
        return card;
    }

    private static Dictionary<int, TRecord> Index<TRecord, TSource>(
        TRecord[] records, Func<TRecord, int> id, Dictionary<int, TSource> sources) where TRecord : class
    {
        var indexed = new Dictionary<int, TRecord>();
        foreach (var record in records)
            Require(record != null && sources.ContainsKey(id(record)) && indexed.TryAdd(id(record), record),
                "Unknown or duplicated source.");
        return indexed;
    }

    private static bool ContainsPrefix(IReadOnlyList<int> ids, int length, int id)
    {
        for (int i = 0; i < length; i++)
            if (ids[i] == id)
                return true;
        return false;
    }

    private static bool Finite(Vector3 point) => float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z);
    private static bool ValidRotation(Quaternion rotation) =>
        Mathf.Abs(Quaternion.Dot(rotation, rotation) - 1f) < .01f;

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidDataException(message);
    }
}
