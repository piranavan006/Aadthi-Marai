using UnityEngine;

[DefaultExecutionOrder(250)]
[RequireComponent(typeof(CharacterController))]
public sealed class AadthiTreeRecovery : MonoBehaviour
{
    readonly Collider[] nearby = new Collider[64];
    CharacterController motor;
    Vector3 lastClear;
    bool haveClear;
    public int RecoveryCount { get; private set; }
    public float LastRecoveryDistance { get; private set; }

    void Awake() { motor = GetComponent<CharacterController>(); }
    bool WoodOverlap(Vector3 position, out Vector3 correction)
    {
        Vector3 scale = transform.lossyScale;
        float radius = motor.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float half = Mathf.Max(radius, motor.height * Mathf.Abs(scale.y) * .5f);
        Vector3 center = position + transform.rotation * Vector3.Scale(motor.center, scale);
        int count = Physics.OverlapCapsuleNonAlloc(center + Vector3.up * (half - radius), center - Vector3.up * (half - radius), radius, nearby, ~0, QueryTriggerInteraction.Ignore);
        correction = Vector3.zero;
        float deepest = .018f;
        for (int i = 0; i < count; i++)
        {
            var solid = nearby[i];
            if (!solid || !solid.GetComponent<AadthiTreeSolid>()) continue;
            if (Physics.ComputePenetration(motor, position, transform.rotation, solid, solid.transform.position, solid.transform.rotation, out var direction, out float depth) && depth > deepest)
            {
                // Horizontal escape avoids launching the character onto the tree.
                if (Mathf.Abs(direction.y) > .7f) continue;
                direction.y = 0;
                if (direction.sqrMagnitude < .01f) continue;
                correction = direction.normalized * (depth + .12f);
                deepest = depth;
            }
        }
        return correction.sqrMagnitude > 0;
    }
    void LateUpdate()
    {
        if (!motor || !motor.enabled || !motor.detectCollisions) return;
        var before = transform.position;
        if (!WoodOverlap(before, out var correction))
        {
            lastClear = before; haveClear = true; return;
        }
        Vector3 destination = before + correction;
        if (haveClear && (lastClear - before).sqrMagnitude < 16 && !WoodOverlap(lastClear, out _)) destination = lastClear;
        else for (int i = 0; i < 8 && WoodOverlap(destination, out correction); i++) destination += correction;
        if (WoodOverlap(destination, out _)) return;
        // A Move from inside a one-sided bark shell can never cross that shell.
        // Re-register once at the resolved point instead of fighting it forever.
        motor.enabled = false;
        transform.position = destination;
        motor.enabled = true;
        Physics.SyncTransforms();
        LastRecoveryDistance = Vector3.Distance(before, destination);
        RecoveryCount++;
        lastClear = destination; haveClear = true;
    }
}
