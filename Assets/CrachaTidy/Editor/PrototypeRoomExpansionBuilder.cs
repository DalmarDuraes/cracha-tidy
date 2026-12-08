using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class PrototypeRoomBuilder
{
    private static bool BuildPhaseFiveRooms(Material floor, Material wall, Material wood, Material teal, Material amber, Shader shader)
    {
        if (Object.FindFirstObjectByType<PrototypeRoomVisibility>() != null)
            return false;

        var root = new GameObject("Phase 5.2 Search Rooms").transform;
        var rooms = new List<PrototypeRoomVisibility.Room>();
        var doorways = new List<PrototypeRoomVisibility.Doorway>();
        var mesh = SearchPileMesh();
        var layers = MaterialFor("Layered Badge Piles", Color.white, shader);
        AddRoom("Records Intake", 0, 0);
        AddRoom("Open Office", 8, 0);
        AddRoom("Basement Archive", 16, 0);
        AddRoom("Executive Storage", 24, 0);
        AddBranch(0, "Intake Sorting Bay", 0, -8, 1.45f, "Incoming mail tubs", "Sorting table drawer", teal);
        AddBranch(1, "Mailroom", 8, 8, 6.55f, "Unclaimed envelopes", "Mail slots drawer", amber);
        AddBranch(1, "HR Records", 8, -8, 9.45f, "Onboarding folders", "Personnel cabinet", wood);
        AddBranch(2, "Archive Vault", 16, 8, 17.45f, "Overflow archive bins", "Reserve archive drawer", teal);
        AddBranch(3, "Executive Staging", 24, 8, 22.55f, "Meeting and visitor returns", "Briefing room drawer", amber);
        AddRoom("Office Museum", 32, 0);

        for (int i = 0; i < 3; i++)
            doorways.Add(Portal(i, i + 1, new(4f + i * 8f, 1.29f, -1f), new(.23f, 2.55f, 2.18f)));
        doorways.Add(Portal(3, 9, new(28, 1.29f, -1), new(.23f, 2.55f, 2.18f), true));

        var visibility = new SerializedObject(root.gameObject.AddComponent<PrototypeRoomVisibility>());
        var roomArray = visibility.FindProperty("rooms");
        roomArray.arraySize = rooms.Count;
        for (int i = 0; i < rooms.Count; i++)
        {
            var entry = roomArray.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("name").stringValue = rooms[i].name;
            entry.FindPropertyRelative("bounds").boundsValue = rooms[i].bounds;
        }

        var portalArray = visibility.FindProperty("doorways");
        portalArray.arraySize = doorways.Count;
        for (int i = 0; i < doorways.Count; i++)
        {
            var entry = portalArray.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("a").intValue = doorways[i].a;
            entry.FindPropertyRelative("b").intValue = doorways[i].b;
            entry.FindPropertyRelative("opening").boundsValue = doorways[i].opening;
            entry.FindPropertyRelative("museumLock").boolValue = doorways[i].museumLock;
        }
        visibility.ApplyModifiedPropertiesWithoutUndo();
        return true;

        void AddRoom(string name, float x, float z)
        {
            rooms.Add(new PrototypeRoomVisibility.Room
            {
                name = name,
                bounds = new Bounds(new Vector3(x, 1.6f, z), new Vector3(8.01f, 3.5f, 8.01f))
            });
        }

        void AddBranch(int parent, string name, float x, float z, float gateX, string pileLabel, string drawerLabel, Material accent)
        {
            int roomId = rooms.Count;
            int branchIndex = roomId - 4;
            AddRoom(name, x, z);
            float direction = Mathf.Sign(z);
            float gateZ = z - direction * 4;
            var room = new GameObject(name).transform;
            room.SetParent(root, false);
            // Rooms use their own world-space footprints; doorways line up with the edited parent wall.
            var oldWall = FindBranchWall(x, gateZ);
            if (oldWall == null)
                throw new InvalidOperationException($"Missing office wall at {x}, {gateZ} for {name}.");
            Object.DestroyImmediate(oldWall);

            Piece("Floor", new(x, -.1f, z), new(8, .2f, 8), floor);
            Piece("Far Wall", new(x, 1.5f, z + direction * 4), new(8, 3, .2f), wall);
            Piece("Left Wall", new(x - 4, 1.5f, z), new(.2f, 3, 8), wall);
            Piece("Right Wall", new(x + 4, 1.5f, z), new(.2f, 3, 8), wall);
            const float halfWidth = .97f;
            AddWallSegment(x - 4, gateX - halfWidth);
            AddWallSegment(gateX + halfWidth, x + 4);
            Piece("Doorway Header", new(gateX, 2.74f, gateZ), new(halfWidth * 2, .52f, .21f), wall);
            doorways.Add(Portal(parent, roomId, new(gateX, 1.24f, gateZ), new(halfWidth * 2, 2.48f, .23f)));

            Sign(name.ToUpperInvariant(), new(gateX, 2.65f, gateZ - direction * .12f), direction > 0 ? 0 : 180, 1.45f);
            Sign(name.ToUpperInvariant(), new(x, 2.3f, z + direction * 3.7f), direction > 0 ? 0 : 180, 2.9f);

            // Room-specific props give each search branch a distinct route and silhouette.
            switch (branchIndex)
            {
                case 0:
                    Piece("Sorting island", new(x - 2.05f, .49f, z + 1.2f), new(1.7f, .98f, .72f), accent);
                    Piece("Incoming mail tub", new(x - 2.05f, 1.11f, z + 1.2f), new(.75f, .26f, .48f), amber);
                    break;
                case 1:
                    for (int row = 0; row < 3; row++)
                    for (int col = 0; col < 4; col++)
                        Piece("Mail slot", new(x + 1.7f + col * .4f, .52f + row * .42f, z + 2.48f),
                            new(.33f, .34f, .47f), (row + col) % 2 == 0 ? wood : teal);
                    break;
                case 2:
                    for (int col = 0; col < 3; col++)
                        Piece("Personnel file cabinet", new(x - 2.85f + col * .65f, .72f, z - 2.25f),
                            new(.55f, 1.44f, .55f), col == 1 ? accent : teal);
                    break;
                case 3:
                    for (int level = 0; level < 3; level++)
                        Piece("Archive shelving", new(x - 2.38f, .38f + level * .55f, z + 2.15f),
                            new(1.6f, .1f, .68f), wood);
                    Piece("Vault shelf post", new(x - 3.17f, .85f, z + 2.15f), new(.09f, 1.7f, .61f), teal);
                    Piece("Vault shelf post", new(x - 1.59f, .85f, z + 2.15f), new(.09f, 1.7f, .61f), teal);
                    break;
                case 4:
                    Piece("Briefing table", new(x + 2.23f, .8f, z + 2.15f), new(1.65f, .13f, .87f), wood);
                    Piece("Briefing table pedestal", new(x + 2.23f, .37f, z + 2.15f), new(.46f, .74f, .49f), teal);
                    break;
            }

            float cabinetX = x + 2.1f;
            float cabinetZ = z + .6f;
            Piece("Search cabinet", new(cabinetX, .49f, cabinetZ), new(.88f, .98f, .67f), wood);
            var front = Piece(drawerLabel, new(cabinetX, .74f, cabinetZ - .36f), new(.59f, .22f, .12f), accent, "Badge drawer");
            var tray = Piece(drawerLabel + " tray", new(cabinetX, .85f, cabinetZ - .78f), new(.38f, .024f, .37f), teal);
            ConfigureContainer(40 + branchIndex, drawerLabel, front, tray);
            var drawer = front.GetComponentInParent<PrototypeContainer>();
            drawer.transform.SetParent(room, true);
            AddDrawerStack(drawer, wall);

            AddSearchPile(room, 140 + branchIndex, name + " pile", pileLabel, new(x - .9f, 0, z - .35f), teal, mesh, layers);
            if (branchIndex == 1 || branchIndex == 3)
            {
                Piece("Badge return desk", new(x + 2.53f, .48f, z - 2.37f), new(.99f, .96f, .68f), teal, "Badge return desk");
                Piece("Badge return reader", new(x + 2.53f, 1.05f, z - 2.37f), new(.43f, .18f, .28f), amber, "Badge return reader");
            }

            void AddWallSegment(float from, float to)
            {
                Piece("Doorway Side Wall", new((from + to) * .5f, 1.5f, gateZ),
                    new(to - from, 3, .21f), wall);
            }

            GameObject Piece(string label, Vector3 point, Vector3 size, Material material, string interaction = null)
            {
                var item = Block(name + " " + label, point, size, material, interaction);
                item.transform.SetParent(room, true);
                return item;
            }

            void Sign(string label, Vector3 point, float yaw, float size)
            {
                var board = Piece("Sign Backing", point + (yaw == 0 ? Vector3.forward : Vector3.back) * .02f,
                    new(size * 1.41f, .31f, .085f), teal);
                var text = new GameObject(label).AddComponent<TextMeshPro>();
                text.transform.SetParent(board.transform, true);
                text.transform.SetPositionAndRotation(point + (yaw == 0 ? Vector3.back : Vector3.forward) * .03f,
                    Quaternion.Euler(0, yaw, 0));
                text.text = label;
                text.font = TMP_Settings.defaultFontAsset;
                text.fontSize = size;
                text.fontStyle = FontStyles.Bold;
                text.alignment = TextAlignmentOptions.Center;
                text.color = new Color32(240, 226, 184, 255);
            }
        }
    }

    private static GameObject FindBranchWall(float x, float z)
    {
        foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            Transform item = renderer.transform;
            if (Mathf.Abs(item.position.x - x) < .02f && Mathf.Abs(item.position.z - z) < .02f &&
                item.name.EndsWith("Wall", StringComparison.Ordinal) && item.localScale.x > 7.9f)
                return item.gameObject;
        }
        return null;
    }

    private static PrototypeRoomVisibility.Doorway Portal(int a, int b, Vector3 center, Vector3 size, bool museum = false)
    {
        return new PrototypeRoomVisibility.Doorway { a = a, b = b, opening = new Bounds(center, size), museumLock = museum };
    }
}
