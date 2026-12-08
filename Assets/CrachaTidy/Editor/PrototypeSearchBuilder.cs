using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class PrototypeRoomBuilder
{
    private const string PileMeshPath = "Assets/CrachaTidy/Badge Pile Surface.asset";
    private const string PileTexturePath = "Assets/CrachaTidy/Prototype Materials/Badge Layers.png";

    private static bool BuildPhaseFiveSearch(Material plastic, Material teal, Shader shader)
    {
        if (GameObject.Find("Phase 5.1 Piles") != null)
            return false;

        var root = new GameObject("Phase 5.1 Piles").transform;
        var archive = new SerializedObject(Object.FindFirstObjectByType<PrototypeArchive>());
        var starting = archive.FindProperty("startingBadges");
        for (int i = starting.arraySize - 1; i >= 0; i--)
        {
            var badge = (PrototypeBadge)starting.GetArrayElementAtIndex(i).objectReferenceValue;
            if (badge == null || badge.Identity.kind == CrachaTidy.BadgeKind.Employee)
                continue;
            starting.GetArrayElementAtIndex(i).objectReferenceValue = null;
            starting.DeleteArrayElementAtIndex(i);
            Object.DestroyImmediate(badge.gameObject);
        }
        archive.ApplyModifiedPropertiesWithoutUndo();

        foreach (PrototypeContainer drawer in Object.FindObjectsByType<PrototypeContainer>(FindObjectsSortMode.None))
        {
            AddDrawerStack(drawer, plastic);
        }

        Mesh mesh = SearchPileMesh();
        Material layers = MaterialFor("Layered Badge Piles", Color.white, shader);
        layers.mainTexture = SearchPileTexture();
        EditorUtility.SetDirty(layers);

        AddPile(100, "Intake spill A", "Incoming badge returns", new(-2.28f, 0, -2.28f));
        AddPile(101, "Intake spill B", "Unsorted delivery", new(.53f, 0, 2.35f));
        AddPile(110, "Office sorting heap A", "Desk clear-out", new(6.03f, 0, -2.37f));
        AddPile(111, "Office sorting heap B", "Staff badges", new(8.42f, 0, .12f));
        AddPile(120, "Archive mound A", "Previous quarter", new(14.03f, 0, -2.37f));
        AddPile(121, "Archive mound B", "Current employee issue", new(16.42f, 0, .12f));
        AddPile(130, "Executive overflow A", "General office returns", new(22.03f, 0, -2.37f));
        AddPile(131, "Executive overflow B", "Executive credentials", new(24.42f, 0, .12f));

        return true;

        void AddPile(int id, string title, string clue, Vector3 point) =>
            AddSearchPile(root, id, title, clue, point, teal, mesh, layers);
    }

    private static void AddDrawerStack(PrototypeContainer drawer, Material plastic)
    {
        var data = new SerializedObject(drawer);
        var tray = (Transform)data.FindProperty("revealTray").objectReferenceValue;
        var stack = Block("Remaining stack", tray.position, new(.054f, .026f, .086f), plastic);
        stack.transform.SetParent(tray, true);
        Object.DestroyImmediate(stack.GetComponent<Collider>());
        data.FindProperty("stackVisual").objectReferenceValue = stack.transform;
        data.ApplyModifiedPropertiesWithoutUndo();
        stack.SetActive(false);
    }

    private static void AddSearchPile(Transform root, int id, string title, string clue, Vector3 point,
        Material teal, Mesh mesh, Material layers)
    {
        var pile = new GameObject(title);
        pile.transform.SetParent(root, false);
        pile.transform.position = point;

        var mound = new GameObject("Layered surface");
        mound.transform.SetParent(pile.transform, false);
        mound.transform.localPosition = new(0f, .02f, .22f);
        mound.transform.localScale = new(1.05f, .59f, .83f);
        mound.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = mound.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = layers;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        var shape = mound.AddComponent<BoxCollider>();
        shape.center = new(0f, .27f, .01f);
        shape.size = new(.9f, .54f, .9f);

        var ledge = Block("Sorting ledge", point + new Vector3(0f, .105f, -.32f),
            new(.51f, .2f, .31f), teal);
        ledge.transform.SetParent(pile.transform, true);
        var spread = new GameObject("Exposed badge row").transform;
        spread.SetParent(pile.transform, false);
        spread.localPosition = new(0f, .206f, -.35f);

        var sign = new GameObject("Pile label").AddComponent<TextMeshPro>();
        sign.transform.SetParent(pile.transform, false);
        sign.transform.localPosition = new(0f, .055f, -.483f);
        sign.rectTransform.sizeDelta = new(.5f, .12f);
        sign.font = TMP_Settings.defaultFontAsset;
        sign.fontSize = .39f;
        sign.fontStyle = FontStyles.Bold;
        sign.alignment = TextAlignmentOptions.Center;
        sign.text = clue;

        var data = new SerializedObject(pile.AddComponent<PrototypePile>());
        data.FindProperty("pileId").intValue = id;
        data.FindProperty("displayName").stringValue = title;
        data.FindProperty("mound").objectReferenceValue = mound.transform;
        data.FindProperty("spreadOrigin").objectReferenceValue = spread;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Mesh SearchPileMesh()
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(PileMeshPath);
        if (mesh != null)
            return mesh;

        const int sides = 14;
        float[] heights = { 0f, .16f, .39f, .61f, .82f, .94f };
        float[] radii = { .49f, .46f, .40f, .31f, .19f, .095f };
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        int ringStride = sides + 1;
        for (int ring = 0; ring < heights.Length; ring++)
        {
            for (int side = 0; side <= sides; side++)
            {
                float a = (side % sides) * Mathf.PI * 2f / sides;
                float skew = 1f + .12f * Mathf.Sin(a * 3f + ring);
                vertices.Add(new Vector3(Mathf.Cos(a) * radii[ring] * skew + ring * .009f,
                    heights[ring], Mathf.Sin(a) * radii[ring] * skew));
                uv.Add(new Vector2(side * 4f / sides, heights[ring] * 2f));
                if (ring == 0 || side == sides)
                    continue;
                int low = (ring - 1) * ringStride + side;
                int high = ring * ringStride + side;
                triangles.AddRange(new[] { low, high, low + 1, low + 1, high, high + 1 });
            }
        }

        int tip = vertices.Count;
        vertices.Add(new(.045f, 1f, 0f));
        uv.Add(new(2f, 2.1f));
        int rim = (heights.Length - 1) * ringStride;
        for (int side = 0; side < sides; side++)
            triangles.AddRange(new[] { rim + side, tip, rim + side + 1 });

        mesh = new Mesh { name = "Layered badge mound" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, PileMeshPath);
        return mesh;
    }

    private static Texture2D SearchPileTexture()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(PileTexturePath);
        if (existing != null)
            return existing;

        const int size = 128;
        var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
        Color32[] paper =
        {
            new(212, 212, 189, 255), new(228, 221, 202, 255),
            new(111, 158, 150, 255), new(173, 151, 112, 255), new(127, 148, 167, 255)
        };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int row = y / 4;
            int col = ((x + row * 13) % size) / 22;
            bool edge = y % 4 == 0 || (x + row * 13) % 22 == 0;
            texture.SetPixel(x, y, edge ? new Color32(72, 82, 79, 255) : paper[(row * 3 + col * 7) % paper.Length]);
        }
        texture.Apply();
        File.WriteAllBytes(PileTexturePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(PileTexturePath, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(PileTexturePath);
    }
}
