using System.Collections.Generic;
using CrachaTidy;
using UnityEngine;

public sealed class PrototypeArchive : MonoBehaviour
{
    public const int BadgeCount = 500;
    public const int PlayerBadgeId = 24;
    public const int TrayCapacity = 12;
    private const int BatchSize = 12;

    [SerializeField] private PrototypeBadge badgePrefab;
    [SerializeField] private Transform drawer;
    [SerializeField] private Transform exitDoor;
    [SerializeField] private GameObject drawerTray;
    [SerializeField] private PrototypeBadge[] startingBadges;

    private readonly List<PrototypeBadge> visible = new();
    private readonly List<BadgeIdentity> tray = new();
    private readonly HashSet<int> returned = new();
    private int nextId = 1;
    private bool open;
    private Vector3 drawerClosedPosition;

    public bool HasPlayerBadge { get; private set; }
    public bool Escaped { get; private set; }
    public int Credits => returned.Count;
    public int TrayCount => tray.Count;
    public int Unrevealed => BadgeCount - nextId + 1 - (nextId <= PlayerBadgeId ? 1 : 0);

    private void Awake()
    {
        drawerClosedPosition = drawer.localPosition;
        if (startingBadges == null || startingBadges.Length == 0)
            return;
        foreach (PrototypeBadge badge in startingBadges)
        {
            badge.Configure(badge.Identity);
            if (badge.Identity.kind == BadgeKind.Employee)
                nextId = Mathf.Max(nextId, badge.Identity.badgeId + 1);
        }
    }

    public string ToggleDrawer()
    {
        open = !open;
        drawer.localPosition = drawerClosedPosition + (open ? Vector3.back * .43f : Vector3.zero);
        drawerTray.SetActive(open);
        if (!open)
        {
            foreach (var card in visible)
                card.gameObject.SetActive(false);
            return "Drawer closed";
        }

        foreach (var card in visible)
            card.gameObject.SetActive(true);
        RevealIfEmpty();
        return visible.Count > 0 ? "Drawer open — take a badge" : "Drawer empty";
    }

    public void RemoveFromDrawer(PrototypeBadge badge)
    {
        if (visible.Remove(badge))
            RevealIfEmpty();
    }

    private void RevealIfEmpty()
    {
        if (!open || visible.Count != 0)
            return;
        for (int slot = 0; slot < BatchSize && nextId <= BadgeCount; slot++)
        {
            var position = drawerClosedPosition + new Vector3(
                -.105f + slot % 3 * .105f, .142f, -.24f - slot / 3 * .09f);
            int id = nextId++;
            if (nextId == PlayerBadgeId)
                nextId++;
            visible.Add(SpawnBadge(id, drawer.parent, position, Quaternion.Euler(90, 0, 0), 1));
        }
    }

    private PrototypeBadge SpawnBadge(int id, Transform parent, Vector3 position, Quaternion rotation, int containerId)
    {
        var card = Instantiate(badgePrefab, parent);
        card.transform.SetLocalPositionAndRotation(position, rotation);
        card.Configure(IdentityFor(id, containerId));
        return card;
    }

    public static BadgeIdentity IdentityFor(int id, int containerId)
    {
        bool isPlayer = id == PlayerBadgeId;
        return new BadgeIdentity
        {
            badgeId = id,
            containerId = containerId,
            titleId = isPlayer ? 2 : 1,
            portraitId = 1,
            kind = isPlayer ? BadgeKind.Player : BadgeKind.Employee,
            fullName = isPlayer ? "Alex Costa (You)" : EmployeeName(id),
            jobTitle = isPlayer ? "Badge Records Assistant" : "Records Technician"
        };
    }

    public bool TryStow(PrototypeBadge badge, out string message)
    {
        BadgeIdentity identity = badge.Identity;
        if (identity.badgeId == PlayerBadgeId)
        {
            HasPlayerBadge = true;
            message = "Your badge is safe in your pocket";
            return true;
        }
        if (identity.kind != BadgeKind.Employee || returned.Contains(identity.badgeId))
        {
            message = "This badge cannot go into the return tray";
            return false;
        }
        if (tray.Count == TrayCapacity)
        {
            message = "Tray full — visit the return desk";
            return false;
        }
        tray.Add(identity);
        message = $"Badge added to tray ({tray.Count}/{TrayCapacity})";
        return true;
    }

    public string Deposit(PrototypeBadge heldBadge, out bool consumedHeldBadge)
    {
        consumedHeldBadge = false;
        if (heldBadge != null)
        {
            if (heldBadge.Identity.badgeId == PlayerBadgeId)
                return "This is your badge. Take it to the exit reader.";
            if (!TryStow(heldBadge, out string message))
                return message;
            consumedHeldBadge = true;
        }

        int credited = 0;
        foreach (BadgeIdentity card in tray)
            if (returned.Add(card.badgeId))
                credited++;
        tray.Clear();
        return credited > 0 ? $"Receipt: {credited} badges returned. +{credited} Office Credits" : "Return tray is empty";
    }

    public string Swipe(PrototypeBadge heldBadge)
    {
        if (!HasPlayerBadge && (heldBadge == null || heldBadge.Identity.badgeId != PlayerBadgeId))
            return "Exit locked — find your badge and bring it here";
        if (!Escaped)
        {
            Escaped = true;
            exitDoor.Translate(Vector3.right * 1.45f, Space.World);
        }
        return "Shift complete! You can keep tidying or step outside";
    }

    private static string EmployeeName(int id)
    {
        string[] given = { "Rita", "Marta", "Nina", "Sara", "Clara", "Eva", "Lia", "Iris", "Joana", "Ines",
            "Andre", "Bruno", "Caio", "Davi", "Hugo", "Ivo", "Leo", "Nuno", "Otavio", "Rui" };
        string[] family = { "Azevedo", "Barros", "Campos", "Duarte", "Esteves", "Faria", "Gomes", "Henriques",
            "Lima", "Matos", "Nunes", "Pires", "Reis", "Santos", "Teixeira", "Vieira", "Alves", "Castro",
            "Freitas", "Lopes", "Machado", "Neves", "Ramos", "Soares", "Tavares" };
        int index = id - 1;
        return $"{given[index % given.Length]} {family[index / given.Length]}";
    }
}
