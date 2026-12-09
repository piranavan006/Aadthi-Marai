// Input System only: refreshed after katana pickup fix.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DefaultExecutionOrder(200)]
[RequireComponent(typeof(CharacterController))]
public class AadthiHeroMovement : MonoBehaviour
{
    public bool UiInputBlocked { get; set; }
    // A scripted scene can hold the hero still without disabling collision.
    public bool CinematicMovementLocked { get; set; }
    public bool IsDead { get; private set; }
    public void EnterDeathState()
    {
        if (IsDead) return;
        IsDead = true; UiInputBlocked = true; IsZiplining = false;
        StopAllCoroutines();
        jumpPending = jumpInFlight = katanaTransferPending = swordBusy = false;
        impactKnockdownAnimation = impactUsedAuthoredFall = false; impactPoseUntil = impactControlUntil = 0f;
        katanaClipPlaying = katanaClipHolding = false;
        slideTimer = 0f; planarVelocity = velocityChange = impactVelocity = Vector3.zero;
        if (animator) animator.SetFloat("Speed", 0f);
    }
    public bool RunToggled { get; private set; }
    // Horizontal speed from the complete controller move, including stair
    // support. CharacterController.velocity may be overwritten by step-down.
    public float GroundSpeed { get; private set; }
    public void ToggleRun() { if (!UiInputBlocked) RunToggled = !RunToggled; }
    public Animator animator;
    public Transform view;
    public AnimationClip katanaDrawClip;
    public AnimationClip katanaSheatheClip;
    public const string KatanaDrawLayer="Katana Draw";
    private bool katanaClipPlaying,katanaClipHolding,katanaClipContact;
    public bool IsUsingKatanaDrawClip=>katanaClipPlaying||katanaClipHolding;
    public float KatanaTransferPositionJump {get;private set;}
    public float KatanaTransferRotationJump {get;private set;}
    public void OnKatanaDrawContact()
    {
        if(!katanaClipPlaying||katanaClipContact)return;
        katanaClipContact=true;katanaTransferToSheath=false;katanaTransferPending=true;
    }


    private bool katanaTransferPending, katanaTransferToSheath;
    public bool IsKatanaDrawn => swordDrawn;
    // The carried katana lives under a separate scale-isolated root when drawn.
    // Expose its actual tip so effects follow the weapon instead of the player root.
    public Vector3 LightningSwordTip
    {
        get
        {
            if (!katana) return swordHand ? swordHand.position : transform.position + Vector3.up;
            var tip = katana.Find("Dark Katana Model/Dark katana swing trail");
            return tip ? tip.position : katana.TransformPoint(0f, .62f, 0f);
        }
    }
    public bool CombatAttackActive { get; set; }
    public bool HasMovementInput { get; private set; }
    public bool IsKatanaBusy => swordBusy || CombatAttackActive || IsReactingToImpact || IsZiplining;
    public void ToggleKatana() { if (!AadthiClueStonePuzzle.IsCarryingStone && !swordBusy && !CombatAttackActive && !IsZiplining && !IsReactingToImpact && !jumpPending && slideTimer <= 0f && motor && motor.isGrounded) StartCoroutine(DrawOrSheatheKatana()); }
    public float walkSpeed = 2.5f;
    public float runSpeed = 5.5f;
    [Min(0.1f)] public float jumpHeight = 1.1f;
    [Min(1f)] public float jumpGravityMultiplier = 1.6f;
    [Min(0f)] public float standingJumpPreparation = .12f;
    [Min(0f)] public float movingJumpPreparation = .08f;
    [Min(.5f)] public float slideDuration = 1.25f;
    private bool jumpPending;
    private float jumpLaunchTime;
    private CharacterController motor;
    private float verticalSpeed;
    private bool supportedGround, jumpInFlight;
    private float lastSupportedTime = float.NegativeInfinity;
    private readonly RaycastHit[] groundSupportHits = new RaycastHit[24];
    public bool HasGroundSupport => supportedGround;
    private const float StepDownDistance = .25f;
    private const float GroundAnimationGrace = .10f;
    private Vector3 planarVelocity;
    private Vector3 velocityChange;
    private Vector3 impactVelocity;
    private float impactControlUntil, impactPoseUntil;
    private bool impactKnockdownAnimation, impactUsedAuthoredFall;
    public bool IsReactingToImpact => impactKnockdownAnimation || Time.time < impactPoseUntil;

    // The CharacterController is kinematic: feed impulses through its own Move call.
    public void ApplyFallingTreeImpact(Vector3 pushDirection)
    {
        if (IsDead || !motor || !motor.enabled) return;
        pushDirection = Vector3.ProjectOnPlane(pushDirection, Vector3.up);
        if (pushDirection.sqrMagnitude < .001f) pushDirection = -transform.forward;
        impactVelocity = pushDirection.normalized * 7.2f;
        impactControlUntil = Time.time + 2.15f;
        impactPoseUntil = Time.time + 2.55f;
        planarVelocity = velocityChange = Vector3.zero;
        jumpPending = false; slideTimer = 0f;
        verticalSpeed = Mathf.Max(verticalSpeed, 3.4f);
        supportedGround = false; jumpInFlight = true;
        if (animator)
        {
            int fallState = Animator.StringToHash("Base Layer.Death");
            impactKnockdownAnimation = animator.HasState(0, fallState);
            impactUsedAuthoredFall = impactKnockdownAnimation;
            if (impactKnockdownAnimation)
            {
                animator.ResetTrigger("Jump");
                animator.SetBool("Sliding", false);
                animator.CrossFadeInFixedTime(fallState, .06f, 0, 0f);
            }
            else { animator.SetFloat("JumpMoving", 0f); animator.SetTrigger("Jump"); }
        }
    }
    // Brief, grounded recoil for a successful bear strike. The existing
    // health event supplies the hurt sound and screen feedback.
    public void ApplyBearImpact(Vector3 pushDirection)
    {
        if (IsDead || IsZiplining || !motor || !motor.enabled) return;
        Vector3 away = Vector3.ProjectOnPlane(pushDirection, Vector3.up);
        if (away.sqrMagnitude < .001f) away = -transform.forward;
        impactVelocity = away.normalized * 3.2f;
        impactControlUntil = Time.time + .40f;
        impactPoseUntil = Time.time + .65f;
        impactKnockdownAnimation = false; impactUsedAuthoredFall = false;
        planarVelocity = velocityChange = Vector3.zero;
        jumpPending = false; slideTimer = 0f;
    }
    public bool IsZiplining { get; private set; }
    private Vector3 ziplineGrip;
    private float ziplinePoseWeight;
    private float ziplineRelease;
    private ZiplineHandGrip ziplineLeftGrip,ziplineRightGrip;
    public float ZiplineGripHeight { get; private set; } = 2.2f;

    public bool BeginZipline()
    {
        if (IsDead || IsZiplining || UiInputBlocked || IsKatanaBusy || swordDrawn || !motor || !motor.enabled || !(motor.isGrounded || supportedGround)) return false;
        BindZiplineHands();
        if(animator && animator.isHuman)
        {
            var upper=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            var lower=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            var hand=animator.GetBoneTransform(HumanBodyBones.RightHand);
            if(upper && lower && hand)
            {
                float armLength=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,hand.position);
                ZiplineGripHeight=Mathf.Clamp(upper.position.y-transform.position.y+armLength*.88f+.07f,1.9f,2.65f);
            }
        }
        ziplinePoseWeight=ziplineRelease=0f;
        IsZiplining = true;
        jumpPending = jumpInFlight = false; slideTimer = 0f;
        planarVelocity = velocityChange = impactVelocity = Vector3.zero; verticalSpeed = 0f;
        motor.enabled = false;
        // Keep a stable torso underneath the hanging pose. The falling clip
        // otherwise lowers the shoulders away from the fixed hand grip.
        if (animator) { animator.SetBool("Grounded", true); animator.SetFloat("Speed", 0f); animator.CrossFadeInFixedTime("Base Layer.Human Locomotion",.12f,0); }
        return true;
    }

    public void MoveZipline(Vector3 feet, Vector3 grip, Vector3 direction, float poseWeight = 1f, float release = 0f)
    {
        if (!IsZiplining || IsDead) return;
        transform.position = feet; ziplineGrip = grip; ziplinePoseWeight=Mathf.Clamp01(poseWeight);
        ziplineRelease=Mathf.Clamp01(release);
        Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
        if (flat.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(flat);
    }

    public void EndZipline(Vector3 landing)
    {
        if (!IsZiplining) return;
        IsZiplining = false;
        if (IsDead) return;
        transform.position = landing;
        motor.enabled = true; verticalSpeed = -2f; supportedGround = false; jumpInFlight = false;
        if(animator)
        {
            animator.SetBool("Grounded",true);animator.SetFloat("VerticalSpeed",0f);
            animator.CrossFadeInFixedTime("Base Layer.Human Locomotion",.18f,0);
        }
        var fall = GetComponent<AadthiFallDamage>(); if (fall) fall.ResetTracking();
    }

    private float slideTimer;
    private Vector3 slideDirection;
    private float defaultHeight;
    private Vector3 defaultCenter;
    private readonly Collider[] slideHeadroomHits = new Collider[16];
    private bool slideRecoveryBlocked;
    private bool hasSlideProgress;
    private bool hasJumpAirProgress;
    public bool IsSliding => slideTimer > 0f;
    public bool IsSlideRecoveryBlocked => slideRecoveryBlocked;
    private bool swordDrawn;
    private bool swordBusy;
    private Transform ikTarget;
    private float ikWeight;
    void Awake()
    {
        motor = GetComponent<CharacterController>(); defaultHeight = motor.height; defaultCenter = motor.center;
        // Remove the detached paper prop on the backpack, not the playable map UI.
        foreach(var child in GetComponentsInChildren<Transform>(true))
            if(child.name=="Folded field map - backpack pocket")child.gameObject.SetActive(false);
        if (animator) foreach (var parameter in animator.parameters)
        {
            if (parameter.name == "SlideProgress") hasSlideProgress = true;
            if (parameter.name == "JumpAirProgress") hasJumpAirProgress = true;
        }
        // Footsteps belong to the player, even when the optional zipline
        // encounter has not been installed or is still initializing.
        if (!GetComponent<AadthiHeroActionAudio>()) gameObject.AddComponent<AadthiHeroActionAudio>();
    }
    private bool HasStandingRoom()
    {
        Vector3 currentTop = transform.TransformPoint(motor.center + Vector3.up * (motor.height * .5f - motor.radius));
        Vector3 standingTop = transform.TransformPoint(defaultCenter + Vector3.up * (defaultHeight * .5f - motor.radius));
        float radius = Mathf.Max(.01f, motor.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z) - .02f);
        int count = Physics.OverlapCapsuleNonAlloc(currentTop, standingTop, radius, slideHeadroomHits, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (slideHeadroomHits[i] && !slideHeadroomHits[i].transform.IsChildOf(transform)) return false;
        return true;
    }
    // Probe below the capsule, ignoring the hero and steep side faces. A
    // shallow downward step is support, not the start of a jump animation.
    private bool FindGroundSupport(out float gap)
    {
        Vector3 up = transform.up;
        Vector3 scale = transform.lossyScale;
        float radialScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float radius = motor.radius * radialScale;
        float height = Mathf.Max(radius * 2f, motor.height * Mathf.Abs(scale.y));
        float shell = Mathf.Min(radius * .35f, Mathf.Max(.015f, motor.skinWidth * radialScale));
        float castRadius = Mathf.Max(.025f, radius - shell);
        const float lift = .08f;
        Vector3 bottomCenter = transform.TransformPoint(motor.center) - up * (height * .5f - radius);
        int count = Physics.SphereCastNonAlloc(bottomCenter + up * lift, castRadius, -up,
            groundSupportHits, lift + shell + StepDownDistance, ~0, QueryTriggerInteraction.Ignore);
        gap = float.PositiveInfinity;
        float minimumNormal = Mathf.Cos(Mathf.Min(60f, motor.slopeLimit + 3f) * Mathf.Deg2Rad);
        for (int i = 0; i < count; i++)
        {
            var hit = groundSupportHits[i];
            if (!hit.collider || hit.collider.transform.IsChildOf(transform)
                || Vector3.Dot(hit.normal, up) < minimumNormal) continue;
            float candidate = hit.distance - lift - shell;
            if (candidate >= -.06f && candidate < gap) gap = candidate;
        }
        return !float.IsPositiveInfinity(gap);
    }

    // Prevent walking up steep rock faces while keeping sideways and downhill
    // movement available. Only consider the mountain collision surface here:
    // stairs, gate panels, jumping and other level geometry keep their rules.
    private Vector3 LimitMountainWallMotion(Vector3 motion)
    {
        Vector3 horizontal = Vector3.ProjectOnPlane(motion, transform.up);
        float distance = horizontal.magnitude;
        if (distance < .00001f) return motion;
        float radialScale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
        float radius = motor.radius * radialScale;
        float probeRadius = Mathf.Max(.025f, radius * .8f);
        Vector3 bottom = transform.TransformPoint(motor.center) - transform.up * (motor.height * Mathf.Abs(transform.lossyScale.y) * .5f - radius);
        Vector3 origin = bottom + transform.up * .12f;
        int count = Physics.SphereCastNonAlloc(origin, probeRadius, horizontal / distance,
            mountainWallHits, distance + radius - probeRadius + .10f, ~0, QueryTriggerInteraction.Ignore);
        Vector3 result = horizontal;
        float maxGroundNormal = Mathf.Cos((motor.slopeLimit + 2f) * Mathf.Deg2Rad);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = mountainWallHits[i];
            if (!hit.collider || hit.collider.name != "Closed walking mountain collision") continue;
            float up = Vector3.Dot(hit.normal, transform.up);
            if (up < -.01f || up >= maxGroundNormal) continue;
            Vector3 outward = Vector3.ProjectOnPlane(hit.normal, transform.up).normalized;
            float uphill = Vector3.Dot(result, outward);
            if (uphill < 0f) result -= outward * uphill;
        }
        // Sphere casts can miss a wall that already overlaps the capsule.
        // Sample the actual rock just ahead as well, including during jumps.
        // The probe is limited to the mountain mesh and the reachable jump
        // height, so it does not change the bridge or ordinary level jumps.
        Vector3 feet = transform.TransformPoint(motor.center) - transform.up * (motor.height * Mathf.Abs(transform.lossyScale.y) * .5f);
        Vector3 groundProbe = feet + horizontal / distance * (radius + distance + .22f) + transform.up * (jumpHeight + .7f);
        count = Physics.RaycastNonAlloc(groundProbe, -transform.up, mountainWallHits, jumpHeight + 2.7f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = mountainWallHits[i];
            if (!hit.collider || hit.collider.name != "Closed walking mountain collision") continue;
            float up = Vector3.Dot(hit.normal, transform.up);
            float height = Vector3.Dot(hit.point - feet, transform.up);
            if (up <= .01f || up >= maxGroundNormal || height < -.10f || height > jumpHeight + .5f) continue;
            Vector3 outward = Vector3.ProjectOnPlane(hit.normal, transform.up).normalized;
            float uphill = Vector3.Dot(result, outward);
            if (uphill < 0f) result -= outward * uphill;
        }
        return result + Vector3.Project(motion, transform.up);
    }
    private readonly RaycastHit[] mountainWallHits = new RaycastHit[24];

    void Update()
    {
        if (IsDead || IsZiplining || !motor || !motor.enabled) return;
        if (CinematicMovementLocked)
        {
            planarVelocity=velocityChange=impactVelocity=Vector3.zero;
            verticalSpeed=-2f;jumpPending=jumpInFlight=false;slideTimer=0f;
            GroundSpeed=0f;HasMovementInput=false;
            if(animator){animator.SetFloat("Speed",0f);animator.SetBool("Sliding",false);}
            return;
        }
        if (impactKnockdownAnimation && Time.time >= impactControlUntil && (supportedGround || motor.isGrounded))
        {
            impactKnockdownAnimation = false;
            if (animator) animator.CrossFadeInFixedTime("Base Layer.Human Locomotion", .45f, 0);
        }
        Vector2 input = Vector2.zero;
        bool running = false;
        bool slidePressed = false;
        bool drawPressed = false;
        bool jumpPressed = false;
        bool wasGrounded = motor.isGrounded || supportedGround;
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            input.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
            input.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
            if (keyboard.capsLockKey.wasPressedThisFrame) ToggleRun();
            running = RunToggled || keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            slidePressed = keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.rightCtrlKey.wasPressedThisFrame;
            drawPressed = keyboard.eKey.wasPressedThisFrame;
            jumpPressed = keyboard.spaceKey.wasPressedThisFrame;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        running = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        jumpPressed = Input.GetKeyDown(KeyCode.Space);
#endif
        if (UiInputBlocked) { input = Vector2.zero; running = false; slidePressed = false; drawPressed = false; jumpPressed = false; planarVelocity = Vector3.zero; velocityChange = Vector3.zero; }
        if (CombatAttackActive) { slidePressed=drawPressed=jumpPressed=false; }
        if (IsReactingToImpact) { input=Vector2.zero; running=false; slidePressed=drawPressed=jumpPressed=false; }
        HasMovementInput=input.sqrMagnitude>.01f;
        Vector3 forward = view ? Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized : Vector3.forward;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 direction = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1);
        if (swordBusy) slidePressed = false;
        if (slidePressed && !jumpPressed && !jumpPending && wasGrounded && running && direction.sqrMagnitude > .2f && slideTimer <= 0f)
        {
            slideTimer = slideDuration;
            slideDirection = direction.normalized;
        }
        bool sliding = slideTimer > 0f;
        float slideProgress = sliding ? Mathf.Clamp01(1f - slideTimer / slideDuration) : 0f;
        slideRecoveryBlocked = sliding && slideProgress >= .64f && !HasStandingRoom();
        if (sliding)
        {
            // Keep the seated pose and the short capsule until the head is clear.
            if (slideRecoveryBlocked) slideTimer = slideDuration * .36f;
            else slideTimer = Mathf.Max(0f, slideTimer - Time.deltaTime);
            slideProgress = Mathf.Clamp01(1f - slideTimer / slideDuration);
        }
        if (drawPressed && !swordBusy && !sliding && !jumpPending && wasGrounded) ToggleKatana();
        Vector3 targetVelocity = direction * (running ? runSpeed : walkSpeed);
        if (sliding)
        {
            float slideSpeed = slideProgress < .64f
                ? Mathf.Lerp(4.8f, 1.6f, Mathf.SmoothStep(0f, 1f, slideProgress / .64f))
                : Mathf.Lerp(1.6f, .25f, Mathf.SmoothStep(0f, 1f, (slideProgress - .64f) / .36f));
            targetVelocity = slideRecoveryBlocked ? direction * walkSpeed * .6f : slideDirection * slideSpeed;
        }
        planarVelocity = Vector3.SmoothDamp(planarVelocity, targetVelocity, ref velocityChange, .14f);
        if (planarVelocity.sqrMagnitude > .004f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(planarVelocity), 540 * Time.deltaTime);
#if ENABLE_INPUT_SYSTEM
        else if (CombatAttackActive && !UiInputBlocked && view && Mouse.current != null &&
                 Cursor.lockState == CursorLockMode.Locked && Mathf.Abs(Mouse.current.delta.ReadValue().x) > .01f && forward.sqrMagnitude > .01f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(forward), 540 * Time.deltaTime);
#endif
        float gravity = Physics.gravity.y * jumpGravityMultiplier;
        if (wasGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        if (jumpPressed && wasGrounded && verticalSpeed <= 0f && !swordBusy && !sliding && !jumpPending)
        {
            bool moving = direction.sqrMagnitude > .01f || planarVelocity.sqrMagnitude > .04f;
            jumpPending = true;
            jumpLaunchTime = Time.time + (moving ? movingJumpPreparation : standingJumpPreparation);
            if (animator)
            {
                animator.SetFloat("JumpMoving", moving ? 1f : 0f);
                animator.SetTrigger("Jump");
            }
        }
        if (jumpPending)
        {
            if (!wasGrounded || swordBusy) jumpPending = false;
            else if (Time.time >= jumpLaunchTime)
            {
                verticalSpeed = Mathf.Sqrt(Mathf.Max(0.01f, -2f * gravity * jumpHeight));
                jumpInFlight = true;
                supportedGround = false;
                jumpPending = false;
            }
        }
        // Integrate the arc over the frame so low frame rates keep the intended jump height.
        float verticalDistance = verticalSpeed * Time.deltaTime + .5f * gravity * Time.deltaTime * Time.deltaTime;
        verticalSpeed += gravity * Time.deltaTime;
        float crouch = sliding ? Mathf.SmoothStep(0f, 1f, slideProgress / .16f)
            * (1f - Mathf.SmoothStep(0f, 1f, (slideProgress - .64f) / .36f)) : 0f;
        motor.height = Mathf.Lerp(defaultHeight, defaultHeight * .62f, crouch);
        motor.center = defaultCenter + Vector3.up * (motor.height - defaultHeight) * .5f;
        Vector3 positionBeforeMove = transform.position;
        Vector3 travel = (planarVelocity + impactVelocity) * Time.deltaTime + Vector3.up * verticalDistance;
        CollisionFlags collisions = motor.Move(LimitMountainWallMotion(travel));
        impactVelocity = Vector3.MoveTowards(impactVelocity, Vector3.zero, (wasGrounded ? 9f : 4f) * Time.deltaTime);
        if ((collisions & CollisionFlags.Sides) != 0) impactVelocity *= .45f;
        if ((collisions & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
        bool grounded = (collisions & CollisionFlags.Below) != 0 && verticalSpeed <= 0f;
        // Stay in contact while descending short stairs. Never snap during
        // jump takeoff or pull an airborne character onto a distant floor.
        bool recentSupport = wasGrounded || Time.time - lastSupportedTime <= .12f;
        if (!jumpPending && verticalSpeed <= 0f && recentSupport
            && FindGroundSupport(out float supportGap))
        {
            if (supportGap > .04f && supportGap <= StepDownDistance)
            {
                var downContact = motor.Move(-transform.up * (supportGap + .015f));
                grounded |= (downContact & CollisionFlags.Below) != 0;
            }
            grounded |= supportGap <= .085f;
        }
        supportedGround = grounded && !jumpPending;
        if (supportedGround)
        {
            lastSupportedTime = Time.time;
            jumpInFlight = false;
            verticalSpeed = -2f;
        }
        bool animationGrounded = supportedGround || (!jumpInFlight && !jumpPending
            && verticalSpeed <= 0f && Time.time - lastSupportedTime < GroundAnimationGrace);
        float actualSpeed = Time.deltaTime > .00001f
            ? Vector3.ProjectOnPlane(transform.position - positionBeforeMove, transform.up).magnitude / Time.deltaTime : 0f;
        float speed = Mathf.Min(planarVelocity.magnitude, actualSpeed);
        GroundSpeed = supportedGround ? speed : 0f;
        float blend = speed <= walkSpeed ? speed / walkSpeed : 1 + (speed - walkSpeed) / Mathf.Max(.01f, runSpeed - walkSpeed);
        if (animator) animator.SetFloat("Speed", Mathf.Clamp(blend, 0, 2), .055f, Time.deltaTime);
        if (animator) animator.SetBool("Sliding", sliding);
        if (animator && hasSlideProgress) animator.SetFloat("SlideProgress", slideProgress);
        if (animator) animator.SetBool("Grounded", animationGrounded && !jumpPending);
        if (animator) animator.SetFloat("VerticalSpeed", jumpPending ? 0f : verticalSpeed);
        // Sample the air pose from the physical arc: apex at .5, feet
        // extending during descent. A low ceiling or ledge cannot leave a
        // timed jump clip hanging in a tucked pose.
        if (animator && hasJumpAirProgress)
        {
            float launchSpeed = Mathf.Sqrt(Mathf.Max(.01f, -2f * gravity * jumpHeight));
            animator.SetFloat("JumpAirProgress", jumpPending ? 0f : animationGrounded ? 1f
                : Mathf.Clamp01(.5f - verticalSpeed / (2f * launchSpeed)));
        }
    }

    private AadthiKatanaReach reachMotion;
    private Transform swordGrip;

    private Transform katana;
    private Transform katanaMount;
    private Transform swordHand;
    private Transform katanaCarryRoot;
    private Vector3 stowedPosition;
    private Quaternion stowedRotation;
    private Vector3 stowedScale;


    private Transform FindPart(string partName)
    {
        foreach (var part in GetComponentsInChildren<Transform>(true))
            if (part.name == partName) return part;
        return null;
    }

    private bool PrepareKatana()
    {
        if (katana && katanaMount && swordHand && swordHand.gameObject.activeInHierarchy) return true;
        katana = FindPart("Drawn Katana");
        katanaMount = FindPart("Visible Katana");
        // Use the Animator's mapped hand, not another active imported wrist.
        swordHand = animator && animator.isHuman
            ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
        if (!katana || !katanaMount || !swordHand) return false;
        stowedPosition = katana.localPosition;
        stowedRotation = katana.localRotation;
        stowedScale = katana.localScale;

        return true;
    }

    private void ShowStoredHandle(bool visible)
    {
        foreach (Transform part in katanaMount)
            if (part.name == "Katana Handle" || part.name == "Katana Guard")
                foreach (var renderer in part.GetComponents<Renderer>()) renderer.enabled = visible;
    }

    private void AlignSwordGrip(Quaternion rotation)
    {
        if (!swordGrip)
            foreach (var part in katana.GetComponentsInChildren<Transform>(true))
                if (part.name == "Katana Palm Socket") { swordGrip = part; break; }
        if (!swordGrip) swordGrip = katana.Find("Katana Grip");
        Vector3 palm = reachMotion ? reachMotion.GripCenter : swordHand.position;
        katana.rotation = rotation;
        // Align the visible handle itself, including its real scale and offset.
        if (swordGrip) katana.position += palm - swordGrip.position;
        else katana.position = palm + rotation * new Vector3(0,.10f,0);
    }

    // The relic animation has already brought the sword to the hero's hands.
    public bool EquipClaimedKatana()
    {
        if(IsDead || swordDrawn || swordBusy || !animator || !PrepareKatana())return false;
        if(!reachMotion)reachMotion=animator.GetComponent<AadthiKatanaReach>();
        if(!reachMotion)reachMotion=animator.gameObject.AddComponent<AadthiKatanaReach>();
        if(!reachMotion.Begin(animator,swordHand,katanaMount,stowedPosition,stowedRotation))return false;
        reachMotion.SetPhase(1f);reachMotion.SetHolding(true);reachMotion.End();
        swordDrawn=true;AttachKatanaToHand();return true;
    }

    private void AttachKatanaToHand()
    {
        Vector3 beforePosition=katana.position;Quaternion beforeRotation=katana.rotation;
        // Animated bones can carry non-uniform scale. Rotating a child under
        // that hierarchy shears/stretches the blade; dividing lossyScale does
        // not undo that matrix. Keep visuals under a unit-scale world root
        // and copy only the hand's position/rotation through AlignSwordGrip.
        Vector3 worldScale = katana.lossyScale;
        if (!katanaCarryRoot)
        {
            var carry = new GameObject("Katana Carry (scale isolated)");
            carry.hideFlags = HideFlags.DontSave;
            katanaCarryRoot = carry.transform;
        }
        katanaCarryRoot.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        katanaCarryRoot.localScale = Vector3.one;
        katana.SetParent(katanaCarryRoot, false);
        katana.localScale = worldScale;
        katana.gameObject.SetActive(true);
        AlignSwordGrip(reachMotion ? reachMotion.SwordRotation : swordHand.rotation);
        KatanaTransferPositionJump=Vector3.Distance(beforePosition,katana.position);
        KatanaTransferRotationJump=Quaternion.Angle(beforeRotation,katana.rotation);
        foreach (var renderer in katana.GetComponentsInChildren<Renderer>(true)) renderer.enabled = true;
        ShowStoredHandle(false);
    }
    void OnDestroy()
    {
        if (katanaCarryRoot) Destroy(katanaCarryRoot.gameObject);
    }
    private void StoreKatana()
    {
        katana.SetParent(katanaMount, false);
        katana.localPosition = stowedPosition;
        katana.localRotation = stowedRotation;
        katana.localScale = stowedScale;
        foreach (var renderer in katana.GetComponentsInChildren<Renderer>(true)) renderer.enabled = true;
        ShowStoredHandle(false);
    }

    private System.Collections.IEnumerator DrawOrSheatheKatana()
    {
        if(!PrepareKatana() || !animator) yield break;
        int drawLayer=animator.GetLayerIndex(KatanaDrawLayer);
        int drawState=Animator.StringToHash(KatanaDrawLayer+".Katana_Draw");
        if(!swordDrawn&&katanaDrawClip&&katanaDrawClip.name=="Katana_Draw"&&drawLayer>=0&&animator.HasState(drawLayer,drawState))
        {
            yield return PlayKatanaDrawClip(drawLayer,drawState);yield break;
        }
        katanaClipHolding=false;
        if(drawLayer>=0)animator.SetLayerWeight(drawLayer,0);
        int layer=animator.GetLayerIndex("Katana Authored");
        if(layer>=0)
        {
            animator.SetLayerWeight(layer,0);
            animator.Play("Katana Authored.Rest",layer,0);
        }
        if(!reachMotion) reachMotion=animator.GetComponent<AadthiKatanaReach>();
        if(!reachMotion) reachMotion=animator.gameObject.AddComponent<AadthiKatanaReach>();
        if(!reachMotion.Begin(animator,swordHand,katanaMount,stowedPosition,stowedRotation)) yield break;
        reachMotion.UseKatanaDrawTargets(false);
        swordBusy=true;
        bool sheathing=swordDrawn;
        bool transferred=false;
        const float duration=2.15f;
        float elapsed=0;
        try
        {
            while(elapsed<duration)
            {
                float progress=Mathf.Clamp01(elapsed/duration);
                float eased=Mathf.SmoothStep(0f,1f,progress);
                float posePhase=sheathing ? 1-eased : eased;
                reachMotion.SetPhase(posePhase);
                // Transfer only while the palm is at the handle. The following
                // LateUpdate poses the arm before positioning the sword.
                bool contact=sheathing ? posePhase<=AadthiKatanaReach.GripPhase : posePhase>=AadthiKatanaReach.GripPhase;
                if(!transferred && contact)
                {
                    katanaTransferToSheath=sheathing;
                    katanaTransferPending=true;
                    transferred=true;
                }
                yield return null;
                elapsed+=Time.deltaTime;
            }
            swordDrawn=!sheathing;
            reachMotion.SetHolding(swordDrawn);
        }
        finally
        {
            reachMotion.End();
            katanaTransferPending=false;
            swordBusy=false;
        }
    }
    private System.Collections.IEnumerator PlayKatanaDrawClip(int layer,int state)
    {
        if(!reachMotion)reachMotion=animator.GetComponent<AadthiKatanaReach>();
        if(!reachMotion)reachMotion=animator.gameObject.AddComponent<AadthiKatanaReach>();
        if(!reachMotion.Begin(animator,swordHand,katanaMount,stowedPosition,stowedRotation))yield break;
        reachMotion.UseKatanaDrawTargets(true);
        swordBusy=true;katanaClipPlaying=true;katanaClipContact=false;
        animator.SetLayerWeight(layer,0);animator.Play(KatanaDrawLayer+".Rest",layer,0);animator.Update(0);
        animator.SetLayerWeight(layer,1);
        animator.CrossFadeInFixedTime(state,.12f,layer,0);
        float elapsed=0,duration=katanaDrawClip.length;
        try
        {
            while(elapsed<duration+.25f)
            {
                var current=animator.GetCurrentAnimatorStateInfo(layer);
                var next=animator.GetNextAnimatorStateInfo(layer);
                float progress=animator.IsInTransition(layer)&&next.fullPathHash==state?next.normalizedTime:current.fullPathHash==state?current.normalizedTime:0;
                reachMotion.SetPhase(Mathf.Clamp01(progress));
                // Event-driven transfer, with a normalized-time fallback for a frame hitch.
                if(!katanaClipContact&&progress>=AadthiKatanaReach.GripPhase)OnKatanaDrawContact();
                if(progress>=1&&!animator.IsInTransition(layer))break;
                yield return null;elapsed+=Time.deltaTime;
            }
            if(!katanaClipContact)throw new System.InvalidOperationException("Katana_Draw did not reach its grip event.");
            swordDrawn=true;katanaClipHolding=false;reachMotion.SetPhase(1);reachMotion.SetHolding(true);
            reachMotion.End();katanaClipPlaying=false;
            // Release the completed draw layer so its final raised-arm pose cannot freeze.
            float settle=0;
            while(settle<.30f)
            {
                animator.SetLayerWeight(layer,1-Mathf.SmoothStep(0f,1f,settle/.30f));
                yield return null;settle+=Time.deltaTime;
            }
            animator.SetLayerWeight(layer,0);animator.Play(KatanaDrawLayer+".Rest",layer,0);
        }
        finally
        {
            reachMotion.End();katanaClipPlaying=false;katanaTransferPending=false;swordBusy=false;
        }
    }
    void LateUpdate()
    {
        if (IsDead)
        {
            if (swordDrawn && animator && katana && katanaCarryRoot)
            {
                var grip = animator.GetComponent<AadthiKatanaGrip>();
                if (grip) { grip.Apply(1f); AlignSwordGrip(grip.SwordRotation); }
            }
            return;
        }
        if (IsZiplining) { ApplyZiplinePose(); return; }
        if (!IsReactingToImpact) ApplyReferenceJumpPose();
        else if (!impactUsedAuthoredFall) ApplyTreeImpactPose();
        if (!IsReactingToImpact) ApplyRavineFallPose();
        if (reachMotion && (swordBusy || swordDrawn) && !CombatAttackActive)
        {
            if(katanaClipPlaying||katanaClipHolding){if(katanaClipPlaying){reachMotion.ConstrainClipContact();reachMotion.BlendDrawFinish();}reachMotion.FollowAnimatedHand();}
            else reachMotion.EvaluatePose();
        }
        // Contact is evaluated after posing the arm, so the hand reaches the
        // stored handle before the weapon leaves its backpack socket.
        if (katanaTransferPending)
        {
            if (katanaTransferToSheath) StoreKatana();
            else AttachKatanaToHand();
            katanaTransferPending = false;
        }
        if ((!swordBusy && !swordDrawn) || !reachMotion || !katana || !swordHand
            || !katanaCarryRoot || katana.parent != katanaCarryRoot) return;
        if (CombatAttackActive) { GetComponent<AadthiKatanaCombat>()?.ApplyAttackPose(); var combatGrip=animator.GetComponent<AadthiKatanaGrip>(); AlignSwordGrip(combatGrip ? combatGrip.SwordRotation : reachMotion.SwordRotation); }
        else AlignSwordGrip(reachMotion.SwordRotation);
    }
    // Called after the normal LateUpdate so locomotion cannot overwrite the cast pose.
    public void ApplyLightningCastPose(AadthiLightningPower lightning)
    {
        if(!lightning || !swordDrawn || IsDead || IsZiplining || IsReactingToImpact || CombatAttackActive || !animator || !katana || !reachMotion || !swordHand || !lightning.ApplyCastPose())return;
        var grip=animator.GetComponent<AadthiKatanaGrip>();
        if(grip)grip.Apply(1f);
        AlignSwordGrip(grip ? grip.SwordRotation : reachMotion.SwordRotation);
    }

    // The moving-jump reference lifts one knee forward and tucks the trailing
    // leg in the air, then extends both before touchdown. Apply this on top of
    // the existing animation so locomotion, weapon grip and physics stay intact.
    void ApplyReferenceJumpPose()
    {
        if (!animator || !animator.isHuman || !jumpInFlight || jumpPending || !hasJumpAirProgress) return;
        float phase = Mathf.Clamp01(animator.GetFloat("JumpAirProgress"));
        float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.05f, .28f, phase));
        float release = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.68f, .95f, phase));
        float weight = rise * release;
        if (weight <= .001f) return;
        float moving = Mathf.Clamp01(animator.GetFloat("JumpMoving"));
        PoseJumpLeg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
                    Mathf.Lerp(20f, 32f, moving) * weight, Mathf.Lerp(35f, 48f, moving) * weight);
        PoseJumpLeg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot,
                    Mathf.Lerp(18f, 14f, moving) * weight, Mathf.Lerp(34f, 42f, moving) * weight);
        var chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        if (chest) chest.rotation = Quaternion.AngleAxis(5f * moving * weight, transform.right) * chest.rotation;
        var arm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        if (arm) arm.rotation = Quaternion.AngleAxis(-12f * weight, transform.right) * arm.rotation;
    }

    // Use the fall pose for long descents everywhere, including the mountain
    // above the river. Short, intentional jumps retain their authored pose.
    void ApplyRavineFallPose()
    {
        if (!animator || !animator.isHuman || supportedGround || jumpPending || verticalSpeed > -2f) return;
        float threshold = jumpInFlight ? -8f : -2f;
        if (verticalSpeed > threshold) return;
        float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(threshold, threshold - 5f, verticalSpeed));
        float sway = Mathf.Sin(Time.time * 5f) * 3f * weight;
        var chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        if (chest) chest.rotation = Quaternion.AngleAxis((-12f+sway)*weight, transform.right) * chest.rotation;
        var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        if (left) left.rotation = Quaternion.AngleAxis(-42f*weight, transform.forward) * left.rotation;
        if (right) right.rotation = Quaternion.AngleAxis(42f*weight, transform.forward) * right.rotation;
        PoseJumpLeg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 18f*weight, 30f*weight);
        PoseJumpLeg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 10f*weight, 20f*weight);
    }

    void ApplyZiplinePose()
    {
        if (!animator || !animator.isHuman || ziplinePoseWeight<=.001f) return;
        BindZiplineHands();
        var chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        if (chest) chest.rotation = Quaternion.AngleAxis((-5f + Mathf.Sin(Time.time * 2f) * 1.2f)*ziplinePoseWeight*(1f-ziplineRelease), transform.right) * chest.rotation;
        float leftRelease=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.9f,ziplineRelease));
        float rightRelease=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.1f,1f,ziplineRelease));
        AimZiplineArm(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, ziplineGrip-transform.right*.23f,leftRelease,ziplineLeftGrip);
        AimZiplineArm(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, ziplineGrip+transform.right*.23f,rightRelease,ziplineRightGrip);
        float sway = Mathf.Sin(Time.time * 1.8f) * 2f;
        PoseHangingLeg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, sway);
        PoseHangingLeg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, -sway);
    }

    // Align each animated thigh and shin with gravity rather than adding a
    // crouched jump pose on top of whichever airborne clip is currently playing.
    void PoseHangingLeg(HumanBodyBones upperBone, HumanBodyBones lowerBone, HumanBodyBones footBone, float sway)
    {
        var upper = animator.GetBoneTransform(upperBone);
        var lower = animator.GetBoneTransform(lowerBone);
        var foot = animator.GetBoneTransform(footBone);
        if (!upper || !lower || !foot) return;
        Vector3 thigh = lower.position - upper.position;
        Vector3 shin = foot.position - lower.position;
        if (thigh.sqrMagnitude > .0001f)
            upper.rotation = Quaternion.Slerp(upper.rotation,Quaternion.FromToRotation(thigh, Quaternion.AngleAxis(sway, transform.right) * Vector3.down) * upper.rotation,ziplinePoseWeight*(1f-ziplineRelease));
        shin = foot.position - lower.position;
        if (shin.sqrMagnitude > .0001f)
            lower.rotation = Quaternion.Slerp(lower.rotation,Quaternion.FromToRotation(shin, Quaternion.AngleAxis(6f - sway, transform.right) * Vector3.down) * lower.rotation,ziplinePoseWeight*(1f-ziplineRelease));
    }

    void BindZiplineHands()
    {
        if(!animator || !animator.isHuman)return;
        if(ziplineLeftGrip==null)ziplineLeftGrip=new ZiplineHandGrip(animator,true);
        if(ziplineRightGrip==null)ziplineRightGrip=new ZiplineHandGrip(animator,false);
    }

    // Cache palm contact and finger curl axes in the model's own hand space.
    // The wrist stays in its animated local pose while the arm reaches.
    sealed class ZiplineHandGrip
    {
        readonly bool left;
        readonly Transform hand;
        readonly Vector3 palmOffset;
        readonly Transform[] fingers=new Transform[15];
        readonly Quaternion[] neutral=new Quaternion[15];
        readonly Vector3[] curlAxis=new Vector3[15];
        public bool Valid {get;private set;}
        public ZiplineHandGrip(Animator a,bool isLeft)
        {
            left=isLeft;hand=a.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
            var index=a.GetBoneTransform(left?HumanBodyBones.LeftIndexProximal:HumanBodyBones.RightIndexProximal);
            var middle=a.GetBoneTransform(left?HumanBodyBones.LeftMiddleProximal:HumanBodyBones.RightMiddleProximal);
            var little=a.GetBoneTransform(left?HumanBodyBones.LeftLittleProximal:HumanBodyBones.RightLittleProximal);
            if(!hand || !index || !middle || !little)return;
            Vector3 along=(middle.position-hand.position).normalized;
            Vector3 across=Vector3.ProjectOnPlane(index.position-little.position,along).normalized;
            Vector3 palm=Vector3.Cross(along,across).normalized*(left?-1f:1f);
            palmOffset=Quaternion.Inverse(hand.rotation)*(Vector3.Lerp(hand.position,middle.position,.72f)+palm*.018f-hand.position);
            var ids=left?new[]{HumanBodyBones.LeftIndexProximal,HumanBodyBones.LeftIndexIntermediate,HumanBodyBones.LeftIndexDistal,
                HumanBodyBones.LeftMiddleProximal,HumanBodyBones.LeftMiddleIntermediate,HumanBodyBones.LeftMiddleDistal,
                HumanBodyBones.LeftRingProximal,HumanBodyBones.LeftRingIntermediate,HumanBodyBones.LeftRingDistal,
                HumanBodyBones.LeftLittleProximal,HumanBodyBones.LeftLittleIntermediate,HumanBodyBones.LeftLittleDistal,
                HumanBodyBones.LeftThumbProximal,HumanBodyBones.LeftThumbIntermediate,HumanBodyBones.LeftThumbDistal}:
                new[]{HumanBodyBones.RightIndexProximal,HumanBodyBones.RightIndexIntermediate,HumanBodyBones.RightIndexDistal,
                HumanBodyBones.RightMiddleProximal,HumanBodyBones.RightMiddleIntermediate,HumanBodyBones.RightMiddleDistal,
                HumanBodyBones.RightRingProximal,HumanBodyBones.RightRingIntermediate,HumanBodyBones.RightRingDistal,
                HumanBodyBones.RightLittleProximal,HumanBodyBones.RightLittleIntermediate,HumanBodyBones.RightLittleDistal,
                HumanBodyBones.RightThumbProximal,HumanBodyBones.RightThumbIntermediate,HumanBodyBones.RightThumbDistal};
            for(int i=0;i<ids.Length;i++)fingers[i]=a.GetBoneTransform(ids[i]);
            for(int i=0;i<fingers.Length;i++)if(fingers[i])
            {
                var joint=fingers[i];neutral[i]=joint.localRotation;
                var next=i%3<2?fingers[i+1]:(joint.childCount>0?joint.GetChild(0):null);
                Vector3 direction=next?next.position-joint.position:along;
                Vector3 inward=i==12?(middle.position-joint.position).normalized:palm;
                Vector3 axis=Vector3.Cross(direction,inward).normalized;
                curlAxis[i]=joint.InverseTransformDirection(axis.sqrMagnitude>.001f?axis:across);
            }
            Valid=true;
        }
        public Vector3 Offset(Quaternion wrist){return wrist*palmOffset;}
        public void Curl(float weight)
        {
            if(!Valid)return;
            for(int i=0;i<fingers.Length;i++)if(fingers[i])
            {
                float angle=i>=12?(i==12?35f:40f):(i%3==0?75f:i%3==1?85f:40f);
                fingers[i].localRotation=Quaternion.Slerp(fingers[i].localRotation,neutral[i]*Quaternion.AngleAxis(angle,curlAxis[i]),weight);
            }
        }
    }

    void AimZiplineArm(HumanBodyBones upperBone, HumanBodyBones lowerBone, HumanBodyBones handBone, Vector3 target,float release,ZiplineHandGrip grip)
    {
        var upper=animator.GetBoneTransform(upperBone); var lower=animator.GetBoneTransform(lowerBone); var hand=animator.GetBoneTransform(handBone);
        if (!upper || !lower || !hand) return;
        Vector3 shoulder=upper.position;
        float upperLength=Vector3.Distance(shoulder,lower.position), lowerLength=Vector3.Distance(lower.position,hand.position);
        float side=upperBone==HumanBodyBones.LeftUpperArm ? -1f : 1f;
        Quaternion naturalHandLocal=hand.localRotation;
        Quaternion originalUpper=upper.rotation,originalLower=lower.localRotation;
        Vector3 relaxed=shoulder-Vector3.up*((upperLength+lowerLength)*.82f)+transform.forward*.08f+transform.right*(side*.08f);
        // Keep the wrist aligned with its forearm. Re-solving palm contact
        // avoids forcing a world-space hand rotation onto a bent wrist.
        Vector3 releaseArc=transform.forward*(Mathf.Sin(release*Mathf.PI)*(upperLength+lowerLength)*.45f);
        Vector3 palmTarget=Vector3.Lerp(target,relaxed,release)+releaseArc;
        for(int iteration=0;iteration<5;iteration++)
        {
            Vector3 palmOffset=grip!=null && grip.Valid?grip.Offset(hand.rotation):Vector3.zero;
            Vector3 to=palmTarget-palmOffset-shoulder;
            float distance=Mathf.Clamp(to.magnitude,.001f,Mathf.Max(.001f,upperLength+lowerLength-.005f));
            Vector3 direction=to.normalized;
            float along=(upperLength*upperLength-lowerLength*lowerLength+distance*distance)/(2f*distance);
            float bend=Mathf.Sqrt(Mathf.Max(0f,upperLength*upperLength-along*along));
            Vector3 hint=Vector3.ProjectOnPlane(-transform.forward*.45f+transform.right*side*.55f,direction).normalized;
            if(hint.sqrMagnitude<.001f)hint=Vector3.ProjectOnPlane(transform.forward,direction).normalized;
            Vector3 elbow=shoulder+direction*along+hint*bend;
            Vector3 from=lower.position-shoulder;
            if(from.sqrMagnitude>.0001f)upper.rotation=Quaternion.FromToRotation(from,elbow-shoulder)*upper.rotation;
            from=hand.position-lower.position;
            if(from.sqrMagnitude>.0001f)lower.rotation=Quaternion.FromToRotation(from,shoulder+direction*distance-lower.position)*lower.rotation;
            hand.localRotation=naturalHandLocal;
        }
        upper.rotation=Quaternion.Slerp(originalUpper,upper.rotation,ziplinePoseWeight);
        lower.localRotation=Quaternion.Slerp(originalLower,lower.localRotation,ziplinePoseWeight);
        hand.localRotation=naturalHandLocal;
        if(grip!=null)grip.Curl(ziplinePoseWeight*(1f-release));
    }

    void ApplyTreeImpactPose()
    {
        if (!animator || !animator.isHuman) return;
        float remaining = Mathf.Clamp01((impactPoseUntil - Time.time) / 2.55f);
        float weight = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, remaining * 2.5f));
        var chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        if (chest) chest.rotation = Quaternion.AngleAxis(-20f * weight, transform.right) * chest.rotation;
        var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        if (left) left.rotation = Quaternion.AngleAxis(-26f * weight, transform.forward) * left.rotation;
        if (right) right.rotation = Quaternion.AngleAxis(26f * weight, transform.forward) * right.rotation;
        PoseJumpLeg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 15f * weight, 27f * weight);
        PoseJumpLeg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 10f * weight, 20f * weight);
    }

    void PoseJumpLeg(HumanBodyBones upperBone, HumanBodyBones lowerBone, HumanBodyBones footBone, float lift, float bend)
    {
        var upper = animator.GetBoneTransform(upperBone);
        var lower = animator.GetBoneTransform(lowerBone);
        var foot = animator.GetBoneTransform(footBone);
        if (!upper || !lower || !foot) return;
        Vector3 axis = transform.right;
        upper.rotation = Quaternion.AngleAxis(-lift, axis) * upper.rotation;
        lower.rotation = Quaternion.AngleAxis(bend, axis) * lower.rotation;
        foot.rotation = Quaternion.AngleAxis(lift - bend, axis) * foot.rotation;
    }
    void OnAnimatorIK(int layerIndex)
    {
        if (!animator || !ikTarget || ikWeight <= 0f) return;
        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, ikWeight);
        animator.SetIKRotationWeight(AvatarIKGoal.RightHand, ikWeight);
        animator.SetIKPosition(AvatarIKGoal.RightHand, ikTarget.position);
        animator.SetIKRotation(AvatarIKGoal.RightHand, ikTarget.rotation);
    }
}

















