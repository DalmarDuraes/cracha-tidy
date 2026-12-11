using UnityEngine;
using UnityEngine.Rendering;

public sealed class CartonAutoFeeder : MonoBehaviour
{
    private PrototypeArchive archive;
    private Vector3 dockPosition;
    private float dockReach;
    private float interval;
    private float nextScan;
    private bool paused;
    internal bool Paused { get => paused; set => paused = value; }
    private string status = "Place a carton on the feeder pad";

    public string Prompt => !archive.HasSkill(BadgeSkill.CartonAutoFeeder)
        ? "Carton Auto Feeder locked"
        : paused || archive.FindFeederCarton(dockPosition, dockReach) is { FeederSuspended: true }
            ? "E  Resume carton feeder" : $"E  Pause feeder  |  {status}";

    internal static CartonAutoFeeder Create(PrototypeArchive archive, Vector3 position, Vector3 dockOffset, float reach, float interval)
    {
        var root = new GameObject("Carton Auto Feeder");
        root.transform.position = position;
        var feeder = root.AddComponent<CartonAutoFeeder>();
        feeder.archive = archive;
        feeder.dockPosition = position + dockOffset;
        feeder.dockReach = reach;
        feeder.interval = Mathf.Max(.1f, interval);

        Material readerMaterial = null;
        foreach (var target in FindObjectsByType<PrototypeInteraction>(FindObjectsSortMode.None))
        {
            if (target.Label != "Badge return reader" || !target.TryGetComponent(out Renderer renderer))
                continue;
            readerMaterial = renderer.sharedMaterial;
            break;
        }
        AddPart("Feeder pedestal", position + Vector3.up * .43f, new(.30f, .86f, .29f), true);
        AddPart("Feeder scanner", position + Vector3.up * .93f, new(.42f, .14f, .33f), true);
        AddPart("Carton feeder pad", feeder.dockPosition + Vector3.up * .004f, new(.62f, .008f, .58f), false);
        return feeder;

        void AddPart(string label, Vector3 center, Vector3 scale, bool solid)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = label;
            part.transform.SetParent(root.transform, false);
            part.transform.position = center;
            part.transform.localScale = scale;
            var renderer = part.GetComponent<Renderer>();
            if (readerMaterial != null)
                renderer.sharedMaterial = readerMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            part.GetComponent<Collider>().enabled = solid;
        }
    }

    public string Interact()
    {
        if (!archive.HasSkill(BadgeSkill.CartonAutoFeeder))
            return "Unlock Carton Auto Feeder in the skill tree.";
        var carton = archive.FindFeederCarton(dockPosition, dockReach);
        if (carton is { IsClosing: true })
            return "Wait for the carton to finish closing.";
        if (carton is { FeederSuspended: true })
        {
            carton.FeederSuspended = false;
            paused = false;
        }
        else
            paused = !paused;
        nextScan = Time.time + interval;
        return paused ? "Carton feeder paused." : "Carton feeder ready.";
    }

    internal bool IsDocked(PackedBadgeCarton carton) => archive.FindFeederCarton(dockPosition, dockReach) == carton;

    private void Update()
    {
        if (!archive.Roster.Confirmed || !archive.HasSkill(BadgeSkill.CartonAutoFeeder) || paused || Time.time < nextScan)
            return;
        nextScan = Time.time + interval;
        var carton = archive.FindFeederCarton(dockPosition, dockReach);
        if (carton == null)
            status = "Place a carton on the feeder pad";
        else if (carton.IsClosing || carton.FeederSuspended)
            status = "Carton closed for handling";
        else if (carton.Unrevealed == 0)
            status = "Carton empty";
        else if (carton.IsOpening)
            status = "Opening carton";
        else if (!carton.IsOpen)
            status = carton.TryOpen() ? "Opening carton" : "Clear space around the carton lid";
        else
            status = carton.TryFeedNext()
                ? $"Scanned one badge  |  {carton.Unrevealed} remaining"
                : $"Check carton manually  |  {carton.Unrevealed} remaining";
    }
}
