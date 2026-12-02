using UnityEngine;
using UnityEngine.InputSystem;

// The imported gate is driven by the existing third-person hero, in world metres.
public sealed class AadthiTempleDoor : MonoBehaviour
{
    public Transform hero;
    public CharacterController heroController;
    public Transform leftPanel, rightPanel;
    public Vector3 leftClosedPosition, rightClosedPosition;
    public Quaternion leftClosedRotation = Quaternion.identity;
    public Quaternion rightClosedRotation = Quaternion.identity;
    public float travel = 9.1f, openingSeconds = 2.6f;
    public float halfWidth = 9f, height = 34.15f, swingDegrees;
    public float interactionReach = 3.2f;
    public bool edgeHinges;
    public string doorLabel = "temple entrance";
    public float OpenFraction => progress;
    public bool Opening => opening;
    float progress;
    bool opening;
    bool wasMoving, lastMovementOpening;
    AadthiHeroMovement heroMovement;

    void Awake()
    {
        if (!hero)
        {
            var player = GameObject.Find("AADTHI MARAI - Player");
            if (player) hero = player.transform;
        }
        if (!heroController && hero) heroController = hero.GetComponent<CharacterController>();
        if (hero) heroMovement = hero.GetComponent<AadthiHeroMovement>();
        ApplyPose(0);
        if(name.StartsWith("Southern outer gate") && !GetComponent<AadthiTempleOuterGatePuzzle>())
            gameObject.AddComponent<AadthiTempleOuterGatePuzzle>();
    }

    public bool CanInteract()
    {
        if (!hero || !heroController || !heroController.enabled || !leftPanel || !rightPanel) return false;
        Vector3 local = transform.InverseTransformPoint(heroController.bounds.center);
        Vector3 nearest = new Vector3(Mathf.Clamp(local.x, -halfWidth, halfWidth), Mathf.Clamp(local.y, 0, height), 0);
        return Vector3.Distance(transform.TransformPoint(nearest), heroController.bounds.center) <= interactionReach;
    }

    public void Toggle()
    {
        if (!CanInteract()) return;
        var puzzle=GetComponent<AadthiTempleOuterGatePuzzle>();
        if(puzzle && !puzzle.Solved){puzzle.Open();return;}
        if (TempleGuardianMission.Instance && TempleGuardianMission.Instance.IsEntrance(this) && TempleGuardianMission.Instance.EntranceLocked) return;
        opening = !opening;
    }

    public void OpenForMission() { opening = true; }

    void OnGUI()
    {
        // The north processional gate uses the existing F interaction; show
        // its prompt only when the same proximity check allows that action.
        if (doorLabel != "north processional gate" || !CanInteract() || AadthiGameSettings.MenuVisible ||
            (heroMovement && (heroMovement.IsDead || heroMovement.UiInputBlocked))) return;
        float width = Mathf.Min(450f, Screen.width - 20f);
        string prompt = opening ? "[F] கதவை மூடவும்" : "[F] கதவைத் திறக்கவும்";
        AadthiTamilGUI.Box(new Rect((Screen.width - width) * .5f, Screen.height - 110f, width, 45f), prompt, 17);
    }

    void Update()
    {
        if (Cursor.lockState == CursorLockMode.Locked && Keyboard.current?.fKey.wasPressedThisFrame == true) Toggle();
        bool occupied = PlayerInDoorway();
        if (!opening && progress > 0 && occupied) opening = true;
        // A swinging leaf must not sweep through the hero while opening either.
        if (swingDegrees != 0 && occupied)
        {
            // Inward-opening entrance leaves swing away from a player outside.
            bool safeOutside = edgeHinges && opening && hero && transform.InverseTransformPoint(hero.position).z < .6f;
            if (!safeOutside) { wasMoving=false; return; }
        }
        float previous=progress;
        progress = Mathf.MoveTowards(progress, opening ? 1 : 0, Time.deltaTime / Mathf.Max(.1f, openingSeconds));
        bool moving=!Mathf.Approximately(previous,progress);
        if(moving && (!wasMoving || lastMovementOpening!=opening))
            AadthiEncounterAudio.Play(transform.position,opening?AadthiEncounterAudio.Cue.GateOpen:AadthiEncounterAudio.Cue.GateClose,.9f);
        wasMoving=moving;lastMovementOpening=opening;
        ApplyPose(Mathf.SmoothStep(0, 1, progress));
    }

    bool PlayerInDoorway()
    {
        if (!heroController || !heroController.enabled) return false;
        float sx = transform.TransformVector(Vector3.right).magnitude;
        float sy = transform.TransformVector(Vector3.up).magnitude;
        float sz = transform.TransformVector(Vector3.forward).magnitude;
        float depth = swingDegrees == 0 ? .75f : halfWidth * sz + .35f;
        Vector3 center = transform.TransformPoint(new Vector3(0, height * .5f, 0));
        Vector3 half = new Vector3(halfWidth * sx + .1f, height * sy * .5f, depth);
        // Bounds in gate space account for rotation, uniform parent scaling and capsule width.
        var box = heroController.bounds;
        var local = transform.InverseTransformPoint(box.center);
        float rx = (Mathf.Abs(transform.right.x) * box.extents.x + Mathf.Abs(transform.right.y) * box.extents.y + Mathf.Abs(transform.right.z) * box.extents.z);
        float rz = (Mathf.Abs(transform.forward.x) * box.extents.x + Mathf.Abs(transform.forward.y) * box.extents.y + Mathf.Abs(transform.forward.z) * box.extents.z);
        return Mathf.Abs(local.x * sx) <= half.x + rx
            && Mathf.Abs(local.z * sz) <= half.z + rz
            && box.max.y > center.y - half.y && box.min.y < center.y + half.y;
    }

    void ApplyPose(float amount)
    {
        if (!leftPanel || !rightPanel) return;
        leftPanel.localPosition = leftClosedPosition;
        rightPanel.localPosition = rightClosedPosition;
        leftPanel.localRotation = leftClosedRotation;
        rightPanel.localRotation = rightClosedRotation;
        if (swingDegrees != 0)
        {
            leftPanel.localRotation = leftClosedRotation * Quaternion.Euler(0, -swingDegrees * amount, 0);
            rightPanel.localRotation = rightClosedRotation * Quaternion.Euler(0, swingDegrees * amount, 0);
            if (edgeHinges)
            {
                float halfPanel = halfWidth * .5f;
                Vector3 leftHinge = leftClosedPosition + leftClosedRotation * Vector3.left * halfPanel;
                Vector3 rightHinge = rightClosedPosition + rightClosedRotation * Vector3.right * halfPanel;
                leftPanel.localPosition = leftHinge + leftPanel.localRotation * Vector3.right * halfPanel;
                rightPanel.localPosition = rightHinge + rightPanel.localRotation * Vector3.left * halfPanel;
            }
        }
        else
        {
            leftPanel.localPosition -= Vector3.right * (travel * amount);
            rightPanel.localPosition += Vector3.right * (travel * amount);
        }
    }
}
