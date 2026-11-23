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
        var ends = new Quaternion[2];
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
            original.enabled = false;
            foreach (var col in tree.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            pivots[i] = pivot;
            ends[i] = Quaternion.FromToRotation(Vector3.up, i == 0 ? Vector3.forward : Vector3.back);
        }
        var obstacle = new GameObject("Fallen trees - climbable path barrier");
        obstacle.layer = trees[0].gameObject.layer; obstacle.transform.SetParent(transform, false);
        obstacle.transform.position = new Vector3(-133.4f, 1.8f, 42.5f);
        obstacle.AddComponent<BoxCollider>().size = new Vector3(2.8f, 1.3f, 17.5f);
        sound = new GameObject("Tree fall audio").AddComponent<AudioSource>(); sound.transform.SetParent(transform, false); sound.spatialBlend = 1f; sound.minDistance = 12f; sound.maxDistance = 65f;
        sound.transform.position = new Vector3(-133.4f, 2f, 42.5f);
        crack = MakeSound(false); impact = MakeSound(true);
        sound.PlayOneShot(crack, .8f);
        float time = 0f; bool firstImpact = false, secondImpact = false;
        while (time < 3.25f)
        {
            time += Time.deltaTime;
            for (int i = 0; i < 2; i++)
            {
                float t = Mathf.Clamp01((time - i * .48f) / 2.7f);
                pivots[i].rotation = Quaternion.Slerp(Quaternion.identity, ends[i], t * t * (3f - 2f * t));
            }
            if (!firstImpact && time >= 2.7f) { firstImpact = true; DoImpact(new Vector3(-133.1f, 1.5f, 41f)); }
            if (!secondImpact && time >= 3.18f) { secondImpact = true; DoImpact(new Vector3(-136f, 1.5f, 44f)); }
            yield return null;
        }
        for (int i = 0; i < 2; i++) pivots[i].rotation = ends[i];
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
