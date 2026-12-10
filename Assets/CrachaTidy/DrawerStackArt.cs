using UnityEngine;

public sealed class DrawerStackArt : ScriptableObject
{
    [SerializeField] private Mesh[] stacks;

    public Mesh ForCount(int count) => count > 0 && count <= stacks.Length ? stacks[count - 1] : null;
}
