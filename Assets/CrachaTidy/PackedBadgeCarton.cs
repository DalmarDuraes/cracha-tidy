using System.Collections.Generic;
using CrachaTidy;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class PackedBadgeCarton : MonoBehaviour
{
    public const float BadgeWidth = .054f;
    public const float BadgeLength = .086f;

    [SerializeField, Range(1, 8)] private int rows = 4;
    [SerializeField, Range(1, 8)] private int columns = 4;
    [SerializeField, Range(1, 128)] private int layers = 32;
    [SerializeField, Tooltip("Center-to-center stack spacing in meters, across X and Z.")]
    private Vector2 stackPitch = new(.070f, .104f);
    [SerializeField, Min(.0026f), Tooltip("Vertical space per card, in meters.")]
    private float layerPitch = .0026f;
    [SerializeField, Min(0f), Tooltip("Maximum offset of a top card along either horizontal axis, in meters.")]
    private float topOffset = .002f;
    [SerializeField, Min(.002f), Tooltip("Cardboard thickness in meters.")]
    private float cardboardThickness = .005f;
    [SerializeField, Min(.01f), Tooltip("Distance from the top cards to the rim, in meters.")]
    private float rimClearance = .028f;
    [SerializeField, Min(0f), Tooltip("Seconds for a newly exposed badge to settle. Used by the reveal pass.")]
    private float revealDuration = .10f;
    [SerializeField, Tooltip("Stable roster source ID. Keep unique across placed cartons.")]
    private int sourceId = CrachaTidy.OfficeLayout.SpawnCartonId;
    [SerializeField, Min(3f), Tooltip("Distance in meters at which the carton switches to pooled top badges.")]
    private float interactionDistance = 4f;
    [SerializeField] private Transform startingShelfSlot;
    [SerializeField] private bool startsClosed;
    [SerializeField, Min(0f)] private float flapOpenDuration = .35f;
    [SerializeField, Range(120f, 180f)] private float flapOpenAngle = 150f;

    private PrototypeArchive archive;
    private Transform viewer;
    private IReadOnlyList<int> contents;
    private PrototypeBadge[] tops;
    private int[] taken;
    private float[] settleUntil;
    private Mesh stock;
    private readonly List<Vector3> vertices = new();
    private readonly List<Vector2> uv = new();
    private readonly List<int> triangles = new();
    private bool nearby;
    private BoxCollider[] shellColliders;
    private Renderer[] shellRenderers;
    private Transform leftFlap;
    private Transform rightFlap;
    private GameObject closedShell;
    private GameObject openShell;
    private GameObject openColliders;
    private MeshFilter stockFilter;
    private GameObject stockObject;
    private PrototypeRoomVisibility visibility;
    private bool opening;
    private float openingTime;

    public int Rows => rows;
    public int Columns => columns;
    public int Layers => layers;
    public int Capacity => rows * columns * layers;
    public int SourceId => sourceId;
    public float LayerPitch => layerPitch;
    public float TopOffset => topOffset;
    public float CardboardThickness => cardboardThickness;
    public float RimClearance => rimClearance;
    public float RevealDuration => revealDuration;
    public float StockHeight => layers * layerPitch;
    public float ShellHeight => cardboardThickness + StockHeight + rimClearance;
    public Vector2 ShellSize => InteriorSize + Vector2.one * (2f * cardboardThickness);
    public bool IsOpen { get; private set; }
    public bool IsCarried { get; private set; }
    public bool IsShelved { get; private set; }
    public bool IsOpening => opening;
    public bool CanLift => archive != null && !IsOpen && !opening && !IsCarried;
    public bool CanOpen => !IsShelved && CanLift;
    public int Unrevealed { get; private set; }
    public Vector2 InteriorSize => new(columns * stackPitch.x, rows * stackPitch.y);

    public Vector3 StackCenter(int row, int column) =>
        new((column + .5f) * stackPitch.x - InteriorSize.x * .5f, cardboardThickness,
            (row + .5f) * stackPitch.y - InteriorSize.y * .5f);

    // The roster slice is row-major, with each stack listed from top to bottom.
    public int SlotIndex(int row, int column, int depth) => (row * columns + column) * layers + depth;

    public Vector3 SlotLocalPosition(int row, int column, int depth)
    {
        int layer = layers - 1 - depth;
        return StackCenter(row, column) + new Vector3(
            ((row + column + depth * 2) % 3 - 1) * topOffset, (layer + .5f) * layerPitch,
            ((row * 2 + column + depth) % 3 - 1) * topOffset);
    }

    public static Quaternion SlotLocalRotation => Quaternion.Euler(90, 0, 0);

    public void Initialize(PrototypeArchive owner, IReadOnlyList<int> ids, Transform cameraTransform)
    {
        stockFilter = transform.Find("Baked carton geometry/Packed badge stock")?.GetComponent<MeshFilter>();
        if (stockFilter == null || (ids.Count != 0 && ids.Count != Capacity))
        {
            Debug.LogError($"Carton {sourceId} requires a baked mesh and {Capacity} roster slots. Found {ids.Count} slots.", this);
            return;
        }
        archive = owner;
        viewer = cameraTransform;
        contents = ids;
        Unrevealed = ids.Count;
        visibility = FindFirstObjectByType<PrototypeRoomVisibility>();
        Transform geometry = stockFilter.transform.parent;
        shellColliders = geometry.GetComponentsInChildren<BoxCollider>(true);
        shellRenderers = geometry.GetComponentsInChildren<Renderer>(true);
        leftFlap = geometry.Find("Left lid hinge");
        rightFlap = geometry.Find("Right lid hinge");
        closedShell = geometry.Find("Closed cardboard shell")?.gameObject;
        openShell = geometry.Find("Cardboard shell")?.gameObject;
        openColliders = geometry.Find("Open carton colliders")?.gameObject;
        stockObject = stockFilter.gameObject;
        IsOpen = !startsClosed;
        IsShelved = startsClosed && startingShelfSlot != null;
        if (IsShelved)
            transform.SetPositionAndRotation(startingShelfSlot.position, startingShelfSlot.rotation);
        SetFlapPose(IsOpen ? 1f : 0f);
        SetShellVisuals(IsOpen);
        if (IsOpen)
            ActivateStock();
    }

    private void ActivateStock()
    {
        tops = new PrototypeBadge[rows * columns];
        taken = new int[tops.Length];
        settleUntil = new float[tops.Length];
        stock = new Mesh { name = $"Carton {sourceId} stock", indexFormat = IndexFormat.UInt16 };
        stock.MarkDynamic();
        stockFilter.sharedMesh = stock;
        stockObject.SetActive(true);
        UpdateProximity();
        if (!nearby)
            RefreshStock();
    }

    public void Lift(Transform anchor, Vector3 offset)
    {
        IsShelved = false;
        IsCarried = true;
        SetShellCollision(false);
        transform.SetParent(anchor, true);
        transform.SetLocalPositionAndRotation(offset, Quaternion.identity);
        UpdateShellVisibility();
    }

    public void Place(Vector3 position, Quaternion rotation)
    {
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(position, rotation);
        IsCarried = false;
        SetShellCollision(true);
        UpdateShellVisibility();
    }

    public bool TryOpen()
    {
        if (!CanOpen)
            return false;
        Vector2 size = ShellSize;
        Vector3 extent = new(size.x * .5f + InteriorSize.x * .5f, InteriorSize.x * .5f + cardboardThickness,
            size.y * .5f);
        Vector3 center = transform.TransformPoint(Vector3.up * (ShellHeight + extent.y));
        foreach (Collider obstacle in Physics.OverlapBox(center, extent, transform.rotation,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (!obstacle.transform.IsChildOf(transform))
                return false;
        opening = true;
        openingTime = 0f;
        SetShellVisuals(true);
        if (flapOpenDuration == 0f)
            FinishOpening();
        return true;
    }

    private void FinishOpening()
    {
        opening = false;
        IsOpen = true;
        SetFlapPose(1f);
        ActivateStock();
        UpdateShellVisibility();
    }

    private void SetShellVisuals(bool showOpenShell)
    {
        if (closedShell != null)
            closedShell.SetActive(!showOpenShell);
        if (openShell != null)
            openShell.SetActive(showOpenShell || closedShell == null);
        if (openColliders != null)
            openColliders.SetActive(showOpenShell || closedShell == null);
        if (leftFlap != null)
            leftFlap.gameObject.SetActive(showOpenShell || closedShell == null);
        if (rightFlap != null)
            rightFlap.gameObject.SetActive(showOpenShell || closedShell == null);
        stockObject.SetActive(false);
    }

    private void SetFlapPose(float fraction)
    {
        if (leftFlap != null)
            leftFlap.localRotation = Quaternion.Euler(0f, 0f, flapOpenAngle * fraction);
        if (rightFlap != null)
            rightFlap.localRotation = Quaternion.Euler(0f, 0f, -flapOpenAngle * fraction);
    }

    private void SetShellCollision(bool active)
    {
        foreach (BoxCollider panel in shellColliders)
            panel.enabled = active;
    }

    private void UpdateShellVisibility()
    {
        bool hidden = !IsCarried && visibility != null && !visibility.IsPositionVisible(transform.position + Vector3.up * .05f);
        foreach (Renderer renderer in shellRenderers)
            renderer.forceRenderingOff = hidden;
    }

    public void Take(PrototypeBadge badge)
    {
        if (tops == null)
            return;
        int stack = System.Array.IndexOf(tops, badge);
        if (stack < 0)
            return;
        AdvanceStack(stack);
    }

    internal void AppendSweepTops(List<PrototypeBadge> badges)
    {
        if (!IsOpen || tops == null)
            return;
        foreach (var top in tops)
            if (top != null)
                badges.Add(top.TopOfDropStack);
    }

    internal bool TryFeedNext()
    {
        if (!IsOpen || tops == null || Unrevealed == 0)
            return false;
        for (int stack = 0; stack < tops.Length; stack++)
        {
            var top = tops[stack];
            if (taken[stack] == layers || (top != null && top.TopOfDropStack != top))
                continue;
            int slot = SlotIndex(stack / columns, stack % columns, taken[stack]);
            BadgeIdentity identity = archive.Roster.Get(contents[slot]);
            if (!archive.ReturnEmployeeBadge(identity))
                continue;
            if (top != null)
                archive.RecycleBadge(top);
            AdvanceStack(stack);
            return true;
        }
        return false;
    }

    private void AdvanceStack(int stack)
    {
        tops[stack] = null;
        taken[stack]++;
        Unrevealed--;
        if (nearby)
            Reveal(stack, true);
        RefreshStock();
    }

    private void LateUpdate()
    {
        if (archive == null)
            return;
        UpdateShellVisibility();
        if (opening)
        {
            openingTime += Time.deltaTime;
            if (openingTime >= flapOpenDuration)
                FinishOpening();
            else
                SetFlapPose(Mathf.SmoothStep(0f, 1f, openingTime / flapOpenDuration));
        }
        if (!IsOpen)
            return;
        UpdateProximity();
        if (!nearby)
            return;
        for (int stack = 0; stack < tops.Length; stack++)
        {
            if (settleUntil[stack] == 0f || tops[stack] == null)
                continue;
            float remain = revealDuration > 0f ? Mathf.Clamp01((settleUntil[stack] - Time.time) / revealDuration) : 0f;
            tops[stack].transform.localPosition = TopPosition(stack) + Vector3.up * (layerPitch * .4f * remain * remain);
            if (remain == 0f)
                settleUntil[stack] = 0f;
        }
    }

    private void UpdateProximity()
    {
        if (viewer == null)
            return;
        // Keep the real tops inside pickup reach, with hysteresis at the swap boundary.
        float threshold = Mathf.Max(interactionDistance,
            PrototypePlayer.BadgeReach + new Vector3(InteriorSize.x, StockHeight, InteriorSize.y).magnitude * .5f);
        float radius = nearby ? threshold + .5f : threshold;
        bool close = (viewer.position - transform.position).sqrMagnitude <= radius * radius;
        if (nearby == close)
            return;
        nearby = close;
        for (int stack = 0; stack < tops.Length; stack++)
        {
            if (nearby)
            {
                if (tops[stack] == null)
                    Reveal(stack, false);
            }
            else if (tops[stack] is { } badge && badge.TopOfDropStack == badge)
            {
                tops[stack] = null;
                archive.RecycleBadge(badge);
            }
        }
        RefreshStock();
    }

    private Vector3 TopPosition(int stack) => SlotLocalPosition(stack / columns, stack % columns, taken[stack]);

    private void Reveal(int stack, bool settle)
    {
        if (contents.Count == 0 || taken[stack] == layers)
            return;
        int slot = SlotIndex(stack / columns, stack % columns, taken[stack]);
        Vector3 position = TopPosition(stack);
        bool animate = settle && revealDuration > 0f;
        settleUntil[stack] = animate ? Time.time + revealDuration : 0f;
        if (animate)
            position.y += layerPitch * .4f;
        PrototypeBadge badge = archive.SpawnBadge(contents[slot], transform, transform.TransformPoint(position));
        badge.transform.localRotation = SlotLocalRotation;
        tops[stack] = badge;
    }

    private void RefreshStock()
    {
        vertices.Clear();
        uv.Clear();
        triangles.Clear();
        if (contents.Count > 0)
        {
            for (int stack = 0; stack < tops.Length; stack++)
            {
                bool realTop = tops[stack] != null;
                int layersToDraw = layers - taken[stack] - (realTop ? 1 : 0);
                if (layersToDraw <= 0)
                    continue;
                Vector3 center = realTop ? StackCenter(stack / columns, stack % columns) : TopPosition(stack);
                float x0 = center.x - BadgeWidth * .5f, x1 = center.x + BadgeWidth * .5f;
                float z0 = center.z - BadgeLength * .5f, z1 = center.z + BadgeLength * .5f;
                float bottom = cardboardThickness, top = bottom + layersToDraw * layerPitch;
                Vector3 a = new(x0, bottom, z0), b = new(x1, bottom, z0);
                Vector3 c = new(x1, bottom, z1), d = new(x0, bottom, z1);
                Vector3 e = new(x0, top, z0), f = new(x1, top, z0);
                Vector3 g = new(x1, top, z1), h = new(x0, top, z1);
                AddQuad(a, e, f, b, .035f, .23f);
                AddQuad(b, f, g, c, .035f, .23f);
                AddQuad(c, g, h, d, .035f, .23f);
                AddQuad(d, h, e, a, .035f, .23f);
                AddQuad(e, h, g, f, realTop ? .035f : .55f, realTop ? .23f : .97f);
            }
        }
        stock.Clear();
        stock.SetVertices(vertices);
        stock.SetUVs(0, uv);
        stock.SetTriangles(triangles, 0);
        stock.RecalculateNormals();
        stock.RecalculateBounds();
    }

    private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float v0, float v1)
    {
        int i = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
        uv.Add(new(.02f, v0)); uv.Add(new(.02f, v1)); uv.Add(new(.98f, v1)); uv.Add(new(.98f, v0));
        triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
        triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
    }

    private void OnDestroy()
    {
        if (stock != null)
            Destroy(stock);
    }

    private void OnValidate()
    {
        stackPitch.x = Mathf.Max(stackPitch.x, BadgeWidth + 2f * topOffset + .002f);
        stackPitch.y = Mathf.Max(stackPitch.y, BadgeLength + 2f * topOffset + .002f);
    }
}
