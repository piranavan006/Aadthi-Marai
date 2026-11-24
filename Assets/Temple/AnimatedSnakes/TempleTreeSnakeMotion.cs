using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class TempleTreeSnakeMotion : MonoBehaviour
{
    public MeshFilter bodyFilter;
    public MeshFilter scaleFilter;
    public Transform headRoot;
    public Transform tongueRoot;
    public float headProtrusion = 0.85f;
    public float coilRadius = 3.4f;
    public float climbHeight = 8.0f;
    public float turns = 1.8f;
    public float bodyRadius = 0.4f;
    public float speed = 0.8f;
    public float phaseOffset = 0.0f;
    public float startAngle = 0.0f;
    [Range(0.0f, 0.35f)] public float waveAmplitude = 0.28f;
    [Range(0.0f, 0.25f)] public float crawlRate = 0.12f;
    [Range(0.55f, 0.95f)] public float headT = 0.76f;
    public bool animateInEditMode = false;

    Mesh bodyRuntime;
    Mesh scaleRuntime;
    Vector2[] bodyUv;
    Vector2[] scaleUv;
    Vector2[] bodyExtra;
    Vector2[] scaleExtra;
    Vector3[] bodyVertices;
    Vector3[] scaleVertices;

    void OnEnable()
    {
        if (Application.isPlaying) PrepareRuntimeMeshes();
    }

    void Awake()
    {
        if (Application.isPlaying) PrepareRuntimeMeshes();
    }

    void LateUpdate()
    {
        if (!Application.isPlaying && !animateInEditMode) return;
        if (Application.isPlaying && (bodyRuntime == null || scaleRuntime == null)) PrepareRuntimeMeshes();
        if (bodyRuntime == null || scaleRuntime == null) return;

        float now = Application.isPlaying ? Time.time : Time.realtimeSinceStartup;
        float phase = now * speed + phaseOffset;
        Deform(bodyRuntime, bodyUv, bodyExtra, bodyVertices, phase);
        Deform(scaleRuntime, scaleUv, scaleExtra, scaleVertices, phase);

        if (headRoot != null)
        {
            float headAngle = startAngle + turns * Mathf.PI * 2.0f * headT;
            headRoot.localPosition = Centerline(headT, phase) + new Vector3(Mathf.Cos(headAngle), 0.0f, Mathf.Sin(headAngle)) * headProtrusion;
            Vector3 tangent = Tangent(Mathf.Max(0.05f, headT - 0.02f), phase);
            Quaternion follow = Quaternion.FromToRotation(Vector3.up, tangent);
            Quaternion searching = Quaternion.Euler(
                6.0f * Mathf.Sin(phase * 0.55f + phaseOffset),
                12.0f * Mathf.Sin(phase * 0.38f + phaseOffset * 0.7f),
                4.0f * Mathf.Sin(phase * 0.72f + phaseOffset));
            headRoot.localRotation = follow * searching;
        }

        if (tongueRoot != null)
        {
            float flickCycle = Mathf.Repeat(now * 0.72f + phaseOffset, 4.4f);
            float flick = Mathf.Clamp01(1.0f - Mathf.Abs(flickCycle - 0.20f) / 0.18f);
            tongueRoot.localPosition = new Vector3(0.0f, 0.36f + flick * 0.08f, 0.02f);
            tongueRoot.localScale = new Vector3(1.0f, 0.10f + flick * 0.90f, 1.0f);
        }
    }

    void PrepareRuntimeMeshes()
    {
        if (bodyFilter != null && (bodyRuntime == null || bodyFilter.sharedMesh != bodyRuntime))
        {
            bodyRuntime = Instantiate(bodyFilter.sharedMesh);
            bodyRuntime.name = name + " animated body";
            bodyRuntime.MarkDynamic();
            bodyFilter.sharedMesh = bodyRuntime;
            bodyUv = bodyRuntime.uv;
            bodyExtra = bodyRuntime.uv2;
            bodyVertices = new Vector3[bodyRuntime.vertexCount];
        }

        if (scaleFilter != null && (scaleRuntime == null || scaleFilter.sharedMesh != scaleRuntime))
        {
            scaleRuntime = Instantiate(scaleFilter.sharedMesh);
            scaleRuntime.name = name + " animated scale plates";
            scaleRuntime.MarkDynamic();
            scaleFilter.sharedMesh = scaleRuntime;
            scaleUv = scaleRuntime.uv;
            scaleExtra = scaleRuntime.uv2;
            scaleVertices = new Vector3[scaleRuntime.vertexCount];
        }
    }

    float RadiusAt(float t)
    {
        float tail = Mathf.SmoothStep(0.0f, 0.14f, t);
        float neck = Mathf.SmoothStep(0.91f, 1.0f, t);
        float taper = (0.30f + 0.70f * tail) * (1.0f - 0.22f * neck);
        return bodyRadius * taper;
    }

    Vector3 Centerline(float t, float phase)
    {
        t = Mathf.Clamp01(t);
        float envelope = Mathf.Sin(Mathf.PI * t);
        float wave = phase * 1.2f - t * 13.0f;
        float baseAngle = startAngle + turns * Mathf.PI * 2.0f * t + phase * crawlRate;
        float angle = baseAngle + waveAmplitude * Mathf.Sin(wave) * envelope;
        float radius = coilRadius
            + 0.12f * Mathf.Sin(phase * 0.9f - t * 10.0f) * envelope
            + 0.045f * Mathf.Sin(phase * 0.37f + t * 7.0f);
        float y = 0.65f + climbHeight * t
            + 0.14f * Mathf.Sin(phase * 1.15f - t * 14.0f) * envelope
            + 0.055f * t * Mathf.Sin(phase * 0.32f);
        return new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
    }

    Vector3 Tangent(float t, float phase)
    {
        const float h = 0.002f;
        float a = Mathf.Clamp01(t - h);
        float b = Mathf.Clamp01(t + h);
        return (Centerline(b, phase) - Centerline(a, phase)).normalized;
    }

    Vector3 SurfacePoint(float t, float angle, float phase, float offset)
    {
        t = Mathf.Clamp01(t);
        Vector3 radial = new Vector3(Mathf.Cos(startAngle + turns * Mathf.PI * 2.0f * t), 0.0f,
            Mathf.Sin(startAngle + turns * Mathf.PI * 2.0f * t));
        Vector3 tangent = Tangent(t, phase);
        Vector3 side = Vector3.Cross(tangent, radial).normalized;
        float r = RadiusAt(t) + offset;
        Vector3 ring = radial * (Mathf.Cos(angle) * r) + side * (Mathf.Sin(angle) * r);
        return Centerline(t, phase) + ring;
    }

    void Deform(Mesh mesh, Vector2[] uv, Vector2[] extra, Vector3[] vertices, float phase)
    {
        for (int i = 0; i < vertices.Length; i++)
        {
            float offset = extra != null && extra.Length == vertices.Length ? extra[i].x : 0.0f;
            vertices[i] = SurfacePoint(uv[i].x, uv[i].y * Mathf.PI * 2.0f, phase, offset);
        }

        mesh.vertices = vertices;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}




