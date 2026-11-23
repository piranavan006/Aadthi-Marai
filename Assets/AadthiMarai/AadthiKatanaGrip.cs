using UnityEngine;

// A hand-relative grip frame and finger pose. No bone translations or scaling.
public class AadthiKatanaGrip : MonoBehaviour
{
    Transform hand;
    Transform[] fingers;
    Quaternion[] neutral,openPose;
    Vector3 palmLocal, axisLocal, faceLocal, alongLocal;
    public float AxisAlongHand => Vector3.Dot(alongLocal,axisLocal);
    public Vector3 Axis => hand ? hand.TransformDirection(axisLocal).normalized : transform.up;
    public Vector3 Center => hand ? hand.TransformPoint(palmLocal) : transform.position;
    public Quaternion SwordRotation => hand ? Quaternion.LookRotation(hand.TransformDirection(faceLocal),hand.TransformDirection(axisLocal)) : transform.rotation;
    public float Weight { get; private set; }
    public Quaternion NaturalWristLocal { get; private set; }
    public bool Bind(Animator animator)
    {
        if (hand) return true;
        if(!animator || !animator.isHuman)return false;
        hand=animator.GetBoneTransform(HumanBodyBones.RightHand);
        if(hand)NaturalWristLocal=hand.localRotation;
        var index=animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
        var middle=animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
        var little=animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
        if(!hand || !index || !middle || !little)return false;
        Vector3 along=(middle.position-hand.position).normalized;
        Vector3 across=(index.position-little.position).normalized;
        Vector3 palm=Vector3.Cross(along,across).normalized;
        // The handle runs diagonally from the palm heel to the index knuckle.
        across=(across+along*.10f).normalized;
        alongLocal=hand.InverseTransformDirection(along);
        axisLocal=hand.InverseTransformDirection(across);
        faceLocal=hand.InverseTransformDirection(palm);
        palmLocal=hand.InverseTransformPoint(Vector3.Lerp(hand.position,middle.position,.82f)+palm*.018f);
        var ids=new[]{HumanBodyBones.RightIndexProximal,HumanBodyBones.RightIndexIntermediate,HumanBodyBones.RightIndexDistal,
            HumanBodyBones.RightMiddleProximal,HumanBodyBones.RightMiddleIntermediate,HumanBodyBones.RightMiddleDistal,
            HumanBodyBones.RightRingProximal,HumanBodyBones.RightRingIntermediate,HumanBodyBones.RightRingDistal,
            HumanBodyBones.RightLittleProximal,HumanBodyBones.RightLittleIntermediate,HumanBodyBones.RightLittleDistal,
            HumanBodyBones.RightThumbProximal,HumanBodyBones.RightThumbIntermediate,HumanBodyBones.RightThumbDistal};
        fingers=new Transform[ids.Length];neutral=new Quaternion[ids.Length];
        for(int i=0;i<ids.Length;i++){fingers[i]=animator.GetBoneTransform(ids[i]);if(fingers[i])neutral[i]=fingers[i].localRotation;}
        openPose=new Quaternion[ids.Length];
        for(int i=0;i<12;i++)if(fingers[i])
        {
            Transform next=i%3<2?fingers[i+1]:(fingers[i].childCount>0?fingers[i].GetChild(0):null);
            Vector3 direction=hand.TransformDirection(alongLocal+axisLocal*(.12f-i/3*.07f)).normalized;
            if(next)fingers[i].rotation=Quaternion.FromToRotation(next.position-fingers[i].position,direction)*fingers[i].rotation;
            openPose[i]=fingers[i].localRotation;
        }
        for(int i=0;i<12;i++)if(fingers[i])fingers[i].localRotation=neutral[i];
        return true;
    }
    public Quaternion WristForSword(Quaternion sword)
    {
        return sword*Quaternion.Inverse(Quaternion.LookRotation(faceLocal,axisLocal));
    }
    public Vector3 WristOffset(Quaternion desiredWrist)
    {
        return desiredWrist*Quaternion.Inverse(hand.rotation)*(Center-hand.position);
    }
    public void Open(float weight)
    {
        if(fingers==null||weight<=0)return;
        for(int i=0;i<12;i++)if(fingers[i])fingers[i].localRotation=Quaternion.Slerp(fingers[i].localRotation,openPose[i],weight);
    }
    public void Apply(float weight)
    {
        Weight=Mathf.Clamp01(weight);
        if(fingers==null || Weight<=0)return;
        // Independent knuckles preserve finger separation around the oval handle.
        float[] curl={35,66,32, 36,70,35, 38,72,37, 40,70,36};
        for(int i=0;i<12;i++)if(fingers[i]) {
            Quaternion target=neutral[i]*Quaternion.Euler(curl[i],0,0);
            fingers[i].localRotation=Quaternion.Slerp(fingers[i].localRotation,target,Weight);
        }
        Quaternion[] thumb={Quaternion.Euler(24,-20,-14),Quaternion.Euler(46,0,0),Quaternion.Euler(26,0,0)};
        for(int i=0;i<3;i++)if(fingers[i+12])fingers[i+12].localRotation=Quaternion.Slerp(fingers[i+12].localRotation,neutral[i+12]*thumb[i],Weight);
    }
}

