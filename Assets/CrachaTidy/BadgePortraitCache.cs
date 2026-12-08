using System.Collections.Generic;
using CrachaTidy;
using UnityEngine;

public static class BadgePortraitCache
{
    private const int Capacity = 32;

    private sealed class Entry
    {
        public Sprite Sprite;
        public int Users;
        public int LastUse;
    }

    private static readonly Dictionary<int, Entry> Entries = new(Capacity);
    private static int tick;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        foreach (Entry entry in Entries.Values)
            Destroy(entry.Sprite);
        Entries.Clear();
        tick = 0;
    }

    public static Sprite Acquire(int recipe)
    {
        if (!Entries.TryGetValue(recipe, out var entry))
        {
            Trim(Capacity - 1);
            entry = new Entry { Sprite = PortraitArt.Create(recipe) };
            Entries.Add(recipe, entry);
        }
        entry.Users++;
        entry.LastUse = ++tick;
        return entry.Sprite;
    }

    public static void Release(int recipe)
    {
        if (!Entries.TryGetValue(recipe, out var entry))
            return;
        entry.Users--;
        Trim(Capacity);
    }

    private static void Trim(int limit)
    {
        while (Entries.Count > limit)
        {
            int earliest = int.MaxValue;
            int key = 0;
            foreach (var pair in Entries)
                if (pair.Value.Users == 0 && pair.Value.LastUse < earliest)
                {
                    earliest = pair.Value.LastUse;
                    key = pair.Key;
                }
            if (key == 0)
                return;
            Destroy(Entries[key].Sprite);
            Entries.Remove(key);
        }
    }

    private static void Destroy(Sprite sprite)
    {
        if (sprite == null)
            return;
        Object.Destroy(sprite.texture);
        Object.Destroy(sprite);
    }
}
