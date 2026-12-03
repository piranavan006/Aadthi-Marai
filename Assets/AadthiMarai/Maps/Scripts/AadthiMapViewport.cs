using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public sealed class AadthiMapViewport : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    public AadthiMapData data;
    public Transform player;
    public RectTransform content, marker, scaleBar;
    public TMP_Text trackingLabel, scaleLabel;
    public bool miniature;
    public float localSpan = 180;
    public RectTransform[] landmarkPins;
    public TMP_Text[] landmarkLabels;
    public Vector2[] landmarkPositions;
    public bool Following { get; private set; }
    public float Zoom { get; private set; } = 1;
    public Vector2 Pan { get; private set; }
    public Vector2 MarkerPosition => marker ? marker.anchoredPosition : Vector2.zero;
    public Vector2 ImageSize => content ? content.sizeDelta : Vector2.zero;
    RectTransform viewport;
    Canvas canvas;
    TMP_Text compassLabel;
    static readonly string[] compassDirections = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
    Vector2 previousSize;
    bool ready;
    RectTransform cluePin;
    Vector3 cluePinScale;

    void Awake()
    {
        viewport = (RectTransform)transform; canvas = GetComponentInParent<Canvas>();
        var compass = miniature ? transform.Find("North") : null;
        if (compass) compassLabel = compass.GetComponent<TMP_Text>();
    }
    void Start() { SetClueRoomMarker(); ResetView(); }
    void SetClueRoomMarker()
    {
        if (!data || landmarkPins == null || landmarkPositions == null) return;
        for (int i = 0; i < landmarkPins.Length && i < landmarkPositions.Length; i++)
        {
            var pin = landmarkPins[i];
            if (!pin || pin.name != "Clue C1") continue;
            cluePin = pin; cluePinScale = pin.localScale;
            // The puzzle occupies the chamber centre; use the same world point
            // on both the minimap and the paper atlas.
            landmarkPositions[i] = data.WorldToUV(new Vector3(-102f, 0f, 515.5f));
            if (pin.Find("Detail label") || landmarkLabels == null) return;
            TMP_Text template = null;
            foreach (var label in landmarkLabels) if (label) { template = label; break; }
            if (!template) return;
            var detail = Instantiate(template, pin, false);
            detail.name = "Detail label";
            detail.text = "CLUE ROOM";
            var labels = new System.Collections.Generic.List<TMP_Text>(landmarkLabels) { detail };
            landmarkLabels = labels.ToArray();
            return;
        }
    }
    void OnEnable() { ready = false; }
    void LateUpdate()
    {
        if (!data || !content || !marker || !player) return;
        if (!cluePin) SetClueRoomMarker();
        if (cluePin)
        {
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 3.2f);
            cluePin.localScale = cluePinScale * (1f + .22f * pulse);
            var graphic = cluePin.GetComponent<UnityEngine.UI.Graphic>();
            if (graphic) { var c = graphic.color; c.a = Mathf.Lerp(.50f, 1f, pulse); graphic.color = c; }
        }
        if (!viewport) viewport = (RectTransform)transform;
        if (!ready || previousSize != viewport.rect.size) { ApplySize(); ready = true; }
        float mapAngle = miniature ? player.eulerAngles.y : 0f;
        if (Following) Pan = -RotateMap(Vector2.Scale(data.WorldToUV(player.position) - Vector2.one * .5f, content.sizeDelta), mapAngle);
        content.anchoredPosition = Pan;
        content.localRotation = Quaternion.Euler(0, 0, mapAngle);
        var location = WorldToLocal(player.position);
        var extent = viewport.rect.size * .5f - Vector2.one * 14;
        var clamped = new Vector2(Mathf.Clamp(location.x, -extent.x, extent.x), Mathf.Clamp(location.y, -extent.y, extent.y));
        marker.anchoredPosition = clamped;
        bool outside = (clamped - location).sqrMagnitude > 4;
        float angle = outside ? Mathf.Atan2(location.y - clamped.y, location.x - clamped.x) * Mathf.Rad2Deg - 90 : -player.eulerAngles.y + mapAngle;
        marker.localRotation = Quaternion.Euler(0, 0, angle);
        if (landmarkPins != null) for (int i = 0; i < landmarkPins.Length; i++)
            if (landmarkPins[i]) landmarkPins[i].anchoredPosition = Pan + RotateMap(Vector2.Scale(landmarkPositions[i] - Vector2.one * .5f, content.sizeDelta), mapAngle);
        if (compassLabel)
        {
            compassLabel.text = compassDirections[Mathf.RoundToInt(Mathf.Repeat(player.eulerAngles.y, 360f) / 45f) % compassDirections.Length];
        }
        if (landmarkLabels != null)
        {
            var occupied = new System.Collections.Generic.List<Rect>();
            foreach (var label in landmarkLabels)
            {
                if (!label) continue;
                var pin = (RectTransform)label.transform.parent;
                Vector2 p = pin.anchoredPosition;
                var box = new Rect(p.x + 15, p.y - 10, label.rectTransform.rect.width, label.rectTransform.rect.height);
                bool visible = content.sizeDelta.x / data.worldSize > 1.4f && Mathf.Abs(p.x) < viewport.rect.width * .5f - 20 && Mathf.Abs(p.y) < viewport.rect.height * .5f - 20;
                foreach (var other in occupied) if (box.Overlaps(other)) { visible = false; break; }
                label.gameObject.SetActive(visible);
                if (visible) occupied.Add(box);
            }
        }
        if (trackingLabel) trackingLabel.text = Following ? "FOLLOWING YOUR LOCATION" : "FREE VIEW  /  LIVE LOCATION";
    }

    public void ResetView() { Zoom = 1; Pan = Vector2.zero; Following = miniature; ApplySize(); }
    public void Recenter() { if (!miniature) Zoom = Mathf.Max(Zoom, 2); Following = true; ApplySize(); }
    public void ShowOverview() { Following = false; Zoom = 1; Pan = Vector2.zero; ApplySize(); }
    static Vector2 RotateMap(Vector2 point, float angle) => Quaternion.Euler(0, 0, angle) * point;
    public Vector2 WorldToLocal(Vector3 world) => Pan + RotateMap(Vector2.Scale(data.WorldToUV(world) - Vector2.one * .5f, content.sizeDelta), miniature && player ? player.eulerAngles.y : 0f);
    void ApplySize()
    {
        if (!content || !data) return;
        if (!viewport) viewport = (RectTransform)transform;
        previousSize = viewport.rect.size;
        float side = miniature ? viewport.rect.width * data.worldSize / localSpan * Zoom : Mathf.Min(viewport.rect.width, viewport.rect.height) * Zoom;
        content.sizeDelta = Vector2.one * side;
        if (scaleBar && scaleLabel)
        {
            float metres = data.worldSize / Mathf.Max(1, side) * 80;
            float unit = metres > 150 ? 200 : metres > 75 ? 100 : metres > 35 ? 50 : metres > 15 ? 20 : 10;
            scaleBar.sizeDelta = new Vector2(unit / data.worldSize * side, 2);
            scaleLabel.text = unit.ToString("0") + " m";
        }
    }
    public void PanBy(Vector2 delta)
    {
        Following = false;
        Pan += delta;
        Vector2 limit = Vector2.Max(Vector2.zero, (content.sizeDelta - viewport.rect.size) * .5f) + viewport.rect.size * .35f;
        Pan = new Vector2(Mathf.Clamp(Pan.x, -limit.x, limit.x), Mathf.Clamp(Pan.y, -limit.y, limit.y));
    }
    public void ZoomAt(float factor, Vector2 localPoint)
    {
        Following = false;
        float mapAngle = miniature && player ? player.eulerAngles.y : 0f;
        var unrotated = RotateMap(localPoint - Pan, -mapAngle);
        var uv = new Vector2(unrotated.x / content.sizeDelta.x, unrotated.y / content.sizeDelta.y);
        Zoom = Mathf.Clamp(Zoom * factor, miniature ? .45f : 1, miniature ? 3.5f : 6);
        ApplySize();
        Pan = localPoint - RotateMap(Vector2.Scale(uv, content.sizeDelta), mapAngle);
    }
    public void ZoomIn() { ZoomAt(1.25f, Vector2.zero); }
    public void ZoomOut() { ZoomAt(.8f, Vector2.zero); }
    public void OnBeginDrag(PointerEventData e) { Following = false; }
    public void OnDrag(PointerEventData e) { PanBy(e.delta / (canvas ? canvas.scaleFactor : 1)); }
    public void OnEndDrag(PointerEventData e) { }
    public void OnScroll(PointerEventData e)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, e.position, e.enterEventCamera, out var point);
        ZoomAt(Mathf.Exp(e.scrollDelta.y * .14f), point);
    }
}
