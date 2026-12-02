using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Read the look direction before AadthiHeroMovement reads camera.forward.
[DefaultExecutionOrder(-100)]
public class AadthiFollowCamera : MonoBehaviour
{
    public bool UiInputBlocked { get; set; }
    bool cinematicViewHeld;
    Vector3 cinematicPosition;
    Quaternion cinematicRotation;
    public void HoldCinematicView()
    {
        if(cinematicViewHeld)return;
        cinematicPosition=transform.position;cinematicRotation=transform.rotation;cinematicViewHeld=true;
    }
    public void ReleaseCinematicView()
    {
        if(!cinematicViewHeld)return;
        // Resume obstruction smoothing from the held viewpoint, so regaining
        // control does not immediately snap the camera to its old distance.
        currentDistance=Vector3.Distance(smoothedFocus,cinematicPosition);
        distanceVelocity=0f;cinematicViewHeld=false;
    }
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
    public bool HasCapturedCursor => ownsCursor;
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
    private Renderer[] hiddenRenderers;
    private bool[] previousForceRenderingOff;
    private bool heroHiddenForCamera;
    private Camera viewCamera;
    private float chamberAvoidance;
    private float lastChamberViewYaw;
    private bool hasChamberViewYaw;
    private static readonly float[] AvoidanceAngles = { 25f, -25f, 50f, -50f, 80f, -80f, 120f, -120f, 180f };
    private static readonly float[] ChamberAngles = { 25f, -25f, 50f, -50f, 80f, -80f };
    private static readonly float[] ChamberEmergencyAngles = { 110f, -110f, 145f, -145f, 180f };

    float ClearDistance(Vector3 focus, Quaternion rotation)
    {
        Vector3 backwards = -(rotation * Vector3.forward);
        float clear = distance;
        foreach (var hit in Physics.SphereCastAll(focus, CameraRadius(), backwards, distance,
                                                 obstructionLayers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform || hit.transform == target || hit.transform.IsChildOf(target)) continue;
            clear = Mathf.Min(clear, Mathf.Max(.25f, hit.distance - .05f));
        }
        // Sphere casts can miss a collider that already contains the focus.
        // Reject embedded camera endpoints at every door and wall, not just
        // inside the clue chamber, before choosing an orbit direction.
        while(clear>.30f && CameraOverlapsGeometry(focus+backwards*clear))
            clear-=.15f;
        return Mathf.Max(.25f,clear);
    }

    float CameraRadius()
    {
        if(!viewCamera)viewCamera=GetComponent<Camera>();
        if(!viewCamera || viewCamera.orthographic)return collisionRadius;
        float halfHeight=viewCamera.nearClipPlane*Mathf.Tan(viewCamera.fieldOfView*.5f*Mathf.Deg2Rad);
        float halfWidth=halfHeight*viewCamera.aspect;
        // Cover the near-plane corners, which otherwise clip through a door
        // even when the camera's centre is outside its collider.
        return Mathf.Max(collisionRadius,Mathf.Sqrt(halfHeight*halfHeight+halfWidth*halfWidth));
    }

    bool CameraOverlapsGeometry(Vector3 position)
    {
        foreach(var hit in Physics.OverlapSphere(position,CameraRadius(),obstructionLayers,QueryTriggerInteraction.Ignore))
            if(hit && hit.transform!=target && !hit.transform.IsChildOf(target))return true;
        return false;
    }

    void HideHeroForCloseCamera(bool hide)
    {
        if (hide == heroHiddenForCamera) return;
        if (hide)
        {
            hiddenRenderers = target.GetComponentsInChildren<Renderer>(true);
            previousForceRenderingOff = new bool[hiddenRenderers.Length];
            for (int i = 0; i < hiddenRenderers.Length; i++)
            {
                if (!hiddenRenderers[i]) continue;
                previousForceRenderingOff[i] = hiddenRenderers[i].forceRenderingOff;
                hiddenRenderers[i].forceRenderingOff = true;
            }
        }
        else if (hiddenRenderers != null)
            for (int i = 0; i < hiddenRenderers.Length; i++)
                if (hiddenRenderers[i]) hiddenRenderers[i].forceRenderingOff = previousForceRenderingOff[i];
        heroHiddenForCamera = hide;
    }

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

    // Entering a connected interior resets the orbit to face the passage.
    public void AlignAfterTeleport(float facingYaw)
    {
        if(!target)return;
        InitializeOrbit();yaw=Mathf.Repeat(facingYaw,360f);smoothedFocus=FocusPoint;
        followVelocity=Vector3.zero;verticalVelocity=0;verticalGoal=smoothedFocus.y;chamberAvoidance=0f;hasChamberViewYaw=false;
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
        // In the gameplay scene the settings menu owns Escape and restores the cursor.
        if (escape && !FindAnyObjectByType<AadthiGameSettings>())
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
        if(cinematicViewHeld){transform.SetPositionAndRotation(cinematicPosition,cinematicRotation);return;}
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
        // Keep the cast anchored near the hero after a sudden change of height.
        if (Vector3.Distance(smoothedFocus, focus) > .75f)
            smoothedFocus = Vector3.MoveTowards(focus, smoothedFocus, .75f);
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        float visibleDistance = ClearDistance(smoothedFocus, rotation);
        const float bodyClearance = 1.8f;
        bool inClueChamber = AadthiClueChamberDoor.ContainsPoint(target.position);
        if (inClueChamber)
        {
            // Retain the player's desired yaw, but slide the view around a
            // nearby obstacle so the camera stays outside the character.
            // Limit correction to less than a quarter-turn to avoid reversing
            // the apparent mouse/movement direction in this confined room.
            float correction=0f;
            if(visibleDistance<bodyClearance)
            {
                float best=visibleDistance;
                foreach(float angle in ChamberAngles)
                {
                    float clear=ClearDistance(smoothedFocus,Quaternion.Euler(pitch,yaw+angle,0f));
                    if(clear>best+.01f){best=clear;correction=angle;}
                    if(clear>=bodyClearance)break;
                }
                // In a tight corner the only clear view can be on the other
                // side of the player; do not push the camera into their body.
                if(best<bodyClearance)foreach(float angle in ChamberEmergencyAngles)
                {
                    float clear=ClearDistance(smoothedFocus,Quaternion.Euler(pitch,yaw+angle,0f));
                    if(clear>best+.01f){best=clear;correction=angle;}
                    if(clear>=bodyClearance)break;
                }
            }
            chamberAvoidance=Mathf.MoveTowardsAngle(chamberAvoidance,correction,720f*dt);
            rotation=Quaternion.Euler(pitch,yaw+chamberAvoidance,0f);
            visibleDistance=ClearDistance(smoothedFocus,rotation);
            // The interpolated orbit can cross a wall even when both endpoints
            // are clear. Keep the camera outside the hero on every frame by
            // choosing the nearest unobstructed view to the previous one.
            if(visibleDistance<bodyClearance)
            {
                float origin=hasChamberViewYaw?lastChamberViewYaw:yaw+chamberAvoidance;
                float bestDistance=visibleDistance;
                float bestYaw=yaw+chamberAvoidance;
                bool found=false;
                for(int step=0;step<=36 && !found;step++)
                {
                    int sides=step==0?1:2;
                    for(int side=0;side<sides;side++)
                    {
                        float candidateYaw=origin+step*5f*(side==0?1f:-1f);
                        float clear=ClearDistance(smoothedFocus,Quaternion.Euler(pitch,candidateYaw,0f));
                        if(clear>bestDistance){bestDistance=clear;bestYaw=candidateYaw;}
                        if(clear>=bodyClearance){bestDistance=clear;bestYaw=candidateYaw;found=true;break;}
                    }
                }
                rotation=Quaternion.Euler(pitch,bestYaw,0f);
                visibleDistance=bestDistance;
                chamberAvoidance=Mathf.DeltaAngle(yaw,bestYaw);
            }
            lastChamberViewYaw=rotation.eulerAngles.y;
            hasChamberViewYaw=true;
        }
        else { chamberAvoidance=0f;hasChamberViewYaw=false; }
        if (visibleDistance < bodyClearance && !inClueChamber)
        {
            // Try another view around the hero before moving inside them.
            float best = visibleDistance;
            foreach (float angle in AvoidanceAngles)
            {
                Quaternion candidate = Quaternion.Euler(pitch, yaw + angle, 0f);
                float clear = ClearDistance(smoothedFocus, candidate);
                if (clear > best) { best = clear; rotation = candidate; }
                if (clear >= bodyClearance) break;
            }
            visibleDistance = best;
        }
        if(visibleDistance<currentDistance){currentDistance=visibleDistance;distanceVelocity=0;}
        else currentDistance=Mathf.SmoothDamp(currentDistance,visibleDistance,ref distanceVelocity,
                                              obstructionReturnTime,Mathf.Infinity,dt);
        if (visibleDistance >= bodyClearance) currentDistance = Mathf.Max(bodyClearance, currentDistance);
        Vector3 backwards = -(rotation * Vector3.forward);
        Vector3 destination=smoothedFocus + backwards * currentDistance;
        if(CameraOverlapsGeometry(destination))
        {
            // If the player is pressed into a doorway and every orbit starts
            // inside geometry, keep the previous clear view for this frame.
            // This avoids placing the near plane inside a wall (black screen).
            Vector3 previous=transform.position;
            if(!CameraOverlapsGeometry(previous) && Vector3.Distance(previous,smoothedFocus)<distance+2f)
            {
                Vector3 look=smoothedFocus-previous;
                if(look.sqrMagnitude>.001f){transform.SetPositionAndRotation(previous,Quaternion.LookRotation(look,Vector3.up));HideHeroForCloseCamera(false);return;}
            }
        }
        // If completely enclosed, don't render the inside of the character.
        HideHeroForCloseCamera(!inClueChamber && currentDistance < 1.25f);
        transform.SetPositionAndRotation(destination, rotation);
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
        HideHeroForCloseCamera(false);
        if (ownsCursor) ReleaseCursor();
    }
}
