using System.Collections.Generic;
using CrachaTidy;
using UnityEngine;

public sealed class PrototypeArchive : MonoBehaviour
{
    public const int BadgeCount = 500;
    public const int PlayerBadgeId = 24;

    [SerializeField] private PrototypeBadge badgePrefab;
    [SerializeField] private Transform drawer;
    [SerializeField] private Transform exitDoor;
    [SerializeField] private GameObject drawerTray;
    [SerializeField] private PrototypeBadge[] startingBadges;
    [SerializeField] private Transform museumDoor;
    [SerializeField] private PrototypeMuseum museum;

    private readonly Dictionary<int, PrototypeContainer> containers = new();
    private readonly Dictionary<int, PrototypePile> piles = new();
    private readonly HashSet<int> returned = new();
    private PrototypeRoomVisibility roomVisibility;
    private readonly Stack<PrototypeBadge> spareCards = new(32);
    public BadgeRoster Roster { get; private set; }
    public PrototypeBadge BadgePrefab => badgePrefab;

    public bool Escaped { get; private set; }
    public bool MuseumOpen { get; private set; }
    public bool BrassUnlocked => museum != null && museum.Solved;
    public int Credits => returned.Count;
    public int Unrevealed
    {
        get
        {
            int total = 0;
            foreach (PrototypeContainer container in containers.Values)
                total += container.Unrevealed;
            foreach (PrototypePile pile in piles.Values)
                total += pile.Unrevealed;
            return total;
        }
    }

    private void Awake()
    {
        Roster = BadgeRoster.Load();
        roomVisibility = FindFirstObjectByType<PrototypeRoomVisibility>();
        for (int i = 0; i < 16; i++)
            RecycleBadge(Instantiate(badgePrefab));
        var placements = new Dictionary<int, List<int>>();
        foreach (var container in FindObjectsByType<PrototypeContainer>(FindObjectsSortMode.None))
        {
            containers.Add(container.ContainerId, container);
            placements.Add(container.ContainerId, new List<int>());
        }
        foreach (var pile in FindObjectsByType<PrototypePile>(FindObjectsSortMode.None))
        {
            piles.Add(pile.PileId, pile);
            placements.Add(pile.PileId, new List<int>());
        }
        var tableIds = new HashSet<int>();
        foreach (PrototypeBadge card in startingBadges)
            tableIds.Add(card.Identity.badgeId);
        for (int id = 1; id <= BadgeCount; id++)
        {
            if (!tableIds.Contains(id))
                placements[Roster.Get(id).containerId].Add(id);
        }
        foreach (var ids in placements.Values)
            ids.Sort((left, right) => Roster.Get(left).placementOrder.CompareTo(Roster.Get(right).placementOrder));
        foreach (var entry in containers)
            entry.Value.Initialize(this, placements[entry.Key]);
        foreach (var entry in piles)
            entry.Value.Initialize(this, placements[entry.Key]);
        if (museum != null)
            museum.Initialize(this);
    }

    public void ApplyRoster()
    {
        foreach (PrototypeBadge badge in startingBadges)
        {
            BadgeIdentity identity = Roster.Get(badge.Identity.badgeId);
            identity.containerId = badge.Identity.containerId;
            badge.Configure(identity);
        }
    }

    public void TakeFromSource(PrototypeBadge badge)
    {
        if (containers.TryGetValue(badge.Identity.containerId, out var container))
            container.Take(badge);
        else if (piles.TryGetValue(badge.Identity.containerId, out var pile))
            pile.Take(badge);
    }

    public PrototypeBadge SpawnBadge(int id, Transform parent, Vector3 position)
    {
        var card = spareCards.Count > 0 ? spareCards.Pop() : Instantiate(badgePrefab);
        card.transform.SetParent(null, false);
        card.transform.localScale = badgePrefab.transform.localScale;
        card.transform.SetPositionAndRotation(position, Quaternion.Euler(90, 0, 0));
        card.transform.SetParent(parent, true);
        BadgeIdentity identity = id == PrototypeMuseum.FirstBadgeId ? new BadgeIdentity
        {
            badgeId = id, kind = BadgeKind.MuseumArtifact, fullName = "Helena Vale",
            portraitId = BadgeRoster.CeoPortrait, jobTitle = "Records Clerk"
        } : Roster.Get(id);
        card.SetRoomRendering(false);
        card.SetDetail(false);
        card.Configure(identity);
        card.gameObject.SetActive(true);
        roomVisibility?.Register(card);
        if (identity.kind == BadgeKind.Player && BrassUnlocked)
            card.AddBrassFrame();
        return card;
    }

    public void RecycleBadge(PrototypeBadge card)
    {
        card.gameObject.SetActive(false);
        card.ResetForPool();
        card.transform.SetParent(transform, false);
        if (spareCards.Count < 32)
            spareCards.Push(card);
        else
            Destroy(card.gameObject);
    }

    public string SwipeCeo(PrototypeBadge heldBadge)
    {
        if (MuseumOpen)
            return "The Office Museum is open.";
        if (heldBadge == null || heldBadge.Identity.badgeId != BadgeRoster.CeoId)
            return "Executive access — Helena Vale’s CEO badge required.";
        MuseumOpen = true;
        museumDoor.Translate(Vector3.forward * 2.45f, Space.World);
        return "Executive access granted. The Office Museum is open.";
    }

    public string MatchMuseumDesk(int desk, PrototypeBadge heldBadge, out bool matched)
    {
        bool solved = museum.Solved;
        string result = museum.TryMatch(desk, heldBadge);
        matched = !solved && museum.Solved;
        if (matched)
        {
            museum.ShowRestoredBadge();
            heldBadge.GetComponent<Collider>().enabled = true;
            foreach (var badge in FindObjectsByType<PrototypeBadge>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (badge.Identity.kind == BadgeKind.Player)
                    badge.AddBrassFrame();
        }
        return result;
    }

    public string GetReturnRejection(PrototypeBadge badge)
    {
        if (badge == null)
            return "Your hand is empty";
        return badge.Identity.kind switch
        {
            BadgeKind.Player => "This is your badge. Take it to the exit reader.",
            BadgeKind.Ceo => "This is the CEO’s badge. Use the reader in Executive Storage.",
            BadgeKind.MuseumArtifact => "The museum badge belongs in the Office Museum.",
            _ => null
        };
    }

    public bool ReturnEmployeeBadge(PrototypeBadge badge)
    {
        return badge.Identity.kind == BadgeKind.Employee && returned.Add(badge.Identity.badgeId);
    }

    public string Swipe(PrototypeBadge heldBadge)
    {
        if (Escaped)
            return "The exit is already open.";
        if (heldBadge == null || heldBadge.Identity.badgeId != PlayerBadgeId)
            return "Exit locked — find your badge and bring it here";
        Escaped = true;
        exitDoor.Translate(Vector3.right * 1.45f, Space.World);
        return "Shift complete! You can keep tidying or step outside";
    }

}
