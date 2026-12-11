using System;
using System.IO;
using UnityEngine;

namespace CrachaTidy
{
    public static class BadgeCheckpointFiles
    {
        public static string DirectoryPath => Path.Combine(Application.persistentDataPath, "Checkpoints");
        public static string Current => Path.Combine(DirectoryPath, "shift.json");
        public static string Backup => Path.Combine(DirectoryPath, "shift.backup.json");
        public static string Temporary => Path.Combine(DirectoryPath, "shift.tmp");
    }

    [Serializable]
    public sealed class BadgeCheckpoint
    {
        public const int CurrentSchema = 1;
        public int schemaVersion;
        public string rosterKey;
        public int rosterVersion;
        public string rosterSha256;
        public string layoutSha256;
        public SavedPlayer player = new();
        public int officeCredits;
        public SavedSkillRank[] skills = Array.Empty<SavedSkillRank>();
        public ReturnedBadgeSet returned = new();
        public SavedBadgeOverride[] overrides = Array.Empty<SavedBadgeOverride>();
        public SavedDrawer[] drawers = Array.Empty<SavedDrawer>();
        public SavedPile[] piles = Array.Empty<SavedPile>();
        public SavedCarton[] cartons = Array.Empty<SavedCarton>();
        public SavedLooseBadge[] looseBadges = Array.Empty<SavedLooseBadge>();
        public SavedShiftProgress progress = new();
    }

    [Serializable]
    public sealed class SavedPlayer
    {
        public bool profileConfirmed;
        public string fullName;
        public string jobTitle;
        public int portraitRecipe;
        public Vector3 position;
        public float yawDegrees;
        public float pitchDegrees;
        public int[] handBadgeIds = Array.Empty<int>();
        public int activeHandIndex = -1;
    }

    [Serializable]
    public struct SavedSkillRank
    {
        public string nodeId;
        public int rank;
    }

    [Serializable]
    public sealed class ReturnedBadgeSet
    {
        public ReturnEncoding encoding;
        public int[] badgeIds = Array.Empty<int>();
        public string base64Bits;
    }

    public enum ReturnEncoding { SortedBadgeIds = 0, Bitset = 1 }

    [Serializable]
    public struct SavedBadgeOverride
    {
        public int badgeId;
        public string fullName;
        public int portraitRecipe;
        public int nameReserveNumber;
        public int portraitReserveNumber;
    }

    [Serializable]
    public sealed class SavedDrawer
    {
        public int sourceId;
        public bool isOpen;
        public bool isChecked;
        public SavedDrawerStack[] changedStacks = Array.Empty<SavedDrawerStack>();
    }

    [Serializable]
    public struct SavedDrawerStack
    {
        public int stackIndex;
        public int[] remainingBadgeIds;
    }

    [Serializable]
    public sealed class SavedPile
    {
        public int sourceId;
        public int nextRosterIndex;
        public SavedPileTop[] exposedTops = Array.Empty<SavedPileTop>();
    }

    [Serializable]
    public struct SavedPileTop
    {
        public int slotIndex;
        public int badgeId;
        public Vector3 position;
        public Quaternion rotation;
    }

    [Serializable]
    public sealed class SavedCarton
    {
        public int sourceId;
        public CartonPlacement placement;
        public string shelfSlotId;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public bool isOpen;
        public int batchOffset;
        public bool isChecked;
        public bool feederSuspended;
        public SavedCartonDepth[] changedStacks = Array.Empty<SavedCartonDepth>();
    }

    public enum CartonPlacement { Shelf = 0, Floor = 1, Carried = 2 }

    [Serializable]
    public struct SavedCartonDepth
    {
        public int stackIndex;
        public int removedFromTop;
    }

    [Serializable]
    public sealed class SavedLooseBadge
    {
        public int badgeId;
        public int parentSourceId;
        public int supportingBadgeId;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
    }

    [Serializable]
    public sealed class SavedShiftProgress
    {
        public bool exitUnlocked;
        public bool shiftComplete;
        public bool executiveDoorUnlocked;
        public bool museumSolved;
        public bool brassFrameUnlocked;
        public bool feederPaused;
    }
}
