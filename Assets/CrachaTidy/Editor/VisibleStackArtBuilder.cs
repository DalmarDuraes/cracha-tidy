using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class PrototypeRoomBuilder
{
    private const string StackArtFolder = "Assets/CrachaTidy/Stack Art";

    private static bool BuildVisibleStackArt(Shader shader)
    {
        const string marker = "Visible Badge Stack Art";
        if (GameObject.Find(marker) != null)
            return false;

        if (!AssetDatabase.IsValidFolder(StackArtFolder))
            AssetDatabase.CreateFolder("Assets/CrachaTidy", "Stack Art");
        var material = MaterialFor("Bulk Badge Art", Color.white, shader);
        material.mainTexture = CreateStackAtlas();
        EditorUtility.SetDirty(material);

        Mesh card = BulkCardMesh();
        DrawerStackArt drawers = CreateDrawerVariants(card);
        foreach (var drawer in Object.FindObjectsByType<PrototypeContainer>(FindObjectsSortMode.None))
        {
            var data = new SerializedObject(drawer);
            var stack = (Transform)data.FindProperty("stackVisual").objectReferenceValue;
            if (stack == null)
                continue;
            stack.GetComponent<MeshFilter>().sharedMesh = drawers.ForCount(PrototypeContainer.MaxStack - 1);
            ConfigureBulkRenderer(stack.GetComponent<MeshRenderer>(), material);
            data.FindProperty("stackArt").objectReferenceValue = drawers;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        var moundMesh = Object.Instantiate(SearchPileMesh());
        moundMesh.name = "Badge pile with card-edge atlas UVs";
        Vector2[] moundUv = moundMesh.uv;
        for (int i = 0; i < moundUv.Length; i++)
            moundUv[i].y = .035f + moundUv[i].y * .195f;
        moundMesh.uv = moundUv;
        AssetDatabase.CreateAsset(moundMesh, $"{StackArtFolder}/Badge Mound Atlas Mesh.asset");

        foreach (var pile in Object.FindObjectsByType<PrototypePile>(FindObjectsSortMode.None))
        {
            if (pile.IsOpenBox)
                continue;
            Transform mound = pile.transform.Find("Layered surface");
            if (mound == null)
                continue;
            Transform surface = mound.Find("Combined surface cards");
            if (surface == null)
                continue;

            mound.GetComponent<MeshFilter>().sharedMesh = moundMesh;
            MeshRenderer moundRenderer = mound.GetComponent<MeshRenderer>();
            MeshRenderer cardsRenderer = surface.GetComponent<MeshRenderer>();
            ConfigureBulkRenderer(moundRenderer, material);
            ConfigureBulkRenderer(cardsRenderer, material);
            surface.GetComponent<MeshFilter>().sharedMesh = WritePileCards(pile.VisualSeed, card);

            var lod = mound.gameObject.AddComponent<LODGroup>();
            lod.fadeMode = LODFadeMode.None;
            lod.SetLODs(new[]
            {
                new LOD(.14f, new Renderer[] { moundRenderer, cardsRenderer }),
                new LOD(.001f, new Renderer[] { moundRenderer })
            });
            lod.RecalculateBounds();
        }

        Object.DestroyImmediate(card);
        new GameObject(marker);
        return true;
    }

    private static Mesh BulkCardMesh()
    {
        Mesh card = Object.Instantiate(SharedBadgeBody());
        card.name = "Bulk badge atlas card";
        Vector2[] uv = card.uv;
        for (int i = 0; i < uv.Length; i++)
            uv[i] = new Vector2(.02f + uv[i].x * .96f, .55f + uv[i].y * .42f);
        card.uv = uv;
        return card;
    }

    private static DrawerStackArt CreateDrawerVariants(Mesh card)
    {
        const string path = StackArtFolder + "/Drawer Stack Variants.asset";
        var asset = AssetDatabase.LoadAssetAtPath<DrawerStackArt>(path);
        if (asset != null)
            return asset;

        asset = ScriptableObject.CreateInstance<DrawerStackArt>();
        AssetDatabase.CreateAsset(asset, path);
        var serialized = new SerializedObject(asset);
        var variants = serialized.FindProperty("stacks");
        variants.arraySize = PrototypeContainer.MaxStack;
        for (int count = 1; count <= variants.arraySize; count++)
        {
            var cards = new CombineInstance[count];
            for (int layer = 0; layer < count; layer++)
            {
                Vector3 offset = new((layer % 4 - 1.5f) * .0018f,
                    (layer + .5f) * PrototypeContainer.CardThickness, ((layer * 5) % 7 - 3) * .0012f);
                cards[layer] = new CombineInstance
                {
                    mesh = card,
                    transform = Matrix4x4.TRS(offset, Quaternion.Euler(90, -4 + layer * 13 % 9, 0), Vector3.one)
                };
            }
            var mesh = new Mesh { name = $"One stack — {count} cards" };
            mesh.CombineMeshes(cards, true, true);
            AssetDatabase.AddObjectToAsset(mesh, asset);
            variants.GetArrayElementAtIndex(count - 1).objectReferenceValue = mesh;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return asset;
    }

    private static Mesh WritePileCards(int seed, Mesh card)
    {
        var placements = new List<CombineInstance>(30);
        var random = new System.Random(seed);
        AddRing(.08f, .92f, 6);
        AddRing(.21f, .77f, 10);
        AddRing(.34f, .59f, 14);
        var mesh = new Mesh { name = $"Visible surface badges {seed}" };
        mesh.CombineMeshes(placements.ToArray(), true, true);
        string path = $"Assets/CrachaTidy/Pile Surface {seed}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        EditorUtility.CopySerialized(mesh, existing);
        Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(existing);
        return existing;

        void AddRing(float radius, float height, int count)
        {
            float phase = (float)random.NextDouble() * 360f;
            for (int i = 0; i < count; i++)
            {
                float angle = phase + i * (360f / count) + (float)random.NextDouble() * 8f;
                float radians = angle * Mathf.Deg2Rad;
                Vector3 outward = new(Mathf.Cos(radians), 0f, Mathf.Sin(radians));
                float radial = radius + ((float)random.NextDouble() - .5f) * .045f;
                Vector3 point = outward * radial + new Vector3(.03f,
                    height + ((float)random.NextDouble() - .5f) * .04f, 0f);
                Vector3 normal = (Vector3.up + outward * (.32f + radius)).normalized;
                Vector3 longEdge = Vector3.Cross(normal, outward).normalized;
                longEdge = Quaternion.AngleAxis((float)random.NextDouble() * 155f, normal) * longEdge;
                Quaternion rotation = Quaternion.LookRotation(-normal, longEdge);
                placements.Add(new CombineInstance
                {
                    mesh = card,
                    transform = Matrix4x4.TRS(point, rotation, new Vector3(1.22f, 1.32f, 1f))
                });
            }
        }
    }

    private static Texture2D CreateStackAtlas()
    {
        const string path = StackArtFolder + "/Bulk Badge Atlas.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null)
            return existing;

        const int size = 256;
        var atlas = new Texture2D(size, size, TextureFormat.RGB24, false);
        Color32[] colors =
        {
            new(221, 220, 200, 255), new(191, 208, 200, 255), new(123, 155, 147, 255),
            new(171, 166, 133, 255), new(159, 176, 187, 255), new(232, 224, 202, 255)
        };
        Color32 edge = new(101, 116, 111, 255);
        Color32 core = new(217, 221, 203, 255);
        Color32 teal = new(36, 103, 103, 255);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Color32 color;
            if (y < 128)
            {
                int line = (y * 2 + x / 7) / 11;
                int tile = (x + line * 29) & 255;
                bool seam = (y * 2 + x / 7) % 11 < 2 || tile % 36 < 2;
                color = seam ? edge : colors[(line + tile / 36) % colors.Length];
                if (!seam && tile % 36 is >= 23 and <= 26)
                    color = Color32.Lerp(color, teal, .34f);
            }
            else
            {
                int cardY = y - 128;
                color = cardY is >= 35 and <= 59 ? teal : core;
                if (x < 12 || x >= 244 || cardY < 14 || cardY >= 122)
                    color = edge;
                int prism = Mathf.Abs(x - 62) + Mathf.Abs(cardY - 83) * 2;
                if (prism is > 8 and < 18)
                    color = teal;
                // Quiet blocks imply printing at midrange without displaying a fictitious name or photo.
                if (x > 92 && x < 182 && cardY is >= 78 and <= 81)
                    color = colors[2];
            }
            atlas.SetPixel(x, y, color);
        }
        atlas.Apply();
        File.WriteAllBytes(path, atlas.EncodeToPNG());
        Object.DestroyImmediate(atlas);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.mipmapEnabled = true;
        importer.filterMode = FilterMode.Trilinear;
        importer.wrapModeU = TextureWrapMode.Repeat;
        importer.wrapModeV = TextureWrapMode.Clamp;
        importer.anisoLevel = 4;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static void ConfigureBulkRenderer(MeshRenderer renderer, Material material)
    {
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }
}
