using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public sealed class AadthiMarkedClue : MonoBehaviour
{
    public AadthiHeroMovement movement;
    public AadthiMapController map;
    public TempleTreasureHunt sourceQuest;
    public TreasureHuntPoint point;
    public TMP_Text prompt, noteBody;
    public GameObject promptPanel, notePanel;
    public bool Recorded { get; private set; }
    public int ReadCount { get; private set; }
    public bool RevealStarted { get; private set; }
    public bool RevealFinished { get; private set; }

    const float RiseDistance = 6f;
    const float RiseDuration = 5.5f;
    bool showing;
    Vector3 restingPosition;
    float revealTime;
    GameObject revealEffects;
    Light revealLight;
    LineRenderer[] rays;
    Material rayMaterial;

    void Start()
    {
        if (!point) { RevealFinished = true; return; }
        restingPosition = point.transform.position;
        point.enabled = false;
        point.transform.position = restingPosition - Vector3.up * RiseDistance;
    }

    public bool CanRead()
    {
        if (!RevealFinished || !movement || !point || movement.UiInputBlocked || map && map.IsOpen) return false;
        Vector3 eye = movement.transform.position + Vector3.up * 1.7f, delta = point.FocusPosition - eye;
        if (Vector3.Distance(movement.transform.position, point.transform.position) > 3.8f) return false;
        foreach (var hit in Physics.RaycastAll(eye, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(movement.transform)) continue;
            if (!hit.transform.IsChildOf(point.transform)) return false;
        }
        return true;
    }

    public bool Read()
    {
        if (!CanRead()) return false;
        Recorded = true; ReadCount++; point.used = true;
        if (sourceQuest) { sourceQuest.inscriptionRead = true; sourceQuest.interactionCount++; }
        if (noteBody) noteBody.text = point.message;
        showing = true;
        return true;
    }

    void Update()
    {
        UpdateReveal();
        bool reachable = CanRead();
        if (promptPanel) promptPanel.SetActive(reachable && !(map && map.IsOpen));
        if (prompt) prompt.text = Recorded ? "[G] READ CLUE AGAIN   •   [J] FIELD NOTE" : "[G] READ THE SUN-MARKED CLUE";
        var k = Keyboard.current;
        if (k != null && !(map && map.IsOpen))
        {
            if (k.gKey.wasPressedThisFrame) Read();
            if (k.jKey.wasPressedThisFrame && Recorded) showing = !showing;
        }
        if (notePanel) notePanel.SetActive(showing && !(map && map.IsOpen));
    }

    void UpdateReveal()
    {
        if (RevealFinished || !point || !movement) return;
        if (!RevealStarted)
        {
            Vector3 delta = movement.transform.position - restingPosition;
            delta.y = 0f;
            // The door must be broken and the player must actually enter the hall.
            if (!AadthiClueChamberDoor.IsBroken || delta.sqrMagnitude > 64f || movement.transform.position.x < restingPosition.x - 2.5f || Mathf.Abs(movement.transform.position.y - restingPosition.y) > 5f) return;
            RevealStarted = true;
            CreateSunEffect();
            CreateRisingDust();
        }
        revealTime += Time.deltaTime;
        float t = Mathf.Clamp01(revealTime / RiseDuration);
        float ease = t * t * (3f - 2f * t);
        point.transform.position = restingPosition - Vector3.up * (RiseDistance * (1f - ease));
        if (revealEffects)
        {
            revealEffects.transform.position = point.FocusPosition;
            var camera = Camera.main;
            if (camera)
            {
                Vector3 towardCamera = camera.transform.position - revealEffects.transform.position;
                if (towardCamera.sqrMagnitude > .01f) revealEffects.transform.rotation = Quaternion.LookRotation(towardCamera, Vector3.up);
            }
            float envelope = Mathf.Sin(t * Mathf.PI);
            if (revealLight) revealLight.intensity = 0.5f + 4f * envelope;
            if (rays != null)
            {
                for (int i = 0; i < rays.Length; i++)
                {
                    float angle = i * Mathf.PI * 2f / rays.Length + Time.time * .08f;
                    Vector3 d = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                    rays[i].SetPosition(0, d * .35f);
                    rays[i].SetPosition(1, d * (1.1f + envelope * (1.3f + .3f * (i % 3))));
                    Color c = new Color(1f, .66f, .18f, envelope * .7f);
                    rays[i].startColor = c; c.a = 0f; rays[i].endColor = c;
                }
            }
        }
        if (t >= 1f)
        {
            point.transform.position = restingPosition;
            RevealFinished = true;
            point.enabled = true;
            if (revealEffects) Destroy(revealEffects);
            if (rayMaterial) Destroy(rayMaterial);
        }
    }

    void CreateSunEffect()
    {
        revealEffects = new GameObject("Sun clue reveal glow");
        revealEffects.transform.position = point.FocusPosition;
        revealLight = revealEffects.AddComponent<Light>();
        revealLight.type = LightType.Point;
        revealLight.color = new Color(1f, .64f, .23f);
        revealLight.range = 10f;
        revealLight.intensity = 0f;
        revealLight.shadows = LightShadows.None;
        Shader shader = Shader.Find("Sprites/Default");
        if (!shader) return;
        rayMaterial = new Material(shader);
        rays = new LineRenderer[16];
        for (int i = 0; i < rays.Length; i++)
        {
            var beam = new GameObject("Sun ray " + (i + 1));
            beam.transform.SetParent(revealEffects.transform, false);
            var line = beam.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = 2;
            line.startWidth = .10f; line.endWidth = .015f;
            line.material = rayMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            rays[i] = line;
        }
    }

    void CreateRisingDust()
    {
        var dust = new GameObject("Dust from rising clue");
        dust.SetActive(false);
        dust.transform.position = restingPosition + Vector3.up * .15f;
        var particles = dust.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 3f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.8f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.2f, .8f);
        main.startSize = new ParticleSystem.MinMaxCurve(.15f, .38f);
        main.startColor = new Color(.48f, .37f, .25f, .3f);
        main.gravityModifier = -.08f;
        main.maxParticles = 64;
        var emission = particles.emission;
        emission.rateOverTime = 18f;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 55f;
        shape.radius = .8f;
        dust.SetActive(true);
        particles.Play();
        Destroy(dust, 5f);
    }

    public void CloseNote() { showing = false; }
}


