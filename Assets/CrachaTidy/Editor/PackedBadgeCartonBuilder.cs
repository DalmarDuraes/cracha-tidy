using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class PrototypeRoomBuilder
{
    private const string CartonFolder = "Assets/CrachaTidy/Packed Carton";
    internal const string CartonPrefab = CartonFolder + "/Packed Badge Carton.prefab";
    internal const string SmallCartonPrefab = CartonFolder + "/Packed Badge Carton Small.prefab";
    internal const string MediumCartonPrefab = CartonFolder + "/Packed Badge Carton Medium.prefab";
    internal const string DeepCartonPrefab = CartonFolder + "/Packed Badge Carton Deep.prefab";
    internal const string JumboCartonPrefab = CartonFolder + "/Packed Badge Carton Jumbo.prefab";

    [MenuItem("Crachá Tidy/Bake Packed Badge Carton")]
    public static void BakePackedBadgeCarton()
    {
        if (!AssetDatabase.IsValidFolder(CartonFolder))
            AssetDatabase.CreateFolder("Assets/CrachaTidy", "Packed Carton");
        BakeSize(CartonPrefab, CartonFolder, 4, 32);
        BakeSize(SmallCartonPrefab, CartonFolder + "/Small", 2, 24);
        BakeSize(MediumCartonPrefab, CartonFolder + "/Medium", 3, 32);
        BakeSize(DeepCartonPrefab, CartonFolder + "/Deep", 4, 64);
        BakeJumboCarton();
        AssetDatabase.SaveAssets();
    }

    internal static void BakeJumboCarton() => BakeSize(JumboCartonPrefab, CartonFolder + "/Jumbo", 8, 160);

    private static void BakeSize(string path, string meshFolder, int side, int layers)
    {
        if (!AssetDatabase.IsValidFolder(meshFolder))
            AssetDatabase.CreateFolder(CartonFolder, System.IO.Path.GetFileName(meshFolder));
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        GameObject root = exists ? PrefabUtility.LoadPrefabContents(path) : new(System.IO.Path.GetFileNameWithoutExtension(path));
        try
        {
            var carton = root.GetComponent<PackedBadgeCarton>() ?? root.AddComponent<PackedBadgeCarton>();
            if (!exists)
            {
                var profile = new SerializedObject(carton);
                profile.FindProperty("rows").intValue = side;
                profile.FindProperty("columns").intValue = side;
                profile.FindProperty("layers").intValue = layers;
                profile.ApplyModifiedPropertiesWithoutUndo();
            }
            BakeCartonGeometry(carton, meshFolder);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            if (exists)
                PrefabUtility.UnloadPrefabContents(root);
            else
                Object.DestroyImmediate(root);
        }
    }

    private static void BakeCartonGeometry(PackedBadgeCarton carton, string meshFolder)
    {
        const string generatedName = "Baked carton geometry";
        Transform previous = carton.transform.Find(generatedName);
        if (previous != null)
            Object.DestroyImmediate(previous.gameObject);
        var generated = new GameObject(generatedName).transform;
        generated.SetParent(carton.transform, false);
        var collisionPanels = new GameObject("Open carton colliders");
        collisionPanels.transform.SetParent(generated, false);
        collisionPanels.SetActive(false);

        var sample = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Mesh cube = sample.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(sample);
        Mesh edges = Object.Instantiate(cube);
        Vector2[] uv = edges.uv;
        for (int i = 0; i < uv.Length; i++)
            uv[i].y = .035f + uv[i].y * .195f;
        edges.uv = uv;
        Mesh card = BulkCardMesh();

        float t = carton.CardboardThickness;
        float height = t + carton.StockHeight + carton.RimClearance;
        float width = carton.InteriorSize.x;
        float depth = carton.InteriorSize.y;
        var shell = new List<CombineInstance>(5);
        Panel(new(0, t * .5f, 0), new(width + 2 * t, t, depth + 2 * t));
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * (width + t) * .5f;
            float z = side * (depth + t) * .5f;
            Panel(new(x, height * .5f, 0), new(t, height, depth));
            Panel(new(0, height * .5f, z), new(width + 2 * t, height, t));
        }
        Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        var cardboard = MaterialFor("Carton Kraft Cardboard", new Color32(169, 123, 77, 255), shader);
        var openShell = WriteMesh("Cardboard shell", shell, cardboard);
        openShell.SetActive(false);
        Lid(-1, "Left lid hinge");
        Lid(1, "Right lid hinge");
        for (int side = -1; side <= 1; side += 2)
            shell.Add(Part(cube, new(side * (width * .25f + t * .5f), height + t * .5f, 0),
                Quaternion.identity, new((width + t) * .5f, t, depth + 2f * t)));
        var closed = WriteMesh("Closed cardboard shell", shell, cardboard);
        var closedCollider = closed.AddComponent<BoxCollider>();
        closedCollider.center = Vector3.up * (height + t) * .5f;
        closedCollider.size = new(width + 2f * t, height + t, depth + 2f * t);

        var stock = new List<CombineInstance>(2 * carton.Rows * carton.Columns);
        for (int row = 0; row < carton.Rows; row++)
        for (int column = 0; column < carton.Columns; column++)
        {
            Vector3 origin = carton.StackCenter(row, column);
            float bodyHeight = carton.StockHeight - carton.LayerPitch;
            if (bodyHeight > 0f)
                stock.Add(Part(edges, origin + Vector3.up * (bodyHeight * .5f), Quaternion.identity,
                    new(PackedBadgeCarton.BadgeWidth, bodyHeight, PackedBadgeCarton.BadgeLength)));
            stock.Add(Part(card, carton.SlotLocalPosition(row, column, 0),
                PackedBadgeCarton.SlotLocalRotation, Vector3.one));
        }
        var badgeMaterial = MaterialFor("Bulk Badge Art", Color.white, shader);
        WriteMesh("Packed badge stock", stock, badgeMaterial).SetActive(false);
        Object.DestroyImmediate(card);
        Object.DestroyImmediate(edges);

        void Lid(int side, string hingeName)
        {
            var hinge = new GameObject(hingeName).transform;
            hinge.SetParent(generated, false);
            hinge.localPosition = new(side * (width + t) * .5f, height + t * .5f, 0);
            var panel = new GameObject("Lid flap", typeof(MeshFilter), typeof(MeshRenderer));
            panel.transform.SetParent(hinge, false);
            panel.transform.localPosition = new(-side * width * .25f, 0, 0);
            panel.transform.localScale = new((width + t) * .5f, t, depth + 2f * t);
            panel.GetComponent<MeshFilter>().sharedMesh = cube;
            ConfigureBulkRenderer(panel.GetComponent<MeshRenderer>(), cardboard);
            hinge.localRotation = Quaternion.Euler(0, 0, -side * 150f);
            hinge.gameObject.SetActive(false);
        }

        void Panel(Vector3 center, Vector3 size)
        {
            shell.Add(Part(cube, center, Quaternion.identity, size));
            var collider = collisionPanels.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
        }

        GameObject WriteMesh(string label, List<CombineInstance> parts, Material material)
        {
            var mesh = new Mesh { name = label };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            string path = $"{meshFolder}/{label}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                mesh = existing;
            }
            else
                AssetDatabase.CreateAsset(mesh, path);

            var child = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            child.transform.SetParent(generated, false);
            child.GetComponent<MeshFilter>().sharedMesh = mesh;
            ConfigureBulkRenderer(child.GetComponent<MeshRenderer>(), material);
            return child;
        }
    }

    private static CombineInstance Part(Mesh mesh, Vector3 center, Quaternion rotation, Vector3 size) =>
        new() { mesh = mesh, transform = Matrix4x4.TRS(center, rotation, size) };
}

[CustomEditor(typeof(PackedBadgeCarton))]
public sealed class PackedBadgeCartonInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var carton = (PackedBadgeCarton)target;
        EditorGUILayout.LabelField("Badge Capacity", $"{carton.Capacity:N0}");
        EditorGUILayout.LabelField("Maximum Exposed Tops", $"{carton.Rows * carton.Columns:N0}");
        EditorGUILayout.HelpBox("Edit size settings on the prefab, then bake the carton meshes. Save Prototype Room before baking the production rosters.", MessageType.Info);
    }
}
