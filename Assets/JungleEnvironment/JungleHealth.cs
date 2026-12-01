using System;
using UnityEngine;
using UnityEngine.Events;

[DefaultExecutionOrder(-400)]
public sealed class JungleHealth : MonoBehaviour
{
    [Min(1f)] public float maximumHealth = 200f;
    [Min(0f)] public float damageInvulnerability = .65f;
    public UnityEvent onDamaged = new UnityEvent();
    public UnityEvent onDefeated = new UnityEvent();
    public event Action<float, float> HealthChanged;
    public float CurrentHealth { get; private set; }
    public float LastDamage { get; private set; }
    public bool IsDefeated => CurrentHealth <= 0f;
    float nextDamageTime = float.NegativeInfinity;

    void Awake() { RestoreFullHealth(); }
    void OnValidate() { maximumHealth = Mathf.Max(1f, maximumHealth); damageInvulnerability = Mathf.Max(0f, damageInvulnerability); }
    public void RestoreFullHealth()
    {
        CurrentHealth = Mathf.Max(1f, maximumHealth);
        LastDamage = 0f;
        nextDamageTime = float.NegativeInfinity;
        HealthChanged?.Invoke(CurrentHealth, maximumHealth);
    }
    public void RestoreCheckpointHealth(float amount)
    {
        if(float.IsNaN(amount)||float.IsInfinity(amount))return;
        CurrentHealth=Mathf.Clamp(amount,1f,maximumHealth);LastDamage=0f;nextDamageTime=float.NegativeInfinity;
        HealthChanged?.Invoke(CurrentHealth,maximumHealth);
    }
    // Returns true only when health actually increases; never revives a defeated hero.
    public bool Heal(float amount)
    {
        if (IsDefeated || float.IsNaN(amount) || float.IsInfinity(amount) || amount <= 0f || CurrentHealth >= maximumHealth) return false;
        CurrentHealth = Mathf.Min(maximumHealth, CurrentHealth + amount);
        HealthChanged?.Invoke(CurrentHealth, maximumHealth);
        return true;
    }
    public void Damage(float amount)
    {
        ApplyDamage(amount, false);
    }
    // A physical landing must not be cancelled by a recent thorn or trap hit.
    public void DamageImpact(float amount) { ApplyDamage(amount, true); }
    void ApplyDamage(float amount, bool impact)
    {
        if (IsDefeated || float.IsNaN(amount) || float.IsInfinity(amount) || amount <= 0f || (!impact && Time.time < nextDamageTime)) return;
        float before = CurrentHealth;
        CurrentHealth = Mathf.Clamp(CurrentHealth - amount, 0f, maximumHealth);
        LastDamage = before - CurrentHealth;
        nextDamageTime = Time.time + damageInvulnerability;
        HealthChanged?.Invoke(CurrentHealth, maximumHealth);
        onDamaged.Invoke();
        if (IsDefeated) onDefeated.Invoke();
    }
}

