using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class PrototypePlayer : MonoBehaviour
{
    [SerializeField] private Camera view;
    private FirstPersonController locomotion;
    private StarterAssetsInputs inputs;
    private PrototypeArchive archive;
    private PrototypeBadge held;
    private Transform grip;
    private bool inspecting;
    private string feedback;
    private float feedbackUntil;

    private void Awake()
    {
        locomotion = GetComponent<FirstPersonController>();
        inputs = GetComponent<StarterAssetsInputs>();
        archive = FindFirstObjectByType<PrototypeArchive>();
        grip = new GameObject("Badge grip").transform;
        grip.SetParent(view.transform, false);
        CreateHand();
        grip.gameObject.SetActive(false);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard == null || mouse == null)
            return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (inspecting)
                SetInspection(false);
            else
                SetCursor(false);
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (mouse.leftButton.wasPressedThisFrame)
                SetCursor(true);
            return;
        }

        if (keyboard.fKey.wasPressedThisFrame && held != null)
            SetInspection(!inspecting);
        if (archive == null)
            return;

        if (keyboard.qKey.wasPressedThisFrame && held != null)
        {
            if (archive.TryStow(held, out string message))
            {
                Destroy(held.gameObject);
                ClearGrip();
            }
            Report(message);
        }

        if (keyboard.eKey.wasPressedThisFrame)
            Interact();
    }

    private void Interact()
    {
        Transform eye = view.transform;
        int mask = Physics.DefaultRaycastLayers & ~(1 << gameObject.layer);
        if (gameObject.layer == 0)
            mask = Physics.DefaultRaycastLayers;
        if (!Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, 2.3f, mask, QueryTriggerInteraction.Ignore))
        {
            Report(held == null ? "Nothing in reach" : "Aim at a flat surface to put down the badge");
            return;
        }

        if (hit.collider.GetComponentInParent<PrototypeInteraction>() is { } target)
        {
            switch (target.Label)
            {
                case "Badge drawer":
                    Report(archive.ToggleDrawer());
                    return;
                case "Badge return desk":
                case "Badge return reader":
                    string receipt = archive.Deposit(held, out bool consumed);
                    if (consumed)
                    {
                        Destroy(held.gameObject);
                        ClearGrip();
                    }
                    Report(receipt);
                    return;
                case "Exit reader":
                case "Exit — badge required":
                    Report(archive.Swipe(held));
                    return;
            }
        }

        var badge = hit.collider.GetComponentInParent<PrototypeBadge>();
        if (held == null && badge != null)
        {
            if (archive.TrayCount >= PrototypeArchive.TrayCapacity)
            {
                Report("Tray full — visit the return desk first");
                return;
            }
            archive.RemoveFromDrawer(badge);
            held = badge;
            held.GetComponent<Collider>().enabled = false;
            held.transform.SetParent(grip, false);
            held.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            grip.gameObject.SetActive(true);
            SetInspection(false);
            Report("F Inspect   |   Q Stow   |   E Put down");
        }
        else if (held != null && badge == null && Vector3.Dot(hit.normal, Vector3.up) > .9f)
        {
            held.transform.SetParent(null, true);
            held.transform.SetPositionAndRotation(hit.point + Vector3.up * .004f, Quaternion.Euler(90, 0, 0));
            held.GetComponent<Collider>().enabled = true;
            ClearGrip();
            Report("Badge put down");
        }
        else
        {
            Report(held == null ? "Aim at a badge to pick it up" : "Aim at a clear, flat surface");
        }
    }

    private void ClearGrip()
    {
        held = null;
        inspecting = false;
        grip.gameObject.SetActive(false);
    }

    private void SetInspection(bool focused)
    {
        inspecting = focused;
        grip.SetLocalPositionAndRotation(focused ? new Vector3(0, 0, .32f) : new Vector3(.16f, -.12f, .36f),
            focused ? Quaternion.identity : Quaternion.Euler(-9, -14, -12));
    }

    private void SetCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        if (inputs != null)
            inputs.cursorLocked = locked;
        SetMovement(locked);
    }

    private void SetMovement(bool enabled)
    {
        if (inputs != null)
        {
            inputs.cursorInputForLook = enabled;
            inputs.look = Vector2.zero;
        }
        if (locomotion != null)
            locomotion.enabled = enabled;
    }

    private void OnDisable() => Cursor.lockState = CursorLockMode.None;

    private void Report(string message)
    {
        feedback = message;
        feedbackUntil = Time.unscaledTime + 4f;
    }

    private void OnGUI()
    {
        string controls = inspecting ? "WASD Move   |   E Interact   |   F or Esc Lower badge" : Cursor.lockState == CursorLockMode.Locked
            ? "WASD Move   |   E Interact / Put down   |   F Inspect   |   Q Stow"
            : "Click to capture the mouse";
        GUI.Label(new Rect(16, 14, 620, 24), controls);
        if (archive != null)
        {
            string pocket = archive.HasPlayerBadge ? "   |   Your badge in pocket" : "";
            int occupied = archive.TrayCount + (held != null ? 1 : 0);
            string carry = held != null ? " (includes held badge)" : "";
            GUI.Label(new Rect(16, 38, 740, 24),
                $"Tray {occupied}/{PrototypeArchive.TrayCapacity}{carry}   |   Office Credits {archive.Credits}   |   Unrevealed {archive.Unrevealed}{pocket}");
        }
        if (!inspecting)
            GUI.Label(new Rect(Screen.width / 2f - 3, Screen.height / 2f - 10, 16, 24), "+");
        if (Time.unscaledTime < feedbackUntil)
            GUI.Box(new Rect(16, 65, Mathf.Min(Screen.width - 32, 540), 29), feedback);
        if (archive != null && archive.Escaped)
            GUI.Box(new Rect(Screen.width / 2f - 95, Screen.height - 50, 190, 30), "SHIFT COMPLETE");
    }

    private void CreateHand()
    {
        var shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null)
            return;
        var skin = new Material(shader) { color = new Color32(183, 120, 87, 255) };
        var sleeve = new Material(shader) { color = new Color32(34, 76, 83, 255) };
        Part("Sleeve", new(.065f, -.072f, .029f), new(.062f, .065f, .06f), sleeve);
        Part("Palm", new(.038f, -.046f, .013f), new(.06f, .058f, .039f), skin);
        Part("Thumb", new(.023f, -.026f, -.004f), new(.022f, .029f, .015f), skin);

        void Part(string name, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            part.name = name;
            part.transform.SetParent(grip, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            var collider = part.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
        }
    }
}

