using UnityEngine;
using UnityEngine.Rendering;

public sealed class BadgeOutline
{
    private readonly LineRenderer line;
    private readonly Material material;
    private readonly Transform home;
    private PrototypeBadge target;

    public BadgeOutline(Transform owner, string name, Color color, float width)
    {
        home = owner;
        var shape = new GameObject(name);
        shape.transform.SetParent(owner, false);
        line = shape.AddComponent<LineRenderer>();
        var template = Resources.Load<Material>("Badge Outline");
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ??
                     Shader.Find("Universal Render Pipeline/Simple Lit");
        if (template != null)
            material = new Material(template) { color = color };
        else if (shader != null)
            material = new Material(shader) { color = color };
        else
        {
            line.enabled = false;
            return;
        }
        line.sharedMaterial = material;
        line.useWorldSpace = false;
        line.loop = true;
        line.widthMultiplier = width;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.lightProbeUsage = LightProbeUsage.Off;
        line.reflectionProbeUsage = ReflectionProbeUsage.Off;
        const float depth = -.0026f;
        line.positionCount = 8;
        line.SetPositions(new Vector3[]
        {
            new(-.022f, -.046f, depth), new(.022f, -.046f, depth),
            new(.030f, -.038f, depth), new(.030f, .038f, depth),
            new(.022f, .046f, depth), new(-.022f, .046f, depth),
            new(-.030f, .038f, depth), new(-.030f, -.038f, depth)
        });
        line.enabled = false;
    }

    public void ShowOn(PrototypeBadge badge)
    {
        if (line == null || material == null || (target == badge && line.enabled == (badge != null)))
            return;
        target = badge;
        line.transform.SetParent(badge != null ? badge.transform : home, false);
        line.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        line.enabled = badge != null;
    }

    public void Dispose()
    {
        if (line != null)
            Object.Destroy(line.gameObject);
        if (material != null)
            Object.Destroy(material);
    }
}
