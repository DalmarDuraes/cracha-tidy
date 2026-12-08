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

    public void Configure(BadgeIdentity value)
    {
        identity = value;
        if (transform.Find("Printed face") is RectTransform existing)
        {
            ApplyFaceLayout(existing);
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
