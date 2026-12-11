using UnityEngine;
using UnityEngine.Rendering;

public sealed class BadgeSupplyShelf : MonoBehaviour
{
    [SerializeField] private PackedBadgeCarton carton;
    [SerializeField] private string label;
    [SerializeField] private int rosterSource;
    [SerializeField] private int tierIndex;
    [SerializeField] private bool trackBatchReturns = true;
    [SerializeField] private string clearedStampText = "CLEARED";
    [SerializeField] private Color clearedStampColor = new Color32(120, 230, 167, 255);
    [SerializeField, Min(.1f), Tooltip("Seconds to display a completion receipt.")]
    private float receiptSeconds = 3f;
    [SerializeField, Min(0f), Tooltip("Minimum seconds a cleared stamp remains before the bay can restock.")]
    private float minimumClearedSeconds = 2f;
    private TMPro.TextMeshPro clearedStamp;
    private float restockAvailableAt;
    internal bool CanRestock => Time.unscaledTime >= restockAvailableAt;
    internal bool TrackBatchReturns => trackBatchReturns;
    internal float ReceiptSeconds => receiptSeconds;
    internal string DisplayName => label;

    internal void SetCleared(bool cleared)
    {
        if (cleared && clearedStamp == null)
        {
            clearedStamp = new GameObject("Shelf batch stamp").AddComponent<TMPro.TextMeshPro>();
            clearedStamp.transform.SetParent(transform, true);
            clearedStamp.transform.SetPositionAndRotation(transform.TransformPoint(new(0f, 0f, -.52f)), transform.rotation);
            clearedStamp.rectTransform.sizeDelta = new(.5f, .05f);
            clearedStamp.fontSize = .63f;
            clearedStamp.alignment = TMPro.TextAlignmentOptions.Center;
            clearedStamp.color = clearedStampColor;
            clearedStamp.text = clearedStampText;
            var renderer = clearedStamp.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            clearedStamp.gameObject.SetActive(false);
        }
        if (cleared && !clearedStamp.gameObject.activeSelf)
            restockAvailableAt = Time.unscaledTime + minimumClearedSeconds;
        else if (!cleared)
            restockAvailableAt = 0f;
        if (clearedStamp != null)
            clearedStamp.gameObject.SetActive(cleared);
    }
    internal PackedBadgeCarton Carton => carton;
    internal int RosterSource => rosterSource;
    internal int TierIndex => tierIndex;

    internal string Prompt => carton.Unrevealed == 0 && carton.ReserveCount > 0
        ? CanRestock ? $"E  Request next carton  |  {label}" : $"{label}  |  CLEARED"
        : carton.IsShelved ? $"{label}  |  Aim at the carton to lift it"
        : $"{label}  |  {carton.ReserveCount:N0} reserve badges";

    internal string Interact() => carton.RequestNextCarton();

    internal static void Replace(PrototypePile legacy, PackedBadgeCarton[] templates, Material material,
        float shelfHeight, float tierSpacing, string shelfLabel, System.Action<int, int> registerSlot,
        System.Func<PackedBadgeCarton, Transform, PackedBadgeCarton> instantiateCarton = null,
        Vector3? rackPosition = null, int firstTier = 0)
    {
        var root = new GameObject(shelfLabel);
        root.transform.position = rackPosition ?? legacy.transform.position;
        float width = .56f, depth = .48f;
        foreach (var template in templates)
        {
            width = Mathf.Max(width, template.ShellSize.x + .22f);
            depth = Mathf.Max(depth, template.ShellSize.y + .12f);
            tierSpacing = Mathf.Max(tierSpacing, template.ShellHeight + .09f);
        }
        float topHeight = shelfHeight + (templates.Length - 1) * tierSpacing;
        Part("Shelf left support", new(-width * .45f, topHeight * .5f, 0f), new(.04f, topHeight, depth));
        Part("Shelf right support", new(width * .45f, topHeight * .5f, 0f), new(.04f, topHeight, depth));
        var sign = new GameObject("Supply shelf label").AddComponent<TMPro.TextMeshPro>();
        sign.transform.SetParent(root.transform, false);
        sign.transform.localPosition = new(0f, shelfHeight - .04f, -depth * .5f - .006f);
        sign.rectTransform.sizeDelta = new(width, .10f);
        sign.fontSize = .95f;
        sign.alignment = TMPro.TextAlignmentOptions.Center;
        sign.text = shelfLabel;
        for (int tier = 0; tier < templates.Length; tier++)
        {
            float height = shelfHeight + tier * tierSpacing;
            int sourceTier = firstTier + tier;
            int source = sourceTier switch
            {
                0 => legacy.PileId,
                < 3 => 1000 + legacy.PileId * 4 + sourceTier,
                _ => 3000 + legacy.PileId * 16 + sourceTier
            };
            var shelf = Part($"Shelf deck {tier + 1}", new(0f, height - .025f, 0f),
                new(width, .05f, depth)).AddComponent<BadgeSupplyShelf>();
            shelf.label = $"{shelfLabel} · tier {tier + 1}";
            shelf.rosterSource = legacy.PileId;
            shelf.tierIndex = sourceTier;
            var slot = new GameObject($"Supply shelf slot {source}").transform;
            slot.SetParent(root.transform, false);
            slot.localPosition = Vector3.up * (height + .002f);
            shelf.carton = instantiateCarton != null ? instantiateCarton(templates[tier], slot) :
                Instantiate(templates[tier], slot, false);
            shelf.carton.name = $"{shelf.label} carton";
            shelf.carton.ConfigureShelfSupply(source, slot);
            registerSlot(source, tier);
        }
        legacy.gameObject.SetActive(false);

        GameObject Part(string name, Vector3 offset, Vector3 dimensions)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = offset;
            part.transform.localScale = dimensions;
            var renderer = part.GetComponent<Renderer>();
            if (material != null)
                renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return part;
        }
    }
}
