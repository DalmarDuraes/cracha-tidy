using System.Collections.Generic;
using CrachaTidy;
using UnityEngine;

public sealed class PrototypePile : MonoBehaviour
{
    public const int LayerSize = 4;

    [SerializeField] private int pileId;
    [SerializeField] private string displayName;
    [SerializeField] private Transform mound;
    [SerializeField] private Transform spreadOrigin;
    [SerializeField] private MeshFilter boxStock;
    [SerializeField] private Mesh boxCardMesh;

    private readonly List<PrototypeBadge> exposed = new(LayerSize);
    private PrototypeArchive archive;
    private IReadOnlyList<int> contents;
    private Vector3 originalScale;
    private int cursor;
    private readonly PrototypeBadge[] boxSlots = new PrototypeBadge[6];
    private Mesh stockMesh;
    private Vector3[] sourceVertices;
    private Vector2[] sourceUv;
    private int[] sourceIndices;
    private readonly List<Vector3> stockVertices = new(600);
    private readonly List<Vector2> stockUv = new(600);
    private readonly List<int> stockIndices = new(2304);

    public int PileId => pileId;
    public int Unrevealed => contents == null ? 0 : contents.Count - cursor;
    public int Remaining => Unrevealed + exposed.Count;
    public bool IsOpenBox => boxStock != null;
    public int VisualSeed => pileId;
    internal int SlotCount => IsOpenBox ? boxSlots.Length : LayerSize;

    internal SavedPile Capture()
    {
        if (cursor == (IsOpenBox ? Mathf.Min(contents.Count, boxSlots.Length) : 0) && exposed.Count == cursor)
            return null;
        var saved = new SavedPile { sourceId = pileId, nextRosterIndex = cursor, exposedTops = new SavedPileTop[exposed.Count] };
        for (int i = 0; i < exposed.Count; i++)
        {
            var card = exposed[i];
            saved.exposedTops[i] = new SavedPileTop
            {
                slotIndex = IsOpenBox ? System.Array.IndexOf(boxSlots, card) : i,
                badgeId = card.Identity.badgeId,
                position = card.transform.position,
                rotation = card.transform.rotation
            };
        }
        return saved;
    }

    internal void Restore(SavedPile saved)
    {
        foreach (var badge in exposed)
            archive.RecycleBadge(badge);
        exposed.Clear();
        System.Array.Clear(boxSlots, 0, boxSlots.Length);
        cursor = saved.nextRosterIndex;
        foreach (var top in saved.exposedTops)
        {
            var badge = archive.SpawnBadge(top.badgeId, spreadOrigin, top.position);
            badge.transform.rotation = top.rotation;
            exposed.Add(badge);
            if (IsOpenBox)
                boxSlots[top.slotIndex] = badge;
        }
        if (IsOpenBox)
            RefreshBoxStock();
        else
            RefreshMound();
    }
    public Bounds VisualBounds => IsOpenBox ? new Bounds(spreadOrigin.position, new(.83f, .35f, .52f)) :
        new Bounds(mound.position, mound.lossyScale);

    public void Initialize(PrototypeArchive owner, IReadOnlyList<int> ids)
    {
        archive = owner;
        contents = ids;
        if (IsOpenBox)
        {
            stockMesh = new Mesh { name = $"Badge box stock {pileId}" };
            stockMesh.MarkDynamic();
            boxStock.sharedMesh = stockMesh;
            sourceVertices = boxCardMesh.vertices;
            sourceUv = boxCardMesh.uv;
            sourceIndices = boxCardMesh.triangles;
            for (int slot = 0; slot < boxSlots.Length; slot++)
                Promote(slot, false);
            RefreshBoxStock();
        }
        else
        {
            originalScale = mound.localScale;
            RefreshMound();
        }
    }

    public string SearchSurface()
    {
        if (archive == null)
            return "This pile is not ready.";
        if (IsOpenBox)
            return Remaining == 0 ? $"{displayName}: empty." : $"{displayName}: take a badge from the top layer.";
        if (exposed.Count > 0)
            return $"{displayName}: pick up or set aside the {exposed.Count} exposed badges.";
        if (Unrevealed == 0)
            return $"{displayName}: cleared.";

        for (int slot = 0; slot < LayerSize && cursor < contents.Count; slot++)
        {
            Vector3 center = spreadOrigin.position;
            Vector3 position = center + new Vector3((slot - 1.5f) * .091f, .008f, 0);
            var badge = archive.SpawnBadge(contents[cursor++], spreadOrigin, position);
            badge.transform.rotation = Quaternion.Euler(90f, (slot - 1.5f) * 11f, 0f);
            exposed.Add(badge);
        }
        RefreshMound();
        return $"{displayName}: surface peeled back. Inspect, carry, or set aside the exposed badges.";
    }

    public void Take(PrototypeBadge badge)
    {
        if (!exposed.Remove(badge))
            return;
        if (!IsOpenBox)
        {
            RefreshMound();
            return;
        }
        int slot = System.Array.IndexOf(boxSlots, badge);
        boxSlots[slot] = null;
        Promote(slot, true);
        RefreshBoxStock();
    }

    internal void AppendSweepTops(List<PrototypeBadge> badges)
    {
        foreach (var top in exposed)
            if (top != null)
                badges.Add(top.TopOfDropStack);
    }

    private void LateUpdate()
    {
        if (!IsOpenBox || contents == null)
            return;
        for (int slot = 0; slot < boxSlots.Length; slot++)
            if (boxSlots[slot] is { } card)
                card.transform.position = Vector3.MoveTowards(card.transform.position, SlotPosition(slot),
                    Time.deltaTime * .10f);
    }

    private void Promote(int slot, bool fromStock)
    {
        if (Unrevealed == 0)
            return;
        Vector3 position = SlotPosition(slot) + (fromStock ? Vector3.down * .008f : Vector3.zero);
        var card = archive.SpawnBadge(contents[cursor++], spreadOrigin, position);
        card.transform.rotation = SlotRotation(slot);
        boxSlots[slot] = card;
        exposed.Add(card);
    }

    private Vector3 SlotPosition(int slot)
    {
        float depth = contents.Count == 0 ? 0f : Mathf.Clamp01((float)Remaining / contents.Count);
        return spreadOrigin.position + new Vector3((slot % 3 - 1) * .179f,
            -.101f * (1f - depth), (slot / 3 - .5f) * .148f);
    }

    private Quaternion SlotRotation(int slot) => Quaternion.Euler(90f, (((pileId * 11 + slot * 29) % 45) - 22), 0);

    private void RefreshBoxStock()
    {
        stockMesh.Clear();
        stockVertices.Clear();
        stockUv.Clear();
        stockIndices.Clear();
        int count = Mathf.Min(Unrevealed, boxSlots.Length * 3);
        for (int i = 0; i < count; i++)
        {
            int slot = i % boxSlots.Length;
            int layer = i / boxSlots.Length;
            Vector3 center = SlotPosition(slot) + new Vector3(layer * .014f, -.008f - layer * .006f, layer * -.009f);
            Quaternion rotation = SlotRotation(slot);
            int first = stockVertices.Count;
            foreach (Vector3 vertex in sourceVertices)
                stockVertices.Add(boxStock.transform.InverseTransformPoint(center + rotation * vertex));
            stockUv.AddRange(sourceUv);
            foreach (int index in sourceIndices)
                stockIndices.Add(first + index);
        }
        if (count == 0)
            return;
        stockMesh.SetVertices(stockVertices);
        stockMesh.SetUVs(0, stockUv);
        stockMesh.SetTriangles(stockIndices, 0);
        stockMesh.RecalculateNormals();
        stockMesh.RecalculateBounds();
    }

    private void OnDestroy()
    {
        if (stockMesh != null)
            Destroy(stockMesh);
    }

    private void RefreshMound()
    {
        float fraction = contents.Count == 0 ? 0f : (float)Unrevealed / contents.Count;
        float footprint = Mathf.Lerp(.5f, 1f, Mathf.Sqrt(fraction));
        mound.localScale = new(originalScale.x * footprint,
            originalScale.y * Mathf.Lerp(.05f, 1f, fraction),
            originalScale.z * footprint);
        // Keep the last flat patch available so players can inspect the exposed cards or see the cleared state.
    }
}
