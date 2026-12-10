using System.Collections;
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
    [Header("Skill tree")]
    [SerializeField, Min(0)] private int largerHandCost = 5;
    [SerializeField, Min(0)] private int largerHandCostIncrease = 5;
    [SerializeField, Range(1, 7)] private int largerHandRankLimit = 7;
    [SerializeField, Min(0)] private int deskSweeperCost = 15;
    [SerializeField, Min(0)] private int deskSweeperCostIncrease = 5;
    [SerializeField, Range(1, 10)] private int deskSweeperRankLimit = 10;
    [SerializeField, Min(0)] private int batchScanCost = 5;
    [SerializeField, Min(0)] private int cartonAutoFeederCost = 25;
    [Header("Carton feeder")]
    [SerializeField] private Vector3 feederPosition = new(10.45f, 0f, -3.15f);
    [SerializeField] private Vector3 feederDockOffset = new(0f, 0f, .8f);
    [SerializeField, Min(.1f)] private float feederDockReach = .45f;
    [SerializeField, Min(.1f)] private float feederScanInterval = 1f;

    private readonly Dictionary<int, PrototypeContainer> containers = new();
    private readonly Dictionary<int, PrototypePile> piles = new();
    private readonly Dictionary<int, PackedBadgeCarton> cartons = new();
    private BitArray returned;
    private int credits;
    private readonly Dictionary<BadgeSkill, int> skillRanks = new();
    private PrototypeRoomVisibility roomVisibility;
    private readonly Stack<PrototypeBadge> spareCards = new(32);
    public BadgeRoster Roster { get; private set; }
    public PrototypeBadge BadgePrefab => badgePrefab;

    public bool Escaped { get; private set; }
    public bool MuseumOpen { get; private set; }
    public bool BrassUnlocked => museum != null && museum.Solved;
    public int Credits => credits;
    public int LifetimeReturns { get; private set; }

    public int SkillRank(BadgeSkill skill) => skillRanks.TryGetValue(skill, out int rank) ? rank : 0;

    public int MaxSkillRank(BadgeSkill skill) => skill switch
    {
        BadgeSkill.LargerHand => largerHandRankLimit,
        BadgeSkill.DeskSweeper => deskSweeperRankLimit,
        _ => 1
    };

    public bool HasSkill(BadgeSkill skill) => SkillRank(skill) > 0;

    public int SkillCost(BadgeSkill skill) => skill switch
    {
        BadgeSkill.LargerHand => largerHandCost + SkillRank(skill) * largerHandCostIncrease,
        BadgeSkill.DeskSweeper => deskSweeperCost + SkillRank(skill) * deskSweeperCostIncrease,
        BadgeSkill.BatchScan => batchScanCost,
        BadgeSkill.CartonAutoFeeder => cartonAutoFeederCost,
        _ => throw new System.ArgumentOutOfRangeException(nameof(skill))
    };

    public string SkillRejection(BadgeSkill skill)
    {
        if (SkillRank(skill) >= MaxSkillRank(skill))
            return MaxSkillRank(skill) > 1 ? "Max rank" : "Unlocked";
        if (skill == BadgeSkill.DeskSweeper && !HasSkill(BadgeSkill.LargerHand))
            return "Requires Larger Hand";
        if (skill == BadgeSkill.CartonAutoFeeder && !HasSkill(BadgeSkill.BatchScan))
            return "Requires Batch Scan";
        return credits < SkillCost(skill) ? "Insufficient credits" : null;
    }

    public bool TryUnlockSkill(BadgeSkill skill)
    {
        if (SkillRejection(skill) != null)
            return false;
        credits -= SkillCost(skill);
        skillRanks[skill] = SkillRank(skill) + 1;
        return true;
    }
    public int Unrevealed
    {
        get
        {
            int total = 0;
            foreach (PrototypeContainer container in containers.Values)
                total += container.Unrevealed;
            foreach (PrototypePile pile in piles.Values)
                total += pile.Unrevealed;
            foreach (PackedBadgeCarton carton in cartons.Values)
                total += carton.Unrevealed;
            return total;
        }
    }

    private void Awake()
    {
        Roster = BadgeRoster.Load();
        returned = new BitArray(Roster.Count + 1);
        roomVisibility = FindFirstObjectByType<PrototypeRoomVisibility>();
        for (int i = 0; i < 16; i++)
            RecycleBadge(Instantiate(badgePrefab));
        foreach (var container in FindObjectsByType<PrototypeContainer>(FindObjectsSortMode.None))
            containers.Add(container.ContainerId, container);
        foreach (var pile in FindObjectsByType<PrototypePile>(FindObjectsSortMode.None))
            piles.Add(pile.PileId, pile);
        foreach (var entry in containers)
            entry.Value.Initialize(this, Roster.CardsAt(entry.Key));
        foreach (var entry in piles)
            entry.Value.Initialize(this, Roster.CardsAt(entry.Key));
        Transform viewer = Camera.main != null ? Camera.main.transform : FindFirstObjectByType<PrototypePlayer>()?.transform;
        foreach (var carton in FindObjectsByType<PackedBadgeCarton>(FindObjectsSortMode.None))
        {
            if (containers.ContainsKey(carton.SourceId) || piles.ContainsKey(carton.SourceId) ||
                !cartons.TryAdd(carton.SourceId, carton))
            {
                Debug.LogError($"Duplicate roster source ID {carton.SourceId} on {carton.name}.", carton);
                continue;
            }
            carton.Initialize(this, Roster.CardsAt(carton.SourceId), viewer);
        }
        if (museum != null)
            museum.Initialize(this);
        if (cartons.Count > 0)
            CartonAutoFeeder.Create(this, feederPosition, feederDockOffset, feederDockReach, feederScanInterval);
    }

    internal PackedBadgeCarton FindFeederCarton(Vector3 dock, float reach)
    {
        PackedBadgeCarton nearest = null;
        float best = reach * reach;
        foreach (var carton in cartons.Values)
        {
            Vector3 offset = carton.transform.position - dock;
            float distance = offset.sqrMagnitude;
            if (carton.IsShelved || carton.IsCarried || Mathf.Abs(offset.y) > .08f || distance >= best)
                continue;
            nearest = carton;
            best = distance;
        }
        return nearest;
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
        else if (cartons.TryGetValue(badge.Identity.containerId, out var carton))
            carton.Take(badge);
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

    public bool ReturnEmployeeBadge(PrototypeBadge badge) => ReturnEmployeeBadge(badge.Identity);

    internal bool ReturnEmployeeBadge(BadgeIdentity identity)
    {
        int id = identity.badgeId;
        if (identity.kind != BadgeKind.Employee || id < 1 || id >= returned.Length || returned[id])
            return false;
        returned[id] = true;
        credits++;
        LifetimeReturns++;
        return true;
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
