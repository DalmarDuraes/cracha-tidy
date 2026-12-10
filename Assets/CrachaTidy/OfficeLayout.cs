namespace CrachaTidy
{
    public static class OfficeLayout
    {
        public const int TableId = 2;
        public const int SpawnCartonId = 3;
        public const int SpawnCartonCapacity = 512;
        public const int SmallCartonId = 145;
        public const int MediumCartonId = 146;
        public const int DeepCartonId = 147;
        private static readonly int[] DrawerIds = { 1, 10, 11, 20, 21, 30, 31, 40, 41, 42, 43, 44 };
        public static int CandidateDrawer(int badgeId) => DrawerIds[badgeId % DrawerIds.Length];

        public static int OverflowPile(int badgeId, int drawerId)
        {
            if (drawerId >= 40)
                return 140 + drawerId - 40;
            int zone = drawerId == 1 ? 0 : drawerId / 10;
            return 100 + zone * 10 + (badgeId / DrawerIds.Length + badgeId % DrawerIds.Length) % 2;
        }

        public static int ChooseLocation(int id, int drawerCount)
        {
            if (id == PrototypeArchive.PlayerBadgeId)
                return BadgeRoster.PlayerPileId;
            if (id == BadgeRoster.CeoId)
                return BadgeRoster.CeoPileId;
            if (id <= 6)
                return TableId;
            int drawer = CandidateDrawer(id);
            return drawerCount < PrototypeContainer.MaxStack ? drawer : OverflowPile(id, drawer);
        }

        public static int RoomForLocation(int location)
        {
            return location switch
            {
                TableId or SpawnCartonId or SmallCartonId or MediumCartonId or 1 or 100 or 101 => 0,
                10 or 11 or 110 or 111 => 1,
                DeepCartonId or 20 or 21 or 120 or 121 => 2,
                30 or 31 or 130 or 131 => 3,
                >= 40 and <= 44 => 4 + location - 40,
                >= 140 and <= 144 => 4 + location - 140,
                _ => -1
            };
        }
    }
}
