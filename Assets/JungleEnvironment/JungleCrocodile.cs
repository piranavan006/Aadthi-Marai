using UnityEngine;

public sealed class JungleCrocodile : MonoBehaviour
{
    public bool bridgeLurker;
    public float swimSpeed = .55f;
    public float patrolRadius = 3f;
    public float damage = 20f;
    public float detectionDistance = 9f;
    public Transform targetPlayer;
    public int BiteCount { get; private set; }

    const float WaterRise = .24f;
    const float BiteRange = 3f;
    const float BiteDuration = 1.05f;
    const float BiteImpactTime = .48f;
    static readonly int BiteOpenId = Shader.PropertyToID("_CrocBiteOpen");
    Vector3 home, visualRest;
    Transform visual;
    Renderer body;
    Transform bodyTransform;
    CapsuleCollider solidBody;
    float snoutZ = 1.2f;
    MaterialPropertyBlock properties;
    float phase, nextBite, nextSearch, biteStarted;
    bool biting, impactProcessed;

    void Start()
    {
        // Keep the crocodile floating at the raised water surface.
        transform.position += Vector3.up * WaterRise;
        home = transform.position;
        phase = Mathf.Abs(home.z) * .71f;
        visual = transform.Find("Crocodile visual");
        if (!visual) return;
        visualRest = visual.localPosition;
        bodyTransform = visual.Find("Body");
        if (bodyTransform) body = bodyTransform.GetComponent<Renderer>();
        var mesh = bodyTransform ? bodyTransform.GetComponent<MeshFilter>() : null;
        if (mesh && mesh.sharedMesh) snoutZ = mesh.sharedMesh.bounds.max.z;
        if (body) properties = new MaterialPropertyBlock();
        // The original long capsule is a trigger, so it cannot stop the hero
        // walking through the crocodile. Add a low solid body under the bridge.
        CapsuleCollider trigger = null;
        foreach (var capsule in GetComponents<CapsuleCollider>())
            if (capsule.isTrigger) { trigger = capsule; break; }
        if (trigger)
        {
            solidBody = gameObject.AddComponent<CapsuleCollider>();
            solidBody.direction = 2;
            solidBody.radius = Mathf.Min(.60f, trigger.height * .15f);
            solidBody.height = Mathf.Max(solidBody.radius * 2, trigger.height);
            solidBody.center = new Vector3(0, .13f, 0);
        }
    }

    // A crocodile in the river cannot bite through a bridge or reach a player above it.
    public bool CanReach(JungleHealth health)
    {
        if (health == null) return false;
        var controller = health.GetComponentInChildren<CharacterController>();
        float feet = controller != null && controller.enabled ? controller.bounds.min.y : health.transform.position.y;
        if (Mathf.Abs(feet - transform.position.y) > .85f) return false;
        Vector3 start = transform.position + Vector3.up * .45f;
        Vector3 end = new Vector3(health.transform.position.x, feet + .45f, health.transform.position.z);
        Vector3 path = end - start;
        if (path.sqrMagnitude < .0001f) return true;
        foreach (var hit in Physics.RaycastAll(start, path.normalized, path.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            var obstacle = hit.collider.transform;
            if (obstacle == transform || obstacle.IsChildOf(transform) ||
                obstacle == health.transform || obstacle.IsChildOf(health.transform)) continue;
            return false;
        }
        return true;
    }

    void Update()
    {
        float t = Time.time;
        if (targetPlayer == null && t > nextSearch)
        {
            nextSearch = t + 1f;
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) targetPlayer = player.transform;
        }
        float z = bridgeLurker ? home.z : home.z + Mathf.Sin(t * swimSpeed * .22f + phase) * patrolRadius;
        float x = bridgeLurker ? home.x : 5f + Mathf.Sin(z * .065f) * 2.5f + Mathf.Sin(phase) * .6f;
        var desired = new Vector3(x, home.y + Mathf.Sin(t * 1.6f + phase) * .025f, z);
        Vector3 direction = desired - transform.position;
        JungleHealth health = targetPlayer ? targetPlayer.GetComponentInParent<JungleHealth>() : null;
        if (targetPlayer)
        {
            Vector3 offset = targetPlayer.position - transform.position;
            float distance = offset.magnitude;
            if (distance < detectionDistance)
            {
                direction = new Vector3(offset.x, 0, offset.z);
                if (!biting && t >= nextBite && distance < BiteRange && health && !health.IsDefeated && CanReach(health))
                {
                    biting = true;
                    impactProcessed = false;
                    biteStarted = t;
                    nextBite = t + 2.2f;
                }
            }
        }
        if (bridgeLurker && !targetPlayer) direction = new Vector3(Mathf.Sin(t * .32f) * .2f, 0, 1);
        if (direction.sqrMagnitude > .005f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z)), Time.deltaTime * (biting ? 400f : 28f));
        transform.position = Vector3.MoveTowards(transform.position, desired, Time.deltaTime * swimSpeed);
        var playerController = health ? health.GetComponentInChildren<CharacterController>() : null;
        ResolveBodyOverlap(playerController);

        float elapsed = biting ? t - biteStarted : 0f;
        if (biting && elapsed >= BiteDuration) { biting = false; elapsed = 0f; }
        float mouth = biting ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.04f, .27f, elapsed)) *
            (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.34f, .55f, elapsed))) : 0f;
        float lunge = biting ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.12f, .46f, elapsed)) *
            (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f, 1f, elapsed))) : 0f;
        if (visual)
        {
            visual.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.1f + phase) * .8f - 8f * lunge,
                Mathf.Sin(t * 1.9f + phase) * 1.1f, Mathf.Sin(t * 2.5f + phase) * 1.3f);
            visual.localPosition = visualRest + Vector3.up * (.16f * lunge);
            float forwardLunge = Mathf.Min(.55f * lunge, SafeLungeDistance(playerController));
            visual.localPosition += Vector3.forward * forwardLunge;
        }
        if (biting && !impactProcessed && elapsed >= BiteImpactTime)
        {
            impactProcessed = true;
            // Only a visible snout-to-capsule contact can damage the hero.
            if (health && !health.IsDefeated && playerController && playerController.enabled &&
                CanReach(health) && SnoutDistance(playerController) <= .30f)
            {
                health.Damage(damage);
                BiteCount++;
            }
        }
        if (body && properties != null)
        {
            body.GetPropertyBlock(properties);
            properties.SetFloat(BiteOpenId, mouth);
            body.SetPropertyBlock(properties);
        }
    }

    Vector3 SnoutPosition()
    {
        return bodyTransform ? bodyTransform.TransformPoint(new Vector3(0, .15f, snoutZ)) : transform.position;
    }

    float SnoutDistance(CharacterController player)
    {
        Vector3 snout = SnoutPosition();
        return Vector3.Distance(snout, player.ClosestPoint(snout));
    }

    float SafeLungeDistance(CharacterController player)
    {
        if (!bodyTransform || !player || !player.enabled) return .55f;
        Vector3 snout = SnoutPosition();
        Vector3 center = player.transform.TransformPoint(player.center);
        Vector3 offset = Vector3.ProjectOnPlane(center - snout, Vector3.up);
        float radius = player.radius * Mathf.Max(Mathf.Abs(player.transform.lossyScale.x), Mathf.Abs(player.transform.lossyScale.z));
        float along = Vector3.Dot(offset, transform.forward);
        float sideways = Mathf.Abs(Vector3.Dot(offset, transform.right));
        if (along <= 0 || sideways > radius + .28f) return .55f;
        return Mathf.Max(0, along - radius - .04f);
    }

    void ResolveBodyOverlap(CharacterController player)
    {
        if (!solidBody || !player || !player.enabled) return;
        if (Physics.ComputePenetration(solidBody, transform.position, transform.rotation,
            player, player.transform.position, player.transform.rotation, out var direction, out var depth))
        {
            Vector3 away = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (away.sqrMagnitude < .0001f) away = Vector3.ProjectOnPlane(transform.position - player.transform.position, Vector3.up);
            if (away.sqrMagnitude < .0001f) away = -transform.forward;
            transform.position += away.normalized * (depth + .02f);
        }
    }
}
