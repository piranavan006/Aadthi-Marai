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
        HideHeroForCloseCamera(false);
    }
    public void ReleaseCinematicView()
    {
        if(!cinematicViewHeld)return;
        // Resume obstruction smoothing from the held viewpoint, so regaining
        // control does not immediately snap the camera to its old distance.
        currentDistance=Vector3.Distance(smoothedFocus,cinematicPosition);
        distanceVelocity=0f;cinematicViewHeld=false;
    }
    public void ResumeCinematicView(Vector3 position,Quaternion rotation)
    {
        if(!target)return;
        if(!initialized)InitializeOrbit();
        // Adopt the returned shot without resetting the orbit to the hero's
        // new facing direction after a cinematic turn.
        smoothedFocus=FocusPoint;followVelocity=Vector3.zero;
        verticalGoal=smoothedFocus.y;verticalVelocity=0f;
        yaw=rotation.eulerAngles.y;
        pitch=Mathf.Clamp(Mathf.DeltaAngle(0f,rotation.eulerAngles.x),minimumPitch,maximumPitch);
        currentDistance=Vector3.Distance(smoothedFocus,position);distanceVelocity=0f;
        chamberAvoidance=0f;hasChamberViewYaw=false;
        cinematicPosition=position;cinematicRotation=rotation;cinematicViewHeld=false;
        transform.SetPositionAndRotation(position,rotation);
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
    // Some decorative rocks have no collider; restore them when they leave the lens.
    private MeshRenderer[] cameraRockCandidates;
    private float nextRockSearch;
    private readonly System.Collections.Generic.HashSet<Renderer> cameraHiddenRocks = new System.Collections.Generic.HashSet<Renderer>();
    private readonly System.Collections.Generic.List<Renderer> rockRestore = new System.Collections.Generic.List<Renderer>();
    void UpdateRockVisibility(Vector3 cameraPosition, Vector3 focus)
    {
        if (cameraRockCandidates == null || Time.time >= nextRockSearch)
        {
            var found = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            var rocks = new System.Collections.Generic.List<MeshRenderer>();
            foreach (var r in found)
            {
                if (!r || (target && r.transform.IsChildOf(target))) continue;
                string n = r.name.ToLowerInvariant();
                if (n.Contains("rock") || n.Contains("boulder")) rocks.Add(r);
            }
            cameraRockCandidates = rocks.ToArray(); nextRockSearch = Time.time + 3f;
        }
        Vector3 line = focus - cameraPosition;
        float length = line.magnitude;
        if (length < .01f) return;
        var ray = new Ray(cameraPosition, line / length);
        rockRestore.Clear();
        foreach (var r in cameraHiddenRocks) rockRestore.Add(r);
        foreach (var r in cameraRockCandidates)
        {
            if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            Bounds b = r.bounds;
            if (b.size.x > 12f || b.size.y > 12f || b.size.z > 12f) continue;
            b.Expand(.08f);
            float entry;
            bool blocks = (b.Contains(cameraPosition) || (b.IntersectRay(ray, out entry) && entry < .45f))
                          && b.SqrDistance(focus) < 36f;
            if (!blocks) continue;
            if (cameraHiddenRocks.Contains(r)) rockRestore.Remove(r);
            else if (!r.forceRenderingOff) { r.forceRenderingOff = true; cameraHiddenRocks.Add(r); }
        }
        foreach (var r in rockRestore) { if (r) r.forceRenderingOff = false; cameraHiddenRocks.Remove(r); }
    }
    void RestoreCameraRocks()
    {
        foreach (var r in cameraHiddenRocks) if (r) r.forceRenderingOff = false;
        cameraHiddenRocks.Clear();
    }
    private AadthiTempleDoor[] nearbyDoors;
    private float nextDoorSearch;

    bool NearTempleDoor(Vector3 position)
    {
        // Doors can be created after this camera, so refresh the small cache.
        if(nearbyDoors==null || Time.time>=nextDoorSearch)
        {
            nearbyDoors=FindObjectsByType<AadthiTempleDoor>(FindObjectsSortMode.None);
            nextDoorSearch=Time.time+2f;
        }
        foreach(var door in nearbyDoors)
        {
            if(!door || !door.isActiveAndEnabled)continue;
            Vector3 local=door.transform.InverseTransformPoint(position);
            Vector3 closest=new Vector3(Mathf.Clamp(local.x,-door.halfWidth,door.halfWidth),
                                        Mathf.Clamp(local.y,0f,door.height),0f);
            if((door.transform.TransformPoint(closest)-position).sqrMagnitude<30.25f)return true;
        }
        return false;
    }

    float ClearDistance(Vector3 focus, Quaternion rotation)
    {
        Vector3 backwards = -(rotation * Vector3.forward);
        float clear = distance;
        foreach (var hit in Physics.SphereCastAll(focus, CameraRadius(), backwards, distance,
                                                 obstructionLayers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform || hit.transform == target || hit.transform.IsChildOf(target) || hit.transform.name=="Clue entrance safety boundary") continue;
            clear = Mathf.Min(clear, Mathf.Max(.25f, hit.distance - .05f));
        }
        // The approach below the mountain gate drops sharply.  On this open
        // slope the camera's near plane can slip below the terrain even when
        // its collision sphere has just cleared the surface.
        clear = KeepMountainCameraAboveGround(focus, backwards, clear);
        // Sphere casts can miss a collider that already contains the focus.
        // Reject embedded camera endpoints at every door and wall, not just
        // inside the clue chamber, before choosing an orbit direction.
        while(clear>.30f && CameraOverlapsGeometry(focus+backwards*clear))
            clear-=.15f;
        return Mathf.Max(.25f,clear);
    }

    bool TryTerrainHeight(Vector3 point, Terrain[] terrains, out float height)
    {
        foreach(var terrain in terrains)
        {
            if(!terrain || !terrain.terrainData)continue;
            Vector3 origin=terrain.transform.position;Vector3 size=terrain.terrainData.size;
            if(point.x<origin.x || point.x>=origin.x+size.x || point.z<origin.z || point.z>=origin.z+size.z)continue;
            height=origin.y+terrain.SampleHeight(point);return true;
        }
        height=0f;return false;
    }

    float KeepMountainCameraAboveGround(Vector3 focus, Vector3 backwards, float clear)
    {
        if(!target)return clear;
        Vector3 hero=target.position;
        // This correction is local to the open mountain approach; underground
        // routes must not be constrained by the terrain above their ceilings.
        if(hero.x < -280f || hero.x > -238f || hero.z < 55f || hero.z > 105f)return clear;
        var terrains=Terrain.activeTerrains;
        if(!TryTerrainHeight(hero,terrains,out float heroGround) || hero.y < heroGround-.8f)return clear;
        float margin=CameraRadius()+.18f;
        float last=0f;
        for(float step=.10f; ; step+=.10f)
        {
            float d=Mathf.Min(step,clear);
            Vector3 point=focus+backwards*d;
            if(TryTerrainHeight(point,terrains,out float ground) && point.y<ground+margin)
                return Mathf.Max(.25f,last-.02f);
            last=d;
            if(d>=clear)break;
        }
        return clear;
    }

    float CameraRadius()
    {
        if(!viewCamera)viewCamera=GetComponent<Camera>();
        if(!viewCamera || viewCamera.orthographic)return collisionRadius;
        float halfHeight=viewCamera.nearClipPlane*Mathf.Tan(viewCamera.fieldOfView*.5f*Mathf.Deg2Rad);
        float halfWidth=halfHeight*viewCamera.aspect;
        // Cover the near-plane corners, which otherwise clip through a door
        // even when the camera's centre is outside its collider.
        float near=viewCamera.nearClipPlane;
        return Mathf.Max(collisionRadius,Mathf.Sqrt(near*near+halfHeight*halfHeight+halfWidth*halfWidth));
    }

    bool CameraOverlapsGeometry(Vector3 position)
    {
        foreach(var hit in Physics.OverlapSphere(position,CameraRadius(),obstructionLayers,QueryTriggerInteraction.Ignore))
            if(hit && hit.transform!=target && !hit.transform.IsChildOf(target) && hit.transform.name!="Clue entrance safety boundary")return true;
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
            if (click && !AadthiLightningPower.Aiming && !(UnityEngine.EventSystems.EventSystem.current && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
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
        if (!target) { RestoreCameraRocks(); return; }
        if(cinematicViewHeld){RestoreCameraRocks();transform.SetPositionAndRotation(cinematicPosition,cinematicRotation);return;}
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
        // Obstructions may change distance, but never replace the player's
        // chosen yaw with a different camera angle.
        chamberAvoidance=0f;hasChamberViewYaw=false;
        if(visibleDistance<currentDistance){currentDistance=visibleDistance;distanceVelocity=0;}
        else currentDistance=Mathf.SmoothDamp(currentDistance,visibleDistance,ref distanceVelocity,
                                              obstructionReturnTime,Mathf.Infinity,dt);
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
                transform.SetPositionAndRotation(previous,rotation);
                HideHeroForCloseCamera(false);UpdateRockVisibility(previous,focus);return;
            }
        }
        // If completely enclosed, don't render the inside of the character.
        // A nearby prop should not turn the game into a first-person view.
        // Hide the mesh only when the camera is actually inside the avatar.
        HideHeroForCloseCamera(heroHiddenForCamera ? currentDistance < .65f : currentDistance < .50f);
        transform.SetPositionAndRotation(destination, rotation);
        UpdateRockVisibility(destination,focus);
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
        RestoreCameraRocks();
        if (ownsCursor) ReleaseCursor();
    }
}
