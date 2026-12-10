using System;
using System.Collections.Generic;
using UnityEngine;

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

    private PrototypeArchive archive;
    private DrawerSlot[] slots;
    private bool open;
    private Vector3 closedPosition;

    private sealed class DrawerSlot
    {
        public readonly List<int> Cards = new();
        public PrototypeBadge Top;
        public Transform Visual;
        public MeshFilter Mesh;
    }

    public int ContainerId => containerId;
    public bool IsOpen => open;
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
        open = !open;
        drawerFront.position = closedPosition + (open ? Vector3.back * .43f : Vector3.zero);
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
            return $"{displayName} closed";
        }
        int remaining = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            ShowTop(i);
            remaining += slots[i].Cards.Count;
        }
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
            return true;
        }
        return false;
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

