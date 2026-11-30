using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// Windows' Nirmala UI shaper keeps Tamil vowel signs and conjuncts readable.
// The game uses IMGUI for puzzle panels, so draw the shaped texture inside the
// existing boxes instead of asking Unity's legacy GUI font to shape the text.
public static class AadthiTamilGUI
{
    static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();
    static readonly MethodInfo Raster = typeof(AadthiMarai.Royal.RoyalIndicText).GetMethod("Raster", BindingFlags.NonPublic | BindingFlags.Static);
    public static Texture2D Texture(string value, int w, int h, int size, bool center = true)
    {
        if (string.IsNullOrEmpty(value) || Raster == null) return null;
        if (Application.platform != RuntimePlatform.WindowsEditor && Application.platform != RuntimePlatform.WindowsPlayer) return null;
        w = Mathf.Clamp(w, 1, 2400); h = Mathf.Clamp(h, 1, 1200);
        string key = value + "|" + w + "|" + h + "|" + size + "|" + center;
        if (Cache.TryGetValue(key, out var texture) && texture) return texture;
        try { texture = Raster.Invoke(null, new object[] { value, w, h, size, center ? 1 : 0, 400 }) as Texture2D; }
        catch (Exception e) { Debug.LogWarning("Tamil puzzle text: " + e.Message); return null; }
        if (texture) Cache[key] = texture;
        return texture;
    }
    public static void Label(Rect rect, string value, int size = 17, bool center = true)
    {
        var texture = Texture(value, Mathf.CeilToInt(rect.width * 1.5f), Mathf.CeilToInt(rect.height * 1.5f), Mathf.RoundToInt(size * 1.5f), center);
        if (texture) GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
        else GUI.Label(rect, value, new GUIStyle(GUI.skin.label) { fontSize = size, wordWrap = true, alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft });
    }
    public static void Box(Rect rect, string value, int size = 17)
    {
        GUI.Box(rect, "");
        Label(new Rect(rect.x + 6, rect.y + 2, Mathf.Max(1, rect.width - 12), Mathf.Max(1, rect.height - 4)), value, size);
    }
    public static void WorldLabel(Transform parent, string value, Vector3 position, Quaternion rotation, Vector2 dimensions, Color color)
    {
        var texture = Texture(value, 512, 128, 72);
        if (!texture) return;
        var label = GameObject.CreatePrimitive(PrimitiveType.Quad);
        label.name = "Tamil puzzle label";
        var collider = label.GetComponent<Collider>(); if (collider) UnityEngine.Object.Destroy(collider);
        label.transform.SetParent(parent, false); label.transform.localPosition = position;
        label.transform.localRotation = rotation; label.transform.localScale = new Vector3(dimensions.x, dimensions.y, 1);
        var shader = Shader.Find("Sprites/Default");
        if (!shader) { UnityEngine.Object.Destroy(label); return; }
        var material = new Material(shader) { mainTexture = texture, color = color };
        label.GetComponent<Renderer>().material = material;
    }
}
