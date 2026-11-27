using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Read the look direction before AadthiHeroMovement reads camera.forward.
[DefaultExecutionOrder(-100)]
public class AadthiFollowCamera : MonoBehaviour
{
    public bool UiInputBlocked { get; set; }
    public void CaptureCursor() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; ownsCursor = true; skipNextLook = true; }
    public Transform target;
    public Vector3 offset = new Vector3(0, 2.4f, -4.5f);
    [Min(0.01f)] public float mouseSensitivity = 0.12f;
    public float targetHeight = 1f;
    public float minimumPitch = -25f;
    public float maximumPitch = 65f;
    [Min(0.1f)] public float followSharpness = 8f;
    [Min(0.01f)] public float collisionRadius = 0.18f;
    public LayerMask obstructionLayers = ~0;
    [Min(0.01f)] public float verticalSmoothTime = .22f;
    [Min(0f)] public float groundedVerticalDeadZone = .015f;
    [Min(0.01f)] public float obstructionReturnTime = .25f;

    private float yaw;
    private float pitch;
    private float distance;
    private Vector3 smoothedFocus;
    private bool initialized;
    private bool initializedOnce;
    private bool ownsCursor;
    private bool skipNextLook;
    // Keep the camera behind the hero while a close-up interaction is active,
    // so the wheel pedestal cannot push the camera inside the character.
    public void FaceInteraction(Vector3 direction)
    {
        direction=Vector3.ProjectOnPlane(direction,Vector3.up);
        if(direction.sqrMagnitude<.001f) return;
        float targetYaw=Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
        yaw=Mathf.LerpAngle(yaw,targetYaw,1f-Mathf.Exp(-10f*Time.deltaTime));
    }
    private Vector3 followVelocity;
    private float verticalVelocity,verticalGoal,currentDistance,distanceVelocity;
    private CharacterController targetController;
    private AadthiHeroMovement targetMovement;

    private Vector3 FocusPoint => target.position + Vector3.up * (targetHeight * Mathf.Abs(target.lossyScale.y));

    void OnEnable()
    {
        initialized = false;
    }

    void InitializeOrbit()
    {
        // Match the hero's starting direction on the first jungle frame.
        Vector3 relative = offset - Vector3.up * targetHeight * target.lossyScale.y;
        distance = Mathf.Max(0.5f, relative.magnitude);
        yaw = Mathf.Atan2(-relative.x, -relative.z) * Mathf.Rad2Deg;
        if (!initializedOnce && target.gameObject.scene.name == "JungleSanctuary_Temple" && target.GetComponent<AadthiHeroMovement>())
            yaw = target.eulerAngles.y;
        pitch = Mathf.Clamp(Mathf.Asin(relative.y / distance) * Mathf.Rad2Deg,
                            minimumPitch, maximumPitch);
        smoothedFocus = FocusPoint;
        followVelocity=Vector3.zero;verticalVelocity=0;verticalGoal=smoothedFocus.y;
        currentDistance=distance;distanceVelocity=0;targetController=target.GetComponent<CharacterController>();
        targetMovement=target.GetComponent<AadthiHeroMovement>();
        initialized = true;
        initializedOnce = true;
    }

    bool GameHasFocus()
    {
        if (!Application.isFocused) return false;
#if UNITY_EDITOR
        var window = UnityEditor.EditorWindow.focusedWindow;
        return window != null && window.GetType().Name == "GameView";
#else
        return true;
#endif
    }

    void Update()
    {
        if (!target) return;
        if (!initialized) InitializeOrbit();
        if (UiInputBlocked) { if (ownsCursor) ReleaseCursor(); return; }
        if (!GameHasFocus())
        {
            if (ownsCursor) ReleaseCursor();
            return;
        }

        bool escape = false;
        bool click = false;
        Vector2 look = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        if (Mouse.current != null)
        {
            click = Mouse.current.leftButton.wasPressedThisFrame;
            look = Mouse.current.delta.ReadValue();
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        escape = Input.GetKeyDown(KeyCode.Escape);
        click = Input.GetMouseButtonDown(0);
        look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
#endif
        if (escape)
        {
            ReleaseCursor();
            return;
        }
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (ownsCursor) ReleaseCursor();
            if (click && !(UnityEngine.EventSystems.EventSystem.current && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                ownsCursor = true;
                skipNextLook = true;
            }
            return;
        }
        if (!ownsCursor) return;
        // Ignore the first delta after capture so cursor warping cannot jerk the camera.
        if (skipNextLook)
        {
            skipNextLook = false;
            return;
        }
        // Mouse delta is pixels since the last input update, not a speed per second.
        yaw = Mathf.Repeat(yaw + look.x * mouseSensitivity, 360f);
        pitch = Mathf.Clamp(pitch - look.y * mouseSensitivity, minimumPitch, maximumPitch);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    void LateUpdate()
    {
        if (!target) return;
        if (!initialized) InitializeOrbit();
        float dt=Time.deltaTime;
        if(dt<=0)return;
        Vector3 focus=FocusPoint;
        if(Vector3.Distance(smoothedFocus,focus)>8f)
        {
            smoothedFocus=focus;followVelocity=Vector3.zero;verticalVelocity=0;verticalGoal=focus.y;
        }
        if (targetMovement && targetMovement.IsZiplining)
        {
            // Keeping the camera focus on the moving rider prevents the
            // obstruction cast starting inside the mountain at the summit.
            smoothedFocus=focus;followVelocity=Vector3.zero;verticalVelocity=0;verticalGoal=focus.y;
            // A small shoulder offset keeps the cable from covering the rider.
            yaw=Mathf.LerpAngle(yaw,target.eulerAngles.y+10f,1f-Mathf.Exp(-8f*dt));
        }
        else
        {
            // Track horizontal travel separately from tiny grounded height corrections.
            var horizontalGoal=new Vector3(focus.x,smoothedFocus.y,focus.z);
            smoothedFocus=Vector3.SmoothDamp(smoothedFocus,horizontalGoal,ref followVelocity,
                                            1f/Mathf.Max(.1f,followSharpness),Mathf.Infinity,dt);
            bool grounded=targetController&&targetController.isGrounded;
            float change=focus.y-verticalGoal;
            if(!grounded||Mathf.Abs(change)>groundedVerticalDeadZone)
                verticalGoal=grounded?focus.y-Mathf.Sign(change)*groundedVerticalDeadZone:focus.y;
            smoothedFocus.y=Mathf.SmoothDamp(smoothedFocus.y,verticalGoal,ref verticalVelocity,
                                           grounded?verticalSmoothTime:.10f,Mathf.Infinity,dt);
        }
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 backwards = -(rotation * Vector3.forward);
        float visibleDistance = distance;
        // Ignore the player's own collider and triggers when avoiding obstructions.
        foreach (var hit in Physics.SphereCastAll(smoothedFocus, collisionRadius, backwards,
                                                 distance, obstructionLayers,
                                                 QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == target || hit.transform.IsChildOf(target)) continue;
            visibleDistance = Mathf.Min(visibleDistance, Mathf.Max(0.25f, hit.distance - 0.05f));
        }
        // Pull in immediately for safety, then ease back out instead of snapping
        // whenever a trunk/terrain edge leaves the obstruction cast.
        if(visibleDistance<currentDistance){currentDistance=visibleDistance;distanceVelocity=0;}
        else currentDistance=Mathf.SmoothDamp(currentDistance,visibleDistance,ref distanceVelocity,
                                              obstructionReturnTime,Mathf.Infinity,dt);
        transform.SetPositionAndRotation(smoothedFocus + backwards * currentDistance, rotation);
    }

    void ReleaseCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ownsCursor = false;
        skipNextLook = true;
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && ownsCursor) ReleaseCursor();
    }

    void OnDisable()
    {
        if (ownsCursor) ReleaseCursor();
    }
}
