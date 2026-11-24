using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// One-shot falling-tree event on the westbound Shadowfen trail.
[DefaultExecutionOrder(-150)]
public sealed class AadthiFallingTrees : MonoBehaviour
{
    const string EventName = "AADTHI - Shadowfen falling trees";
    static readonly Vector3 TriggerPoint = new Vector3(-116.5f, 1.15f, 42.3f);
    static readonly Vector3[] TreePositions = {
        new Vector3(-133.04f, .95f, 34.25f), new Vector3(-136.45f, 1.60f, 51.21f)
    };
    AadthiHeroMovement hero;
    bool triggered;
    AudioSource sound;
    AudioClip crack, impact;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() { SceneManager.sceneLoaded -= Install; SceneManager.sceneLoaded += Install; }
    static void Install(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "JungleSanctuary_Temple") return;
        foreach (var root in scene.GetRootGameObjects()) if (root.name == EventName) return;
        var go = new GameObject(EventName);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<AadthiFallingTrees>();
    }

    void Update()
    {
        if (!hero) hero = FindAnyObjectByType<AadthiHeroMovement>();
        if (!hero || hero.IsDead) return;
        if (!triggered)
        {
            Vector3 delta = hero.transform.position - TriggerPoint;
            if (hero.transform.position.x <= -115f && delta.x * delta.x + delta.z * delta.z < 25f && Mathf.Abs(delta.y) < 4f)
            { triggered = true; StartCoroutine(Fall()); }
        }

    }

    IEnumerator Fall()
    {
        Transform[] trees = new Transform[2];
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!t.name.StartsWith("Ancient twisted tree with buttress roots")) continue;
            for (int i = 0; i < trees.Length; i++) if (Vector3.Distance(t.position, TreePositions[i]) < .5f) trees[i] = t;
        }
        if (!trees[0] || !trees[1]) { Debug.LogWarning("Shadowfen falling trees: matching trees not found."); yield break; }
        foreach (var tree in trees) if (!tree.GetComponent<MeshFilter>() || !tree.GetComponent<MeshRenderer>())
        { Debug.LogWarning("Shadowfen falling trees: tree mesh missing."); yield break; }

        var pivots = new Transform[2];
        var directions = new[] { Vector3.forward, Vector3.back };
        var rotations = new Quaternion[2];
        var bark = new Material[2];
        for (int i = 0; i < trees.Length; i++)
        {
            Transform tree = trees[i];
            var pivot = new GameObject("Falling tree " + (i + 1)).transform;
            pivot.SetParent(transform, true); pivot.position = tree.position;
            var visual = new GameObject("Broken tree visual"); visual.layer = tree.gameObject.layer;
            visual.transform.SetParent(pivot, false); visual.transform.rotation = tree.rotation; visual.transform.localScale = tree.lossyScale;
            visual.AddComponent<MeshFilter>().sharedMesh = tree.GetComponent<MeshFilter>().sharedMesh;
            var original = tree.GetComponent<MeshRenderer>(); var renderer = visual.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = original.sharedMaterials; renderer.shadowCastingMode = original.shadowCastingMode; renderer.receiveShadows = original.receiveShadows;
            bark[i] = original.sharedMaterial;
            original.enabled = false;
            foreach (var col in tree.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            pivots[i] = pivot;
            rotations[i] = Quaternion.FromToRotation(Vector3.up, directions[i]);
        }
        var obstacle = new GameObject("Fallen trees - path barrier");
        obstacle.layer = trees[0].gameObject.layer; obstacle.transform.SetParent(transform, false);
        obstacle.transform.position = new Vector3(-133.4f, 1.8f, 42.5f);
        var barrier = obstacle.AddComponent<BoxCollider>();
        barrier.size = new Vector3(2.8f, 1.3f, 17.5f);
        barrier.enabled = false; // Do not stop the hero against an invisible wall during the fall.
        sound = new GameObject("Tree fall audio").AddComponent<AudioSource>(); sound.transform.SetParent(transform, false); sound.spatialBlend = 1f; sound.minDistance = 12f; sound.maxDistance = 65f;
        sound.transform.position = new Vector3(-133.4f, 2f, 42.5f);
        crack = MakeSound(false); impact = MakeSound(true);

        const float stagger = .52f, preparation = .42f, fallDuration = 2.25f, settleDuration = .75f;
        float total = stagger + preparation + fallDuration + settleDuration;
        float time = 0f;
        float[] previousAngles = { 0f, 0f };
        bool[] started = { false, false }, landed = { false, false };
        bool heroHit = false;
        while (time < total)
        {
            time += Time.deltaTime;
            for (int i = 0; i < pivots.Length; i++)
            {
                float local = time - i * stagger;
                if (local < 0f) continue;
                if (!started[i])
                {
                    started[i] = true;
                    sound.PlayOneShot(crack, .65f);
                    EmitSplinters(pivots[i].position + Vector3.up * .35f, directions[i], bark[i], 8, i + 10);
                }
                float angle;
                if (local < preparation)
                {
                    // Small creaks and increasing lean build tension before the trunk breaks.
                    float anticipation = local / preparation;
                    angle = Mathf.Max(0f, 2.4f * anticipation + Mathf.Sin(local * 32f) * .55f * anticipation);
                }
                else
                {
                    float progress = Mathf.Clamp01((local - preparation) / fallDuration);
                    angle = Mathf.Lerp(2.4f, 90f, Mathf.Pow(progress, 1.65f));
                    if (progress >= 1f)
                    {
                        float after = local - preparation - fallDuration;
                        angle = 90f - Mathf.Max(0f, Mathf.Sin(after * 16f)) * 3.2f * Mathf.Exp(-after * 4f);
                    }
                }
                pivots[i].rotation = Quaternion.SlerpUnclamped(Quaternion.identity, rotations[i], angle / 90f);
                if (!heroHit && angle >= 25f) heroHit = TryHitHero(pivots[i].position, directions[i], previousAngles[i], angle);
                previousAngles[i] = angle;
                if (!landed[i] && local >= preparation + fallDuration)
                {
                    landed[i] = true;
                    Vector3 where = i == 0 ? new Vector3(-133.1f, 1.5f, 41f) : new Vector3(-136f, 1.5f, 44f);
                    DoImpact(where);
                    EmitSplinters(where + Vector3.up * .2f, directions[i], bark[i], 7, i + 50);
                }
            }
            yield return null;
        }
        for (int i = 0; i < pivots.Length; i++) pivots[i].rotation = rotations[i];
        // If the hero is inside the final barrier, allow them to leave before making it solid.
        var controller = hero ? hero.GetComponent<CharacterController>() : null;
        var barrierBounds = new Bounds(obstacle.transform.position, barrier.size);
        while (controller && controller.enabled && barrierBounds.Intersects(controller.bounds)) yield return null;
        barrier.enabled = true;
    }

    bool TryHitHero(Vector3 root, Vector3 fallDirection, float previousAngle, float angle)
    {
        if (!hero || hero.IsDead) return false;
        var controller = hero.GetComponent<CharacterController>();
        if (!controller || !controller.enabled) return false;
        Vector3 center = controller.bounds.center;
        const float trunkReach = 12.5f;
        // Sample the swept arc between frames, so a low frame rate cannot skip the hit.
        for (int step = 0; step <= 5; step++)
        {
            float radians = Mathf.Lerp(previousAngle, angle, step / 5f) * Mathf.Deg2Rad;
            Vector3 axis = Vector3.up * Mathf.Cos(radians) + fallDirection * Mathf.Sin(radians);
            Vector3 closest = root + axis * Mathf.Clamp(Vector3.Dot(center - root, axis), 0f, trunkReach);
            float radius = .95f + controller.radius;
            if ((center - closest).sqrMagnitude > radius * radius) continue;
            Vector3 push = Vector3.ProjectOnPlane(center - closest, Vector3.up);
            if (push.sqrMagnitude < .04f)
            {
                push = Vector3.Cross(fallDirection, Vector3.up);
                if (Vector3.Dot(center - root, push) < 0f) push = -push;
            }
            // A direct hit from a massive trunk is severe. One event can hit the hero only once.
            var health = hero.GetComponent<JungleHealth>();
            if (health) health.DamageImpact(health.maximumHealth * .75f);
            if (!hero.IsDead) hero.ApplyFallingTreeImpact(push);
            return true;
        }
        return false;
    }

    static void EmitSplinters(Vector3 point, Vector3 direction, Material material, int count, int seed)
    {
        if (!material) return;
        var random = new System.Random(seed);
        for (int i = 0; i < count; i++)
        {
            var chip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chip.name = "Tree splinter";
            chip.transform.position = point + new Vector3((float)random.NextDouble() - .5f, .2f, (float)random.NextDouble() - .5f);
            chip.transform.rotation = Quaternion.Euler((float)random.NextDouble() * 180f, (float)random.NextDouble() * 180f, (float)random.NextDouble() * 180f);
            chip.transform.localScale = new Vector3(.05f + (float)random.NextDouble() * .06f, .18f + (float)random.NextDouble() * .18f, .05f + (float)random.NextDouble() * .06f);
            var col = chip.GetComponent<Collider>(); if (col) { col.enabled = false; Destroy(col); }
            chip.GetComponent<Renderer>().sharedMaterial = material;
            var body = chip.AddComponent<Rigidbody>();
            body.linearVelocity = direction * (1f + (float)random.NextDouble() * 2f) + Vector3.up * (1.8f + (float)random.NextDouble() * 2f) + Vector3.right * ((float)random.NextDouble() - .5f) * 2f;
            body.angularVelocity = new Vector3((float)random.NextDouble() * 8f, (float)random.NextDouble() * 8f, (float)random.NextDouble() * 8f);
            Destroy(chip, 1.5f);
        }
    }

    void DoImpact(Vector3 position)
    {
        sound.PlayOneShot(impact, .95f);
        var go = new GameObject("Tree impact dust"); go.transform.position = position;
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var main = ps.main; main.loop = false; main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.1f); main.startSpeed = new ParticleSystem.MinMaxCurve(.8f, 2.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(.45f, 1.1f); main.startColor = new Color(.48f, .39f, .28f, .5f);
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = -.06f; main.maxParticles = 90;
        var emission = ps.emission; emission.enabled = false;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Hemisphere; shape.radius = 1.8f;
        var color = ps.colorOverLifetime; color.enabled = true;
        var gradient = new Gradient(); gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(.35f, 0), new GradientAlphaKey(.45f, .2f), new GradientAlphaKey(0, 1) }); color.color = gradient;
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit"); if (!shader) shader = Shader.Find("Particles/Standard Unlit");
        if (shader)
        {
            var material = new Material(shader);
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float radius = new Vector2((x - 31.5f) / 31.5f, (y - 31.5f) / 31.5f).magnitude;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - radius), 1.5f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
            texture.Apply();
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            else material.mainTexture = texture;
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = 3000;
            ps.GetComponent<ParticleSystemRenderer>().material = material;
            Destroy(texture, 4f); Destroy(material, 4f);
        }
        ps.Emit(55); Destroy(go, 4f);
    }
    static AudioClip MakeSound(bool thud)
    {
        const int rate = 22050; float duration = thud ? 1.2f : 2.8f; var data = new float[(int)(rate * duration)];
        var random = new System.Random(thud ? 71 : 19); float low = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate; float noise = (float)random.NextDouble() * 2f - 1f;
            low += (noise - low) * (thud ? .035f : .16f);
            float env = thud ? Mathf.Exp(-t * 4f) : Mathf.Clamp01(t * 7f) * Mathf.Pow(1f - t / duration, .7f) * (.35f + .65f * Mathf.Abs(Mathf.Sin(t * 12f)));
            float rumble = Mathf.Sin(2f * Mathf.PI * (thud ? 48f : 63f) * t) * Mathf.Exp(-t * (thud ? 6f : 1.2f));
            data[i] = Mathf.Clamp((low * (thud ? 2.2f : 1.3f) + rumble * .35f) * env, -1f, 1f);
        }
        var clip = AudioClip.Create(thud ? "Tree impact" : "Tree cracking", data.Length, 1, rate, false); clip.SetData(data, 0); return clip;
    }
    void OnDestroy() { if (crack) Destroy(crack); if (impact) Destroy(impact); }
}
