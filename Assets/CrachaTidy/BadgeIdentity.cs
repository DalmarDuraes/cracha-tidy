using System;

namespace CrachaTidy
{
    public enum BadgeKind { Employee, Player, Ceo, MuseumArtifact }

    [Serializable]
    public struct BadgeIdentity
    {
        public int badgeId;
        public int containerId;
        public int placementOrder;
        public int titleId;
        public int portraitId;
        public string portraitKey;
        public BadgeKind kind;
        public string fullName;
        public string jobTitle;
    }

    public enum BadgeLocation { Container, Held, Returned, Protected }

    public sealed class BadgeRunState
    {
        public BadgeLocation Location { get; private set; } = BadgeLocation.Container;

        public bool TryPickUp()
        {
            if (Location != BadgeLocation.Container)
                return false;
            Location = BadgeLocation.Held;
            return true;
        }

        public bool TryPutDown()
        {
            if (Location != BadgeLocation.Held)
                return false;
            Location = BadgeLocation.Container;
            return true;
        }

        public bool TryReturn(BadgeKind kind)
        {
            if (Location != BadgeLocation.Held)
                return false;
            Location = kind == BadgeKind.Employee ? BadgeLocation.Returned : BadgeLocation.Protected;
            return Location == BadgeLocation.Returned;
        }
    }
}
