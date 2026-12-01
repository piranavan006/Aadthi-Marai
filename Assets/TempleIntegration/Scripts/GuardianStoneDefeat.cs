using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Break the original continuous statue mesh into physical stone sections when
// defeated. Generated fragments are transient and never modify the FBX asset.
public static class GuardianStoneDefeat
{
    const int BandCount = 4;
    const float DebrisLifetime = 18f;

    public static IEnumerator Collapse(Transform statue, int side)
    {
        if (!statue) yield break;
        var start = statue.rotation;
        // Let the player read the fatal blow before the stone breaks apart.
        float time = 0f;
        while (statue && time < .48f)
        {
            time += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / .48f));
            statue.rotation = Quaternion.AngleAxis((side == 0 ? -1f : 1f) * 22f * t, Vector3.forward) * start;
            yield return null;
        }
        if (!statue) yield break;
        GuardianStoneAudio.Play(statue, GuardianStoneAudio.Cue.Break);
        AadthiEncounterAudio.Play(statue.position,AadthiEncounterAudio.Cue.StoneBreak,.8f);
        var filter = statue.GetComponent<MeshFilter>();
        var source = statue.GetComponent<MeshRenderer>();
        if (!filter || !source || !filter.sharedMesh || !filter.sharedMesh.isReadable)
        {
            // If a future imported mesh cannot be read, retain a visible fallen statue.
            statue.rotation = Quaternion.AngleAxis((side == 0 ? -1f : 1f) * 70f, Vector3.forward) * start;
            yield break;
        }
        var appearance = new MaterialPropertyBlock();
        source.GetPropertyBlock(appearance);
        CreateFragments(statue, filter.sharedMesh, source.sharedMaterials, appearance, side);
        foreach (var renderer in statue.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
        foreach (var light in statue.GetComponentsInChildren<Light>(true)) light.enabled = false;
    }

    static void CreateFragments(Transform statue, Mesh mesh, Material[] materials, MaterialPropertyBlock appearance, int side)
    {
        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = mesh.normals;
        Vector2[] uv = mesh.uv;
        bool hasNormals = normals != null && normals.Length == vertices.Length;
        bool hasUV = uv != null && uv.Length == vertices.Length;
        Bounds bounds = mesh.bounds;
        var fragments = new Fragment[BandCount * 2];
        for (int i = 0; i < fragments.Length; ++i) fragments[i] = new Fragment(mesh.subMeshCount);
        for (int sub = 0; sub < mesh.subMeshCount; ++sub)
        {
            int[] triangles = mesh.GetTriangles(sub);
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                Vector3 center = (vertices[a] + vertices[b] + vertices[c]) / 3f;
                int band = Mathf.Min(BandCount - 1, Mathf.FloorToInt(Mathf.InverseLerp(bounds.min.z, bounds.max.z, center.z) * BandCount));
                int column = center.x < bounds.center.x ? 0 : 1;
                fragments[band * 2 + column].AddTriangle(sub, a, b, c, vertices, normals, uv, hasNormals, hasUV);
            }
        }
        var colliders = new List<Collider>();
        var hero = Object.FindAnyObjectByType<AadthiHeroMovement>();
        var heroColliders = hero ? hero.GetComponentsInChildren<Collider>(true) : new Collider[0];
        for (int i = 0; i < fragments.Length; ++i)
        {
            Fragment fragment = fragments[i];
            if (fragment.vertices.Count < 3) continue;
            var piece = new GameObject("Guardian broken stone fragment");
            piece.transform.SetPositionAndRotation(statue.position, statue.rotation);
            piece.transform.localScale = statue.lossyScale;
            var chunk = new Mesh { name = "Guardian runtime stone fragment" };
            if (fragment.vertices.Count > 65535) chunk.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            chunk.SetVertices(fragment.vertices);
            if (hasNormals) chunk.SetNormals(fragment.normals);
            if (hasUV) chunk.SetUVs(0, fragment.uv);
            chunk.subMeshCount = mesh.subMeshCount;
            for (int sub = 0; sub < mesh.subMeshCount; ++sub) chunk.SetTriangles(fragment.triangles[sub], sub);
            if (!hasNormals) chunk.RecalculateNormals();
            chunk.RecalculateBounds();
            piece.AddComponent<MeshFilter>().sharedMesh = chunk;
            var fragmentRenderer = piece.AddComponent<MeshRenderer>();
            fragmentRenderer.sharedMaterials = materials;
            fragmentRenderer.SetPropertyBlock(appearance);
            // Simple colliders keep the debris inexpensive and allow it to settle.
            var box = piece.AddComponent<BoxCollider>();
            box.center = chunk.bounds.center;
            box.size = Vector3.Max(chunk.bounds.size, Vector3.one * .06f);
            foreach (var col in colliders) if (col) Physics.IgnoreCollision(box, col);
            // A piece can be created around the player at the instant of the
            // final hit. Move it clear before the next physics step, instead
            // of permanently letting the player pass through all the debris.
            SeparateFromHero(box, heroColliders);
            colliders.Add(box);
            var body = piece.AddComponent<Rigidbody>();
            body.mass = 8f;
            body.angularDamping = .8f;
            body.linearDamping = .12f;
            Vector3 outward = statue.rotation * new Vector3((i % 2 == 0 ? -1f : 1f), 0f, 0f);
            body.AddForce(outward * 1.1f + Vector3.up * .25f + Vector3.forward * (side == 0 ? -.35f : .35f), ForceMode.VelocityChange);
            body.AddTorque(new Vector3(.2f, .12f, (i % 2 == 0 ? -.5f : .5f)), ForceMode.VelocityChange);
            var cleanup = piece.AddComponent<GuardianStoneFragmentCleanup>();
            cleanup.runtimeMesh = chunk;
            Object.Destroy(piece, DebrisLifetime);
        }
    }

    static void SeparateFromHero(BoxCollider piece, Collider[] heroColliders)
    {
        // Separate along the shortest horizontal axis. This leaves the hero
        // in control and avoids pushing a fragment down through the floor.
        for (int pass = 0; pass < 4; ++pass)
        {
            bool moved = false;
            Physics.SyncTransforms();
            foreach (var hero in heroColliders)
            {
                if (!hero || !hero.enabled || hero.isTrigger || !hero.gameObject.activeInHierarchy || !hero.gameObject.scene.IsValid()) continue;
                if (!Physics.ComputePenetration(piece, piece.transform.position, piece.transform.rotation,
                    hero, hero.transform.position, hero.transform.rotation, out _, out _)) continue;
                Bounds stone = piece.bounds, player = hero.bounds;
                float left = player.min.x - stone.max.x - .08f;
                float right = player.max.x - stone.min.x + .08f;
                float back = player.min.z - stone.max.z - .08f;
                float forward = player.max.z - stone.min.z + .08f;
                Vector3 shift = Vector3.right * left;
                if (Mathf.Abs(right) < shift.magnitude) shift = Vector3.right * right;
                if (Mathf.Abs(back) < shift.magnitude) shift = Vector3.forward * back;
                if (Mathf.Abs(forward) < shift.magnitude) shift = Vector3.forward * forward;
                piece.transform.position += shift;
                Physics.SyncTransforms();
                moved = true;
            }
            if (!moved) break;
        }
    }

    sealed class Fragment
    {
        public readonly List<Vector3> vertices = new List<Vector3>();
        public readonly List<Vector3> normals = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int>[] triangles;
        readonly Dictionary<int, int> remap = new Dictionary<int, int>();
        public Fragment(int count)
        {
            triangles = new List<int>[count];
            for (int i = 0; i < count; ++i) triangles[i] = new List<int>();
        }
        public void AddTriangle(int sub, int a, int b, int c, Vector3[] source, Vector3[] sourceNormals, Vector2[] sourceUV, bool hasNormals, bool hasUV)
        {
            AddIndex(sub, a, source, sourceNormals, sourceUV, hasNormals, hasUV);
            AddIndex(sub, b, source, sourceNormals, sourceUV, hasNormals, hasUV);
            AddIndex(sub, c, source, sourceNormals, sourceUV, hasNormals, hasUV);
        }
        void AddIndex(int sub, int original, Vector3[] source, Vector3[] sourceNormals, Vector2[] sourceUV, bool hasNormals, bool hasUV)
        {
            if (!remap.TryGetValue(original, out int index))
            {
                index = vertices.Count; remap.Add(original, index); vertices.Add(source[original]);
                if (hasNormals) normals.Add(sourceNormals[original]);
                if (hasUV) uv.Add(sourceUV[original]);
            }
            triangles[sub].Add(index);
        }
    }
}

public sealed class GuardianStoneFragmentCleanup : MonoBehaviour
{
    public Mesh runtimeMesh;
    void OnDestroy() { if (runtimeMesh) Destroy(runtimeMesh); }
}
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Break the original continuous statue mesh into physical stone sections when
// defeated. Generated fragments are transient and never modify the FBX asset.
public static class GuardianStoneDefeat
{
    const int BandCount = 4;
    const float DebrisLifetime = 18f;

    public static IEnumerator Collapse(Transform statue, int side)
    {
        if (!statue) yield break;
        var start = statue.rotation;
        // Let the player read the fatal blow before the stone breaks apart.
        float time = 0f;
        while (statue && time < .48f)
        {
            time += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / .48f));
            statue.rotation = Quaternion.AngleAxis((side == 0 ? -1f : 1f) * 22f * t, Vector3.forward) * start;
            yield return null;
        }
        if (!statue) yield break;
        GuardianStoneAudio.Play(statue, GuardianStoneAudio.Cue.Break);
        AadthiEncounterAudio.Play(statue.position,AadthiEncounterAudio.Cue.StoneBreak,.8f);
        var filter = statue.GetComponent<MeshFilter>();
        var source = statue.GetComponent<MeshRenderer>();
        if (!filter || !source || !filter.sharedMesh || !filter.sharedMesh.isReadable)
        {
            // If a future imported mesh cannot be read, retain a visible fallen statue.
            statue.rotation = Quaternion.AngleAxis((side == 0 ? -1f : 1f) * 70f, Vector3.forward) * start;
            yield break;
        }
        var appearance = new MaterialPropertyBlock();
        source.GetPropertyBlock(appearance);
        CreateFragments(statue, filter.sharedMesh, source.sharedMaterials, appearance, side);
        foreach (var renderer in statue.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
        foreach (var light in statue.GetComponentsInChildren<Light>(true)) light.enabled = false;
    }

    static void CreateFragments(Transform statue, Mesh mesh, Material[] materials, MaterialPropertyBlock appearance, int side)
    {
        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = mesh.normals;
        Vector2[] uv = mesh.uv;
        bool hasNormals = normals != null && normals.Length == vertices.Length;
        bool hasUV = uv != null && uv.Length == vertices.Length;
        Bounds bounds = mesh.bounds;
        var fragments = new Fragment[BandCount * 2];
        for (int i = 0; i < fragments.Length; ++i) fragments[i] = new Fragment(mesh.subMeshCount);
        for (int sub = 0; sub < mesh.subMeshCount; ++sub)
        {
            int[] triangles = mesh.GetTriangles(sub);
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                Vector3 center = (vertices[a] + vertices[b] + vertices[c]) / 3f;
                int band = Mathf.Min(BandCount - 1, Mathf.FloorToInt(Mathf.InverseLerp(bounds.min.z, bounds.max.z, center.z) * BandCount));
                int column = center.x < bounds.center.x ? 0 : 1;
                fragments[band * 2 + column].AddTriangle(sub, a, b, c, vertices, normals, uv, hasNormals, hasUV);
            }
        }
        var colliders = new List<Collider>();
        var hero = Object.FindAnyObjectByType<AadthiHeroMovement>();
        var heroColliders = hero ? hero.GetComponentsInChildren<Collider>(true) : new Collider[0];
        for (int i = 0; i < fragments.Length; ++i)
        {
            Fragment fragment = fragments[i];
            if (fragment.vertices.Count < 3) continue;
            var piece = new GameObject("Guardian broken stone fragment");
            piece.transform.SetPositionAndRotation(statue.position, statue.rotation);
            piece.transform.localScale = statue.lossyScale;
            var chunk = new Mesh { name = "Guardian runtime stone fragment" };
            if (fragment.vertices.Count > 65535) chunk.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            chunk.SetVertices(fragment.vertices);
            if (hasNormals) chunk.SetNormals(fragment.normals);
            if (hasUV) chunk.SetUVs(0, fragment.uv);
            chunk.subMeshCount = mesh.subMeshCount;
            for (int sub = 0; sub < mesh.subMeshCount; ++sub) chunk.SetTriangles(fragment.triangles[sub], sub);
            if (!hasNormals) chunk.RecalculateNormals();
            chunk.RecalculateBounds();
            piece.AddComponent<MeshFilter>().sharedMesh = chunk;
            var fragmentRenderer = piece.AddComponent<MeshRenderer>();
            fragmentRenderer.sharedMaterials = materials;
            fragmentRenderer.SetPropertyBlock(appearance);
            // Simple colliders keep the debris inexpensive and allow it to settle.
            var box = piece.AddComponent<BoxCollider>();
            box.center = chunk.bounds.center;
            box.size = Vector3.Max(chunk.bounds.size, Vector3.one * .06f);
            foreach (var col in colliders) if (col) Physics.IgnoreCollision(box, col);
            // A piece can be created around the player at the instant of the
            // final hit. Move it clear before the next physics step, instead
            // of permanently letting the player pass through all the debris.
            SeparateFromHero(box, heroColliders);
            colliders.Add(box);
            var body = piece.AddComponent<Rigidbody>();
            body.mass = 8f;
            body.angularDamping = .8f;
            body.linearDamping = .12f;
            Vector3 outward = statue.rotation * new Vector3((i % 2 == 0 ? -1f : 1f), 0f, 0f);
            body.AddForce(outward * 1.1f + Vector3.up * .25f + Vector3.forward * (side == 0 ? -.35f : .35f), ForceMode.VelocityChange);
            body.AddTorque(new Vector3(.2f, .12f, (i % 2 == 0 ? -.5f : .5f)), ForceMode.VelocityChange);
            var cleanup = piece.AddComponent<GuardianStoneFragmentCleanup>();
            cleanup.runtimeMesh = chunk;
            Object.Destroy(piece, DebrisLifetime);
        }
    }

    static void SeparateFromHero(BoxCollider piece, Collider[] heroColliders)
    {
        // Separate along the shortest horizontal axis. This leaves the hero
        // in control and avoids pushing a fragment down through the floor.
        for (int pass = 0; pass < 4; ++pass)
        {
            bool moved = false;
            Physics.SyncTransforms();
            foreach (var hero in heroColliders)
            {
                if (!hero || !hero.enabled || hero.isTrigger || !hero.gameObject.activeInHierarchy || !hero.gameObject.scene.IsValid()) continue;
                if (!Physics.ComputePenetration(piece, piece.transform.position, piece.transform.rotation,
                    hero, hero.transform.position, hero.transform.rotation, out _, out _)) continue;
                Bounds stone = piece.bounds, player = hero.bounds;
                float left = player.min.x - stone.max.x - .08f;
                float right = player.max.x - stone.min.x + .08f;
                float back = player.min.z - stone.max.z - .08f;
                float forward = player.max.z - stone.min.z + .08f;
                Vector3 shift = Vector3.right * left;
                if (Mathf.Abs(right) < shift.magnitude) shift = Vector3.right * right;
                if (Mathf.Abs(back) < shift.magnitude) shift = Vector3.forward * back;
                if (Mathf.Abs(forward) < shift.magnitude) shift = Vector3.forward * forward;
                piece.transform.position += shift;
                Physics.SyncTransforms();
                moved = true;
            }
            if (!moved) break;
        }
    }

    sealed class Fragment
    {
        public readonly List<Vector3> vertices = new List<Vector3>();
        public readonly List<Vector3> normals = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int>[] triangles;
        readonly Dictionary<int, int> remap = new Dictionary<int, int>();
        public Fragment(int count)
        {
            triangles = new List<int>[count];
            for (int i = 0; i < count; ++i) triangles[i] = new List<int>();
        }
        public void AddTriangle(int sub, int a, int b, int c, Vector3[] source, Vector3[] sourceNormals, Vector2[] sourceUV, bool hasNormals, bool hasUV)
        {
            AddIndex(sub, a, source, sourceNormals, sourceUV, hasNormals, hasUV);
            AddIndex(sub, b, source, sourceNormals, sourceUV, hasNormals, hasUV);
            AddIndex(sub, c, source, sourceNormals, sourceUV, hasNormals, hasUV);
        }
        void AddIndex(int sub, int original, Vector3[] source, Vector3[] sourceNormals, Vector2[] sourceUV, bool hasNormals, bool hasUV)
        {
            if (!remap.TryGetValue(original, out int index))
            {
                index = vertices.Count; remap.Add(original, index); vertices.Add(source[original]);
                if (hasNormals) normals.Add(sourceNormals[original]);
                if (hasUV) uv.Add(sourceUV[original]);
            }
            triangles[sub].Add(index);
        }
    }
}

public sealed class GuardianStoneFragmentCleanup : MonoBehaviour
{
    public Mesh runtimeMesh;
    void OnDestroy() { if (runtimeMesh) Destroy(runtimeMesh); }
}
