using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class PrototypeRoomVisibility : MonoBehaviour
{
    [Serializable]
    public struct Room
    {
        public string name;
        public Bounds bounds;
    }

    [Serializable]
    public struct Doorway
    {
        public int a;
        public int b;
        public Bounds opening;
        public bool museumLock;
    }

    [SerializeField] private Room[] rooms;
    [SerializeField] private Doorway[] doorways;

    private readonly List<PrototypeBadge> dynamicCards = new();
    private const int DetailBudget = 16;
    private const float DetailReach = 5f;
    private readonly PrototypeBadge[] detailedCards = new PrototypeBadge[DetailBudget];
    private readonly float[] detailDistance = new float[DetailBudget];
    private List<Renderer>[] roomRenderers;
    private PrototypeArchive archive;
    private PrototypePlayer player;
    private Camera view;
    private int lastVisible = -1;
    private int visible;
    private const float UpdateInterval = .05f;
    private float nextUpdate;

    public int VisibleRoomCount { get; private set; }
    public int RoomCount => rooms.Length;
    public int DetailedCardCount { get; private set; }

    private void Start()
    {
        view = Camera.main;
        archive = FindFirstObjectByType<PrototypeArchive>();
        player = FindFirstObjectByType<PrototypePlayer>();
        roomRenderers = new List<Renderer>[rooms.Length];
        for (int i = 0; i < rooms.Length; i++)
            roomRenderers[i] = new List<Renderer>();
        foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (renderer.GetComponentInParent<PrototypeBadge>() != null ||
                (view != null && renderer.transform.IsChildOf(view.transform)))
                continue;
            // Walls and floors stay resident so a visible doorway never looks out into an unloaded void.
            string name = renderer.gameObject.name;
            if (name.Contains("Wall", StringComparison.Ordinal) || name.Contains("Floor", StringComparison.Ordinal) ||
                name.Contains("Header", StringComparison.Ordinal) || name.Contains("Door", StringComparison.Ordinal))
                continue;
            Bounds bounds = renderer.bounds;
            int id = RoomAt(renderer.gameObject.activeInHierarchy ? bounds.center : renderer.transform.position);
            if (id >= 0)
                roomRenderers[id].Add(renderer);
        }

        foreach (var badge in FindObjectsByType<PrototypeBadge>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Register(badge);
        Refresh();
    }

    public void Register(PrototypeBadge badge)
    {
        if (badge != null && !dynamicCards.Contains(badge))
            dynamicCards.Add(badge);
    }

    public bool IsRoomVisible(int id) => id >= 0 && (visible & (1 << id)) != 0;

    private void LateUpdate()
    {
        if (Time.unscaledTime >= nextUpdate)
            Refresh();
    }

    private void Refresh()
    {
        if (view == null || roomRenderers == null)
            return;
        nextUpdate = Time.unscaledTime + UpdateInterval;
        int here = RoomAt(view.transform.position);
        visible = 0;
        if (here < 0)
        {
            // Crossing into the exterior landing should keep the interior in view.
            visible = rooms.Length == 0 ? 0 : 1;
        }
        else
        {
            Walk(here, 0, Rect.MinMaxRect(-.06f, -.06f, 1.06f, 1.06f));
            foreach (Doorway edge in doorways)
            {
                int neighbor = OtherRoom(edge, here);
                if (neighbor >= 0 && IsOpen(edge))
                    visible |= 1 << neighbor;
            }
        }

        if (lastVisible != visible)
        {
            VisibleRoomCount = 0;
            for (int i = 0; i < rooms.Length; i++)
            {
                bool shown = IsRoomVisible(i);
                if (shown)
                    VisibleRoomCount++;
                foreach (Renderer renderer in roomRenderers[i])
                    if (renderer != null)
                        renderer.forceRenderingOff = !shown;
            }
            lastVisible = visible;
        }

        Array.Clear(detailedCards, 0, detailedCards.Length);
        Array.Fill(detailDistance, float.PositiveInfinity);
        PrototypeBadge aimedBadge = player != null ? player.AimedBadge : null;
        int pinned = 0;
        for (int i = dynamicCards.Count - 1; i >= 0; i--)
        {
            PrototypeBadge badge = dynamicCards[i];
            if (badge == null)
            {
                dynamicCards.RemoveAt(i);
                continue;
            }
            if (!badge.gameObject.activeInHierarchy)
                continue;
            int id = RoomAt(badge.transform.position);
            bool carried = badge.transform.IsChildOf(view.transform);
            bool hidden = id >= 0 && !IsRoomVisible(id) && !carried;
            badge.SetRoomRendering(hidden);
            if (carried && badge.ForceDetail)
            {
                pinned++;
                continue;
            }
            if (carried || hidden)
                continue;
            float distance = -1f;
            if (badge != aimedBadge)
            {
                Vector3 delta = badge.transform.position - view.transform.position;
                distance = delta.sqrMagnitude;
                if (distance > DetailReach * DetailReach)
                    continue;
                Vector3 screen = view.WorldToViewportPoint(badge.transform.position);
                if (screen.z < view.nearClipPlane || screen.x < 0f || screen.x > 1f ||
                    screen.y < 0f || screen.y > 1f)
                    continue;
            }
            for (int rank = 0; rank < detailedCards.Length; rank++)
            {
                if (distance >= detailDistance[rank])
                    continue;
                for (int move = detailedCards.Length - 1; move > rank; move--)
                {
                    detailedCards[move] = detailedCards[move - 1];
                    detailDistance[move] = detailDistance[move - 1];
                }
                detailedCards[rank] = badge;
                detailDistance[rank] = distance;
                break;
            }
        }

        int available = Mathf.Max(0, detailedCards.Length - pinned);
        DetailedCardCount = pinned;
        foreach (PrototypeBadge badge in dynamicCards)
        {
            if (!badge.gameObject.activeInHierarchy)
                continue;
            bool detail = badge.ForceDetail;
            for (int i = 0; !detail && i < available; i++)
                detail = badge == detailedCards[i];
            if (detail && !badge.ForceDetail)
                DetailedCardCount++;
            badge.SetDetail(detail);
        }
    }

    private void Walk(int room, int visited, Rect aperture)
    {
        int bit = 1 << room;
        if ((visited & bit) != 0)
            return;
        visible |= bit;
        visited |= bit;
        foreach (Doorway edge in doorways)
        {
            int neighbor = OtherRoom(edge, room);
            if (neighbor < 0 || (visited & (1 << neighbor)) != 0 || !IsOpen(edge))
                continue;
            if (!ProjectedOpening(edge.opening, out Rect projected))
                continue;
            var clipped = Rect.MinMaxRect(Mathf.Max(aperture.xMin, projected.xMin), Mathf.Max(aperture.yMin, projected.yMin),
                Mathf.Min(aperture.xMax, projected.xMax), Mathf.Min(aperture.yMax, projected.yMax));
            if (clipped.width > 0f && clipped.height > 0f)
                Walk(neighbor, visited, clipped);
        }
    }

    private bool ProjectedOpening(Bounds opening, out Rect rect)
    {
        Vector3 min = opening.min, max = opening.max;
        float xMin = float.PositiveInfinity, yMin = float.PositiveInfinity;
        float xMax = float.NegativeInfinity, yMax = float.NegativeInfinity;
        int behind = 0;
        for (int i = 0; i < 8; i++)
        {
            Vector3 point = view.WorldToViewportPoint(new((i & 1) == 0 ? min.x : max.x,
                (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z));
            if (point.z <= view.nearClipPlane)
            {
                behind++;
                continue;
            }
            xMin = Mathf.Min(xMin, point.x); yMin = Mathf.Min(yMin, point.y);
            xMax = Mathf.Max(xMax, point.x); yMax = Mathf.Max(yMax, point.y);
        }
        if (behind == 8)
        {
            rect = default;
            return false;
        }
        rect = behind > 0 ? Rect.MinMaxRect(-2, -2, 3, 3)
            : Rect.MinMaxRect(xMin - .045f, yMin - .045f, xMax + .045f, yMax + .045f);
        return true;
    }

    private bool IsOpen(Doorway edge) => !edge.museumLock || archive != null && archive.MuseumOpen;
    private static int OtherRoom(Doorway edge, int room) => edge.a == room ? edge.b : edge.b == room ? edge.a : -1;

    private int RoomAt(Vector3 point)
    {
        for (int i = 0; i < rooms.Length; i++)
            if (rooms[i].bounds.Contains(point))
                return i;
        return -1;
    }
}
