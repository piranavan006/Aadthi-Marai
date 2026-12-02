// Input System only: refreshed after katana pickup fix.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DefaultExecutionOrder(200)]
[RequireComponent(typeof(CharacterController))]
public class AadthiHeroMovement : MonoBehaviour
{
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
    public bool IsKatanaBusy => swordBusy;
    public void ToggleKatana() { if (!swordBusy && slideTimer <= 0f) StartCoroutine(DrawOrSheatheKatana()); }
    public float walkSpeed = 1.15f;
    public float runSpeed = 2.85f;
    private CharacterController motor;
    private float verticalSpeed;
    private Vector3 planarVelocity;
    private Vector3 velocityChange;
    private float slideTimer;
    private Vector3 slideDirection;
    private float defaultHeight;
    private Vector3 defaultCenter;
    private bool swordDrawn;
    private bool swordBusy;
    private Transform ikTarget;
    private float ikWeight;
    void Awake() { motor = GetComponent<CharacterController>(); defaultHeight = motor.height; defaultCenter = motor.center; }
    void Update()
    {
        Vector2 input = Vector2.zero;
        bool running = false;
        bool slidePressed = false;
        bool drawPressed = false;
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            input.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
            input.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
            running = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            slidePressed = keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.rightCtrlKey.wasPressedThisFrame;
            drawPressed = keyboard.eKey.wasPressedThisFrame;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        running = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
        Vector3 forward = view ? Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized : Vector3.forward;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 direction = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1);
        if (swordBusy) { direction = Vector3.zero; running = false; slidePressed = false; }
        if (slidePressed && running && direction.sqrMagnitude > .2f && slideTimer <= 0f)
        {
            slideTimer = .62f;
            slideDirection = direction.normalized;
        }
        bool sliding = slideTimer > 0f;
        if (sliding) slideTimer -= Time.deltaTime;
        if (drawPressed && !swordBusy && !sliding) ToggleKatana();
        Vector3 targetVelocity = direction * (running ? runSpeed : walkSpeed);
        if (sliding) targetVelocity = slideDirection * Mathf.Lerp(4.2f, 1.4f, 1f - Mathf.Clamp01(slideTimer / .62f));
        planarVelocity = Vector3.SmoothDamp(planarVelocity, targetVelocity, ref velocityChange, .14f);
        if (planarVelocity.sqrMagnitude > .004f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(planarVelocity), 540 * Time.deltaTime);
        verticalSpeed = motor.isGrounded && verticalSpeed < 0 ? -2 : verticalSpeed + Physics.gravity.y * Time.deltaTime;
        motor.Move((planarVelocity + Vector3.up * verticalSpeed) * Time.deltaTime);
        motor.height = sliding ? defaultHeight * .62f : defaultHeight;
        motor.center = sliding ? defaultCenter + Vector3.down * defaultHeight * .19f : defaultCenter;
        float speed = planarVelocity.magnitude;
        float blend = speed <= walkSpeed ? speed / walkSpeed : 1 + (speed - walkSpeed) / Mathf.Max(.01f, runSpeed - walkSpeed);
        if (animator) animator.SetFloat("Speed", Mathf.Clamp(blend, 0, 2), .055f, Time.deltaTime);
        if (animator) animator.SetBool("Sliding", sliding);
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
                float posePhase=sheathing ? 1-progress : progress;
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
            swordDrawn=true;katanaClipHolding=true;reachMotion.SetPhase(1);reachMotion.SetHolding(true);
        }
        finally
        {
            reachMotion.End();katanaClipPlaying=false;katanaTransferPending=false;swordBusy=false;
        }
    }
    void LateUpdate()
    {
        if (reachMotion && (swordBusy || swordDrawn))
        {
            if(katanaClipPlaying||katanaClipHolding){if(katanaClipPlaying)reachMotion.ConstrainClipContact();reachMotion.FollowAnimatedHand();}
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
        AlignSwordGrip(reachMotion.SwordRotation);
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

















