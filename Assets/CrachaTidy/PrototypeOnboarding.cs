using CrachaTidy;
using UnityEngine;

public sealed class PrototypeOnboarding
{
    // These are name traditions for suggestions, not employee nationality assignments.
    private static readonly (string[] Given, string[] Family)[] NamePools =
    {
        (new[] { "Avery", "Jordan", "Taylor", "Maya", "Morgan", "Elijah", "Mason", "Zoe" },
         new[] { "Brooks", "Bennett", "Carter", "Hayes", "Reed", "Sullivan", "Washington", "Parker" }),
        (new[] { "Camille", "Émile", "Maëlle", "Olivier", "Elliot", "Noah", "Sophie", "Léa" },
         new[] { "Bouchard", "Côté", "Dubois", "Gagnon", "Lavoie", "Roy", "Tremblay", "Campbell" }),
        (new[] { "Alice", "Arthur", "Beatrice", "Florence", "Henry", "Imogen", "Oliver", "Poppy" },
         new[] { "Atkinson", "Clarke", "Fletcher", "Hughes", "Mills", "Shaw", "Turner", "Whitaker" }),
        (new[] { "Alejandra", "Camila", "Diego", "Emiliano", "Lucía", "Mateo", "Renata", "Valeria" },
         new[] { "Aguilar", "Cabrera", "García", "Méndez", "Morales", "Reyes", "Santiago", "Vargas" }),
        (new[] { "Amélia", "Beatriz", "Florencia", "Ignacio", "Júlia", "Mateus", "Rafael", "Vitória" },
         new[] { "Almeida", "Brito", "Cardoso", "Fonseca", "Oliveira", "Pereira", "Rojas", "Silva" }),
        (new[] { "Amélie", "Anika", "Chiara", "Ingrid", "Jakub", "Luca", "Marta", "Nikos" },
         new[] { "Bernard", "Bianchi", "Costa", "Hansen", "Kowalski", "Martin", "Novák", "Schneider" })
    };

    private readonly PrototypeArchive archive;
    private readonly Camera view;
    private readonly int[] options = new int[PortraitArt.Options.Length];
    private PrototypeBadge preview;
    private string playerName = "Alex Costa";
    private string jobTitle = BadgeRoster.DefaultPlayerTitle;
    private string error;
    private bool editing;
    private Vector2 optionScroll;

    public bool Open => preview != null;
    public bool Editing => editing;

    public PrototypeOnboarding(PrototypeArchive archive, Camera view)
    {
        this.archive = archive;
        this.view = view;
    }

    public void Show(bool create)
    {
        editing = create;
        preview = Object.Instantiate(archive.BadgePrefab, view.transform, false);
        preview.name = create ? "Character creator badge preview" : "Onboarding badge reference";
        preview.GetComponent<Collider>().enabled = false;
        preview.ForceDetail = true;
        Object.FindFirstObjectByType<PrototypeRoomVisibility>()?.Register(preview);
        preview.transform.localRotation = Quaternion.identity;
        preview.transform.localScale = Vector3.one * 1.45f;
        preview.transform.localPosition = view.transform.InverseTransformPoint(
            view.ViewportToWorldPoint(new Vector3(.74f, .52f, .28f)));
        Refresh();
    }

    public void Close()
    {
        if (preview != null)
        {
            preview.gameObject.SetActive(false);
            Object.Destroy(preview.gameObject);
            preview = null;
        }
    }

    public bool Draw()
    {
        float width = Mathf.Min(390, Screen.width * .46f);
        const float row = 29;
        float contentHeight = options.Length * row;
        float scrollHeight = Mathf.Clamp(Screen.height - 273, row * 2, contentHeight);
        Rect panel = new(14, 14, width, editing ? 241 + scrollHeight : 151);
        GUI.Box(panel, GUIContent.none);

        const float left = 26;
        float right = panel.xMax - 12;
        float inner = right - left;
        GUI.Label(new Rect(left, 25, inner, 26), editing ? "PRISMA — CREATE YOUR BADGE" : "PRISMA — ONBOARDING SLIP");
        if (!editing)
        {
            GUI.Label(new Rect(left, 55, inner, 24), archive.Roster.Get(PrototypeArchive.PlayerBadgeId).fullName);
            GUI.Label(new Rect(left, 79, inner, 24), archive.Roster.Get(PrototypeArchive.PlayerBadgeId).jobTitle);
            GUI.Label(new Rect(left, 104, inner, 24), "Find this badge and take it to the exit reader.");
            return GUI.Button(new Rect(left, 132, inner, 23), "Close reference");
        }

        GUI.Label(new Rect(left, 54, inner, 22), "Full name");
        const float nameButtonWidth = 113;
        string editedName = GUI.TextField(new Rect(left, 77, inner - nameButtonWidth - 6, 24), playerName, 40);
        if (editedName != playerName)
        {
            playerName = editedName;
            error = null;
            Refresh();
        }
        if (GUI.Button(new Rect(right - nameButtonWidth, 77, nameButtonWidth, 24), "Randomize name"))
        {
            GUI.FocusControl(null);
            RandomizeName();
        }
        GUI.Label(new Rect(left, 106, inner, 22), "Job title");
        string editedTitle = GUI.TextField(new Rect(left, 129, inner, 24), jobTitle, 48);
        if (editedTitle != jobTitle)
        {
            jobTitle = editedTitle;
            error = null;
            Refresh();
        }
        if (GUI.Button(new Rect(left, 162, inner, 25), "Randomize appearance"))
        {
            for (int i = 0; i < options.Length; i++)
            {
                int count = PortraitArt.Count(i);
                options[i] = (options[i] + Random.Range(1, count)) % count;
            }
            error = null;
            Refresh();
        }

        const float scrollTop = 195;
        float optionWidth = inner - 19;
        optionScroll = GUI.BeginScrollView(new Rect(left, scrollTop, inner, scrollHeight), optionScroll,
            new Rect(0, 0, optionWidth, contentHeight));
        for (int i = 0; i < options.Length; i++)
        {
            float y = i * row;
            GUI.Label(new Rect(0, y, optionWidth - 102, row - 3), PortraitArt.Options[i]);
            int delta = 0;
            if (GUI.Button(new Rect(optionWidth - 100, y, 27, row - 3), "<")) delta = -1;
            if (GUI.Button(new Rect(optionWidth - 27, y, 27, row - 3), ">")) delta = 1;
            if (delta != 0)
            {
                int count = PortraitArt.Count(i);
                options[i] = (options[i] + delta + count) % count;
                error = null;
                Refresh();
            }
            GUI.Label(new Rect(optionWidth - 69, y, 42, row - 3), $"{options[i] + 1}/{PortraitArt.Count(i)}");
        }
        GUI.EndScrollView();

        float buttonY = scrollTop + scrollHeight + 8;
        if (GUI.Button(new Rect(left, buttonY, inner, 26), "Confirm badge"))
        {
            if (archive.Roster.TryConfirm(playerName, PortraitArt.Encode(options), jobTitle, out error))
            {
                archive.ApplyRoster();
                return true;
            }
        }
        if (!string.IsNullOrEmpty(error))
        {
            var wrapped = new GUIStyle(GUI.skin.label) { wordWrap = true };
            GUI.Label(new Rect(left, buttonY + 29, inner, 44), error, wrapped);
        }
        return false;
    }

    private void RandomizeName()
    {
        var pool = NamePools[Random.Range(0, NamePools.Length)];
        int count = pool.Given.Length * pool.Family.Length;
        int combination = Random.Range(0, count);
        string candidate = Candidate(combination);
        if (BadgeRoster.NameKey(candidate) == BadgeRoster.NameKey(playerName))
            candidate = Candidate((combination + 1) % count);
        playerName = candidate;
        error = null;
        Refresh();

        string Candidate(int index) =>
            $"{pool.Given[index % pool.Given.Length]} {pool.Family[index / pool.Given.Length]}";
    }

    private void Refresh()
    {
        BadgeIdentity identity = archive.Roster.Get(PrototypeArchive.PlayerBadgeId);
        if (editing)
        {
            identity.fullName = playerName;
            identity.portraitId = PortraitArt.Encode(options);
            identity.jobTitle = string.IsNullOrWhiteSpace(jobTitle) ? BadgeRoster.DefaultPlayerTitle : jobTitle;
        }
        preview.Configure(identity);
        if (archive.BrassUnlocked)
            preview.AddBrassFrame();
    }
}
