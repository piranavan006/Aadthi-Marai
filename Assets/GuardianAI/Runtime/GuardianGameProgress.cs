using UnityEngine;
namespace AadthiMarai.GuardianAI
{
    public static class GuardianGameProgress
    {
        public static GuardianProgress Capture()
        {
            var result=new GuardianProgress();
            var mission=JsonUtility.FromJson<TempleGuardianProgress>(TempleGuardianMission.CaptureCheckpointProgress());
            if(mission!=null)
            {
                if(mission.Current>=TempleGuardianProgress.Objective.DiscoverShrine)result.stage=1;
                if(mission.BladeClaimed)result.stage=2;
                var hero=Object.FindAnyObjectByType<AadthiHeroMovement>();
                if(mission.BladeClaimed && hero && hero.transform.position.z>=186f)result.stage=3;
                if(mission.Current>=TempleGuardianProgress.Objective.DefeatGuardians)result.stage=4;
                if(mission.Current>=TempleGuardianProgress.Objective.FindTempleKey)result.stage=5;
                if(mission.Current>=TempleGuardianProgress.Objective.EnterTemple)result.stage=6;
            }
            if(AadthiClueChamberDoor.IsBroken)result.stage=Mathf.Max(result.stage,6);
            var mural=Object.FindAnyObjectByType<AadthiClueMuralPuzzle>();if(mural && mural.Solved)result.stage=7;
            var clue=Object.FindAnyObjectByType<AadthiMarkedClue>();
            if(clue){if(clue.SymbolCollected)result.stage=8;if(clue.SymbolPlaced)result.stage=9;if(clue.Recorded)result.stage=10;}
            result.location=result.stage>=6?"Clue chamber and temple interior":result.stage>=3?"Temple entrance":result.stage>=1?"Mountain shrine approach":"Jungle river approach";
            return result;
        }
    }
}
