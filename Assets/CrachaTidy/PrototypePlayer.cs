using System.Collections.Generic;
using StarterAssets;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class PrototypePlayer : MonoBehaviour
{
    public const int HandCapacity = 3;
    public const float BadgeReach = 2.3f;
    private const float WorldZoomFieldOfView = 25f;

    [SerializeField] private Camera view;
    private CinemachineCamera followCamera;
    private float unzoomedFieldOfView;
    private bool zooming;
    private FirstPersonController locomotion;
    private StarterAssetsInputs inputs;
    private PrototypeArchive archive;
    private readonly List<PrototypeBadge> hand = new(HandCapacity);
    private int activeIndex;
    private PrototypeBadge Active => hand.Count == 0 ? null : hand[activeIndex];
    private BadgeOutline activeOutline;
    private BadgeOutline pickupOutline;
    private PrototypeBadge pickupTarget;
    public PrototypeBadge AimedBadge { get; private set; }
    private Transform grip;
    private bool inspecting;
    private string feedback;
    private float feedbackUntil;
    private PrototypeOnboarding onboarding;
    private bool scriptedRoute;

    private void Awake()
    {
        locomotion = GetComponent<FirstPersonController>();
        followCamera = FindFirstObjectByType<CinemachineCamera>();
        inputs = GetComponent<StarterAssetsInputs>();
        archive = FindFirstObjectByType<PrototypeArchive>();
        grip = new GameObject("Badge grip").transform;
        grip.SetParent(view.transform, false);
        activeOutline = new BadgeOutline(transform, "Yellow active badge outline", new Color32(255, 209, 37, 255), .0016f);
        pickupOutline = new BadgeOutline(transform, "Blue pickup outline", new Color32(82, 209, 255, 255), .003f);
        CreateHand();
        grip.gameObject.SetActive(false);
    }

    private void Start()
    {
        if (archive == null)
            return;
        onboarding = new PrototypeOnboarding(archive, view);
        OpenOnboarding(true);
    }

    private void Update()
    {
        if (scriptedRoute)
            return;
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard == null || mouse == null)
        {
            ClearViewControls();
            return;
        }

        if (onboarding != null && onboarding.Open)
        {
            if (!onboarding.Editing &&
                (keyboard.tabKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
                CloseOnboarding();
            return;
        }

        if (onboarding != null && keyboard.tabKey.wasPressedThisFrame)
        {
            OpenOnboarding(false);
            return;
        }

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            SetCursor(false);
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            ClearViewControls();
            ClearPickupTarget();
            if (mouse.leftButton.wasPressedThisFrame)
                SetCursor(true);
            return;
        }

        bool focusHeldBadge = keyboard.fKey.isPressed && Active != null;
        SetWorldZoom(keyboard.zKey.isPressed && !focusHeldBadge);
        SetInspection(focusHeldBadge);
        if (archive == null)
            return;

        float scroll = mouse.scroll.ReadValue().y;
        if (keyboard.rKey.wasPressedThisFrame || scroll < 0f)
            Cycle(1);
        else if (scroll > 0f)
            Cycle(-1);

        bool hitTarget = TryAim(out RaycastHit hit);
        if (keyboard.qKey.wasPressedThisFrame)
        {
            DropActive(hitTarget, hit);
            hitTarget = TryAim(out hit);
        }
        if (keyboard.eKey.wasPressedThisFrame)
        {
            if (hitTarget)
                Interact(hit);
            else
                Report("Nothing in reach");
            hitTarget = TryAim(out hit);
        }
        AimedBadge = hitTarget ? hit.collider.GetComponentInParent<PrototypeBadge>()?.TopOfDropStack : null;
        pickupTarget = hand.Count < HandCapacity ? AimedBadge : null;
        pickupOutline.ShowOn(pickupTarget);
        SetInspection(keyboard.fKey.isPressed && Active != null);
    }

    internal void BeginPerformanceRoute()
    {
        scriptedRoute = true;
        onboarding?.Close();
        SetCursor(false);
    }

    internal void SetPerformanceLookPitch(float pitch)
    {
        if (locomotion != null && locomotion.CinemachineCameraTarget != null)
            locomotion.CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    private int InteractionMask => gameObject.layer == 0
        ? Physics.DefaultRaycastLayers : Physics.DefaultRaycastLayers & ~(1 << gameObject.layer);

    private bool TryAim(out RaycastHit hit)
    {
        Transform eye = view.transform;
        return Physics.Raycast(eye.position, eye.forward, out hit, BadgeReach, InteractionMask, QueryTriggerInteraction.Ignore);
    }

    private void Interact(RaycastHit hit)
    {
        var badge = hit.collider.GetComponentInParent<PrototypeBadge>();
        if (badge != null)
        {
            PickUp(badge.TopOfDropStack);
            return;
        }
        if (hit.collider.GetComponentInParent<PrototypePile>() is { } pile)
        {
            Report(pile.SearchSurface());
            return;
        }
        if (hit.collider.GetComponentInParent<MuseumDesk>() is { } desk)
        {
            string result = archive.MatchMuseumDesk(desk.DeskNumber, Active, out bool matched);
            if (matched)
                RemoveActive();
            Report(result);
            return;
        }

        if (hit.collider.GetComponentInParent<PrototypeInteraction>() is { } target)
        {
            switch (target.Label)
            {
                case "Badge drawer":
                    Report(target.GetComponentInParent<PrototypeContainer>().Toggle());
                    return;
                case "Badge return desk":
                case "Badge return reader":
                    ReturnActiveBadge();
                    return;
                case "Exit reader":
                case "Exit — badge required":
                    Report(archive.Swipe(Active));
                    return;
                case "Executive reader":
                case "Concealed door":
                    Report(archive.SwipeCeo(Active));
                    return;
                case "Founding memo":
                    Report("Founding memo: Helena ran the original return desk. Check the staff photo.");
                    return;
                case "Founding staff photo":
                    Report("Photo caption: Helena Vale at Desk 5, the original badge return station.");
                    return;
            }
        }
        Report("Aim at a badge or reader to interact");
    }

    private void PickUp(PrototypeBadge badge)
    {
        if (hand.Count >= HandCapacity)
        {
            Report("Hand full — drop or return a badge first.");
            return;
        }
        ClearPickupTarget();
        badge.ClearDropSupport();
        badge.SetRoomRendering(false);
        archive.TakeFromSource(badge);
        badge.GetComponent<Collider>().enabled = false;
        badge.transform.SetParent(grip, true);
        hand.Add(badge);
        activeIndex = hand.Count - 1;
        ArrangeHand();
        Report($"Picked up {badge.Identity.fullName} ({hand.Count}/{HandCapacity})");
    }

    private void Cycle(int direction)
    {
        if (hand.Count < 2)
            return;
        activeIndex = (activeIndex + direction + hand.Count) % hand.Count;
        ArrangeHand();
    }

    private void DropActive(bool hasAimHit, RaycastHit aimHit)
    {
        if (Active == null)
            return;
        if (hasAimHit && TryPlaceActive(aimHit))
            return;

        Vector3 origin = transform.position + Vector3.up * .48f;
        Vector3 direction = transform.forward;
        const float distance = .72f;
        if (!Physics.Raycast(origin, direction, distance, InteractionMask, QueryTriggerInteraction.Ignore) &&
            Physics.Raycast(origin + direction * distance, Vector3.down, out RaycastHit floor, .8f,
                InteractionMask, QueryTriggerInteraction.Ignore) && TryPlaceActive(floor))
            return;
        Report("No clear surface to drop the active badge.");
    }

    private bool TryPlaceActive(RaycastHit hit)
    {
        if (hit.normal.y < .9f)
            return false;
        if (hit.collider.GetComponentInParent<PrototypeBadge>() is { } support)
            return TryStackActiveOn(support.TopOfDropStack);
        if (hit.collider.GetComponentInParent<PrototypePile>() != null)
            return false;
        Vector3 position = hit.point + Vector3.up * .006f;
        if (Physics.CheckBox(position, new Vector3(.029f, .002f, .045f), Quaternion.identity,
                InteractionMask, QueryTriggerInteraction.Ignore))
            return false;
        const float edge = .04f;
        if (!HasSupport(Vector3.forward * edge) || !HasSupport(Vector3.back * edge) ||
            !HasSupport(Vector3.left * .025f) || !HasSupport(Vector3.right * .025f))
            return false;

        var card = Active;
        var container = hit.collider.GetComponentInParent<PrototypeContainer>();
        if (container != null && !container.TryReplace(card, hit.point))
            return false;
        if (container == null)
        {
            card.transform.SetParent(null, true);
            card.transform.SetPositionAndRotation(position, Quaternion.Euler(90, 0, 0));
        }
        card.GetComponent<Collider>().enabled = true;
        RemoveActive();
        Report("Badge dropped");
        return true;

        bool HasSupport(Vector3 offset) =>
            Physics.Raycast(position + offset + Vector3.up * .01f, Vector3.down, out RaycastHit support, .028f,
                InteractionMask, QueryTriggerInteraction.Ignore) && support.collider == hit.collider;
    }

    private bool TryStackActiveOn(PrototypeBadge support)
    {
        if (Active == null || support == Active ||
            Mathf.Abs(Vector3.Dot(support.transform.forward, Vector3.up)) < .99f ||
            !support.TryGetComponent(out BoxCollider supportCollider) || !supportCollider.enabled)
            return false;

        BoxCollider activeCollider = Active.GetComponent<BoxCollider>();
        Vector3 scale = Active.transform.lossyScale;
        Vector3 half = new(activeCollider.size.x * Mathf.Abs(scale.x) * .5f,
            activeCollider.size.z * Mathf.Abs(scale.z) * .5f,
            activeCollider.size.y * Mathf.Abs(scale.y) * .5f);
        Vector3 position = supportCollider.bounds.center;
        position.y = supportCollider.bounds.max.y + half.y + .0006f;
        Vector3 forward = Vector3.ProjectOnPlane(support.transform.up, Vector3.up);
        if (Physics.CheckBox(position, half, Quaternion.LookRotation(forward, Vector3.up),
            InteractionMask, QueryTriggerInteraction.Ignore))
            return false;

        Active.StackOn(support, position);
        activeCollider.enabled = true;
        RemoveActive();
        Report("Badge stacked");
        return true;
    }

    private void ReturnActiveBadge()
    {
        var card = Active;
        string rejection = archive.GetReturnRejection(card);
        if (rejection != null)
        {
            Report(rejection);
            return;
        }
        if (!archive.ReturnEmployeeBadge(card))
        {
            Report("This badge was already returned.");
            return;
        }
        RemoveActive();
        archive.RecycleBadge(card);
        Report("Receipt: 1 badge returned. +1 Office Credit.");
    }

    private void RemoveActive()
    {
        activeOutline.ShowOn(null);
        Active.ForceDetail = false;
        hand.RemoveAt(activeIndex);
        activeIndex = hand.Count == 0 ? 0 : activeIndex % hand.Count;
        ArrangeHand();
    }

    private void SetInspection(bool focused)
    {
        if (inspecting == focused)
            return;
        inspecting = focused;
        ArrangeHand();
    }

    private void SetWorldZoom(bool enabled)
    {
        if (zooming == enabled)
            return;
        if (enabled)
            unzoomedFieldOfView = followCamera != null ? followCamera.Lens.FieldOfView : view.fieldOfView;
        zooming = enabled;
        float fieldOfView = enabled ? Mathf.Min(unzoomedFieldOfView, WorldZoomFieldOfView) : unzoomedFieldOfView;
        if (followCamera != null)
            followCamera.Lens.FieldOfView = fieldOfView;
        view.fieldOfView = fieldOfView;
    }

    private void ClearViewControls()
    {
        SetInspection(false);
        SetWorldZoom(false);
    }

    private void ArrangeHand()
    {
        if (hand.Count == 0)
            inspecting = false;
        grip.gameObject.SetActive(hand.Count > 0);
        grip.SetLocalPositionAndRotation(inspecting ? new Vector3(0, 0, .32f) : new Vector3(.16f, -.12f, .36f),
            inspecting ? Quaternion.identity : Quaternion.Euler(-9, -14, -12));
        for (int rank = 0; rank < hand.Count; rank++)
        {
            var held = hand[(activeIndex + rank) % hand.Count];
            held.ForceDetail = rank == 0;
            held.SetDetail(rank == 0);
            Transform card = held.transform;
            card.SetLocalPositionAndRotation(new Vector3(.019f * rank, -.009f * rank, .013f * rank),
                Quaternion.Euler(0, 0, -13f * rank));
        }
        activeOutline.ShowOn(Active);
    }

    private void SetCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        if (!locked)
        {
            ClearViewControls();
            ClearPickupTarget();
        }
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

    private void OpenOnboarding(bool create)
    {
        SetCursor(false);
        grip.gameObject.SetActive(false);
        onboarding.Show(create);
    }

    private void CloseOnboarding()
    {
        onboarding.Close();
        ArrangeHand();
        SetCursor(true);
    }

    private void OnDisable()
    {
        onboarding?.Close();
        ClearViewControls();
        ClearPickupTarget();
        activeOutline?.ShowOn(null);
        Cursor.lockState = CursorLockMode.None;
    }

    private void OnDestroy()
    {
        activeOutline?.Dispose();
        pickupOutline?.Dispose();
    }

    private void ClearPickupTarget()
    {
        AimedBadge = null;
        pickupTarget = null;
        pickupOutline?.ShowOn(null);
    }

    private void Report(string message)
    {
        feedback = message;
        feedbackUntil = Time.unscaledTime + 4f;
    }

    private void OnGUI()
    {
        if (onboarding != null && onboarding.Open)
        {
            if (onboarding.Draw())
                CloseOnboarding();
            return;
        }
        string controls = inspecting ? "WASD Move   |   R / Wheel Cycle   |   Q Drop   |   Release F to lower"
            : Cursor.lockState == CursorLockMode.Locked
            ? "E Pick up / Use   |   R / Wheel Cycle   |   Q Drop   |   Hold F Inspect   |   Hold Z Zoom   |   Tab Reference"
            : "Click to capture the mouse";
        GUI.Label(new Rect(16, 14, Screen.width - 32, 24), controls);
        if (archive != null)
        {
            string selection = Active != null ? $"   |   Active: {Active.Identity.fullName}" : "";
            GUI.Label(new Rect(16, 38, 740, 24),
                $"Hand {hand.Count}/{HandCapacity}   |   Office Credits {archive.Credits}   |   Unrevealed {archive.Unrevealed}{selection}");
        }
        if (!inspecting)
            GUI.Label(new Rect(Screen.width / 2f - 3, Screen.height / 2f - 10, 16, 24), "+");
        if (Time.unscaledTime < feedbackUntil)
            GUI.Box(new Rect(16, 65, Mathf.Min(Screen.width - 32, 540), 29), feedback);
        if (pickupTarget != null)
            GUI.Label(new Rect(16, 95, 270, 24), "E  Pick up badge");
        if (archive != null && archive.Escaped)
            GUI.Box(new Rect(Screen.width / 2f - 95, Screen.height - 50, 190, 30), "SHIFT COMPLETE");
        if (archive != null && archive.BrassUnlocked)
            GUI.Label(new Rect(16, 122, 270, 24), "Brass badge frame unlocked");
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

