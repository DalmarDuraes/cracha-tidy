using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using CrachaTidy;
using StarterAssets;
using Unity.Cinemachine;

public static partial class PrototypeRoomBuilder
{
    private const string ScenePath = "Assets/CrachaTidy/Prototype Room.unity";
    private const string MaterialFolder = "Assets/CrachaTidy/Prototype Materials";
    private const string ControllerPrefabs = "Assets/Starter Assets/Runtime/FirstPersonController/Prefabs";

    [MenuItem("Crachá Tidy/Open Prototype Room")]
    public static void Open()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (!EnsureBadgeFonts())
            return;
        EnsurePrismaLogo();
        var rosterAsset = Resources.Load<TextAsset>("Prototype Badge Roster");
        if (rosterAsset == null || JsonUtility.FromJson<BadgeRosterData>(rosterAsset.text).version < 4)
            BadgeRosterBuilder.Bake();

        var capsulePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ControllerPrefabs}/PlayerCapsule.prefab");
        var cameraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ControllerPrefabs}/MainCamera.prefab");
        var followPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ControllerPrefabs}/PlayerFollowCamera.prefab");
        if (capsulePrefab == null || cameraPrefab == null || followPrefab == null)
        {
            Debug.LogError("Import the Starter Assets first-person controller prefabs before opening the prototype.");
            return;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null)
        {
            Debug.LogError("Prototype Room requires the URP Simple Lit shader.");
            return;
        }
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/CrachaTidy", "Prototype Materials");

        Material floor = MaterialFor("Slate", new Color32(73, 88, 98, 255), shader);
        Material wall = MaterialFor("Ivory", new Color32(212, 208, 185, 255), shader);
        Material wood = MaterialFor("Oak", new Color32(141, 94, 60, 255), shader);
        Material teal = MaterialFor("Teal", new Color32(39, 111, 110, 255), shader);
        Material amber = MaterialFor("Amber", new Color32(213, 151, 69, 255), shader);

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            Scene existingScene = SceneManager.GetActiveScene();
            if (existingScene.path != ScenePath)
                existingScene = EditorSceneManager.OpenScene(ScenePath);
            bool changed = false;
            var oldPlayer = Object.FindFirstObjectByType<PrototypePlayer>();
            if (oldPlayer == null || !oldPlayer.TryGetComponent<FirstPersonController>(out _))
            {
                Vector3 spawn = oldPlayer != null ? oldPlayer.transform.position : new(0, .02f, -2.4f);
                if (oldPlayer != null)
                    Object.DestroyImmediate(oldPlayer.gameObject);
                PlacePlayer(capsulePrefab, cameraPrefab, followPrefab, spawn);
                changed = true;
            }
            if (Object.FindFirstObjectByType<PrototypeArchive>() == null)
            {
                foreach (var sample in Object.FindObjectsByType<PrototypeBadge>(FindObjectsSortMode.None))
                    Object.DestroyImmediate(sample.gameObject);
                PlaceArchive(wall, teal);
                changed = true;
            }
            changed |= PlaceStartingBadges();
            changed |= BuildPhaseFour(floor, wall, wood, teal, amber);
            changed |= BuildPhaseFiveSearch(wall, teal, shader);
            changed |= BuildPhaseFiveRooms(floor, wall, wood, teal, amber, shader);
            changed |= BuildPhaseFiveRendering(wood, teal, shader);
            changed |= BuildVisibleStackArt(shader);
            foreach (var badge in Object.FindObjectsByType<PrototypeBadge>(FindObjectsSortMode.None))
                changed |= badge.RefreshCompanyLogo();
            if (changed)
                EditorSceneManager.SaveScene(existingScene);
            AssetDatabase.SaveAssets();
            return;
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        Block("Floor", new(0, -.1f, 0), new(8, .2f, 8), floor);
        Block("Back Wall", new(0, 1.5f, 4), new(8, 3, .2f), wall);
        Block("Front Wall", new(0, 1.5f, -4), new(8, 3, .2f), wall);
        Block("Left Wall", new(-4, 1.5f, 0), new(.2f, 3, 8), wall);
        Block("Right Wall", new(4, 1.5f, 0), new(.2f, 3, 8), wall);

        Block("Search Desk", new(-2, .86f, 1.3f), new(2.2f, .14f, .95f), wood, "Search desk");
        Block("Desk Pedestal Left", new(-2.85f, .4f, 1.3f), new(.36f, .8f, .78f), teal);
        Block("Desk Pedestal Right", new(-1.15f, .4f, 1.3f), new(.36f, .8f, .78f), teal);
        Block("Drawer", new(-2.85f, .63f, .86f), new(.34f, .22f, .12f), wood, "Badge drawer");
        Block("Drawer Pull", new(-2.85f, .63f, .77f), new(.16f, .04f, .05f), amber);
        Block("Return Desk", new(2.2f, .5f, 1.35f), new(1.6f, 1f, .8f), teal, "Badge return desk");
        Block("Reader", new(2.2f, 1.1f, 1.25f), new(.52f, .2f, .34f), amber, "Badge return reader");
        Block("Exit", new(0, 1.1f, 3.82f), new(1.3f, 2.2f, .15f), teal, "Exit — badge required");
        Block("Exit Reader", new(.87f, 1.25f, 3.77f), new(.15f, .26f, .13f), amber, "Exit reader");
        PlaceArchive(wall, teal);
        PlaceStartingBadges();
        BuildPhaseFour(floor, wall, wood, teal, amber);
        BuildPhaseFiveSearch(wall, teal, shader);
        BuildPhaseFiveRooms(floor, wall, wood, teal, amber, shader);
        BuildPhaseFiveRendering(wood, teal, shader);
        BuildVisibleStackArt(shader);

        var sun = new GameObject("Prototype Light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.5f;
        sun.transform.rotation = Quaternion.Euler(52, -27, 0);

        PlacePlayer(capsulePrefab, cameraPrefab, followPrefab, new(0, .02f, -2.4f));

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
    }

    private static void EnsurePrismaLogo()
    {
        const string folder = "Assets/CrachaTidy/Resources";
        const string path = folder + "/Prisma Logo.png";
        if (AssetDatabase.LoadAssetAtPath<Sprite>(path) != null)
            return;
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/CrachaTidy", "Resources");
        const int size = 96;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = x + .5f - size / 2f;
            float v = y + .5f - size / 2f;
            float distance = Mathf.Abs(u) + Mathf.Abs(v);
            Color color = u < 0 ? new Color32(28, 89, 90, 255) : new Color32(53, 146, 137, 255);
            if (v < -Mathf.Abs(u))
                color = new Color32(206, 139, 59, 255);
            color.a = Mathf.Clamp01(41f - distance) * Mathf.Clamp01(distance - 13f);
            texture.SetPixel(x, y, color);
        }
        texture.Apply();
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.SaveAndReimport();
    }

    private static bool PlaceStartingBadges()
    {
        var archive = new SerializedObject(Object.FindFirstObjectByType<PrototypeArchive>());
        var cards = archive.FindProperty("startingBadges");
        if (cards.arraySize != 0)
            return false;
        var prefab = (PrototypeBadge)archive.FindProperty("badgePrefab").objectReferenceValue;
        Bounds table = GameObject.Find("Search Desk").GetComponent<BoxCollider>().bounds;
        var roster = BadgeRoster.Load();
        cards.arraySize = 6;
        for (int slot = 0; slot < cards.arraySize; slot++)
        {
            int id = slot + 1;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject);
            instance.name = $"Desk Badge {id}";
            Vector3 position = new(table.center.x + (slot % 3 - 1) * .19f, table.max.y + .006f,
                    table.min.z + .13f + slot / 3 * .16f);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, (slot % 3 - 1) * 12f, 0f));
            var badge = instance.GetComponent<PrototypeBadge>();
            badge.Configure(roster.Get(id));
            PrefabUtility.RecordPrefabInstancePropertyModifications(badge);
            cards.GetArrayElementAtIndex(slot).objectReferenceValue = badge;
        }
        archive.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    private static bool EnsureBadgeFonts()
    {
        if (Resources.Load<TMPro.TMP_Settings>("TMP Settings") != null)
            return true;
        var uiPackage = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
        if (uiPackage == null)
            return false;
        string essentials = System.IO.Path.Combine(uiPackage.resolvedPath,
            "Package Resources", "TMP Essential Resources.unitypackage");
        if (!System.IO.File.Exists(essentials))
        {
            Debug.LogError("TextMesh Pro Essential Resources could not be found in the uGUI package.");
            return false;
        }
        AssetDatabase.ImportPackage(essentials, false);
        return true;
    }

    private static void PlacePlayer(GameObject capsulePrefab, GameObject cameraPrefab, GameObject followPrefab, Vector3 spawn)
    {
        var player = (GameObject)PrefabUtility.InstantiatePrefab(capsulePrefab);
        player.name = "Player";
        player.transform.SetPositionAndRotation(spawn, Quaternion.identity);
        var controller = player.GetComponent<FirstPersonController>();
        Transform eye = controller.CinemachineCameraTarget.transform;
        eye.localPosition = new(0, 1.65f, 0);

        var main = (GameObject)PrefabUtility.InstantiatePrefab(cameraPrefab);
        main.transform.SetPositionAndRotation(eye.position, eye.rotation);
        var gameplayCamera = main.GetComponent<Camera>();
        gameplayCamera.useOcclusionCulling = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(gameplayCamera);
        var follow = (GameObject)PrefabUtility.InstantiatePrefab(followPrefab);
        follow.transform.SetPositionAndRotation(eye.position, eye.rotation);
        follow.GetComponent<CinemachineCamera>().Follow = eye;
        var noise = follow.GetComponent<CinemachineBasicMultiChannelPerlin>();
        if (noise != null)
            noise.AmplitudeGain = 0f;

        var interaction = new SerializedObject(player.AddComponent<PrototypePlayer>());
        interaction.FindProperty("view").objectReferenceValue = gameplayCamera;
        interaction.ApplyModifiedPropertiesWithoutUndo();
        foreach (GameObject instance in new[] { player, main, follow })
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            foreach (var component in instance.GetComponentsInChildren<Component>())
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }
    }

    private static void PlaceArchive(Material plastic, Material stripe)
    {
        GameObject drawer = GameObject.Find("Drawer");
        GameObject pull = GameObject.Find("Drawer Pull");
        pull.transform.SetParent(drawer.transform, true);
        Object.DestroyImmediate(pull.GetComponent<Collider>());
        GameObject wall = GameObject.Find("Back Wall");
        wall.transform.position = new(-2.36f, 1.5f, 4f);
        wall.transform.localScale = new(3.28f, 3f, .2f);
        Block("Exit Wall Right", new(2.36f, 1.5f, 4f), new(3.28f, 3f, .2f), plastic);
        Block("Exit Header", new(0, 2.64f, 4f), new(1.44f, .72f, .2f), plastic);
        Block("Landing", new(0, -.1f, 5.1f), new(2.5f, .2f, 2.2f), stripe);
        Block("Landing Barrier", new(0, .65f, 6.2f), new(2.5f, 1.3f, .2f), plastic);
        Block("Landing Left", new(-1.23f, .65f, 5.1f), new(.14f, 1.3f, 2.2f), plastic);
        Block("Landing Right", new(1.23f, .65f, 5.1f), new(.14f, 1.3f, 2.2f), plastic);
        Block("Sliding Drawer Tray", drawer.transform.position + new Vector3(0, .125f, -.375f),
            new(.36f, .024f, .37f), stripe);
        GameObject drawerTray = GameObject.Find("Sliding Drawer Tray");
        drawerTray.SetActive(false);
        var archive = new SerializedObject(new GameObject("Prototype Archive").AddComponent<PrototypeArchive>());
        archive.FindProperty("badgePrefab").objectReferenceValue = CreateBadge(plastic, stripe).GetComponent<PrototypeBadge>();
        archive.FindProperty("drawer").objectReferenceValue = drawer.transform;
        archive.FindProperty("exitDoor").objectReferenceValue = GameObject.Find("Exit").transform;
        archive.FindProperty("drawerTray").objectReferenceValue = drawerTray;
        archive.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateBadge(Material plastic, Material stripe)
    {
        const string path = "Assets/CrachaTidy/Archive Badge.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing;

        var root = new GameObject("Prototype Badge");
        var badge = new SerializedObject(root.AddComponent<PrototypeBadge>());
        var identity = badge.FindProperty("identity");
        identity.FindPropertyRelative("badgeId").intValue = 1;
        identity.FindPropertyRelative("containerId").intValue = 1;
        identity.FindPropertyRelative("titleId").intValue = 1;
        identity.FindPropertyRelative("portraitId").intValue = 1;
        identity.FindPropertyRelative("fullName").stringValue = "Rita Azevedo";
        identity.FindPropertyRelative("jobTitle").stringValue = "Records Technician";
        badge.FindProperty("portrait").objectReferenceValue = CreatePortrait();
        badge.ApplyModifiedPropertiesWithoutUndo();

        CardPart("Plastic", new(0, -.006f, 0), new(.054f, .074f, .0025f), plastic);
        CardPart("Top Rim", new(0, .040f, 0), new(.054f, .006f, .0025f), plastic);
        CardPart("Left Shoulder", new(-.017f, .034f, 0), new(.020f, .006f, .0025f), plastic);
        CardPart("Right Shoulder", new(.017f, .034f, 0), new(.020f, .006f, .0025f), plastic);
        CardPart("Department Stripe", new(0, -.030f, -.0015f), new(.053f, .016f, .0005f), stripe);
        var picker = root.AddComponent<BoxCollider>();
        picker.size = new(.054f, .086f, .004f);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;

        void CardPart(string name, Vector3 point, Vector3 size, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = point;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(part.GetComponent<Collider>());
        }
    }

    private static Sprite CreatePortrait()
    {
        const string path = "Assets/CrachaTidy/Prototype Portrait.png";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null)
            return existing;
        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int offset = x - 16;
            Color32 color = new(179, 209, 202, 255);
            if (y < 10 && Mathf.Abs(offset) < 13)
                color = new(35, 102, 114, 255);
            if (offset * offset + (y - 18) * (y - 18) < 100)
                color = y > 22 ? new(66, 42, 35, 255) : new(202, 143, 104, 255);
            if (y == 18 && (x == 12 || x == 20))
                color = new(47, 34, 32, 255);
            texture.SetPixel(x, y, color);
        }
        texture.Apply();
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Material MaterialFor(string name, Color color, Shader shader)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
            return existing;
        var material = new Material(shader) { color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static GameObject Block(string name, Vector3 center, Vector3 size, Material material, string label = null)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.position = center;
        block.transform.localScale = size;
        block.GetComponent<Renderer>().sharedMaterial = material;
        if (label == null)
            return block;
        var target = new SerializedObject(block.AddComponent<PrototypeInteraction>());
        target.FindProperty("label").stringValue = label;
        target.ApplyModifiedPropertiesWithoutUndo();
        return block;
    }
}
