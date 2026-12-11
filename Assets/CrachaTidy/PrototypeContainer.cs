using System;
using System.Collections.Generic;
using CrachaTidy;
using UnityEngine;
using TMPro;

internal enum ContainerCue { Empty, DrawerSlide, DrawerLatch, CartonSnap }

[Serializable]
public sealed class ContainerSearchFeedback
{
    [SerializeField] private AudioClip emptyClip;
    [SerializeField] private AudioClip slideClip;
    [SerializeField] private AudioClip closeClip;
    [SerializeField, Range(0f, 1f)] private float volume = .65f;
    [SerializeField] private string checkedText = "CHECKED";
    [SerializeField] private Color checkedColor = new Color32(163, 217, 255, 255);
    [SerializeField, Min(.1f)] private float markerFontSize = .75f;
    [NonSerialized] private TextMeshPro checkedMarker;

    internal void PlayEmpty(PrototypeArchive archive, Vector3 position) =>
        archive.PlayContainerCue(emptyClip, position, volume, ContainerCue.Empty);
    internal void PlaySlide(PrototypeArchive archive, Vector3 position) =>
        archive.PlayContainerCue(slideClip, position, volume, ContainerCue.DrawerSlide);
    internal void PlayClose(PrototypeArchive archive, Vector3 position, bool carton = false) =>
        archive.PlayContainerCue(closeClip, position, volume, carton ? ContainerCue.CartonSnap : ContainerCue.DrawerLatch);

    internal void SetChecked(bool active, Transform parent, Vector3 position)
    {
        if (active && checkedMarker == null)
            checkedMarker = MakeLabel(parent, position, parent.rotation, checkedText, checkedColor, markerFontSize);
        if (checkedMarker != null)
            checkedMarker.gameObject.SetActive(active);
    }

    internal static void SetNote(ref TextMeshPro note, Transform parent, Vector3 position, string text,
        bool visible, float fontSize, float width, Quaternion rotation)
    {
        visible &= !string.IsNullOrWhiteSpace(text);
        if (visible && note == null)
        {
            note = MakeLabel(parent, position, rotation, text, new Color32(27, 47, 50, 255), fontSize);
            note.rectTransform.sizeDelta = new(width, .12f);
        }
        if (note != null)
            note.gameObject.SetActive(visible);
    }

    private static TextMeshPro MakeLabel(Transform parent, Vector3 position, Quaternion rotation,
        string text, Color color, float fontSize)
    {
        var label = new GameObject("Container label").AddComponent<TextMeshPro>();
        label.transform.SetPositionAndRotation(position, rotation);
        label.transform.SetParent(parent, true);
        label.rectTransform.sizeDelta = new(.35f, .035f);
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.fontSize = fontSize;
        label.richText = false;
        label.text = text;
        var renderer = label.GetComponent<Renderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return label;
    }
}

public sealed class PrototypeContainer : MonoBehaviour
{
    public const int MaxStack = 12;
    public const float CardThickness = .0026f;

    [SerializeField] private int containerId;
    [SerializeField] private string displayName;
    [SerializeField] private Transform drawerFront;
    [SerializeField] private Transform revealTray;
    [SerializeField] private Transform stackVisual;
    [SerializeField] private DrawerStackArt stackArt;
    [SerializeField, Range(1, 3)] private int rows = 2;
    [SerializeField, Range(1, 4)] private int columns = 3;
    [SerializeField, Tooltip("Stack spacing in meters along the width and depth of the tray.")]
    private Vector2 stackPitch = new(.075f, .108f);
    [Header("Search feedback")]
    [SerializeField] private ContainerSearchFeedback searchFeedback = new();
    [SerializeField, TextArea] private string bottomNote;
    [SerializeField] private bool showBottomNotes = true;
    [SerializeField, Min(.1f)] private float noteFontSize = .55f;
    [SerializeField, Tooltip("Note offset from the liner center in world axis meters.")]
    private Vector3 noteOffset;
    [SerializeField] private Material emptyLinerMaterial;
    [SerializeField, Min(0f), Tooltip("Seconds for the drawer front to slide shut.")]
    private float closeSeconds = .23f;

    private PrototypeArchive archive;
    private DrawerSlot[] slots;
    private bool open;
    private Vector3 closedPosition;
    private Coroutine closing;
    private Renderer liner;
    private Material stockedLinerMaterial;
    private TMPro.TextMeshPro note;
    private bool isChecked;
    private string NoteText => !string.IsNullOrWhiteSpace(bottomNote) ? bottomNote :
        containerId == 1 ? "Supply note: the label maker is also missing its label." : null;

    private sealed class DrawerSlot
    {
        public readonly List<int> Cards = new();
        public PrototypeBadge Top;
        public Transform Visual;
        public MeshFilter Mesh;
    }

    public int ContainerId => containerId;
    public bool IsOpen => open;
    internal int StackCount => rows * columns;
    internal string SaveLayout => FormattableString.Invariant($"{rows}:{columns}:{stackPitch.x:R}:{stackPitch.y:R}");

    internal SavedDrawer Capture()
    {
        var initial = archive.Roster.CardsAt(containerId);
        var changes = new List<SavedDrawerStack>();
        for (int stack = 0; stack < slots.Length; stack++)
        {
            var cards = slots[stack].Cards;
            int initialCount = (initial.Count + slots.Length - 1 - stack) / slots.Length;
            bool changed = cards.Count != initialCount;
            for (int i = 0; !changed && i < cards.Count; i++)
                changed = cards[i] != initial[stack + i * slots.Length];
            if (changed)
                changes.Add(new SavedDrawerStack { stackIndex = stack, remainingBadgeIds = cards.ToArray() });
        }
        return !open && !isChecked && changes.Count == 0 ? null : new SavedDrawer
            { sourceId = containerId, isOpen = open, isChecked = isChecked, changedStacks = changes.ToArray() };
    }

    internal void Restore(SavedDrawer saved)
    {
        foreach (var stack in saved.changedStacks)
        {
            var cards = slots[stack.stackIndex].Cards;
            cards.Clear();
            cards.AddRange(stack.remainingBadgeIds);
        }
        isChecked = saved.isChecked;
        RefreshChecked();
        if (saved.isOpen)
            Toggle();
    }

    internal void MaterializeSupports(HashSet<int> supports)
    {
        for (int i = 0; i < slots.Length; i++)
            if (slots[i].Cards.Count > 0 && supports.Contains(slots[i].Cards[0]))
                ShowTop(i);
    }
    public int Unrevealed
    {
        get
        {
            int count = 0;
            if (slots != null)
                foreach (var slot in slots)
                    count += slot.Cards.Count - (slot.Top != null ? 1 : 0);
            return count;
        }
    }

    public void Initialize(PrototypeArchive owner, IReadOnlyList<int> ids)
    {
        archive = owner;
        closedPosition = drawerFront.position;
        liner = revealTray.GetComponent<Renderer>();
        stockedLinerMaterial = liner != null ? liner.sharedMaterial : null;
        revealTray.gameObject.SetActive(false);
        slots = new DrawerSlot[rows * columns];
        if ((ids.Count + slots.Length - 1) / slots.Length > MaxStack)
            throw new InvalidOperationException($"{displayName} exceeds the baked depth of {MaxStack} badges per stack.");
        for (int i = 0; i < slots.Length; i++)
        {
            var slot = new DrawerSlot();
            if (stackVisual != null)
            {
                slot.Visual = i == 0 ? stackVisual : Instantiate(stackVisual, revealTray, false);
                slot.Mesh = slot.Visual.GetComponent<MeshFilter>();
                slot.Visual.gameObject.SetActive(false);
            }
            slots[i] = slot;
        }
        for (int i = 0; i < ids.Count; i++)
            slots[i % slots.Length].Cards.Add(ids[i]);
    }

    public string Toggle()
    {
        if (archive == null)
            return "Container is not ready";
        if (closing != null)
            return $"{displayName} is closing";
        open = !open;
        revealTray.gameObject.SetActive(open);
        if (!open)
        {
            foreach (var slot in slots)
            {
                if (slot.Top == null || slot.Top.TopOfDropStack != slot.Top)
                    continue;
                archive.RecycleBadge(slot.Top);
                slot.Top = null;
            }
            searchFeedback.PlaySlide(archive, drawerFront.position);
            if (closeSeconds > 0f)
                closing = StartCoroutine(SlideClosed());
            else
                FinishClosing();
            return $"{displayName} closing";
        }
        drawerFront.position = closedPosition + Vector3.back * .43f;
        int remaining = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            ShowTop(i);
            remaining += slots[i].Cards.Count;
        }
        RefreshInterior();
        return remaining == 0 ? $"{displayName}: empty" : $"{displayName}: {remaining} badges across {rows} × {columns} stacks";
    }

    public void Take(PrototypeBadge badge)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            DrawerSlot slot = slots[i];
            if (slot.Top != badge)
                continue;
            slot.Top = null;
            slot.Cards.RemoveAt(0);
            if (open)
                ShowTop(i);
            if (RefreshInterior())
                searchFeedback.PlayEmpty(archive, revealTray.position);
            return;
        }
    }

    internal void AppendSweepTops(List<PrototypeBadge> badges)
    {
        if (!open)
            return;
        foreach (var slot in slots)
            if (slot.Top != null)
                badges.Add(slot.Top.TopOfDropStack);
    }

    public bool TryReplace(PrototypeBadge badge, RaycastHit hit)
    {
        if (!open || badge.Identity.containerId != containerId || hit.collider.transform != revealTray)
            return false;
        for (int i = 0; i < slots.Length; i++)
        {
            Vector3 offset = hit.point - Surface(i);
            if (Mathf.Abs(Vector3.Dot(offset, revealTray.right)) > PackedBadgeCarton.BadgeWidth * .5f ||
                Mathf.Abs(Vector3.Dot(offset, revealTray.forward)) > PackedBadgeCarton.BadgeLength * .5f)
                continue;
            DrawerSlot slot = slots[i];
            if (slot.Cards.Count > MaxStack || (slot.Top != null && slot.Top.TopOfDropStack != slot.Top))
                return false;
            if (slot.Top != null)
                archive.RecycleBadge(slot.Top);
            slot.Cards.Insert(0, badge.Identity.badgeId);
            slot.Top = badge;
            PositionStack(i);
            RefreshInterior();
            return true;
        }
        return false;
    }

    internal string ToggleChecked()
    {
        isChecked = !isChecked;
        RefreshChecked();
        return isChecked ? $"{displayName} marked checked" : $"{displayName} mark removed";
    }

    private void RefreshChecked()
    {
        var bounds = drawerFront.GetComponent<Renderer>().bounds;
        searchFeedback.SetChecked(isChecked, drawerFront,
            new Vector3(bounds.center.x, bounds.center.y, bounds.min.z - .004f));
    }

    private bool RefreshInterior()
    {
        bool empty = Array.TrueForAll(slots, slot => slot.Cards.Count == 0);
        if (liner != null && emptyLinerMaterial != null)
            liner.sharedMaterial = empty ? emptyLinerMaterial : stockedLinerMaterial;
        Vector3 position = revealTray.position + Vector3.up * .009f;
        if (liner != null)
            position.y = liner.bounds.max.y + .001f;
        ContainerSearchFeedback.SetNote(ref note, revealTray, position + noteOffset, NoteText, empty && showBottomNotes,
            noteFontSize, .23f, Quaternion.Euler(90f, 0f, 0f));
        return empty;
    }

    private System.Collections.IEnumerator SlideClosed()
    {
        Vector3 start = drawerFront.position;
        for (float elapsed = 0f; elapsed < closeSeconds; elapsed += Time.deltaTime)
        {
            drawerFront.position = Vector3.Lerp(start, closedPosition, Mathf.SmoothStep(0f, 1f, elapsed / closeSeconds));
            yield return null;
        }
        FinishClosing();
    }

    private void FinishClosing()
    {
        closing = null;
        drawerFront.position = closedPosition;
        searchFeedback.PlayClose(archive, drawerFront.position);
    }

    private void ShowTop(int index)
    {
        DrawerSlot slot = slots[index];
        if (slot.Top == null && slot.Cards.Count > 0)
            slot.Top = archive.SpawnBadge(slot.Cards[0], revealTray, Surface(index));
        PositionStack(index);
    }

    private Vector3 Surface(int index) => revealTray.position + Vector3.up * .012f +
        revealTray.right * ((index % columns - (columns - 1) * .5f) * stackPitch.x) +
        revealTray.forward * ((index / columns - (rows - 1) * .5f) * stackPitch.y);

    private void PositionStack(int index)
    {
        DrawerSlot slot = slots[index];
        Vector3 surface = Surface(index);
        int buried = Mathf.Max(0, slot.Cards.Count - 1);
        float height = buried * CardThickness;
        if (slot.Visual != null)
        {
            slot.Visual.gameObject.SetActive(buried > 0);
            Vector3 trayScale = revealTray.lossyScale;
            if (stackArt != null && slot.Mesh != null)
            {
                slot.Mesh.sharedMesh = stackArt.ForCount(buried);
                slot.Visual.position = surface;
                slot.Visual.localScale = new(1f / trayScale.x, 1f / trayScale.y, 1f / trayScale.z);
            }
            else
            {
                slot.Visual.position = surface + Vector3.up * (height * .5f);
                slot.Visual.localScale = new(.054f / trayScale.x, height / trayScale.y, .086f / trayScale.z);
            }
        }
        if (slot.Top == null)
            return;
        slot.Top.transform.SetParent(revealTray, true);
        slot.Top.transform.SetPositionAndRotation(surface + Vector3.up * (height + .004f),
            revealTray.rotation * Quaternion.Euler(90, 0, 0));
    }
}

