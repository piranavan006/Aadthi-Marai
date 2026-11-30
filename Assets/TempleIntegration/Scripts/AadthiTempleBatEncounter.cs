using UnityEngine;

// A short reaction when a flock bursts out of the opened temple entrance.
[DefaultExecutionOrder(500)]
public sealed class AadthiTempleBatEncounter : MonoBehaviour
{
    const float Duration=4.6f;
    sealed class Bat { public Transform root,left,right; public float delay,lane,height,phase; }
    readonly System.Collections.Generic.List<Bat> bats=new System.Collections.Generic.List<Bat>();
    AadthiHeroMovement hero; AadthiFollowCamera follow;
    bool oldHeroBlock,oldCameraBlock,held;
    float elapsed;
    AudioClip flockSound;
    Material fallbackMaterial; Mesh fallbackWing;
    // Restore the animator's pose if it did not overwrite our previous frame.
    readonly Transform[] posedBones=new Transform[4];
    readonly Quaternion[] baseRotations=new Quaternion[4], appliedRotations=new Quaternion[4];
    readonly bool[] posed=new bool[4];

    public static AadthiTempleBatEncounter Begin(AadthiHeroMovement player)
    {
        if(!player || player.IsDead || player.UiInputBlocked)return null;
        var go=new GameObject("Temple bats encounter");
        var effect=go.AddComponent<AadthiTempleBatEncounter>();
        effect.Initialize(player);return effect;
    }
    void Initialize(AadthiHeroMovement player)
    {
        hero=player;oldHeroBlock=hero.UiInputBlocked;hero.UiInputBlocked=true;
        follow=hero.view?hero.view.GetComponent<AadthiFollowCamera>():null;
        if(follow){oldCameraBlock=follow.UiInputBlocked;follow.UiInputBlocked=true;}
        held=true;
        var template=FindAnyObjectByType<JungleBatFlight>();
        for(int i=0;i<12;i++)
        {
            Transform root,left,right;
            if(template)
            {
                var instance=Instantiate(template.gameObject,transform);
                instance.name="Temple startled bat";
                var flight=instance.GetComponent<JungleBatFlight>();flight.enabled=false;
                root=instance.transform;left=flight.leftWing;right=flight.rightWing;
                root.localScale=Vector3.one*(.34f+(i%3)*.035f);
            }
            else MakeFallback(out root,out left,out right);
            root.gameObject.SetActive(false);
            bats.Add(new Bat{root=root,left=left,right=right,delay=.15f+i*.19f,lane=((i%5)-2)*.35f,height=(i%3)*.16f,phase=i*1.7f});
        }
        PlayFlock();
    }
    void MakeFallback(out Transform root,out Transform left,out Transform right)
    {
        if(!fallbackMaterial)
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            fallbackMaterial=new Material(shader){color=new Color(.055f,.045f,.04f)};
            if(fallbackMaterial.HasProperty("_Cull"))fallbackMaterial.SetFloat("_Cull",0);
            fallbackWing=new Mesh{name="Temple bat wing"};
            fallbackWing.vertices=new[]{new Vector3(0,0,.08f),new Vector3(.2f,.03f,.3f),new Vector3(.85f,0,.12f),new Vector3(.58f,0,-.04f),new Vector3(.40f,0,-.22f),new Vector3(.20f,0,-.12f),new Vector3(0,0,-.1f)};
            fallbackWing.triangles=new[]{0,1,2,0,2,3,0,3,4,0,4,5,0,5,6};fallbackWing.RecalculateNormals();fallbackWing.RecalculateBounds();
        }
        var body=GameObject.CreatePrimitive(PrimitiveType.Sphere);body.name="Temple startled bat";body.transform.SetParent(transform,false);
        Destroy(body.GetComponent<Collider>());body.GetComponent<Renderer>().sharedMaterial=fallbackMaterial;
        // A separate parent prevents body scaling from shrinking the wings.
        var parent=new GameObject("Temple bat flight").transform;parent.SetParent(transform,false);body.transform.SetParent(parent,false);body.transform.localScale=new Vector3(.18f,.17f,.42f);
        root=parent;root.localScale=Vector3.one*.38f;
        left=Wing(root,-1);right=Wing(root,1);
    }
    Transform Wing(Transform parent,int side)
    {
        var go=new GameObject("Flapping wing",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);
        go.transform.localScale=new Vector3(side,1,1);go.GetComponent<MeshFilter>().sharedMesh=fallbackWing;go.GetComponent<Renderer>().sharedMaterial=fallbackMaterial;
        return go.transform;
    }
    void Update()
    {
        if(!hero || hero.IsDead){Destroy(gameObject);return;}
        elapsed+=Time.deltaTime;
        Vector3 forward=Vector3.ProjectOnPlane(hero.transform.forward,Vector3.up).normalized;
        if(forward.sqrMagnitude<.01f)forward=Vector3.forward;
        Vector3 right=Vector3.Cross(Vector3.up,forward);
        foreach(var bat in bats)
        {
            if(!bat.root)continue;
            float u=(elapsed-bat.delay)/1.55f;
            bool visible=u>=0f && u<=1f; if(bat.root.gameObject.activeSelf!=visible)bat.root.gameObject.SetActive(visible);
            if(!visible)continue;
            float side=bat.lane+Mathf.Sin(u*5f+bat.phase)*.14f;
            bat.root.position=hero.transform.position+forward*Mathf.Lerp(3.2f,-2.6f,u)+right*side+Vector3.up*(1.60f+bat.height+Mathf.Sin(u*7f+bat.phase)*.12f);
            bat.root.rotation=Quaternion.LookRotation(-forward+right*.12f,Vector3.up);
            float flap=Mathf.Sin(elapsed*35f+bat.phase)*43f;
            if(bat.left)bat.left.localRotation=Quaternion.Euler(0,0,flap);
            if(bat.right)bat.right.localRotation=Quaternion.Euler(0,0,-flap);
        }
        if(elapsed>=Duration)Destroy(gameObject);
    }
    void LateUpdate()
    {
        if(!hero || hero.IsDead || !hero.animator || !hero.animator.isHuman || !hero.animator.enabled)return;
        var head=hero.animator.GetBoneTransform(HumanBodyBones.Head);
        if(!head)return;
        float weight=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.05f,.55f,elapsed))*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(Duration-.8f,Duration,elapsed)));
        // Hold both hands over the face instead of sweeping them from side to side.
        // Anchor the target to the real head, so different character scales work.
        Vector3 face=head.position+hero.transform.up*.12f+hero.transform.forward*.14f;
        ShieldArm(HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,-1f,face,weight,0);
        ShieldArm(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,1f,face,weight,2);
    }
    void RestorePose(int index)
    {
        var bone=posedBones[index];
        if(posed[index] && bone && Quaternion.Angle(bone.localRotation,appliedRotations[index])<.05f)
            bone.localRotation=baseRotations[index];
        posed[index]=false;
    }
    void ShieldArm(HumanBodyBones upperBone,HumanBodyBones lowerBone,HumanBodyBones handBone,float side,Vector3 face,float weight,int index)
    {
        var upper=hero.animator.GetBoneTransform(upperBone);var lower=hero.animator.GetBoneTransform(lowerBone);var hand=hero.animator.GetBoneTransform(handBone);
        if(!upper || !lower || !hand)return;
        RestorePose(index);RestorePose(index+1);
        posedBones[index]=upper;posedBones[index+1]=lower;
        baseRotations[index]=upper.localRotation;baseRotations[index+1]=lower.localRotation;
        Vector3 target=face+hero.transform.right*(side*.085f);
        Vector3 shoulder=upper.position, elbow=lower.position, wrist=hand.position;
        float upperLength=Vector3.Distance(shoulder,elbow),lowerLength=Vector3.Distance(elbow,wrist);
        Vector3 toTarget=target-shoulder;
        if(upperLength<.001f || lowerLength<.001f || toTarget.sqrMagnitude<.0001f)return;
        float distance=Mathf.Clamp(toTarget.magnitude,Mathf.Abs(upperLength-lowerLength)+.001f,upperLength+lowerLength-.001f);
        Vector3 direction=toTarget.normalized;
        // Elbows bend outward and slightly downward, hands stay at the eyes.
        Vector3 elbowOut=Vector3.ProjectOnPlane(hero.transform.right*side-hero.transform.up*.55f-hero.transform.forward*.12f,direction).normalized;
        if(elbowOut.sqrMagnitude<.001f)elbowOut=Vector3.Cross(direction,hero.transform.forward).normalized;
        float along=(upperLength*upperLength-lowerLength*lowerLength+distance*distance)/(2f*distance);
        float bend=Mathf.Sqrt(Mathf.Max(0f,upperLength*upperLength-along*along));
        Vector3 elbowTarget=shoulder+direction*along+elbowOut*bend;
        Quaternion upperTarget=Quaternion.FromToRotation(elbow-shoulder,elbowTarget-shoulder)*upper.rotation;
        upper.rotation=Quaternion.Slerp(upper.rotation,upperTarget,weight);
        Vector3 currentForearm=hand.position-lower.position,desiredForearm=target-lower.position;
        if(currentForearm.sqrMagnitude>.0001f && desiredForearm.sqrMagnitude>.0001f)
            lower.rotation=Quaternion.Slerp(lower.rotation,Quaternion.FromToRotation(currentForearm,desiredForearm)*lower.rotation,weight);
        appliedRotations[index]=upper.localRotation;appliedRotations[index+1]=lower.localRotation;
        posed[index]=posed[index+1]=true;
    }
    void PlayFlock()
    {
        const int rate=22050;var data=new float[rate*4];var rng=new System.Random(341);float low=0f;
        for(int i=0;i<data.Length;i++)
        {
            float t=(float)i/rate,noise=(float)rng.NextDouble()*2f-1f;low+=(noise-low)*.15f;
            float envelope=Mathf.Clamp01(t*2f)*Mathf.Clamp01((4f-t)*1.4f);
            float flutter=Mathf.Pow(Mathf.Max(0f,Mathf.Sin(t*31f)+.3f*Mathf.Sin(t*19f)),3f);
            float chirp=Mathf.Sin(t*2f*Mathf.PI*(1100f+200f*Mathf.Sin(t*8f)))*Mathf.Pow(Mathf.Max(0f,Mathf.Sin(t*8f)),16f);
            data[i]=Mathf.Clamp((low*flutter*.38f+chirp*.035f)*envelope,-.8f,.8f);
        }
        flockSound=AudioClip.Create("Temple bats flutter",data.Length,1,rate,false);flockSound.SetData(data,0);
        var source=gameObject.AddComponent<AudioSource>();source.spatialBlend=0f;source.volume=.7f;source.clip=flockSound;source.Play();
    }
    void OnDestroy()
    {
        for(int i=0;i<posed.Length;i++)RestorePose(i);
        if(held && hero && !hero.IsDead)hero.UiInputBlocked=oldHeroBlock;
        if(held && follow && hero && !hero.IsDead)
        {
            follow.UiInputBlocked=oldCameraBlock;
            if(!oldCameraBlock && !oldHeroBlock && Application.isFocused)follow.CaptureCursor();
        }
        if(flockSound)Destroy(flockSound);if(fallbackMaterial)Destroy(fallbackMaterial);if(fallbackWing)Destroy(fallbackWing);
    }
}
