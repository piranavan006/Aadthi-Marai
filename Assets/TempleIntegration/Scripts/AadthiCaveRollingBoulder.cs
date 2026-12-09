using UnityEngine;

// One telegraphed boulder encounter. The main tunnel is unsafe; its side recesses
// are deliberately beyond the boulder's swept radius.
public sealed class AadthiCaveRollingBoulder : MonoBehaviour
{
    const int FromForest = 200, FromOpposite = 138;
    const float WarningSeconds = 6f, StartingSpeed = 5f, Radius = 3.2f, PlayerRadius = .28f;
    Vector3[] route;
    float[] distances;
    Material rock;
    AadthiHeroMovement hero;
    JungleHealth health;
    GameObject stone;
    Transform rollingVisual;
    Mesh stoneMesh;
    AudioSource audioSource, rollingSource;
    AudioClip rumble;
    AudioClip rollingImpact, rollingStone;
    float nextRollingImpact, nextRollingStone;
    float remainingWarning, travelled, distanceFrom, distanceTo, rollSpeed;
    bool started, finished;

    public void Setup(Vector3[] path, Material material)
    {
        if (path == null || path.Length <= FromForest) { enabled = false; return; }
        route = (Vector3[])path.Clone(); rock = material;
        distances = new float[route.Length];
        for (int i = 1; i < route.Length; i++)
            distances[i] = distances[i - 1] + Vector3.Distance(route[i - 1], route[i]);
    }

    void Start()
    {
        hero = FindFirstObjectByType<AadthiHeroMovement>();
        health = hero ? hero.GetComponent<JungleHealth>() : null;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f; audioSource.minDistance = 15f; audioSource.maxDistance = 80f;
        audioSource.volume = .85f; audioSource.loop = true;
        EnsureRollingAudio();
        const int sampleRate = 22050, count = sampleRate * 2;
        var samples = new float[count]; var rng = new System.Random(9271); float smooth = 0f;
        for (int i = 0; i < count; i++) {
            smooth = smooth * .96f + ((float)rng.NextDouble() * 2f - 1f) * .04f;
            float fade = Mathf.Min(1f, Mathf.Min(i, count - 1 - i) / 1024f);
            samples[i] = Mathf.Clamp(smooth * 2.4f, -1f, 1f) * fade;
        }
        rumble = AudioClip.Create("Cave boulder rumble", count, 1, sampleRate, false);
        rumble.SetData(samples, 0); audioSource.clip = rumble;
        rollingImpact=Resources.Load<AudioClip>("RealisticSfx/StoneImpact");
    }

    void EnsureRollingAudio()
    {
        if(!rollingSource)
        {
            var existing=transform.Find("Cave boulder rolling audio");
            var sound=existing ? existing.gameObject : new GameObject("Cave boulder rolling audio");
            if(!existing)sound.transform.SetParent(transform,false);
            rollingSource=sound.GetComponent<AudioSource>();
            if(!rollingSource)rollingSource=sound.AddComponent<AudioSource>();
            rollingSource.playOnAwake=false;rollingSource.spatialBlend=1f;
            rollingSource.minDistance=15f;rollingSource.maxDistance=80f;rollingSource.volume=.9f;
        }
        if(!rollingStone)rollingStone=Resources.Load<AudioClip>("RealisticSfx/StoneMove");
    }

    void Update()
    {
        EnsureRollingAudio();
        if (finished || route == null || !hero || !health || hero.IsDead || health.IsDefeated) return;
        if (hero.UiInputBlocked) { if (audioSource && audioSource.isPlaying) audioSource.Pause(); if(rollingSource && rollingSource.isPlaying)rollingSource.Pause(); return; }
        if (started && audioSource && !audioSource.isPlaying) audioSource.UnPause();
        if (started && rollingSource && !rollingSource.isPlaying) rollingSource.UnPause();
        if (!started) {
            Vector3 p = hero.transform.position;
            // Each direction gets a warning while already close to a refuge.
            if (NearStation(p, FromForest)) Begin(true);
            else if (NearStation(p, FromOpposite)) Begin(false);
            return;
        }
        if (remainingWarning > 0f) {
            remainingWarning -= Time.deltaTime;
            if (remainingWarning > 0f) return;
        }
        // The warning is audible, but the stone only appears when it starts moving.
        if (!stone) CreateStone();
        if(rollingStone && rollingSource && Time.time>=nextRollingStone)
        {
            rollingSource.pitch=Random.Range(.78f,.94f);
            rollingSource.PlayOneShot(rollingStone,.85f);
            nextRollingStone=Time.time+Random.Range(.58f,.83f);
        }
        if(rollingImpact && Time.time>=nextRollingImpact)
        {
            audioSource.PlayOneShot(rollingImpact,.6f);
            nextRollingImpact=Time.time+Random.Range(.65f,1.1f);
        }
        float previous = travelled;
        // Gain momentum on the descent, then lose it on the opposite incline.
        float direction = Mathf.Sign(distanceTo - travelled);
        Vector3 here = PositionAt(travelled);
        Vector3 ahead = PositionAt(Mathf.Clamp(travelled + direction * .5f, 0f, distances[distances.Length - 1]));
        float slope = (ahead.y - here.y) / Mathf.Max(.001f, Vector3.Distance(here, ahead));
        rollSpeed = Mathf.Clamp(rollSpeed + (-9.81f * slope - .25f) * Time.deltaTime, 3f, 14f);
        travelled = Mathf.MoveTowards(travelled, distanceTo, rollSpeed * Time.deltaTime);
        Vector3 a = PositionAt(previous), b = PositionAt(travelled);
        transform.position = b + Vector3.up * 2.22f;
        Vector3 motion = b - a; motion.y = 0;
        if (motion.sqrMagnitude > .000001f)
            rollingVisual.Rotate(Vector3.Cross(Vector3.up, motion.normalized), motion.magnitude / 3.05f * Mathf.Rad2Deg, Space.World);
        // A swept check avoids tunnelling at low frame rates, and does not use an
        // oversized collider that would hit someone sheltering in the alcove.
        Vector3 person = hero.transform.position;
        Vector3 flatA = new Vector3(a.x, 0, a.z), flatB = new Vector3(b.x, 0, b.z);
        Vector3 flatP = new Vector3(person.x, 0, person.z), ab = flatB - flatA;
        float t = ab.sqrMagnitude > .000001f ? Mathf.Clamp01(Vector3.Dot(flatP - flatA, ab) / ab.sqrMagnitude) : 0f;
        float floor = Mathf.Lerp(a.y, b.y, t);
        if (Mathf.Abs(person.y - floor) < 2.5f && Vector3.Distance(flatP, flatA + ab * t) < Radius + PlayerRadius)
            health.DamageImpact(health.maximumHealth + 1f);
        if (Mathf.Approximately(travelled, distanceTo) || health.IsDefeated) Finish();
    }

    bool NearStation(Vector3 p, int index)
    {
        Vector3 d = p - route[index];
        return Mathf.Abs(d.y) < 3f && d.x * d.x + d.z * d.z < 3.7f * 3.7f;
    }

    void Begin(bool forestDirection)
    {
        started = true; remainingWarning = WarningSeconds;
        distanceFrom = distances[forestDirection ? 0 : route.Length - 1];
        distanceTo = distances[forestDirection ? route.Length - 1 : 0];
        travelled = distanceFrom;
        rollSpeed = StartingSpeed;
        transform.position = PositionAt(travelled) + Vector3.up * 2.22f;
        audioSource.Play();
    }

    void CreateStone()
    {
        stone = new GameObject("Rolling cave boulder"); stone.transform.SetParent(transform, false);
        // The controller cannot pass through the stone; a slightly larger sweep
        // handles lethal contact and still leaves the side alcoves safe.
        var solid = stone.AddComponent<SphereCollider>(); solid.radius = 3.05f;
        var body = stone.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
        // Rotating the inner sphere inside a fixed scale maintains an oval profile:
        // it fills the passage without protruding through the cave ceiling.
        var oval = new GameObject("Boulder profile"); oval.transform.SetParent(stone.transform, false);
        oval.transform.localScale = new Vector3(6.2f, 4.2f, 6.2f);
        var visual = GameObject.CreatePrimitive(PrimitiveType.Sphere); visual.name = "Rolling rock";
        visual.transform.SetParent(oval.transform, false); rollingVisual = visual.transform;
        stoneMesh=Instantiate(visual.GetComponent<MeshFilter>().sharedMesh);
        var vertices=stoneMesh.vertices;
        for(int i=0;i<vertices.Length;i++) {
            var v=vertices[i];float n=Mathf.PerlinNoise(v.x*5.3f+8f,v.y*4.7f+v.z*3.1f+3f);
            vertices[i]=v*(.90f+.13f*n);
        }
        stoneMesh.vertices=vertices;stoneMesh.RecalculateNormals();stoneMesh.RecalculateBounds();
        visual.GetComponent<MeshFilter>().sharedMesh=stoneMesh;
        visual.GetComponent<Renderer>().sharedMaterial = rock;
        Destroy(visual.GetComponent<Collider>());
    }

    Vector3 PositionAt(float distance)
    {
        int lo = 0, hi = distances.Length - 1;
        while (hi - lo > 1) { int m = (lo + hi) / 2; if (distances[m] < distance) lo = m; else hi = m; }
        return Vector3.Lerp(route[lo], route[hi], Mathf.InverseLerp(distances[lo], distances[hi], distance));
    }

    void Finish()
    {
        finished = true; if (stone) Destroy(stone); if (audioSource) audioSource.Stop(); if(rollingSource)rollingSource.Stop();
    }

    void OnGUI()
    {
        if (!started || finished || !hero || hero.IsDead || (health && health.IsDefeated)) return;
        var rect = new Rect(Screen.width * .5f - 245f, 50f, 490f, 48f);
        AadthiTamilGUI.Box(rect, "பாறை உருள்கிறது! பக்க ஒதுக்கிடத்தில் ஒளியுங்கள்");
    }

    void OnDestroy() { if (rumble) Destroy(rumble); if(stoneMesh)Destroy(stoneMesh); }
}
