using System;
using System.Buffers.Binary;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]

namespace CrachaTidy
{
    internal sealed class ProductionRoster
    {
        internal const uint Magic = 0x35424449; // IDB5, little endian
        internal const int Format = 1;
        internal const int Total = 1000000;
        internal const int ReserveCount = 1024;
        internal const int LocationCount = 148;
        internal const int HeaderBytes = 12;
        internal const int RecordBytes = 12;
        internal const int OrderMask = (1 << 17) - 1;
        private const int PortraitCapacity = 7077888;
        private const int NameOffset = 524287;
        private const int PortraitOffset = 7717;
        private const int Multiplier = 104729;
        private static readonly int[] PortraitDigits = { 4, 6, 6, 6, 8, 4, 4, 4, 4, 4 };
        private static readonly int[] PortraitOptions = { 0, 1, 2, 3, 6, 8, 10, 11, 12, 13 };
        internal static readonly string[] Titles =
        {
            "Records Technician", "Facilities Coordinator", "Finance Analyst", "IT Support Specialist",
            "Logistics Assistant", "Customer Support Advisor", "Office Coordinator", "Graphic Designer",
            "Payroll Assistant", "Inventory Clerk", "Procurement Analyst", "Systems Administrator",
            "Mailroom Clerk", "Compliance Assistant", "Credential Auditor", "Training Coordinator",
            "Security Desk Operator", "Workplace Planner", "Document Controller", "Accounts Assistant",
            "Reception Associate", "Office Services Specialist", "Archive Technician", "Facilities Scheduler"
        };
        private static readonly int NameInverse = Inverse(Multiplier, ProductionNames.Capacity);
        private static readonly int PortraitInverse = Inverse(Multiplier, PortraitCapacity);

        private readonly byte[] bytes;
        private readonly int indexOffset;
        private readonly int locationCount;
        private string ceoPortraitKey;

        public int Count { get; }

        public ProductionRoster(byte[] bytes)
        {
            this.bytes = bytes;
            if (bytes.Length < HeaderBytes || Read(0) != Magic || Read(4) != Format)
                throw new InvalidOperationException("The baked roster has an unsupported format.");
            Count = Read(8);
            if (Count < BadgeRoster.CeoId || Count > Total)
                throw new InvalidOperationException("The baked roster has an invalid count.");
            indexOffset = HeaderBytes + Count * RecordBytes;
            int indexBytes = bytes.Length - indexOffset - Count * sizeof(int);
            locationCount = indexBytes / sizeof(int) - 1;
            if (indexBytes % sizeof(int) != 0 || (locationCount != 145 && locationCount != LocationCount))
                throw new InvalidOperationException("The baked roster is incomplete.");
        }

        public BadgeIdentity Get(int id)
        {
            if (id < 1 || id > Count)
                throw new ArgumentOutOfRangeException(nameof(id));
            int row = HeaderBytes + (id - 1) * RecordBytes;
            int name = Read(row), portrait = Read(row + 4), packed = Read(row + 8);
            int title = (packed >> 17) & 127;
            bool player = id == PrototypeArchive.PlayerBadgeId, ceo = id == BadgeRoster.CeoId;
            return new BadgeIdentity
            {
                badgeId = id, containerId = (int)((uint)packed >> 24), placementOrder = packed & OrderMask,
                titleId = player ? 1001 : ceo ? 1002 : title + 1, portraitId = portrait,
                portraitKey = ceo ? ceoPortraitKey ??= PortraitArt.Fingerprint(BadgeRoster.CeoPortrait) : null,
                kind = player ? BadgeKind.Player : ceo ? BadgeKind.Ceo : BadgeKind.Employee,
                fullName = player ? "Alex Costa" : ceo ? BadgeRoster.CeoName : ProductionNames.Display(name),
                jobTitle = player ? BadgeRoster.DefaultPlayerTitle : ceo ? "Chief Executive Officer" : Titles[title]
            };
        }

        public IReadOnlyList<int> CardsAt(int location)
        {
            if (location < 0 || location >= locationCount)
                return Array.Empty<int>();
            int first = Read(indexOffset + location * sizeof(int));
            int end = Read(indexOffset + (location + 1) * sizeof(int));
            return new Slice(this, indexOffset + (locationCount + 1 + first) * sizeof(int), end - first);
        }

        public int MatchName(string name)
        {
            int index = ProductionNames.IndexOf(name);
            if (index < 0)
                return 0;
            return EmployeeId(Unpermute(index, NameOffset, ProductionNames.Capacity, NameInverse));
        }

        public int MatchPortrait(int recipe)
        {
            var options = PortraitArt.Decode(recipe);
            if (options[4] != 0 || options[5] != 0 || options[7] != 1 || options[9] != 0)
                return 0;
            int code = 0;
            for (int index = PortraitOptions.Length - 1; index >= 0; index--)
                code = code * PortraitDigits[index] + options[PortraitOptions[index]];
            return EmployeeId(Unpermute(code, PortraitOffset, PortraitCapacity, PortraitInverse));
        }

        public static BadgeIdentity Reserve(int index)
        {
            int portrait = RecipeForRank(Total + index);
            return new BadgeIdentity { fullName = ProductionNames.Display(NameForRank(Total + index)),
                portraitId = portrait, portraitKey = PortraitArt.Fingerprint(portrait) };
        }

        public static int NameForRank(int rank) => Permute(rank, NameOffset, ProductionNames.Capacity);
        public static int RecipeForRank(int rank)
        {
            int code = Permute(rank, PortraitOffset, PortraitCapacity);
            var options = new int[PortraitArt.Options.Length];
            options[7] = 1;
            for (int i = 0; i < PortraitOptions.Length; i++)
            {
                options[PortraitOptions[i]] = code % PortraitDigits[i];
                code /= PortraitDigits[i];
            }
            return PortraitArt.Encode(options);
        }

        public static int Pack(int location, int title, int order)
        {
            if (location >= LocationCount || title >= 128 || order > OrderMask)
                throw new InvalidOperationException("A placement exceeds the compact roster format.");
            return (location << 24) | (title << 17) | order;
        }

        private int EmployeeId(int rank)
        {
            int id = rank + 1;
            return id > Count || id == PrototypeArchive.PlayerBadgeId || id == BadgeRoster.CeoId ? 0 : id;
        }

        private int Read(int offset) => BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset, sizeof(int)));
        private static int Permute(int value, int offset, int capacity) => (int)(((long)value * Multiplier + offset) % capacity);
        private static int Unpermute(int value, int offset, int capacity, int inverse) =>
            (int)(((long)value + capacity - offset) * inverse % capacity);

        private static int Inverse(int value, int modulus)
        {
            long oldR = value, r = modulus, oldT = 1, t = 0;
            while (r != 0)
            {
                long q = oldR / r;
                (oldR, r) = (r, oldR - q * r);
                (oldT, t) = (t, oldT - q * t);
            }
            if (oldR != 1)
                throw new InvalidOperationException("Roster permutation is not bijective.");
            return (int)((oldT % modulus + modulus) % modulus);
        }

        private sealed class Slice : IReadOnlyList<int>
        {
            private readonly ProductionRoster owner;
            private readonly int offset;
            public int Count { get; }
            public Slice(ProductionRoster owner, int offset, int count)
            {
                this.owner = owner;
                this.offset = offset;
                Count = count;
            }
            public int this[int index] => index >= 0 && index < Count
                ? owner.Read(offset + index * sizeof(int)) : throw new ArgumentOutOfRangeException(nameof(index));
            public IEnumerator<int> GetEnumerator()
            {
                for (int i = 0; i < Count; i++)
                    yield return this[i];
            }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }
}
