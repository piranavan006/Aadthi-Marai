using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

[DefaultExecutionOrder(-200)]
public sealed class AadthiMapController : MonoBehaviour
{
    public AadthiMapData data;
    public Transform player;
    public AadthiHeroMovement movement;
    public AadthiFollowCamera follow;
    public GameObject minimapRoot, modalRoot, paperRoot, bagRoot, storedMap;
    public AadthiMapViewport minimap, paperMap;
    public TMP_Text zoneLabel, coordinates, paperPosition, headingLabel, hint;
    public CanvasGroup paperFade;
    public float paperScale = .88f;
    public int State { get; private set; }
    public bool IsOpen => State != 0;
    bool restoreCursor;
    float unfoldedAt, hintUntil;

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.mKey.wasPressedThisFrame) { if (State == 1) Close(); else OpenPaper(); }
            else if (keyboard.bKey.wasPressedThisFrame) { if (State == 2) Close(); else OpenBag(); }
            else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame) Close();
            if (State == 1 && keyboard.rKey.wasPressedThisFrame) paperMap.Recenter();
        }
        if (!player || !data) return;
        string location = $"X {player.position.x:0}   Z {player.position.z:0}";
        if (zoneLabel) zoneLabel.text = data.RegionAt(player.position);
        if (coordinates) coordinates.text = location + $"   {Mathf.Repeat(player.eulerAngles.y,360):000}°";
        if (paperPosition)
        {
            var here = new Vector2(player.position.x, player.position.z);
            AadthiMapLandmark nearest = null; float distance = float.MaxValue;
            foreach (var point in data.landmarks)
            {
                if (point.category == "jungle") continue;
                float d = Vector2.Distance(here, point.worldPosition);
                if (d < distance) { distance = d; nearest = point; }
            }
            paperPosition.text = $"YOUR LOCATION\n{data.RegionAt(player.position)}\n{location}   Y {player.position.y:0}\nHEADING {Mathf.Repeat(player.eulerAngles.y,360):000}°\n" + (nearest == null ? "" : $"{nearest.label.ToUpperInvariant()}  {distance:0} m");
        }
        if (headingLabel) headingLabel.text = $"N  /  {Mathf.Repeat(player.eulerAngles.y, 360):000}°";
        if (hint && Time.unscaledTime > hintUntil) hint.text = "M  FIELD MAP    B  BACKPACK";
        if (State == 1 && paperFade)
        {
            float amount = Mathf.SmoothStep(0, 1, (Time.unscaledTime - unfoldedAt) / .22f);
            paperFade.alpha = amount;
            paperRoot.transform.localScale = Vector3.one * paperScale * Mathf.Lerp(.965f, 1, amount);
        }
    }
    bool CanOpen()
    {
        if (movement && movement.UiInputBlocked && !IsOpen) return false;
        var cc = movement ? movement.GetComponent<CharacterController>() : null;
        if (!movement || !cc || !cc.isGrounded || movement.IsSliding || movement.IsKatanaBusy)
        {
            if (hint) { hint.text = "Stand on firm ground to unfold the map"; hintUntil = Time.unscaledTime + 2; }
            return false;
        }
        return true;
    }
    void SetState(int state)
    {
        if (State == 0)
        {
            restoreCursor = Cursor.lockState == CursorLockMode.Locked;
            movement.UiInputBlocked = true;
            follow.UiInputBlocked = true;
        }
        State = state;
        modalRoot.SetActive(true);
        paperRoot.SetActive(state == 1);
        bagRoot.SetActive(state == 2);
        minimapRoot.SetActive(false);
        if (storedMap) storedMap.SetActive(state != 1);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (state == 1) { paperMap.ShowOverview(); unfoldedAt = Time.unscaledTime; if (paperFade) paperFade.alpha = 0; }
    }
    public void OpenPaper() { if (IsOpen || CanOpen()) SetState(1); }
    public void OpenBag() { if (IsOpen || CanOpen()) SetState(2); }
    public void Close()
    {
        if (State == 0) return;
        State = 0;
        paperRoot.SetActive(false); bagRoot.SetActive(false); modalRoot.SetActive(false); minimapRoot.SetActive(true);
        if (storedMap) storedMap.SetActive(true);
        movement.UiInputBlocked = false; follow.UiInputBlocked = false;
        if (UnityEngine.EventSystems.EventSystem.current) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        if (restoreCursor) follow.CaptureCursor();
        else { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }
    void OnDisable() { if (State != 0 && movement && follow) Close(); }
}
