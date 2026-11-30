using System;

// Session-only story state. The encounter will own this state once its scene
// objects and combat integration have been connected; it does not alter saves.
[Serializable]
public sealed class TempleGuardianProgress
{
    public enum Objective
    {
        InvestigateEntrance, DiscoverShrine, SolveTrial, ClaimBlade,
        ReturnToTemple, DefeatGuardians, FindTempleKey, UnlockTempleDoor, EnterTemple, Complete
    }

    [field: UnityEngine.SerializeField] public Objective Current { get; private set; } = Objective.InvestigateEntrance;
    [field: UnityEngine.SerializeField] public bool BladeClaimed { get; private set; }
    [field: UnityEngine.SerializeField] public bool FirstGuardianDefeated { get; private set; }
    [field: UnityEngine.SerializeField] public bool SecondGuardianDefeated { get; private set; }
    public event Action<Objective> ObjectiveChanged;

    public bool DiscoverEntrance() => Advance(Objective.InvestigateEntrance, Objective.DiscoverShrine);
    public bool DiscoverShrine() => Advance(Objective.DiscoverShrine, Objective.SolveTrial);
    public bool CompleteTrial() => Advance(Objective.SolveTrial, Objective.ClaimBlade);
    public bool ClaimBlade()
    {
        if (Current != Objective.ClaimBlade || BladeClaimed) return false;
        BladeClaimed = true;
        return Advance(Objective.ClaimBlade, Objective.ReturnToTemple);
    }
    public bool BeginBattle() => BladeClaimed && Advance(Objective.ReturnToTemple, Objective.DefeatGuardians);
    public bool DefeatGuardian(int index)
    {
        if (Current != Objective.DefeatGuardians || !BladeClaimed || (index != 0 && index != 1)) return false;
        if (index == 0) { if (FirstGuardianDefeated) return false; FirstGuardianDefeated = true; }
        else { if (SecondGuardianDefeated) return false; SecondGuardianDefeated = true; }
        if (FirstGuardianDefeated && SecondGuardianDefeated) Advance(Objective.DefeatGuardians, Objective.FindTempleKey);
        return true;
    }
    public bool CollectTempleKey() => Advance(Objective.FindTempleKey, Objective.UnlockTempleDoor);
    public bool UnlockTempleDoor() => Advance(Objective.UnlockTempleDoor, Objective.EnterTemple);
    public bool EnterTemple() => Advance(Objective.EnterTemple, Objective.Complete);
    public void ResetBattleAfterDeath()
    {
        if (Current != Objective.DefeatGuardians) return;
        FirstGuardianDefeated = false;
        SecondGuardianDefeated = false;
    }
    bool Advance(Objective expected, Objective next)
    {
        if (Current != expected) return false;
        Current = next;
        ObjectiveChanged?.Invoke(Current);
        return true;
    }
}
