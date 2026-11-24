using UnityEngine;
using UnityEngine.InputSystem;

public sealed class TempleEntranceDoor : MonoBehaviour
{
    public JungleTempleExplorer player;
    public Transform leftPanel;
    public Transform rightPanel;
    public float travel = 9.1f;
    public float openingSeconds = 2.6f;

    public float halfWidth = 9f;
    public float height = 34.15f;
    public float reach = 5f;
    public float swingDegrees;
    public string doorLabel = "entrance gate";

    private Vector3 leftClosed;
    private Vector3 rightClosed;
    private CharacterController controller;
    private float progress;
    private bool opening;
    private bool showPrompt;
    private GUIStyle promptStyle;

    private void Awake()
    {
        leftClosed = leftPanel.localPosition;
        rightClosed = rightPanel.localPosition;
        controller = player.GetComponent<CharacterController>();
    }

    private void Update()
    {
        showPrompt = Cursor.lockState == CursorLockMode.Locked && IsAimingAtDoor();
        if (showPrompt && Keyboard.current?.eKey.wasPressedThisFrame == true)
            opening = !opening;

        Advance(Time.deltaTime);
    }

    private bool IsAimingAtDoor()
    {
        var view = player.view.transform;
        var ray = new Ray(view.position, view.forward);
        if (!new Plane(transform.forward, transform.position).Raycast(ray, out float distance) || distance > reach)
            return false;

        Vector3 point = transform.InverseTransformPoint(ray.GetPoint(distance));
        if (Mathf.Abs(point.x) >= halfWidth || point.y < 0 || point.y >= height)
            return false;

        return !Physics.Raycast(ray, out var hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            || hit.transform.IsChildOf(transform);
    }

    private void Advance(float deltaTime)
    {
        if (swingDegrees != 0f && PlayerInDoorway())
            return;

        if (!opening && progress > 0 && PlayerInDoorway())
            opening = true;

        float next = Mathf.MoveTowards(progress, opening ? 1f : 0f, deltaTime / openingSeconds);
        if (next == progress)
            return;

        progress = next;
        float easedProgress = Mathf.SmoothStep(0f, 1f, progress);
        if (swingDegrees != 0f)
        {
            leftPanel.localRotation = Quaternion.Euler(0f, -swingDegrees * easedProgress, 0f);
            rightPanel.localRotation = Quaternion.Euler(0f, swingDegrees * easedProgress, 0f);
            return;
        }

        float displacement = travel * easedProgress;
        leftPanel.localPosition = leftClosed - Vector3.right * displacement;
        rightPanel.localPosition = rightClosed + Vector3.right * displacement;
    }

    private bool PlayerInDoorway()
    {
        // The gate is axis-aligned. Expand beyond the panel faces so it reverses
        // before the player's capsule reaches the moving panels.
        float depth = swingDegrees == 0f ? 0f : halfWidth;
        float frontMargin = swingDegrees == 0f ? 1.4f : .6f;
        float back = depth + frontMargin;
        var clearance = new Bounds(transform.position + new Vector3(0, height / 2f, (back - frontMargin) / 2f),
            new Vector3(halfWidth * 2f, height, back + frontMargin));
        return controller.enabled && clearance.Intersects(controller.bounds);
    }

    private void OnGUI()
    {
        if (!showPrompt || Event.current.type != EventType.Repaint)
            return;

        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18
            };
        }

        var rect = new Rect((Screen.width - 270) / 2f, Screen.height * 0.61f, 270, 38);
        GUI.Box(rect, (opening ? "[E] Close " : "[E] Open ") + doorLabel, promptStyle);
    }
}
