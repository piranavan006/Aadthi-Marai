using UnityEngine;

// Movement resolves the CharacterController contact first, then we measure
// the completed arc. Continuous downhill walking resets the peak each frame.
[DefaultExecutionOrder(250)]
[DisallowMultipleComponent]
[RequireComponent(typeof(AadthiHeroMovement), typeof(JungleHealth), typeof(CharacterController))]
public sealed class AadthiFallDamage : MonoBehaviour
{
    [Min(0f)] public float safeDropHeight = 3f;
    [Min(0f)] public float damagePerMetre = 10f;
    public float LastDropHeight { get; private set; }
    public float LastImpactDamage { get; private set; }
    public int DamagingLandings { get; private set; }
    AadthiHeroMovement movement;
    JungleHealth health;
    CharacterController motor;
    float peakHeight, previousHeight;
    bool airborne;

    void Awake()
    {
        movement = GetComponent<AadthiHeroMovement>();
        health = GetComponent<JungleHealth>();
        motor = GetComponent<CharacterController>();
    }
    void OnEnable() { ResetTracking(); }

    // Call after an intentional teleport, rather than treating it as a fall.
    public void ResetTracking()
    {
        peakHeight = previousHeight = transform.position.y;
        airborne = false;
        LastDropHeight = LastImpactDamage = 0f;
    }

    void LateUpdate()
    {
        if (!motor.enabled || movement.IsDead || health.IsDefeated)
        {
            ResetTracking();
            return;
        }
        float height = transform.position.y;
        if (!movement.HasGroundSupport)
        {
            if (!airborne) peakHeight = Mathf.Max(previousHeight, height);
            else peakHeight = Mathf.Max(peakHeight, height);
            airborne = true;
        }
        else
        {
            if (airborne)
            {
                LastDropHeight = Mathf.Max(0f, peakHeight - height);
                LastImpactDamage = Mathf.Max(0f, LastDropHeight - safeDropHeight) * damagePerMetre;
                // Clear before invoking health events; death may disable the motor.
                airborne = false;
                if (LastImpactDamage > 0f)
                {
                    DamagingLandings++;
                    health.DamageImpact(LastImpactDamage);
                }
            }
            peakHeight = height;
        }
        previousHeight = height;
    }
}
