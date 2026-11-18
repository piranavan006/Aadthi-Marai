using System;
using UnityEngine;

/// <summary>Mild ground-level bramble damage outside the surveyed jungle trails.</summary>
[RequireComponent(typeof(JungleHealth), typeof(CharacterController))]
public sealed class AadthiOffTrailDanger : MonoBehaviour
{
    [Serializable] public struct TrailSegment { public Vector3 start, end; }
    public Terrain[] forestTerrains = Array.Empty<Terrain>();
    public TrailSegment[] trails = Array.Empty<TrailSegment>();
    public Bounds[] safeSurfaces = Array.Empty<Bounds>();
    public Vector3 trailEntrance;
    public float trailClearance = 2.3f;
    public float damage = 3f, damageInterval = 2.5f, entryGrace = 1.25f;
    public bool IsInBramble { get; private set; }
    public int DamageTicks { get; private set; }
    JungleHealth health;
    CharacterController motor;
    float nextSample, enteredAt = -1, nextDamage;

    void Awake() { health = GetComponent<JungleHealth>(); motor = GetComponent<CharacterController>(); }

    public bool TryForestGround(Vector3 point, out Terrain terrain, out float height)
    {
        foreach (var candidate in forestTerrains)
        {
            if (!candidate || !candidate.isActiveAndEnabled || !candidate.terrainData) continue;
            var origin = candidate.transform.position;
            var size = candidate.terrainData.size;
            if (point.x < origin.x || point.x >= origin.x + size.x || point.z < origin.z || point.z >= origin.z + size.z) continue;
            terrain = candidate;
            height = origin.y + candidate.SampleHeight(point);
            return true;
        }
        terrain = null; height = 0; return false;
    }

    public bool IsOffTrail(Vector3 point)
    {
        if (!TryForestGround(point, out var terrain, out _)) return false;
        var flat = new Vector2(point.x, point.z);
        if (Vector2.Distance(flat, new Vector2(trailEntrance.x, trailEntrance.z)) < 4f) return false;
        foreach (var segment in trails)
        {
            var a = new Vector2(segment.start.x, segment.start.z);
            var b = new Vector2(segment.end.x, segment.end.z);
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(flat - a, ab) / Mathf.Max(.001f, ab.sqrMagnitude));
            if ((flat - (a + ab * t)).sqrMagnitude <= trailClearance * trailClearance) return false;
        }
        foreach (var bounds in safeSurfaces)
            if (point.x >= bounds.min.x && point.x <= bounds.max.x && point.z >= bounds.min.z && point.z <= bounds.max.z) return false;

        // Layer 1 is the existing painted dirt trail used by the scanned field map.
        // Sample a small surrounding patch to keep the road's soft painted edges safe.
        var data = terrain.terrainData;
        if (data.alphamapLayers < 2) return true;
        var local = point - terrain.transform.position;
        int x = Mathf.Clamp(Mathf.RoundToInt(local.x / data.size.x * (data.alphamapWidth - 1)), 0, data.alphamapWidth - 1);
        int z = Mathf.Clamp(Mathf.RoundToInt(local.z / data.size.z * (data.alphamapHeight - 1)), 0, data.alphamapHeight - 1);
        int padX = Mathf.CeilToInt(.65f / data.size.x * data.alphamapWidth);
        int padZ = Mathf.CeilToInt(.65f / data.size.z * data.alphamapHeight);
        int minX = Mathf.Max(0, x - padX), minZ = Mathf.Max(0, z - padZ);
        var paint = data.GetAlphamaps(minX, minZ, Mathf.Min(data.alphamapWidth - 1, x + padX) - minX + 1, Mathf.Min(data.alphamapHeight - 1, z + padZ) - minZ + 1);
        for (int row = 0; row < paint.GetLength(0); row++)
            for (int col = 0; col < paint.GetLength(1); col++)
                if (paint[row, col, 1] >= .32f) return false;
        return true;
    }

    void Update()
    {
        if (Time.time < nextSample) return;
        nextSample = Time.time + .2f;
        if (health.IsDefeated || !motor.enabled) { ResetContact(); return; }
        var point = transform.position;
        IsInBramble = IsOffTrail(point);
        if (!IsInBramble) { ResetContact(); return; }
        if (enteredAt < 0) { enteredAt = Time.time; nextDamage = Time.time + entryGrace; }
        if (!motor.isGrounded || !TryForestGround(point, out _, out float ground) || point.y > ground + .65f) return;
        // Stone floors, bridges, and other walkable surfaces above the earth are safe.
        if (Physics.Raycast(point + Vector3.up * .45f, Vector3.down, out var hit, 1.15f, ~0, QueryTriggerInteraction.Ignore) && !(hit.collider is TerrainCollider) && hit.collider != motor) return;
        if (Time.time >= nextDamage)
        {
            float before = health.CurrentHealth;
            health.Damage(damage);
            if (health.CurrentHealth < before) DamageTicks++;
            nextDamage = Time.time + damageInterval;
        }
    }

    void ResetContact() { IsInBramble = false; enteredAt = -1; nextDamage = 0; }
    void OnDisable() { ResetContact(); }
}
