using CrachaTidy;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed class PrototypeBadge : MonoBehaviour
{
    public const string Company = "Prisma Office Systems";
    [SerializeField] private BadgeIdentity identity;
    [SerializeField] private Sprite portrait;
    public BadgeIdentity Identity => identity;
    public Sprite Portrait => portrait;
    public string Department => identity.kind switch
    {
        BadgeKind.Ceo => "Executive",
        BadgeKind.Player => "Badge Records",
        BadgeKind.MuseumArtifact => "Office Museum",
        _ => identity.titleId switch
        {
            1 or 21 or 23 => "Records",
            2 or 19 or 24 => "Facilities",
            3 or 9 or 20 => "Finance",
            4 or 12 => "IT",
            5 or 10 or 11 or 13 => "Operations",
            6 or 22 => "Client Services",
            8 => "Design",
            14 or 15 or 17 => "Security and Compliance",
            16 => "Training",
            _ => "Office Administration"
        }
    };
    private Sprite generatedPortrait;
    private int generatedRecipe;
    private Material brassMaterial;
    private bool roomHidden;
    private bool detailed = true;
    public bool ForceDetail { get; set; }
    private PrototypeBadge badgeAbove;
    private PrototypeBadge badgeBelow;
    internal PrototypeBadge DropSupport => badgeBelow;

    public PrototypeBadge TopOfDropStack
    {
        get
        {
            PrototypeBadge top = this;
            while (top.badgeAbove != null)
                top = top.badgeAbove;
            return top;
        }
    }

    public void StackOn(PrototypeBadge support, Vector3 position)
    {
        badgeBelow = support;
        support.badgeAbove = this;
        transform.SetParent(support.transform, true);
        transform.SetPositionAndRotation(position, support.transform.rotation);
    }

    public void ClearDropSupport()
    {
        if (badgeBelow != null)
            badgeBelow.badgeAbove = null;
        badgeBelow = null;
    }

    public void SetDetail(bool enabled)
    {
        if (detailed == enabled)
            return;
        detailed = enabled;
        UpdateFaceVisibility();
    }

    public void SetRoomRendering(bool hidden)
    {
        if (roomHidden == hidden)
            return;
        roomHidden = hidden;
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
            renderer.forceRenderingOff = hidden;
        UpdateFaceVisibility();
    }

    public void Configure(BadgeIdentity value)
    {
        identity = value;
        if (transform.Find("Printed face") is RectTransform existing)
        {
            ApplyFaceLayout(existing);
            UpdateFaceVisibility();
            return;
        }
        var face = new GameObject("Printed face", typeof(RectTransform), typeof(Canvas));
        var rect = (RectTransform)face.transform;
        rect.SetParent(transform, false);
        rect.localPosition = new(0, 0, -.0019f);
        rect.localScale = Vector3.one * .0001f;
        rect.sizeDelta = new(520, 810);
        face.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        Print("PRISMA\nOFFICE SYSTEMS", 62, FontStyles.Bold);
        Print(identity.fullName, 61, FontStyles.Bold);
        Print(identity.jobTitle, 48, FontStyles.Normal, true);
        if (portrait != null)
        {
            var photo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            photo.transform.SetParent(rect, false);
            var image = photo.GetComponent<Image>();
            image.sprite = portrait;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }
        ApplyFaceLayout(rect);
        UpdateFaceVisibility();

        void Print(string value, int fontSize, FontStyles style, bool onStripe = false)
        {
            var label = new GameObject("Printed text", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(rect, false);
            var text = label.GetComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontStyle = style;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = onStripe ? Color.white : new Color32(20, 42, 47, 255);
            text.enableAutoSizing = true;
            text.fontSizeMin = 27;
            text.fontSizeMax = fontSize;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.richText = false;
            text.text = value;
            text.raycastTarget = false;
        }

    }

    private void RefreshIdentity(RectTransform face)
    {
        var labels = face.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (labels.Length == 3)
        {
            labels[0].text = $"PRISMA\nOFFICE SYSTEMS\n{Department}";
            labels[1].text = identity.fullName;
            labels[2].text = identity.jobTitle;
        }
        if (!Application.isPlaying || !detailed || roomHidden || identity.portraitId < 1 ||
            face.Find("Portrait") is not RectTransform photo)
            return;
        if (generatedRecipe != identity.portraitId)
        {
            ReleasePortrait();
            generatedPortrait = BadgePortraitCache.Acquire(identity.portraitId);
            generatedRecipe = identity.portraitId;
        }
        photo.GetComponent<Image>().sprite = generatedPortrait;
    }

    private void OnDestroy()
    {
        ReleasePortrait();
        if (brassMaterial != null)
            Destroy(brassMaterial);
    }

    public void AddBrassFrame()
    {
        if (brassMaterial != null)
            return;
        Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null)
            return;
        brassMaterial = new Material(shader) { color = new Color32(200, 146, 59, 255) };
        Strip(-.026f);
        Strip(.026f);

        void Strip(float x)
        {
            var edge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            edge.name = "Brass frame";
            edge.transform.SetParent(transform, false);
            edge.transform.localPosition = new(x, 0, -.0016f);
            edge.transform.localScale = new(.002f, .082f, .001f);
            edge.GetComponent<Renderer>().sharedMaterial = brassMaterial;
            var collider = edge.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
        }
    }

    private void ReleasePortrait()
    {
        if (generatedPortrait == null)
            return;
        BadgePortraitCache.Release(generatedRecipe);
        generatedPortrait = null;
        generatedRecipe = 0;
    }

    private void UpdateFaceVisibility()
    {
        if (transform.Find("Printed face") is not RectTransform face)
            return;
        bool show = detailed && !roomHidden;
        face.gameObject.SetActive(show);
        if (show)
            RefreshIdentity(face);
        else
            ReleasePortrait();
    }

    public void ResetForPool()
    {
        ClearDropSupport();
        SetRoomRendering(false);
        ForceDetail = false;
        SetDetail(false);
        if (brassMaterial != null)
        {
            foreach (Transform child in transform)
                if (child.name == "Brass frame")
                    Destroy(child.gameObject);
            Destroy(brassMaterial);
            brassMaterial = null;
        }
        GetComponent<Collider>().enabled = true;
    }

    public bool RefreshCompanyLogo()
    {
        return transform.Find("Printed face") is RectTransform face && ApplyFaceLayout(face);
    }

    private bool ApplyFaceLayout(RectTransform face)
    {
        bool changed = false;
        if (face.Find("Company Logo") is not RectTransform logo)
        {
            logo = (RectTransform)new GameObject("Company Logo", typeof(RectTransform), typeof(Image)).transform;
            logo.SetParent(face, false);
            var image = logo.GetComponent<Image>();
            image.sprite = Resources.Load<Sprite>("Prisma Logo");
            image.preserveAspect = true;
            image.raycastTarget = false;
            changed = true;
        }
        Place(logo, new(-151, -309), new(167, 167));
        Place(face.Find("Portrait") as RectTransform, new(0, 149), new(296, 296));
        var labels = face.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (labels.Length == 3)
        {
            Place(labels[0].rectTransform, new(73, -309), new(302, 166));
            Place(labels[1].rectTransform, new(0, -63), new(486, 107));
            Place(labels[2].rectTransform, new(0, -171), new(482, 105));
        }
        if (transform.Find("Department Stripe") is { } stripe && stripe.localPosition.y != -.0171f)
        {
            Vector3 position = stripe.localPosition;
            position.y = -.0171f;
            stripe.localPosition = position;
            changed = true;
        }
        return changed;

        void Place(RectTransform element, Vector2 center, Vector2 size)
        {
            if (element == null || (element.anchoredPosition == center && element.sizeDelta == size))
                return;
            element.anchoredPosition = center;
            element.sizeDelta = size;
            changed = true;
        }
    }
}
