using System.Collections;
using System.Collections.Generic;
using CrachaTidy;
using UnityEngine;

public sealed partial class PrototypeArchive : MonoBehaviour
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
    [Header("Badge access")]
    [SerializeField] private string exitAcceptedMessage = "Identity confirmed";
    [SerializeField] private string exitDeniedMessage = "Your badge required";
    [SerializeField] private string executiveAcceptedMessage = "Executive access granted";
    [SerializeField] private string executiveDeniedMessage = "Executive badge required";
    [SerializeField, Min(.1f), Tooltip("Seconds for the exit door to slide open.")]
    private float exitOpeningSeconds = .85f;
    [SerializeField, Min(.1f), Tooltip("Seconds for the concealed door to slide open.")]
    private float executiveOpeningSeconds = 1.25f;
    [SerializeField, Min(0f), Tooltip("Seconds between the acceptance chime and door motion.")]
    private float doorReleaseDelay = .25f;
    [SerializeField, Min(0f), Tooltip("Distance beyond the closed exit plane in meters required to finish the shift.")]
    private float exitCrossingDepth = .35f;
    private Vector3 exitClosedPosition;
    private Vector3 museumClosedPosition;
    private float exitHalfWidth;
    private static readonly Vector3 ExitTravel = Vector3.right * 1.45f;
    private static readonly Vector3 MuseumTravel = Vector3.forward * 2.45f;
    public bool ShiftComplete { get; private set; }
    [SerializeField, Tooltip("Shared body material for carton badges. When empty, use the badge atlas with unlit shading.")]
    private Material cartonBadgeBodyMaterial;
    private Material generatedCartonBadgeBodyMaterial;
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
    [Header("Supply shelves")]
    [SerializeField] private bool replacePilesWithShelves = true;
    [SerializeField, Min(.4f), Tooltip("Height of the supply shelf surface in meters.")]
    private float supplyShelfHeight = .45f;
    [SerializeField, Min(.25f), Tooltip("Vertical spacing between supply shelf tiers in meters.")]
    private float supplyShelfTierSpacing = .38f;
    private readonly Dictionary<int, IReadOnlyList<int>> supplyStock = new();
#if UNITY_EDITOR
    [Header("Editor playtest placement")]
    [SerializeField, Tooltip("Place the player and CEO badges on the floor near spawn for a new test shift.")]
    private bool specialBadgesAtSpawn = true;
    [SerializeField, Min(.25f), Tooltip("Distance in meters ahead of the spawn point.")]
    private float testBadgeDistance = 1.25f;
    [SerializeField, Min(.05f), Tooltip("Distance in meters between the two test badges.")]
    private float testBadgeSpacing = .32f;
    private readonly List<int> relocatedSpecialBadges = new();
#endif
    private readonly Dictionary<int, BadgeSupplyShelf> batchShelves = new();
    private readonly Dictionary<int, ShelfBatch> pendingShelfReturns = new();
    private readonly Queue<(string message, float seconds)> shelfReceipts = new();
    private PrototypePlayer containerFeedbackPlayer;

    internal void SetContainerFeedbackPlayer(PrototypePlayer player) => containerFeedbackPlayer = player;

    internal void PlayContainerCue(AudioClip clip, Vector3 position, float volume, ContainerCue fallback) =>
        containerFeedbackPlayer?.PlayContainerCue(clip, position, volume, fallback);

    internal bool CanRestockShelf(PackedBadgeCarton carton) =>
        !batchShelves.TryGetValue(carton.SourceId, out var shelf) || shelf.CanRestock;

    private sealed class ShelfBatch
    {
        public BadgeSupplyShelf Shelf;
        public int Offset;
        public int Required;
        public int Remaining;
    }

    private void RebuildShelfBatches()
    {
        batchShelves.Clear();
        pendingShelfReturns.Clear();
        shelfReceipts.Clear();
        foreach (var shelf in FindObjectsByType<BadgeSupplyShelf>(FindObjectsSortMode.None))
        {
            var carton = shelf.Carton;
            shelf.SetCleared(false);
            if (!shelf.TrackBatchReturns || carton == null || !cartons.ContainsKey(carton.SourceId))
                continue;
            batchShelves.Add(carton.SourceId, shelf);
            for (int offset = 0; offset <= carton.BatchOffset; offset += carton.Capacity)
                TrackShelfBatch(shelf, offset);
        }
    }

    internal void RegisterRestockedBatch(PackedBadgeCarton carton)
    {
        if (batchShelves.TryGetValue(carton.SourceId, out var shelf))
            TrackShelfBatch(shelf, carton.BatchOffset);
    }

    private void TrackShelfBatch(BadgeSupplyShelf shelf, int offset)
    {
        var carton = shelf.Carton;
        var batch = new ShelfBatch { Shelf = shelf, Offset = offset };
        var ids = CartonCardsAt(carton.SourceId);
        int end = Mathf.Min(ids.Count, offset + carton.Capacity);
        for (int i = offset; i < end; i++)
        {
            int id = ids[i];
            if (id < 1 || id >= returned.Length || id == PlayerBadgeId || id == BadgeRoster.CeoId)
                continue;
            batch.Required++;
            if (returned[id])
                continue;
            batch.Remaining++;
            pendingShelfReturns.Add(id, batch);
        }
        if (offset == carton.BatchOffset)
            shelf.SetCleared(batch.Required > 0 && batch.Remaining == 0);
    }

    private void RecordShelfReturn(int badgeId)
    {
        if (!pendingShelfReturns.Remove(badgeId, out var batch) || --batch.Remaining != 0)
            return;
        if (batch.Offset == batch.Shelf.Carton.BatchOffset)
            batch.Shelf.SetCleared(true);
        int generation = batch.Offset / batch.Shelf.Carton.Capacity + 1;
        shelfReceipts.Enqueue(($"{batch.Required:N0} badges returned · {batch.Shelf.DisplayName} · Batch {generation} cleared",
            batch.Shelf.ReceiptSeconds));
    }

    internal bool TryTakeShelfReceipt(out (string message, float seconds) receipt) => shelfReceipts.TryDequeue(out receipt);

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

    public int SkillRank(BadgeSkill skill)
    {
#if UNITY_EDITOR
        if (EditorSkillsMaxed)
            return MaxSkillRank(skill);
#endif
        return skillRanks.TryGetValue(skill, out int rank) ? rank : 0;
    }

#if UNITY_EDITOR
    internal bool EditorSkillsMaxed { get; private set; }
    internal void MaxSkillsForEditorPlaytest() => EditorSkillsMaxed = true;
#endif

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
                total += carton.Unrevealed + carton.ReserveCount;
            return total;
        }
    }

    private void Awake()
    {
        exitClosedPosition = exitDoor.position;
        museumClosedPosition = museumDoor.position;
        exitHalfWidth = exitDoor.GetComponent<Collider>().bounds.extents.x;
        Roster = BadgeRoster.Load();
        returned = new BitArray(Roster.Count + 1);
        roomVisibility = FindFirstObjectByType<PrototypeRoomVisibility>();
        for (int i = 0; i < 16; i++)
            RecycleBadge(Instantiate(badgePrefab));
        foreach (var container in FindObjectsByType<PrototypeContainer>(FindObjectsSortMode.None))
            containers.Add(container.ContainerId, container);
        if (replacePilesWithShelves)
            BuildSupplyShelves();
        else
        {
            foreach (var shelf in FindObjectsByType<BadgeSupplyShelf>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                shelf.transform.parent.gameObject.SetActive(false);
            foreach (var legacy in FindObjectsByType<PrototypePile>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                legacy.gameObject.SetActive(true);
        }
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
            carton.Initialize(this, CartonCardsAt(carton.SourceId), viewer);
        }
        if (museum != null)
            museum.Initialize(this);
#if UNITY_EDITOR
        var player = FindFirstObjectByType<PrototypePlayer>();
        if (player != null)
        {
            foreach (int id in relocatedSpecialBadges)
            {
                float side = id == PlayerBadgeId ? -.5f : .5f;
                Vector3 point = player.transform.position + player.transform.forward * testBadgeDistance +
                    player.transform.right * (side * testBadgeSpacing);
                if (Physics.Raycast(point + Vector3.up * .25f, Vector3.down, out var floor, 3f))
                    point.y = floor.point.y;
                TrackLooseBadge(SpawnBadge(id, null, point + Vector3.up * .012f));
            }
        }
#endif
        RebuildShelfBatches();
        if (cartons.Count > 0)
            feeder = CartonAutoFeeder.Create(this, feederPosition, feederDockOffset, feederDockReach, feederScanInterval);
    }

    private void BuildSupplyShelves()
    {
        var baked = FindObjectsByType<BadgeSupplyShelf>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (baked.Length > 0)
        {
            var tierCounts = new Dictionary<int, int>();
            foreach (var slot in baked)
            {
                tierCounts.TryGetValue(slot.RosterSource, out int count);
                tierCounts[slot.RosterSource] = Mathf.Max(count, slot.TierIndex + 1);
            }
            foreach (var slot in baked)
            {
                var ids = Roster.CardsAt(slot.RosterSource);
                int count = Mathf.Min(tierCounts[slot.RosterSource], ids.Count);
                bool occupied = slot.TierIndex < count;
                slot.Carton.gameObject.SetActive(occupied);
                if (occupied)
                    RegisterSupplySlot(slot.Carton.SourceId, slot.RosterSource, ids, slot.TierIndex, count);
            }
            return;
        }
        var sizes = new PackedBadgeCarton[4];
        foreach (var carton in FindObjectsByType<PackedBadgeCarton>(FindObjectsSortMode.None))
        {
            int index = carton.SourceId switch
            {
                OfficeLayout.SmallCartonId => 0, OfficeLayout.MediumCartonId => 1,
                OfficeLayout.SpawnCartonId => 2, OfficeLayout.DeepCartonId => 3,
                _ => -1
            };
            if (index >= 0)
                sizes[index] = carton;
        }
        if (sizes[2] == null)
            return;
        Material shelfMaterial = GameObject.Find("Top shelf")?.GetComponent<Renderer>()?.sharedMaterial;
        foreach (var pile in FindObjectsByType<PrototypePile>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var ids = Roster.CardsAt(pile.PileId);
            if (ids.Count == 0)
            {
                pile.gameObject.SetActive(false);
                continue;
            }
            var templates = new PackedBadgeCarton[Mathf.Min(3, ids.Count)];
            for (int tier = 0; tier < templates.Length; tier++)
                templates[tier] = sizes[(pile.PileId + tier) % sizes.Length] ?? sizes[2];
            string label = pile.PileId switch
            {
                BadgeRoster.PlayerPileId => "Current employee issue",
                BadgeRoster.CeoPileId => "Executive credentials",
                _ => $"Badge supply {pile.PileId}"
            };
            BadgeSupplyShelf.Replace(pile, templates, shelfMaterial, supplyShelfHeight, supplyShelfTierSpacing, label,
                (source, tier) => RegisterSupplySlot(source, pile.PileId, ids, tier, templates.Length));
        }
    }

    private void RegisterSupplySlot(int source, int rosterSource, IReadOnlyList<int> ids, int tier, int count)
    {
        int start = (ids.Count * tier + count - 1) / count;
        int end = (ids.Count * (tier + 1) + count - 1) / count;
        IReadOnlyList<int> stock = new SupplySlice(ids, start, end - start);
#if UNITY_EDITOR
        if (specialBadgesAtSpawn && (rosterSource == BadgeRoster.PlayerPileId ||
            rosterSource == BadgeRoster.CeoPileId))
        {
            var filtered = new List<int>(stock.Count);
            foreach (int id in stock)
            {
                if (id == PlayerBadgeId || id == BadgeRoster.CeoId)
                    relocatedSpecialBadges.Add(id);
                else
                    filtered.Add(id);
            }
            stock = filtered;
        }
#endif
        supplyStock.Add(source, stock);
    }

    private IReadOnlyList<int> CartonCardsAt(int source) =>
        supplyStock.TryGetValue(source, out var stock) ? stock : Roster.CardsAt(source);

    private sealed class SupplySlice : IReadOnlyList<int>
    {
        private readonly IReadOnlyList<int> ids;
        private readonly int start;
        public int Count { get; }
        public int this[int index] => (uint)index < (uint)Count ? ids[start + index] :
            throw new System.ArgumentOutOfRangeException(nameof(index));

        public SupplySlice(IReadOnlyList<int> ids, int start, int count)
        {
            this.ids = ids;
            this.start = start;
            Count = count;
        }

        public IEnumerator<int> GetEnumerator()
        {
            for (int i = 0; i < Count; i++)
                yield return ids[start + i];
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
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

    internal bool IsAtFeeder(PackedBadgeCarton carton) => feeder != null && feeder.IsDocked(carton);

    public void ApplyRoster()
    {
        foreach (PrototypeBadge badge in startingBadges)
        {
            BadgeIdentity identity = Roster.Get(badge.Identity.badgeId);
            identity.containerId = badge.Identity.containerId;
            badge.Configure(identity);
        }
        foreach (var pair in liveBadges)
            if (pair.Key > 0)
                pair.Value.Configure(Roster.Get(pair.Key));
    }

    public void TakeFromSource(PrototypeBadge badge)
    {
        looseBadges.Remove(badge.Identity.badgeId);
        if (badge.GetComponentInParent<PackedBadgeCarton>() is { } owningCarton)
            owningCarton.Take(badge);
        else if (containers.TryGetValue(badge.Identity.containerId, out var container))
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
        if (card.TryGetComponent(out MeshRenderer body) && badgePrefab.TryGetComponent(out MeshRenderer prefabBody))
        {
            Material original = prefabBody.sharedMaterial;
            body.sharedMaterial = parent != null && parent.TryGetComponent<PackedBadgeCarton>(out _)
                ? CartonBadgeMaterial(original) : original;
        }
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
        liveBadges[id] = card;
        if (identity.kind == BadgeKind.Player && BrassUnlocked)
            card.AddBrassFrame();
        return card;
    }

    private Material CartonBadgeMaterial(Material original)
    {
        if (cartonBadgeBodyMaterial != null)
            return cartonBadgeBodyMaterial;
        if (generatedCartonBadgeBodyMaterial != null)
            return generatedCartonBadgeBodyMaterial;
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null || original == null)
            return original;
        generatedCartonBadgeBodyMaterial = new Material(shader)
        {
            name = "Carton badge body",
            mainTexture = original.mainTexture,
            color = original.color
        };
        return generatedCartonBadgeBodyMaterial;
    }

    private void OnDestroy()
    {
        if (generatedCartonBadgeBodyMaterial != null)
            Destroy(generatedCartonBadgeBodyMaterial);
    }

    public void RecycleBadge(PrototypeBadge card)
    {
        int id = card.Identity.badgeId;
        if (liveBadges.TryGetValue(id, out var current) && current == card)
            liveBadges.Remove(id);
        card.gameObject.SetActive(false);
        card.ResetForPool();
        card.transform.SetParent(transform, false);
        if (spareCards.Count < 32)
            spareCards.Push(card);
        else
            Destroy(card.gameObject);
    }

    public string SwipeCeo(PrototypeBadge heldBadge, System.Action<Vector3> releaseSound)
    {
        if (MuseumOpen)
            return "The Office Museum is open.";
        if (heldBadge == null || heldBadge.Identity.badgeId != BadgeRoster.CeoId)
            return executiveDeniedMessage;
        MuseumOpen = true;
        StartCoroutine(OpenAccessDoor(museumDoor, museumClosedPosition, MuseumTravel, executiveOpeningSeconds, releaseSound));
        return executiveAcceptedMessage;
    }

    public string MatchMuseumDesk(int desk, PrototypeBadge heldBadge, out bool matched)
    {
        bool solved = museum.Solved;
        string result = museum.TryMatch(desk, heldBadge);
        matched = !solved && museum.Solved;
        if (matched)
        {
            looseBadges.Remove(PrototypeMuseum.FirstBadgeId);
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
        RecordShelfReturn(id);
        return true;
    }

    public string Swipe(PrototypeBadge heldBadge, System.Action<Vector3> releaseSound)
    {
        if (Escaped)
            return "The exit is already open.";
        if (heldBadge == null || heldBadge.Identity.badgeId != PlayerBadgeId)
            return exitDeniedMessage;
        Escaped = true;
        StartCoroutine(OpenAccessDoor(exitDoor, exitClosedPosition, ExitTravel, exitOpeningSeconds, releaseSound));
        return exitAcceptedMessage;
    }

    public void CheckExitCrossing(Vector3 playerPosition)
    {
        if (!Escaped || ShiftComplete)
            return;
        Vector3 relativePosition = playerPosition - exitClosedPosition;
        if (relativePosition.z >= exitCrossingDepth && Mathf.Abs(relativePosition.x) <= exitHalfWidth)
            ShiftComplete = true;
    }

    private IEnumerator OpenAccessDoor(Transform door, Vector3 closedPosition, Vector3 travel,
        float duration, System.Action<Vector3> releaseSound)
    {
        yield return new WaitForSeconds(doorReleaseDelay);
        releaseSound?.Invoke(closedPosition);
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            door.position = closedPosition + travel * Mathf.SmoothStep(0f, 1f, elapsed / duration);
            yield return null;
        }
        door.position = closedPosition + travel;
    }

}
