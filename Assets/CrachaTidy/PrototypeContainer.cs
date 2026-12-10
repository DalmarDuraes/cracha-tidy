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

    private PrototypeArchive archive;
    private List<int> contents;
    private PrototypeBadge top;
    private int next;
    private bool open;
    private Vector3 closedPosition;
    private MeshFilter stackMesh;

    public int ContainerId => containerId;
    public int Unrevealed => contents == null ? 0 : contents.Count - next;

    public void Initialize(PrototypeArchive owner, IReadOnlyList<int> ids)
    {
        if (ids.Count > MaxStack)
            throw new InvalidOperationException($"{displayName} has more than one stack.");

        archive = owner;
        contents = new List<int>(ids);
        closedPosition = drawerFront.position;
        if (stackVisual != null)
            stackMesh = stackVisual.GetComponent<MeshFilter>();
        revealTray.gameObject.SetActive(false);
    }

    public string Toggle()
    {
        if (archive == null)
            return "Container is not ready";
        open = !open;
        drawerFront.position = closedPosition + (open ? Vector3.back * .43f : Vector3.zero);
        revealTray.gameObject.SetActive(open);
        if (!open)
            return $"{displayName} closed";

        ShowTop();
        int remaining = Unrevealed + (top != null ? 1 : 0);
        return remaining == 0 ? $"{displayName}: empty" : $"{displayName}: one stack, {remaining} remaining";
    }

    public void Take(PrototypeBadge badge)
    {
        if (top != badge)
            return;
        top = null;
        if (open)
            ShowTop();
    }

    public bool TryReplace(PrototypeBadge badge, Vector3 point)
    {
        if (!open || badge.Identity.containerId != containerId)
            return false;
        if (top != null)
        {
            if (top.TopOfDropStack != top)
                return false;
            contents.Insert(next, top.Identity.badgeId);
            archive.RecycleBadge(top);
        }
        top = badge;
        PositionStack();
        return true;
    }

    private void ShowTop()
    {
        if (top == null && next < contents.Count)
            top = archive.SpawnBadge(contents[next++], revealTray, revealTray.position);
        PositionStack();
    }

    private void PositionStack()
    {
        Vector3 surface = revealTray.position + Vector3.up * .012f;
        float height = Unrevealed * CardThickness;
        if (stackVisual != null)
        {
            stackVisual.gameObject.SetActive(height > 0f);
            Vector3 trayScale = revealTray.lossyScale;
            if (stackArt != null && stackMesh != null)
            {
                stackMesh.sharedMesh = stackArt.ForCount(Unrevealed);
                stackVisual.position = surface;
                stackVisual.localScale = new(1f / trayScale.x, 1f / trayScale.y, 1f / trayScale.z);
            }
            else
            {
                stackVisual.position = surface + Vector3.up * (height * .5f);
                stackVisual.localScale = new(.054f / trayScale.x, height / trayScale.y, .086f / trayScale.z);
            }
        }
        if (top == null)
            return;
        top.transform.SetParent(revealTray, true);
        top.transform.SetPositionAndRotation(surface + Vector3.up * (height + .004f), Quaternion.Euler(90, 0, 0));
    }
}

