using System.Collections;
using UnityEngine;

// The first gate opens only once the camera has reached its reveal shot.
[DefaultExecutionOrder(1000)]
public sealed class AadthiGateOpeningCinematic : MonoBehaviour
{
    static AadthiGateOpeningCinematic active;
    public static bool IsAnyPlaying => active && active.playing;
    public bool IsPlaying => playing;

    AadthiTempleDoor gate;
    AadthiHeroMovement hero;
    Camera view;
    AadthiFollowCamera follow;
    bool playing, followHeld, wasMovementBlocked, wasMotionLocked, wasCameraBlocked, ownedCursor, cursorVisible, ownsDisplay;
    CursorLockMode cursorLock;
    Vector3 originalPosition, shotPosition;
    Quaternion originalRotation, shotRotation;
    float originalFov, shotFov, originalOpeningSeconds, bars;

    public static bool TryPlay(AadthiTempleDoor door, AadthiHeroMovement traveller)
    {
        if (!door || !traveller || IsAnyPlaying) return false;
        var camera = traveller.view ? traveller.view.GetComponent<Camera>() : Camera.main;
        if (!camera) return false;
        var cinematic = door.GetComponent<AadthiGateOpeningCinematic>();
        if (!cinematic) cinematic = door.gameObject.AddComponent<AadthiGateOpeningCinematic>();
        return cinematic.Begin(door, traveller, camera);
    }

    public bool Begin(AadthiTempleDoor door, AadthiHeroMovement traveller, Camera camera)
    {
        if (playing || IsAnyPlaying || !isActiveAndEnabled || !door || !door.leftPanel || !door.rightPanel ||
            !traveller || traveller.IsDead || traveller.IsZiplining || traveller.UiInputBlocked ||
            traveller.CinematicMovementLocked || !camera || Time.timeScale <= 0f || door.OpenFraction >= .995f || door.Opening) return false;

        gate = door; hero = traveller; view = camera;
        ownsDisplay = view.isActiveAndEnabled && !view.targetTexture;
        originalPosition = shotPosition = view.transform.position;
        originalRotation = shotRotation = view.transform.rotation;
        originalFov = shotFov = view.fieldOfView;
        originalOpeningSeconds = gate.openingSeconds;
        wasMovementBlocked = hero.UiInputBlocked; wasMotionLocked = hero.CinematicMovementLocked;
        cursorLock = Cursor.lockState; cursorVisible = Cursor.visible;
        follow = view.GetComponent<AadthiFollowCamera>();
        if (follow)
        {
            wasCameraBlocked = follow.UiInputBlocked; ownedCursor = follow.HasCapturedCursor;
            followHeld = follow.isActiveAndEnabled;
            if (followHeld) follow.HoldCinematicView();
            follow.UiInputBlocked = true;
        }
        hero.UiInputBlocked = true; hero.CinematicMovementLocked = true;
        playing = true; active = this;
        StartCoroutine(Reveal());
        return true;
    }

    bool CanContinue => playing && view && gate && hero && !hero.IsDead;

    IEnumerator Reveal()
    {
        try
        {
            var forward = Vector3.ProjectOnPlane(gate.transform.forward, Vector3.up).normalized;
            float side = Vector3.Dot(hero.transform.position - gate.transform.position, forward) > 0f ? 1f : -1f;
            var outside = forward * side;
            var right = Vector3.ProjectOnPlane(gate.transform.right, Vector3.up).normalized;
            float width = gate.transform.TransformVector(Vector3.right * gate.halfWidth * 2f).magnitude;
            float height = gate.transform.TransformVector(Vector3.up * gate.height).magnitude;
            var focus = gate.transform.TransformPoint(new Vector3(0f, gate.height * .42f, 0f)) + outside * .65f;
            float distance = Mathf.Clamp(Mathf.Max(width * .92f, height * .98f), 4f, 18f);
            var first = ClearView(focus + outside * distance + right * (width * .12f) + Vector3.up * (height * .025f), focus);
            var last = ClearView(focus + outside * (distance * .85f) - right * (width * .04f) + Vector3.up * (height * .04f), focus);
            var firstRotation = Quaternion.LookRotation(focus - first, Vector3.up);
            var lastRotation = Quaternion.LookRotation(focus - last, Vector3.up);
            float closeFov = Mathf.Clamp(originalFov - 6f, 48f, 60f);

            yield return MoveCamera(originalPosition, first, originalRotation, firstRotation, originalFov, closeFov, 1.15f, .55f, 0f, 1f);
            if (!CanContinue) yield break;

            gate.openingSeconds = Mathf.Max(3.2f, originalOpeningSeconds);
            gate.OpenForMission();
            // A slow forward and sideways move keeps both moving leaves visible.
            yield return MoveCamera(first, last, firstRotation, lastRotation, closeFov, closeFov - 2f, gate.openingSeconds + .35f, 0f, 1f, 1f);
            if (!CanContinue) yield break;
            float held = 0f;
            while (CanContinue && held < .45f) { held += Time.deltaTime; yield return null; }
            if (!CanContinue) yield break;
            yield return MoveCamera(shotPosition, originalPosition, shotRotation, originalRotation, shotFov, originalFov, 1.05f, .25f, 1f, 0f);
        }
        finally { Finish(); }
    }

    IEnumerator MoveCamera(Vector3 from, Vector3 to, Quaternion rotationFrom, Quaternion rotationTo,
        float fovFrom, float fovTo, float seconds, float lift, float barsFrom, float barsTo)
    {
        float elapsed = 0f;
        while (CanContinue && elapsed < seconds)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / seconds));
            shotPosition = Vector3.Lerp(from, to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * lift);
            shotRotation = Quaternion.Slerp(rotationFrom, rotationTo, t);
            shotFov = Mathf.Lerp(fovFrom, fovTo, t); bars = Mathf.Lerp(barsFrom, barsTo, t);
            yield return null;
        }
    }

    Vector3 ClearView(Vector3 desired, Vector3 focus)
    {
        var direction = desired - focus; float distance = direction.magnitude;
        if (distance < .01f) return desired;
        direction /= distance; float clear = distance;
        foreach (var hit in Physics.SphereCastAll(focus, .22f, direction, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform || hit.transform.IsChildOf(gate.transform) || hit.transform.IsChildOf(hero.transform)) continue;
            clear = Mathf.Min(clear, Mathf.Max(.8f, hit.distance - .25f));
        }
        return focus + direction * clear;
    }

    void LateUpdate()
    {
        if (!playing || !view) return;
        // Run after the held follow camera, preserving its original orbit state.
        view.transform.SetPositionAndRotation(shotPosition, shotRotation); view.fieldOfView = shotFov;
        if (ownsDisplay) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
    }

    void OnGUI()
    {
        if (!playing || !ownsDisplay || bars <= 0f) return;
        var oldColor = GUI.color; int oldDepth = GUI.depth;
        GUI.depth = -2000; GUI.color = new Color(0f, 0f, 0f, bars * .95f);
        float h = Screen.height * .065f;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, h), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, Screen.height - h, Screen.width, h), Texture2D.whiteTexture);
        GUI.color = oldColor; GUI.depth = oldDepth;
    }

    void Finish()
    {
        if (!playing) return;
        playing = false; bars = 0f;
        // A scene change, death or script reload must never leave a solved gate shut.
        if (gate) { gate.OpenForMission(); gate.openingSeconds = originalOpeningSeconds; }
        if (view) { view.transform.SetPositionAndRotation(originalPosition, originalRotation); view.fieldOfView = originalFov; }
        if (follow)
        {
            if (followHeld) follow.ReleaseCinematicView();
            follow.UiInputBlocked = wasCameraBlocked;
        }
        if (hero && !hero.IsDead) { hero.UiInputBlocked = wasMovementBlocked; hero.CinematicMovementLocked = wasMotionLocked; }
        if (ownsDisplay)
        {
            Cursor.lockState = cursorLock; Cursor.visible = cursorVisible;
            if (follow && ownedCursor && cursorLock == CursorLockMode.Locked) follow.CaptureCursor();
        }
        followHeld = false;
        if (active == this) active = null;
    }

    void OnDisable() { StopAllCoroutines(); Finish(); }
}
