using System;
using UnityEngine;

[Serializable]
public sealed class AadthiMapLandmark
{
    public string id, label, category;
    public Vector2 worldPosition;
}

public sealed class AadthiMapData : ScriptableObject
{
    public float minX, minZ, worldSize;
    public Texture2D digitalTexture, paperTexture;
    public AadthiMapLandmark[] landmarks;
    public Vector2 WorldToUV(Vector3 position) => new Vector2((position.x - minX) / worldSize, (position.z - minZ) / worldSize);
    public Vector3 UVToWorld(Vector2 uv, float y = 0) => new Vector3(minX + uv.x * worldSize, y, minZ + uv.y * worldSize);
    public string RegionAt(Vector3 position)
    {
        if (position.z >= 85 && position.z <= 185 && position.x > -330 && position.x < -190) return "MOUNTAIN PASS";
        if (position.z >= 100 && position.z <= 180) return "MOUNTAIN RANGE";
        if (position.z > 205 && position.x > -580 && position.x < 60) return "SACRED TEMPLE";
        AadthiMapLandmark closest = null;
        float distance = float.MaxValue;
        foreach (var landmark in landmarks)
        {
            if (landmark.category != "jungle") continue;
            float d = (landmark.worldPosition - new Vector2(position.x, position.z)).sqrMagnitude;
            if (d < distance) { distance = d; closest = landmark; }
        }
        return closest == null ? "JUNGLE SANCTUARY" : closest.label.ToUpperInvariant();
    }
}
