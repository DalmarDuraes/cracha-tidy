using CrachaTidy;
using TMPro;
using UnityEditor;
using UnityEngine;

public static partial class PrototypeRoomBuilder
{
    private static bool BuildPhaseFour(Material floor, Material wall, Material wood, Material teal, Material amber)
    {
        const string rootName = "Phase 4 Office";
        if (GameObject.Find(rootName) != null)
            return false;

        var root = new GameObject(rootName).transform;
        var archiveObject = Object.FindFirstObjectByType<PrototypeArchive>();
        var archive = new SerializedObject(archiveObject);
        var cards = archive.FindProperty("startingBadges");
        for (int i = cards.arraySize - 1; i >= 0; i--)
        {
            var card = (PrototypeBadge)cards.GetArrayElementAtIndex(i).objectReferenceValue;
            if (card == null || card.Identity.kind != BadgeKind.Player)
                continue;
            cards.GetArrayElementAtIndex(i).objectReferenceValue = null;
            cards.DeleteArrayElementAtIndex(i);
            Object.DestroyImmediate(card.gameObject);
        }

        ConfigureContainer(1, "Intake sorting drawer", GameObject.Find("Drawer"),
            (GameObject)archive.FindProperty("drawerTray").objectReferenceValue);
        Object.DestroyImmediate(GameObject.Find("Right Wall"));
        Partition(4, "Intake passage");
        Partition(12, "Archive passage");
        Partition(20, "Executive passage");
        Partition(28, "Museum entrance");
        Piece("Museum East Wall", new(36, 1.5f, 0), new(.2f, 3, 8), wall);

        Room(8, "OPEN OFFICE", floor);
        Room(16, "BASEMENT ARCHIVE", teal);
        Room(24, "EXECUTIVE STORAGE", wood);
        Room(32, "OFFICE MUSEUM", floor);
        Sign("RECORDS INTAKE", new(-1.8f, 2.4f, 3.85f), 2.9f);
        Sign("Search →", new(3.75f, 1.5f, -2.9f), 1.7f);

        Desk("Workstation A", new(6.2f, 0, 1.6f), wood);
        Desk("Workstation B", new(9.3f, 0, 1.6f), wood);
        Piece("Monitor A", new(6.2f, 1.23f, 2.05f), new(.46f, .35f, .08f), teal);
        Piece("Monitor B", new(9.3f, 1.23f, 2.05f), new(.46f, .35f, .08f), teal);
        Cabinet(10, "Desk A · staff badges", new(5.85f, .64f, 1.01f), wood);
        Cabinet(11, "Desk B · staff badges", new(8.95f, .64f, 1.01f), wood);
        ReturnStation(new(9.2f, 0, -2.65f));

        Shelving("Archive Shelf A", new(14.35f, 0, 2.17f));
        Shelving("Archive Shelf B", new(17.55f, 0, 2.17f));
        Cabinet(20, "Archive Box A · old stock", new(14.35f, .78f, 1.77f), amber);
        Cabinet(21, "Archive Box B · current employees", new(17.55f, .78f, 1.77f), amber);
        ReturnStation(new(17.8f, 0, -2.65f));

        Desk("Executive Filing Desk", new(22.25f, 0, 1.8f), wood);
        Shelving("Executive Cabinets", new(25.75f, 0, 2.15f));
        Cabinet(30, "Executive filing drawer", new(21.9f, .64f, 1.21f), wood);
        Cabinet(31, "Executive credential case", new(25.75f, .78f, 1.75f), teal);
        ReturnStation(new(23.1f, 0, -2.65f));
        GameObject door = Piece("Concealed Values Door", new(28, 1.27f, -1), new(.17f, 2.53f, 2.11f), wood, "Concealed door");
        var values = Sign("PRISMA VALUES\nAccuracy · Care · Curiosity", new(27.895f, 1.78f, -1), 1.3f);
        values.rotation = Quaternion.Euler(0, 90, 0);
        values.SetParent(door.transform, true);
        Piece("Executive Reader", new(27.84f, 1.21f, -2.32f), new(.14f, .33f, .2f), amber, "Executive reader");

        string[] museumRoles = { "Finance", "Facilities", "Design", "IT", "Badge Returns", "Sales", "Dispatch" };
        for (int index = 0; index < museumRoles.Length; index++)
        {
            Vector3 point = new(29.4f + index % 4 * 1.73f, 0, index < 4 ? 2.25f : -2.5f);
            var top = Desk($"Museum Desk {index + 1}", point, wood);
            var data = new SerializedObject(top.AddComponent<MuseumDesk>());
            data.FindProperty("deskNumber").intValue = index + 1;
            data.ApplyModifiedPropertiesWithoutUndo();
            Sign($"{index + 1}  {museumRoles[index]}", point + new Vector3(0, 1.06f, -.34f), 1.13f);
        }
        Piece("First Lost Badge Display", new(33.7f, .51f, -.26f), new(.83f, 1.02f, .6f), teal);
        Sign("FIRST LOST BADGE", new(33.7f, .82f, -.57f), 1f);
        var display = new GameObject("Museum Badge Placement").transform;
        display.SetParent(root, false);
        display.position = new(33.7f, 1.027f, -.37f);

        Piece("Founding Memo", new(31.3f, 1.41f, 3.82f), new(1.17f, .58f, .11f), wood, "Founding memo");
        Sign("FOUNDING MEMO\nHelena managed badge returns.", new(31.3f, 1.41f, 3.755f), 1.02f);
        Piece("Founding Staff Photo", new(34.05f, 1.48f, 3.82f), new(1.38f, .86f, .11f), wood, "Founding staff photo");
        var photo = new GameObject("Photo of Helena").AddComponent<SpriteRenderer>();
        photo.transform.SetParent(root, false);
        photo.transform.position = new(34.05f, 1.60f, 3.754f);
        Sign("Helena Vale · Desk 5", new(34.05f, 1.16f, 3.752f), 1.1f);
        Sign("Match the lost badge to its original desk.", new(32, 2.03f, 3.85f), 1.4f);

        var museum = new SerializedObject(root.gameObject.AddComponent<PrototypeMuseum>());
        museum.FindProperty("displaySpot").objectReferenceValue = display;
        museum.FindProperty("foundingPhoto").objectReferenceValue = photo;
        museum.ApplyModifiedPropertiesWithoutUndo();
        archive.FindProperty("museumDoor").objectReferenceValue = door.transform;
        archive.FindProperty("museum").objectReferenceValue = museum.targetObject;
        archive.ApplyModifiedPropertiesWithoutUndo();
        return true;

        GameObject Piece(string name, Vector3 point, Vector3 size, Material material, string label = null)
        {
            GameObject item = Block(name, point, size, material, label);
            item.transform.SetParent(root, true);
            return item;
        }

        Transform Sign(string value, Vector3 point, float size)
        {
            var label = new GameObject("Sign — " + value.Split('\n')[0]).AddComponent<TextMeshPro>();
            label.transform.SetParent(root, false);
            label.transform.position = point;
            label.text = value;
            label.font = TMP_Settings.defaultFontAsset;
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color32(241, 222, 172, 255);
            return label.transform;
        }

        void Room(float x, string name, Material roomFloor)
        {
            Piece(name + " Floor", new(x, -.1f, 0), new(8, .2f, 8), roomFloor);
            Piece(name + " Front Wall", new(x, 1.5f, -4), new(8, 3, .2f), wall);
            Piece(name + " Rear Wall", new(x, 1.5f, 4), new(8, 3, .2f), wall);
            Piece(name + " Sign Backing", new(x, 2.4f, 3.82f), new(4.75f, .45f, .1f), teal);
            Sign(name, new(x, 2.4f, 3.755f), 2.7f);
        }

        void Partition(float x, string name)
        {
            Piece(name + " South Wall", new(x, 1.5f, -3.05f), new(.2f, 3, 1.9f), wall);
            Piece(name + " North Wall", new(x, 1.5f, 2.05f), new(.2f, 3, 3.9f), wall);
            Piece(name + " Header", new(x, 2.79f, -1), new(.2f, .42f, 2.2f), wall);
        }

        GameObject Desk(string name, Vector3 point, Material surface)
        {
            Piece(name + " Left Leg", point + new Vector3(-.57f, .45f, 0), new(.15f, .9f, .58f), teal);
            Piece(name + " Right Leg", point + new Vector3(.57f, .45f, 0), new(.15f, .9f, .58f), teal);
            return Piece(name, point + new Vector3(0, .935f, 0), new(1.37f, .1f, .85f), surface);
        }

        void Shelving(string name, Vector3 point)
        {
            for (int row = 0; row < 3; row++)
                Piece(name + " Shelf " + (row + 1), point + new Vector3(0, .52f + row * .49f, 0),
                    new(1.9f, .08f, .64f), wood);
            Piece(name + " Left Post", point + new Vector3(-.91f, .83f, 0), new(.09f, 1.66f, .62f), teal);
            Piece(name + " Right Post", point + new Vector3(.91f, .83f, 0), new(.09f, 1.66f, .62f), teal);
        }

        void Cabinet(int id, string name, Vector3 frontPosition, Material material)
        {
            var front = Piece(name, frontPosition, new(.54f, .21f, .13f), material, "Badge drawer");
            var handle = Piece(name + " Handle", frontPosition + Vector3.back * .084f, new(.16f, .046f, .046f), teal);
            handle.transform.SetParent(front.transform, true);
            Object.DestroyImmediate(handle.GetComponent<Collider>());
            Sign(name, frontPosition + new Vector3(0, .21f, -.07f), 1f);
            var tray = Piece(name + " Tray", frontPosition + new Vector3(0, .12f, -.48f), new(.39f, .024f, .37f), teal);
            ConfigureContainer(id, name, front, tray);
        }

        void ReturnStation(Vector3 point)
        {
            Piece("Badge Return Desk", point + Vector3.up * .48f, new(1f, .96f, .72f), teal, "Badge return desk");
            Piece("Badge Return Reader", point + new Vector3(0, 1.05f, 0), new(.46f, .18f, .29f), amber, "Badge return reader");
            Sign("RETURNS", point + new Vector3(0, .75f, .371f), 1.15f).rotation = Quaternion.Euler(0, 180, 0);
        }
    }

    private static void ConfigureContainer(int id, string name, GameObject front, GameObject tray)
    {
        var group = new GameObject(name);
        tray.transform.SetParent(group.transform, true);
        front.transform.SetParent(group.transform, true);
        var container = new SerializedObject(group.AddComponent<PrototypeContainer>());
        container.FindProperty("containerId").intValue = id;
        container.FindProperty("displayName").stringValue = name;
        container.FindProperty("drawerFront").objectReferenceValue = front.transform;
        container.FindProperty("revealTray").objectReferenceValue = tray.transform;
        container.ApplyModifiedPropertiesWithoutUndo();
        tray.SetActive(false);
    }
}
