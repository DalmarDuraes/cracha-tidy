using System.Collections.Generic;
using CrachaTidy;
using StarterAssets;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class PrototypePlayer : MonoBehaviour
{
    public const int HandCapacity = 3;
    public const float BadgeReach = 2.3f;
    [SerializeField] private Camera view;
    [SerializeField, Range(1f, 179f)]
    [Tooltip("Vertical field of view in degrees while holding Z. Lower values zoom in farther.")]
    private float worldZoomFieldOfView = 25f;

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
    private string shelfReceipt;
    private float shelfReceiptUntil;
    private PrototypeOnboarding onboarding;
    private bool scriptedRoute;
    [SerializeField, Range(0f, 1f)] private float effectsVolume = .5f;
    [SerializeField, Min(.01f)] private float minimumLookSpeed = .25f;
    [SerializeField, Min(.01f)] private float maximumLookSpeed = 3f;
    [SerializeField] private AudioClip pickupSound;
    [SerializeField] private AudioClip shuffleSound;
    [SerializeField] private AudioClip scanSound;
    [SerializeField] private AudioClip acceptedSound;
    [Header("Badge access feedback")]
    [SerializeField] private AudioClip exitChime;
    [SerializeField] private AudioClip executiveChime;
    [SerializeField] private AudioClip denialTone;
    [SerializeField] private AudioClip exitLockSound;
    [SerializeField] private AudioClip executiveLatchSound;
    [SerializeField, Range(0f, 1f), Tooltip("Volume multiplier for exit and executive reader feedback.")]
    private float accessFeedbackVolume = .85f;
    [SerializeField, Range(0f, 1f), Tooltip("Additional volume multiplier for the executive acceptance chime.")]
    private float executiveChimeVolume = .55f;
    [Header("Container search")]
    [SerializeField] private Key markCheckedKey = Key.M;
    private AudioClip[] containerCues;
    private readonly List<AudioClip> generatedSounds = new();
    private AudioSource feedbackAudio;
    private bool optionsOpen;
    private bool muteEffects;
    private string interactionPrompt;
    private GUIStyle focusedBadgeText;
    [SerializeField, Min(.05f), Tooltip("Seconds between badge drops while holding Q.")]
    private float badgeDropRepeatSeconds = .20f;
    private float nextBadgeDrop = float.PositiveInfinity;
    [SerializeField, Tooltip("Carton carry position relative to the first-person camera.")]
    private Vector3 cartonCarryOffset = new(0f, -.31f, .68f);
    [SerializeField, Min(.5f)] private float cartonPlacementReach = 3f;
    [SerializeField, Min(0f)] private float cartonPlacementClearance = .025f;
    [SerializeField, Min(.01f)] private float cartonFloorTolerance = .12f;
    private PackedBadgeCarton carriedCarton;
    private LineRenderer cartonPreview;
    private Material cartonPreviewMaterial;
    [Header("Handling skills")]
    [SerializeField, Min(.1f), Tooltip("Sweep reach in meters from the camera.")]
    private float sweeperReach = BadgeReach;
    [SerializeField, Range(0f, 180f), Tooltip("Horizontal sweep angle in degrees.")]
    private float sweeperAngle = 85f;
    [SerializeField, Min(1), Tooltip("Badges added to the sweep limit per Desk Sweeper rank. At rank 10 with this set to 1, G can sweep up to 10 badges per press, limited by free hand slots.")]
    private int sweepCardsPerRank = 1;
    private bool skillTreeOpen;
    private GUIStyle skillDescription;
    private Vector2 skillScroll;
    [Header("Checkpoints")]
    [SerializeField, Min(5f), Tooltip("Seconds between periodic checkpoint writes.")]
    private float autosaveInterval = 30f;
    private float nextAutosave;
    private bool continueMenu;
    private bool confirmNewShift;
    private string checkpointStatus;
    private int CurrentHandCapacity => HandCapacity + (archive != null ? archive.SkillRank(BadgeSkill.LargerHand) : 0);

    private void Awake()
    {
        view.useOcclusionCulling = false;
        locomotion = GetComponent<FirstPersonController>();
        followCamera = FindFirstObjectByType<CinemachineCamera>();
        inputs = GetComponent<StarterAssetsInputs>();
        feedbackAudio = gameObject.AddComponent<AudioSource>();
        feedbackAudio.playOnAwake = false;
        if (exitChime == null)
            exitChime = CreateFeedbackSound("Identity confirmed", .24f, 620f, 1050f);
        if (executiveChime == null)
            executiveChime = CreateFeedbackSound("Executive access", .20f, 440f, 680f);
        if (denialTone == null)
            denialTone = CreateFeedbackSound("Access denied", .17f, 350f, 170f);
        if (exitLockSound == null)
            exitLockSound = CreateFeedbackSound("Exit lock release", .14f, 160f, 58f);
        if (executiveLatchSound == null)
            executiveLatchSound = CreateFeedbackSound("Concealed latch", .10f, 240f, 75f);
        if (pickupSound == null)
            pickupSound = CreateFeedbackSound("Badge pickup", .07f, 1600f, 650f);
        if (shuffleSound == null)
            shuffleSound = CreateFeedbackSound("Hand shuffle", .11f, 600f, 220f);
        if (scanSound == null)
            scanSound = CreateFeedbackSound("Reader scan", .12f, 530f, 390f);
        if (acceptedSound == null)
            acceptedSound = CreateFeedbackSound("Reader accepted", .22f, 660f, 990f);
        archive = FindFirstObjectByType<PrototypeArchive>();
        archive?.SetContainerFeedbackPlayer(this);
        containerCues = new[]
        {
            CreateFeedbackSound("Last badge flick", .09f, 1100f, 310f, .6f),
            CreateFeedbackSound("Drawer rail glide", .22f, 160f, 85f, .65f),
            CreateFeedbackSound("Drawer latch", .08f, 260f, 130f, .35f),
            CreateFeedbackSound("Carton flap snap", .08f, 620f, 220f, .75f)
        };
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
        if (BadgeCheckpointStore.HasCheckpoint)
        {
            continueMenu = true;
            SetCursor(false);
        }
        else
            OpenOnboarding(true);
    }

    private void Update()
    {
        if (scriptedRoute || continueMenu)
            return;
        archive?.CheckExitCrossing(transform.position);
        if (Time.unscaledTime >= shelfReceiptUntil && archive != null && archive.TryTakeShelfReceipt(out var receipt))
        {
            shelfReceipt = receipt.message;
            shelfReceiptUntil = Time.unscaledTime + receipt.seconds;
        }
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
            ToggleOptions();
            return;
        }
        if (optionsOpen)
            return;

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
        if (carriedCarton != null)
        {
            UpdateCarriedCarton(keyboard.eKey.wasPressedThisFrame || keyboard.qKey.wasPressedThisFrame);
            return;
        }

        float scroll = mouse.scroll.ReadValue().y;
        if (keyboard.rKey.wasPressedThisFrame || scroll < 0f)
            Cycle(1);
        else if (scroll > 0f)
            Cycle(-1);

        bool hitTarget = TryAim(out RaycastHit hit);
        if (hitTarget && markCheckedKey != Key.None && keyboard[markCheckedKey].wasPressedThisFrame)
        {
            if (hit.collider.GetComponentInParent<PackedBadgeCarton>() is { } checkedCarton)
                Report(checkedCarton.ToggleChecked());
            else if (hit.collider.GetComponentInParent<PrototypeContainer>() is { } checkedDrawer)
                Report(checkedDrawer.ToggleChecked());
        }
        if (keyboard.gKey.wasPressedThisFrame)
        {
            if (archive.HasSkill(BadgeSkill.DeskSweeper))
                SweepBadges();
            else
                Report("Desk Sweeper is locked. Unlock rank 1 in Esc → Skill Tree.");
            hitTarget = TryAim(out hit);
        }
        if (!keyboard.qKey.isPressed || Active == null)
            nextBadgeDrop = float.PositiveInfinity;
        if (keyboard.qKey.wasPressedThisFrame && Active != null)
            nextBadgeDrop = Time.unscaledTime;
        if (Active != null && Time.unscaledTime >= nextBadgeDrop)
        {
            nextBadgeDrop = Time.unscaledTime + badgeDropRepeatSeconds;
            DropActive(hitTarget, hit);
            hitTarget = TryAim(out hit);
        }
        if (keyboard.eKey.wasPressedThisFrame)
        {
            if (hitTarget)
                Interact(hit, keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
            else
                Report("Nothing in reach");
            hitTarget = TryAim(out hit);
        }
        AimedBadge = hitTarget ? hit.collider.GetComponentInParent<PrototypeBadge>()?.TopOfDropStack : null;
        pickupTarget = hand.Count < CurrentHandCapacity ? AimedBadge : null;
        pickupOutline.ShowOn(pickupTarget);
        interactionPrompt = hitTarget ? GetInteractionPrompt(hit.collider) : null;
        if (hitTarget && markCheckedKey != Key.None &&
            (hit.collider.GetComponentInParent<PackedBadgeCarton>() != null ||
             hit.collider.GetComponentInParent<PrototypeContainer>() != null))
            interactionPrompt = $"{interactionPrompt}  |  {keyboard[markCheckedKey].displayName}  Toggle checked";
        SetInspection(keyboard.fKey.isPressed && Active != null);
    }

    internal void BeginPerformanceRoute()
    {
        scriptedRoute = true;
        continueMenu = false;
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

    private void Interact(RaycastHit hit, bool alternate)
    {
        if (hit.collider.GetComponentInParent<BadgeSupplyShelf>() is { } shelf)
        {
            Report(shelf.Interact());
            return;
        }
        if (hit.collider.GetComponentInParent<CartonAutoFeeder>() is { } feeder)
        {
            Report(feeder.Interact());
            return;
        }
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
        if (hit.collider.GetComponentInParent<PackedBadgeCarton>() is { } carton)
        {
            if (carton.IsClosing)
            {
                Report("Wait for the carton to finish closing.");
                return;
            }
            if (carton.IsOpen && alternate)
            {
                Report(carton.TryClose());
                return;
            }
            if (carton.CanOpen && !alternate)
            {
                Report(carton.TryOpen() ? "Opening carton" : "Clear space around the lid before opening.");
                return;
            }
            if (carton.CanLift)
            {
                if (hand.Count != 0)
                {
                    Report("Free both hands before lifting the carton.");
                    return;
                }
                ClearPickupTarget();
                carriedCarton = carton;
                Vector3 carryOffset = cartonCarryOffset;
                carryOffset.z = Mathf.Max(carryOffset.z, carton.ShellSize.y * .5f + view.nearClipPlane + .1f);
                carton.Lift(view.transform, carryOffset);
                PlayFeedback(pickupSound);
                Report("Carton lifted. Aim at clear floor and press E or Q.");
                return;
            }
            if (!carton.IsOpen)
                return;
            Report(carton.Unrevealed == 0 ? "Carton empty." : "Aim at the top badge of a stack to pick it up.");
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
                    if (alternate && archive.HasSkill(BadgeSkill.BatchScan))
                        ReturnBatch();
                    else
                        ReturnActiveBadge();
                    return;
                case "Exit reader":
                case "Exit — badge required":
                    ScanAccessBadge(false);
                    return;
                case "Executive reader":
                case "Concealed door":
                    ScanAccessBadge(true);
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
        if (hand.Count >= CurrentHandCapacity)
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
        PlayFeedback(pickupSound);
        Report($"Picked up {badge.Identity.fullName} ({hand.Count}/{CurrentHandCapacity})");
    }

    private void SweepBadges()
    {
        if (hand.Count >= CurrentHandCapacity)
        {
            Report("Hand full — return or drop a badge before sweeping.");
            return;
        }
        Vector3 eye = view.transform.position;
        Vector3 forward = transform.forward;
        float cone = Mathf.Cos(sweeperAngle * .5f * Mathf.Deg2Rad);
        Component focusedSource = null;
        float aimReach = sweeperReach + Mathf.Abs(eye.y - transform.position.y);
        if (Physics.Raycast(eye, view.transform.forward, out var aim, aimReach, InteractionMask, QueryTriggerInteraction.Ignore))
            focusedSource = OpenSweepSource(aim.collider);
        if (focusedSource == null)
            focusedSource = FindNearbyOpenBox(eye, forward, cone, aimReach);
        var eligible = new List<PrototypeBadge>();
        if (focusedSource is PackedBadgeCarton carton)
            carton.AppendSweepTops(eligible);
        else if (focusedSource is PrototypeContainer drawer)
            drawer.AppendSweepTops(eligible);
        else if (focusedSource is PrototypePile box)
            box.AppendSweepTops(eligible);

        if (focusedSource != null)
            eligible.RemoveAll(badge => !WithinSweepReach(badge.transform.position));
        else
        {
            foreach (Collider collider in Physics.OverlapSphere(eye, sweeperReach, InteractionMask, QueryTriggerInteraction.Ignore))
            {
                var badge = collider.GetComponentInParent<PrototypeBadge>();
                if (badge == null || badge.TopOfDropStack != badge || eligible.Contains(badge))
                    continue;
                Vector3 offset = collider.bounds.center - eye;
                Vector3 horizontal = Vector3.ProjectOnPlane(offset, Vector3.up);
                if (horizontal.sqrMagnitude > .0001f && Vector3.Dot(forward, horizontal.normalized) < cone)
                    continue;
                if (Physics.Raycast(eye, offset.normalized, out var hit, sweeperReach, InteractionMask, QueryTriggerInteraction.Ignore) &&
                    hit.collider == collider)
                    eligible.Add(badge);
            }
        }
        int rankLimit = archive.SkillRank(BadgeSkill.DeskSweeper) * sweepCardsPerRank;
        int count = Mathf.Min(Mathf.Min(eligible.Count, CurrentHandCapacity - hand.Count), rankLimit);
        for (int i = 0; i < count; i++)
        {
            int choice = Random.Range(i, eligible.Count);
            (eligible[i], eligible[choice]) = (eligible[choice], eligible[i]);
            PickUp(eligible[i]);
        }
        Report(count == 0 ? "No exposed badges within sweep reach." : $"Swept {count} badges into your hand.");
    }

    private Component FindNearbyOpenBox(Vector3 eye, Vector3 forward, float cone, float aimReach)
    {
        Component closest = null;
        float best = float.PositiveInfinity;
        Vector3 feet = transform.position;
        foreach (Collider collider in Physics.OverlapCapsule(feet, eye, sweeperReach, InteractionMask, QueryTriggerInteraction.Ignore))
        {
            Component source = OpenSweepSource(collider);
            if (source is not (PackedBadgeCarton or PrototypePile))
                continue;
            Vector3 target = collider.bounds.center;
            Vector3 horizontal = Vector3.ProjectOnPlane(target - feet, Vector3.up);
            if (!WithinSweepReach(target) || horizontal.sqrMagnitude >= best ||
                (horizontal.sqrMagnitude > .0001f && Vector3.Dot(forward, horizontal.normalized) < cone))
                continue;
            if (!Physics.Raycast(eye, (target - eye).normalized, out var hit, aimReach, InteractionMask, QueryTriggerInteraction.Ignore) ||
                OpenSweepSource(hit.collider) != source)
                continue;
            best = horizontal.sqrMagnitude;
            closest = source;
        }
        return closest;
    }

    private bool WithinSweepReach(Vector3 position)
    {
        Vector3 relative = position - transform.position;
        float eyeHeight = view.transform.position.y - transform.position.y;
        relative.y -= Mathf.Clamp(relative.y, 0f, Mathf.Max(0f, eyeHeight));
        return relative.sqrMagnitude <= sweeperReach * sweeperReach;
    }

    private static Component OpenSweepSource(Collider collider)
    {
        if (collider.GetComponentInParent<PackedBadgeCarton>() is { IsOpen: true } carton)
            return carton;
        if (collider.GetComponentInParent<PrototypeContainer>() is { IsOpen: true } drawer)
            return drawer;
        if (collider.GetComponentInParent<PrototypePile>() is { IsOpenBox: true } box)
            return box;
        return null;
    }

    private void Cycle(int direction)
    {
        if (hand.Count < 2)
            return;
        activeIndex = (activeIndex + direction + hand.Count) % hand.Count;
        ArrangeHand();
        PlayFeedback(shuffleSound);
    }

    private void DropActive(bool hasAimHit, RaycastHit aimHit)
    {
        if (Active == null)
            return;
        if (hasAimHit)
        {
            if (!TryPlaceActive(aimHit))
                Report("Aim at a clear, flat surface or a badge within reach.");
            return;
        }

        Vector3 origin = transform.position + Vector3.up * .48f;
        Vector3 forward = transform.forward;
        const float distance = .72f;
        if (!Physics.Raycast(origin, forward, distance, InteractionMask, QueryTriggerInteraction.Ignore) &&
            Physics.Raycast(origin + forward * distance, Vector3.down, out RaycastHit floor, .8f,
                InteractionMask, QueryTriggerInteraction.Ignore) && TryPlaceActive(floor))
            return;

        Report("No clear floor in front of you.");
    }

    private bool TryPlaceActive(RaycastHit hit)
    {
        if (hit.normal.y < .9f)
            return false;
        if (hit.collider.GetComponentInParent<PrototypeBadge>() is { } support)
            return TryStackActiveOn(support.TopOfDropStack);
        if (hit.collider.GetComponentInParent<PrototypePile>() != null)
            return false;
        if (hit.collider.GetComponentInParent<PackedBadgeCarton>() is { } carton &&
            (!carton.IsOpen || carton.IsClosing))
            return false;
        var container = hit.collider.GetComponentInParent<PrototypeContainer>();
        float yaw = container == null ? transform.eulerAngles.y : 0f;
        Quaternion footprint = Quaternion.Euler(0f, yaw, 0f);
        Vector3 position = hit.point + Vector3.up * .006f;
        if (Physics.CheckBox(position, new Vector3(.029f, .002f, .045f), footprint,
                InteractionMask, QueryTriggerInteraction.Ignore))
            return false;
        const float edge = .04f;
        if (!HasSupport(Vector3.forward * edge) || !HasSupport(Vector3.back * edge) ||
            !HasSupport(Vector3.left * .025f) || !HasSupport(Vector3.right * .025f))
            return false;

        var card = Active;
        if (container != null && !container.TryReplace(card, hit))
            return false;
        if (container == null)
        {
            card.transform.SetParent(null, true);
            card.transform.SetPositionAndRotation(position, footprint * Quaternion.Euler(90f, 0f, 0f));
            archive.TrackLooseBadge(card);
        }
        card.GetComponent<Collider>().enabled = true;
        RemoveActive();
        Report("Badge dropped");
        return true;

        bool HasSupport(Vector3 offset) =>
            Physics.Raycast(position + footprint * offset + Vector3.up * .01f, Vector3.down, out RaycastHit support, .028f,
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
        archive.TrackLooseBadge(Active);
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
            PlayFeedback(scanSound);
            Report(rejection);
            return;
        }
        if (!archive.ReturnEmployeeBadge(card))
        {
            PlayFeedback(scanSound);
            Report("This badge was already returned.");
            return;
        }
        RemoveActive();
        archive.RecycleBadge(card);
        PlayFeedback(acceptedSound);
        Report($"Badge cleared from the office   |   Credits {archive.Credits - 1} → {archive.Credits}");
    }

    private void ReturnBatch()
    {
        var preferred = Active;
        int count = 0;
        activeOutline.ShowOn(null);
        for (int i = hand.Count - 1; i >= 0; i--)
        {
            var badge = hand[i];
            if (!archive.ReturnEmployeeBadge(badge))
                continue;
            hand.RemoveAt(i);
            archive.RecycleBadge(badge);
            count++;
        }
        activeIndex = Mathf.Max(0, hand.IndexOf(preferred));
        ArrangeHand();
        PlayFeedback(count == 0 ? scanSound : acceptedSound);
        Report(count == 0 ? "No eligible employee badges in hand." : $"Returned {count} employee badges   |   +{count} Office Credits");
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
        float fieldOfView = enabled ? Mathf.Min(unzoomedFieldOfView, worldZoomFieldOfView) : unzoomedFieldOfView;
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
        float fanStep = 1f / Mathf.Max(1f, (hand.Count - 1) / 3f);
        for (int rank = 0; rank < hand.Count; rank++)
        {
            var held = hand[(activeIndex + rank) % hand.Count];
            held.ForceDetail = rank == 0;
            held.SetDetail(rank == 0);
            Transform card = held.transform;
            float fan = rank * fanStep;
            card.SetLocalPositionAndRotation(new Vector3(.019f * fan, -.009f * fan, .013f * fan),
                Quaternion.Euler(0, 0, -13f * fan));
        }
        activeOutline.ShowOn(Active);
    }

    private void SetCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        if (!locked)
        {
            nextBadgeDrop = float.PositiveInfinity;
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
        bool newShift = onboarding.Editing && archive.Roster.Confirmed;
        onboarding.Close();
        ArrangeHand();
        SetCursor(true);
        if (newShift)
            SaveCheckpoint(false);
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
        if (cartonPreviewMaterial != null)
            Destroy(cartonPreviewMaterial);
        foreach (AudioClip clip in generatedSounds)
            Destroy(clip);
        activeOutline?.Dispose();
        pickupOutline?.Dispose();
    }

    private void ClearPickupTarget()
    {
        if (cartonPreview != null)
            cartonPreview.enabled = false;
        interactionPrompt = null;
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
        if (continueMenu)
        {
            DrawContinueMenu();
            return;
        }
        if (onboarding != null && onboarding.Open)
        {
            if (onboarding.Draw())
                CloseOnboarding();
            return;
        }
        if (optionsOpen)
        {
            DrawOptions();
            return;
        }
        string controls = inspecting ? "WASD Move   |   E Use   |   R / Wheel Cycle   |   Q Drop   |   Release F to lower"
            : Cursor.lockState == CursorLockMode.Locked
            ? "E Pick up / Use   |   R / Wheel Cycle   |   Q Drop   |   Hold F Inspect   |   Hold Z Zoom   |   Tab Reference   |   Esc Options"
            : "Click to capture the mouse";
        GUI.Label(new Rect(16, 14, Screen.width - 32, 24), controls);
        if (archive != null)
        {
            string selection = Active != null ? $"   |   Active: {Active.Identity.fullName}" : "";
            GUI.Label(new Rect(16, 38, 740, 24),
                $"Hand {hand.Count}/{CurrentHandCapacity}   |   Office Credits {archive.Credits}   |   Unrevealed {archive.Unrevealed}{selection}");
        }
        if (!inspecting)
            GUI.Label(new Rect(Screen.width / 2f - 3, Screen.height / 2f - 10, 16, 24), "+");
        if (Time.unscaledTime < feedbackUntil)
            GUI.Box(new Rect(16, 65, Mathf.Min(Screen.width - 32, 540), 29), feedback);
        if (Time.unscaledTime < shelfReceiptUntil)
        {
            float width = Mathf.Min(Screen.width - 32, 640);
            GUI.Box(new Rect((Screen.width - width) * .5f, 16, width, 29), shelfReceipt);
        }
        if (!string.IsNullOrEmpty(interactionPrompt))
            GUI.Label(new Rect(16, 95, Screen.width - 32, 24), interactionPrompt);
        if (inspecting && Active != null)
        {
            float width = Mathf.Min(640, Screen.width - 32);
            GUI.Box(new Rect((Screen.width - width) * .5f, Screen.height - 124, width, 66), GUIContent.none);
            focusedBadgeText ??= new GUIStyle(GUI.skin.label)
                { alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = false };
            GUI.Label(new Rect((Screen.width - width) * .5f + 8, Screen.height - 124, width - 16, 66),
                $"{Active.Identity.fullName}\n{Active.Identity.jobTitle}  |  {Active.Department}", focusedBadgeText);
        }
        if (archive != null && archive.ShiftComplete)
            GUI.Box(new Rect(Screen.width / 2f - 95, Screen.height - 50, 190, 30), "SHIFT COMPLETE");
        if (archive != null && archive.BrassUnlocked)
            GUI.Label(new Rect(16, 122, 270, 24), "Brass badge frame unlocked");
    }

    private string GetInteractionPrompt(Collider target)
    {
        if (target.GetComponentInParent<BadgeSupplyShelf>() is { } shelf)
            return shelf.Prompt;
        if (target.GetComponentInParent<CartonAutoFeeder>() is { } feeder)
            return feeder.Prompt;
        if (AimedBadge != null)
            return pickupTarget != null ? "E  Pick up badge" : "Hand full  |  Q Drop an active badge";
        if (target.GetComponentInParent<PrototypePile>() != null)
            return "E  Search pile";
        if (target.GetComponentInParent<PackedBadgeCarton>() is { } carton)
        {
            if (carton.IsClosing)
                return "Closing carton";
            if (carton.CanOpen)
                return "E  Open carton  |  Shift+E  Lift again";
            if (carton.CanLift)
                return hand.Count == 0 ? "E  Lift carton" : "Free both hands to lift carton";
            if (!carton.IsOpen)
                return "Opening carton";
            return carton.Unrevealed == 0 ? "Carton empty  |  Shift+E Close"
                : $"Carton  |  {carton.Unrevealed} remaining  |  Shift+E Close";
        }
        if (target.GetComponentInParent<MuseumDesk>() != null)
            return "E  Check museum desk";
        return target.GetComponentInParent<PrototypeInteraction>()?.Label switch
        {
            "Badge drawer" => "E  Open / close drawer",
            "Badge return desk" or "Badge return reader" => archive.HasSkill(BadgeSkill.BatchScan)
                ? "E  Return active badge  |  Shift+E  Batch scan" : "E  Return active employee badge",
            "Exit reader" or "Exit — badge required" => "E  Scan your badge at the exit",
            "Executive reader" or "Concealed door" => "E  Scan the CEO badge",
            "Founding memo" or "Founding staff photo" => "E  Read clue",
            _ => null
        };
    }

    private void UpdateCarriedCarton(bool place)
    {
        ClearPickupTarget();
        interactionPrompt = "Aim at clear floor to set the carton down";
        if (!Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit,
                cartonPlacementReach, InteractionMask, QueryTriggerInteraction.Ignore))
            return;
        if (hit.collider.GetComponentInParent<BadgeSupplyShelf>() is { } shelf &&
            carriedCarton.CanReturnToShelf(shelf))
        {
            interactionPrompt = "E / Q  Put empty carton back on shelf";
            if (place)
            {
                if (carriedCarton.TryReturnToShelf(shelf))
                {
                    carriedCarton = null;
                    Report("Empty carton put away.");
                }
                else
                    Report("The shelf slot is blocked.");
            }
            return;
        }
        if (hit.normal.y < .98f || Mathf.Abs(hit.point.y - transform.position.y) > cartonFloorTolerance)
            return;

        Vector3 point = hit.point;
        Quaternion rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        Vector2 half = carriedCarton.ShellSize * .5f;
        Vector3 right = rotation * Vector3.right * half.x;
        Vector3 forward = rotation * Vector3.forward * half.y;
        float height = carriedCarton.ShellHeight;
        Vector3 extents = new(half.x + cartonPlacementClearance, height * .5f, half.y + cartonPlacementClearance);
        bool valid = !Physics.CheckBox(point + Vector3.up * (height * .5f + .008f), extents,
            rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
            HasSupport(right + forward) && HasSupport(right - forward) &&
            HasSupport(-right + forward) && HasSupport(-right - forward);
        DrawCartonOutline(point + Vector3.up * .012f, right, forward, valid);
        interactionPrompt = valid ? "E / Q  Set carton down" : "Placement blocked";
        if (!place || !valid)
            return;
        carriedCarton.Place(point + Vector3.up * .002f, rotation);
        carriedCarton = null;
        ClearPickupTarget();
        Report("Carton placed. Aim at it and press E to open.");

        bool HasSupport(Vector3 offset) =>
            Physics.Raycast(point + offset + Vector3.up * .06f, Vector3.down, out RaycastHit floor,
                .10f, InteractionMask, QueryTriggerInteraction.Ignore) &&
            floor.normal.y >= .98f && Mathf.Abs(floor.point.y - point.y) <= .015f;
    }

    private void DrawCartonOutline(Vector3 point, Vector3 right, Vector3 forward, bool valid)
    {
        if (cartonPreview == null)
        {
            cartonPreview = new GameObject("Carton placement preview").AddComponent<LineRenderer>();
            cartonPreview.transform.SetParent(transform, false);
            cartonPreviewMaterial = new Material(Shader.Find("Sprites/Default"));
            cartonPreview.sharedMaterial = cartonPreviewMaterial;
            cartonPreview.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cartonPreview.receiveShadows = false;
            cartonPreview.loop = true;
            cartonPreview.positionCount = 4;
            cartonPreview.widthMultiplier = .008f;
        }
        cartonPreview.startColor = cartonPreview.endColor = valid ? Color.green : Color.red;
        cartonPreview.SetPosition(0, point + right + forward);
        cartonPreview.SetPosition(1, point - right + forward);
        cartonPreview.SetPosition(2, point - right - forward);
        cartonPreview.SetPosition(3, point + right - forward);
        cartonPreview.enabled = true;
    }

    private void ToggleOptions()
    {
        if (skillTreeOpen)
        {
            skillTreeOpen = false;
            return;
        }
        optionsOpen = !optionsOpen;
        SetCursor(!optionsOpen);
    }

    private void DrawOptions()
    {
        if (skillTreeOpen)
        {
            DrawSkillTree();
            return;
        }
        float width = Mathf.Min(420, Screen.width - 32);
        GUILayout.BeginArea(new Rect((Screen.width - width) * .5f, 48, width, 355), GUI.skin.box);
        GUILayout.Label("Options");
        GUILayout.Label($"Look sensitivity  {locomotion.RotationSpeed:0.00}");
        locomotion.RotationSpeed = GUILayout.HorizontalSlider(locomotion.RotationSpeed, minimumLookSpeed, maximumLookSpeed);
        GUILayout.Label($"Effects volume  {effectsVolume:P0}");
        effectsVolume = GUILayout.HorizontalSlider(effectsVolume, 0f, 1f);
        muteEffects = GUILayout.Toggle(muteEffects, "Mute effects");
        GUILayout.Space(12);
        GUILayout.Label("WASD Move   |   Mouse Look   |   E Interact");
        GUILayout.Label("Q Drop   |   R / Wheel Cycle   |   Hold F Inspect");
        GUILayout.Label("Hold Z Zoom   |   Tab Reference");
        if (archive != null && GUILayout.Button("Skill Tree"))
            skillTreeOpen = true;
        if (archive != null && archive.Roster.Confirmed && GUILayout.Button("Save Checkpoint"))
            SaveCheckpoint(true);
        if (!string.IsNullOrEmpty(checkpointStatus))
            GUILayout.Label(checkpointStatus);
        if (GUILayout.Button("Resume (Esc)"))
            ToggleOptions();
        GUILayout.EndArea();
    }

    private void DrawContinueMenu()
    {
        float width = Mathf.Min(420f, Screen.width - 32f);
        GUILayout.BeginArea(new Rect((Screen.width - width) * .5f, 48, width, 220f), GUI.skin.box);
        GUILayout.Label("Where’s My ID Badge");
        if (GUILayout.Button("Continue") && archive.TryContinue(this, out checkpointStatus))
        {
            continueMenu = false;
            SetCursor(true);
            nextAutosave = Time.unscaledTime + autosaveInterval;
            Report(checkpointStatus);
        }
        if (GUILayout.Button(confirmNewShift ? "Confirm New Shift" : "New Shift"))
        {
            if (confirmNewShift)
            {
                continueMenu = false;
                checkpointStatus = null;
                OpenOnboarding(true);
            }
            else
                confirmNewShift = true;
        }
        if (confirmNewShift)
            GUILayout.Label("Confirming a new badge starts a new checkpoint.");
        if (!string.IsNullOrEmpty(checkpointStatus))
            GUILayout.Label(checkpointStatus);
        GUILayout.EndArea();
    }

    internal SavedPlayer CaptureCheckpointPlayer(BadgeIdentity identity)
    {
        var ids = new int[hand.Count];
        for (int i = 0; i < ids.Length; i++)
            ids[i] = hand[i].Identity.badgeId;
        return new SavedPlayer
        {
            profileConfirmed = archive.Roster.Confirmed, fullName = identity.fullName,
            jobTitle = identity.jobTitle, portraitRecipe = identity.portraitId,
            position = transform.position, yawDegrees = transform.eulerAngles.y,
            pitchDegrees = Mathf.DeltaAngle(0f, locomotion.CinemachineCameraTarget.transform.localEulerAngles.x),
            handBadgeIds = ids, activeHandIndex = ids.Length == 0 ? -1 : activeIndex
        };
    }

    internal void RestoreCheckpointPlayer(SavedPlayer saved, PackedBadgeCarton carton)
    {
        var controller = GetComponent<CharacterController>();
        controller.enabled = false;
        transform.SetPositionAndRotation(saved.position, Quaternion.Euler(0f, saved.yawDegrees, 0f));
        controller.enabled = true;
        locomotion.RestoreLookPitch(saved.pitchDegrees);
        foreach (int id in saved.handBadgeIds)
        {
            var card = archive.SpawnRestoredBadge(id, grip, grip.position);
            card.GetComponent<Collider>().enabled = false;
            hand.Add(card);
        }
        activeIndex = Mathf.Max(0, saved.activeHandIndex);
        ArrangeHand();
        if (carton != null)
        {
            carriedCarton = carton;
            Vector3 offset = cartonCarryOffset;
            offset.z = Mathf.Max(offset.z, carton.ShellSize.y * .5f + view.nearClipPlane + .1f);
            carton.Lift(view.transform, offset);
        }
    }

    private void LateUpdate()
    {
        if (Time.unscaledTime >= nextAutosave)
            SaveCheckpoint(false);
    }

    private void OnApplicationQuit() => SaveCheckpoint(false);

    private void SaveCheckpoint(bool showSuccess)
    {
        nextAutosave = Time.unscaledTime + autosaveInterval;
        if (archive == null || !archive.Roster.Confirmed || continueMenu || scriptedRoute)
            return;
#if UNITY_EDITOR
        if (archive.EditorSkillsMaxed)
        {
            if (showSuccess)
                checkpointStatus = "Saving is paused for this skill cheat session.";
            return;
        }
#endif
        try
        {
            archive.SaveCheckpoint(this);
            checkpointStatus = showSuccess ? "Checkpoint saved." : null;
        }
        catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
        {
            checkpointStatus = $"Could not save. {ex.Message}";
            Report(checkpointStatus);
        }
    }

    private void DrawSkillTree()
    {
        float width = Mathf.Min(580, Screen.width - 32);
        GUILayout.BeginArea(new Rect((Screen.width - width) * .5f, 32, width, Mathf.Min(440, Screen.height - 48)), GUI.skin.box);
        GUILayout.Label($"Skill Tree   |   {archive.Credits} Office Credits   |   {archive.LifetimeReturns} total returns");
        skillScroll = GUILayout.BeginScrollView(skillScroll);
        skillDescription ??= new GUIStyle(GUI.skin.label) { wordWrap = true };
        GUILayout.Space(8);
        GUILayout.Label("Handling");
        int handRank = archive.SkillRank(BadgeSkill.LargerHand);
        int maxHandRank = archive.MaxSkillRank(BadgeSkill.LargerHand);
        string handDetails = handRank < maxHandRank
            ? $"Capacity {CurrentHandCapacity} → {CurrentHandCapacity + 1} badges."
            : $"Capacity {CurrentHandCapacity} badges.";
        Node(BadgeSkill.LargerHand, $"Larger Hand  {handRank}/{maxHandRank}", handDetails);
        int sweepRank = archive.SkillRank(BadgeSkill.DeskSweeper);
        int maxSweepRank = archive.MaxSkillRank(BadgeSkill.DeskSweeper);
        int nextSweepCount = Mathf.Min(sweepRank + 1, maxSweepRank) * sweepCardsPerRank;
        string sweepDetails = sweepRank < maxSweepRank
            ? $"Press G to sweep random exposed badges. Next rank collects up to {nextSweepCount}, limited by hand space. At rank {maxSweepRank}, this reaches up to {maxSweepRank * sweepCardsPerRank} per press."
            : $"Press G to sweep up to {nextSweepCount} random exposed badges per press, limited by hand space.";
        Node(BadgeSkill.DeskSweeper, $"Desk Sweeper  {sweepRank}/{maxSweepRank}", sweepDetails);
        GUILayout.Space(8);
        GUILayout.Label("Returns");
        Node(BadgeSkill.BatchScan, "Batch Scan", "Shift+E at a normal return reader scans every eligible badge in hand.");
        Node(BadgeSkill.CartonAutoFeeder, "Carton Auto Feeder",
            "Place a carton on the feeder pad by the Open Office return desk. The reader scans one badge at a time.");
        GUILayout.EndScrollView();
        GUILayout.Space(8);
        if (GUILayout.Button("Back (Esc)"))
            skillTreeOpen = false;
        GUILayout.EndArea();

        void Node(BadgeSkill skill, string label, string details)
        {
            GUILayout.Label(details, skillDescription);
            string rejection = archive.SkillRejection(skill);
            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && rejection == null;
            string cost = $"{archive.SkillCost(skill)} credits";
            string button = archive.SkillRank(skill) >= archive.MaxSkillRank(skill) ? $"{label}   |   {rejection}"
                : rejection == null ? $"Unlock {label}   |   {cost}" : $"{label}   |   {cost}   |   {rejection}";
            if (GUILayout.Button(button))
                archive.TryUnlockSkill(skill);
            GUI.enabled = previousEnabled;
        }
    }

    private void ScanAccessBadge(bool executive)
    {
        bool wasOpen = executive ? archive.MuseumOpen : archive.Escaped;
        void PlayRelease(Vector3 position)
        {
            AudioClip releaseClip = executive ? executiveLatchSound : exitLockSound;
            if (releaseClip != null && !muteEffects && effectsVolume * accessFeedbackVolume > 0f)
                AudioSource.PlayClipAtPoint(releaseClip, position, effectsVolume * accessFeedbackVolume);
        }

        Report(executive ? archive.SwipeCeo(Active, PlayRelease) : archive.Swipe(Active, PlayRelease));
        bool isOpen = executive ? archive.MuseumOpen : archive.Escaped;
        if (wasOpen || muteEffects || effectsVolume * accessFeedbackVolume <= 0f)
            return;
        AudioClip clip = !isOpen ? denialTone : executive ? executiveChime : exitChime;
        float volume = executive && isOpen ? executiveChimeVolume : 1f;
        if (clip != null)
            feedbackAudio.PlayOneShot(clip, effectsVolume * accessFeedbackVolume * volume);
    }

    private void PlayFeedback(AudioClip clip)
    {
        if (clip != null && !muteEffects && effectsVolume > 0f)
            feedbackAudio.PlayOneShot(clip, effectsVolume);
    }

    internal void PlayContainerCue(AudioClip clip, Vector3 position, float volume, ContainerCue fallback)
    {
        if (muteEffects || volume * effectsVolume <= 0f)
            return;
        if (clip == null)
            clip = containerCues[(int)fallback];
        if (clip != null)
            AudioSource.PlayClipAtPoint(clip, position, volume * effectsVolume);
    }

    private AudioClip CreateFeedbackSound(string label, float duration, float startPitch, float endPitch, float noise = 0f)
    {
        const int sampleRate = 22050;
        var samples = new float[Mathf.RoundToInt(duration * sampleRate)];
        float phase = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float progress = (float)i / (samples.Length - 1);
            phase += Mathf.Lerp(startPitch, endPitch, progress) * (2f * Mathf.PI / sampleRate);
            float envelope = Mathf.Min(1f, progress * 30f) * (1f - progress) * (1f - progress);
            float texture = noise > 0f ? Mathf.Sin(i * 12.9898f) * Mathf.Sin(i * 3.917f) : 0f;
            samples[i] = Mathf.Lerp(Mathf.Sin(phase), texture, noise) * envelope * .45f;
        }
        AudioClip clip = AudioClip.Create(label, samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        generatedSounds.Add(clip);
        return clip;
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

