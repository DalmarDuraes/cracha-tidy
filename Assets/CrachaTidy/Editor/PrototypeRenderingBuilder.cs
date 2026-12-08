using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class PrototypeRoomBuilder
{
    private const string BadgeMeshPath = "Assets/CrachaTidy/Shared Badge Body.asset";
    private const string BadgeAtlasPath = "Assets/CrachaTidy/Prototype Materials/Shared Badge Atlas.png";

    private static bool BuildPhaseFiveRendering(Material wood, Material teal, Shader shader)
    {
        if (GameObject.Find("Phase 5.3 Rendering") != null)
            return false;
        new GameObject("Phase 5.3 Rendering");
        Mesh body = SharedBadgeBody();
        Material material = MaterialFor("Shared Badge Atlas", Color.white, shader);
        material.mainTexture = SharedBadgeAtlas();
        EditorUtility.SetDirty(material);
        InstallSharedBody(body, material);

        foreach (var pile in Object.FindObjectsByType<PrototypePile>(FindObjectsSortMode.None))
        {
            if (pile.PileId == 140 || pile.PileId == 144)
                BuildOpenBox(pile, body, material, wood, teal);
            else
                BuildSurfaceCards(pile, body, material);
        }
        MarkFixedOccluders();
        return true;
    }

    [MenuItem("Crachá Tidy/Mark Fixed Occlusion Walls")]
    private static void MarkFixedOccluders()
    {
        foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (!renderer.name.EndsWith("Wall", System.StringComparison.Ordinal) || renderer.bounds.size.y < 2.7f)
                continue;
            var flags = GameObjectUtility.GetStaticEditorFlags(renderer.gameObject);
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags | StaticEditorFlags.OccluderStatic);
        }
    }

    private static void InstallSharedBody(Mesh body, Material material)
    {
        const string path = "Assets/CrachaTidy/Archive Badge.prefab";
        var contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (string part in new[] { "Plastic", "Top Rim", "Left Shoulder", "Right Shoulder", "Department Stripe" })
                if (contents.transform.Find(part) is { } child)
                    Object.DestroyImmediate(child.gameObject);
            contents.AddComponent<MeshFilter>().sharedMesh = body;
            var renderer = contents.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            PrefabUtility.SaveAsPrefabAsset(contents, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static void BuildSurfaceCards(PrototypePile pile, Mesh body, Material material)
    {
        var mound = pile.transform.Find("Layered surface");
        var surface = new GameObject("Combined surface cards");
        surface.transform.SetParent(mound, false);
        var random = new System.Random(pile.PileId);
        var parts = new CombineInstance[8];
        for (int i = 0; i < parts.Length; i++)
        {
            float angle = i * (360f / parts.Length);
            float radians = angle * Mathf.Deg2Rad;
            float radial = .12f + (float)random.NextDouble() * .13f;
            Vector3 point = new(Mathf.Cos(radians) * radial + .025f,
                Mathf.Lerp(.98f, .67f, (radial - .12f) / .13f), Mathf.Sin(radians) * radial);
            parts[i] = new CombineInstance
            {
                mesh = body,
                transform = Matrix4x4.TRS(point, Quaternion.Euler(76 + i % 3 * 8, angle, 12),
                    new Vector3(1.23f, 1.03f, .95f))
            };
        }
        var combined = new Mesh { name = "Pile surface " + pile.PileId };
        combined.CombineMeshes(parts, true, true);
        string path = $"Assets/CrachaTidy/Pile Surface {pile.PileId}.asset";
        AssetDatabase.CreateAsset(combined, path);
        surface.AddComponent<MeshFilter>().sharedMesh = combined;
        var renderer = surface.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static void BuildOpenBox(PrototypePile pile, Mesh body, Material material, Material wood, Material teal)
    {
        Transform root = pile.transform;
        Vector3 point = root.position + Vector3.forward * .12f;
        BoxPart("Crate Bottom", new(0, .16f, 0), new(.83f, .095f, .52f), wood);
        BoxPart("Crate Left Wall", new(-.396f, .29f, 0), new(.065f, .20f, .52f), teal);
        BoxPart("Crate Right Wall", new(.396f, .29f, 0), new(.065f, .20f, .52f), teal);
        BoxPart("Crate Back Wall", new(0, .29f, .246f), new(.79f, .20f, .06f), teal);
        BoxPart("Crate Front Wall", new(0, .25f, -.246f), new(.79f, .12f, .06f), teal);
        Transform mound = root.Find("Layered surface");
        Object.DestroyImmediate(mound.gameObject);
        Transform ledge = root.Find("Sorting ledge");
        Object.DestroyImmediate(ledge.gameObject);
        Transform label = root.Find("Pile label");
        if (label != null)
            label.position = point + new Vector3(0f, .249f, -.28f);

        var layer = new GameObject("Shared proxy stock");
        layer.transform.SetParent(root, false);
        var filter = layer.AddComponent<MeshFilter>();
        var renderer = layer.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;

        var data = new SerializedObject(pile);
        data.FindProperty("mound").objectReferenceValue = null;
        data.FindProperty("boxStock").objectReferenceValue = filter;
        data.FindProperty("boxCardMesh").objectReferenceValue = body;
        data.FindProperty("spreadOrigin").objectReferenceValue = root.Find("Exposed badge row");
        root.Find("Exposed badge row").position = point + new Vector3(0, .354f, -.023f);
        data.ApplyModifiedPropertiesWithoutUndo();

        void BoxPart(string name, Vector3 offset, Vector3 size, Material tint)
        {
            Block(name, point + offset, size, tint).transform.SetParent(root, true);
        }
    }

    private static Mesh SharedBadgeBody()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(BadgeMeshPath);
        if (existing != null)
            return existing;
        Vector2[] edge = { new(-.023f, -.043f), new(.023f, -.043f), new(.027f, -.039f), new(.027f, .039f),
            new(.023f, .043f), new(-.023f, .043f), new(-.027f, .039f), new(-.027f, -.039f) };
        Vector2[] slot = { new(-.0055f, .026f), new(.0055f, .026f), new(.0072f, .0275f), new(.0072f, .0305f),
            new(.0055f, .032f), new(-.0055f, .032f), new(-.0072f, .0305f), new(-.0072f, .0275f) };
        var vertices = new List<Vector3>(32);
        var uv = new List<Vector2>(32);
        var indices = new List<int>(192);
        Add(edge, -.00125f);
        Add(slot, -.00125f);
        Add(edge, .00125f);
        Add(slot, .00125f);
        for (int i = 0; i < 8; i++)
        {
            int j = (i + 1) % 8;
            Quad(i, i + 8, j + 8, j);
            Quad(i + 16, j + 16, j + 24, i + 24);
            Quad(i, j, j + 16, i + 16);
            Quad(i + 8, i + 24, j + 24, j + 8);
        }
        var body = new Mesh { name = "Beveled shared card with lanyard slot" };
        body.SetVertices(vertices);
        body.SetUVs(0, uv);
        body.SetTriangles(indices, 0);
        body.RecalculateNormals();
        body.RecalculateBounds();
        AssetDatabase.CreateAsset(body, BadgeMeshPath);
        return body;

        void Add(Vector2[] ring, float z)
        {
            foreach (Vector2 p in ring)
            {
                vertices.Add(new(p.x, p.y, z));
                uv.Add(new(p.x / .054f + .5f, p.y / .086f + .5f));
            }
        }

        void Quad(int a, int b, int c, int d)
        {
            indices.AddRange(new[] { a, b, c, a, c, d });
        }
    }

    private static Texture2D SharedBadgeAtlas()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(BadgeAtlasPath);
        if (existing != null)
            return existing;
        var atlas = new Texture2D(64, 96, TextureFormat.RGB24, false);
        for (int y = 0; y < atlas.height; y++)
        for (int x = 0; x < atlas.width; x++)
        {
            Color32 color = new(220, 220, 200, 255);
            if (y >= 21 && y <= 38)
                color = new(36, 103, 103, 255);
            if (x < 2 || x >= 62 || y < 2 || y >= 94)
                color = new(178, 189, 172, 255);
            int gem = Mathf.Abs(x - 13) + Mathf.Abs(y - 13);
            if (gem < 7 && gem > 3)
                color = new(36, 103, 103, 255);
            atlas.SetPixel(x, y, color);
        }
        atlas.Apply();
        File.WriteAllBytes(BadgeAtlasPath, atlas.EncodeToPNG());
        Object.DestroyImmediate(atlas);
        AssetDatabase.ImportAsset(BadgeAtlasPath, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(BadgeAtlasPath);
    }
}
