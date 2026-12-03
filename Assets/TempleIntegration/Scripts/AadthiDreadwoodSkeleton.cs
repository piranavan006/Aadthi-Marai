using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// A one-shot ambush at the marked Rootbound Sanctuary trail. Scene-local state means the
// encounter starts fresh with the rest of the adventure after player death.
public sealed class AadthiDreadwoodSkeletonAmbush : MonoBehaviour
{
    const string RootName="AADTHI - Dreadwood skeleton ambush";
    static readonly Vector2 Trigger=new Vector2(-372f,0f);
    static readonly Vector2[] SpawnPoints={new Vector2(-367f,-8f),new Vector2(-367f,-4f),new Vector2(-367f,7f),new Vector2(-367f,12f),new Vector2(-379f,8f)};
    AadthiHeroMovement hero;
    bool started, sideStarted;
    float noticeUntil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;}
    static void Install(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="JungleSanctuary_Temple")return;
        foreach(var root in scene.GetRootGameObjects())if(root.name==RootName)return;
        var go=new GameObject(RootName);SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<AadthiDreadwoodSkeletonAmbush>();
    }
    void Update()
    {
        if(started && sideStarted)return;
        if(!hero)hero=FindAnyObjectByType<AadthiHeroMovement>();
        if(!hero || hero.IsDead || hero.UiInputBlocked)return;
        Vector3 pos=hero.transform.position;
        if(pos.y>8f)return;
        var position=new Vector2(pos.x,pos.z);
        if(!started && (position-Trigger).sqrMagnitude<=9f*9f) {
            started=true;Spawn(SpawnPoints,pos.y);
        }
        // This branch is separate from the straight road with the falling arches.
        if(!sideStarted && (position-new Vector2(-496f,51f)).sqrMagnitude<=6f*6f) {
            sideStarted=true;
            Spawn(new[]{new Vector2(-492f,48f),new Vector2(-500f,48f)},pos.y);
        }
    }
    void Spawn(Vector2[] points,float playerY)
    {
        noticeUntil=Time.time+9f;
        for(int i=0;i<points.Length;i++)
        {
            var point=points[i];
            Vector3 p=new Vector3(point.x,playerY,point.y);
            foreach(var terrain in Terrain.activeTerrains)
            {
                var origin=terrain.transform.position;var size=terrain.terrainData.size;
                if(p.x>=origin.x && p.x<=origin.x+size.x && p.z>=origin.z && p.z<=origin.z+size.z)
                {p.y=origin.y+terrain.SampleHeight(p);break;}
            }
            var enemy=new GameObject("Dreadwood skeletal warrior");enemy.transform.SetParent(transform);enemy.transform.position=p;
            enemy.AddComponent<AadthiDreadwoodSkeleton>().Initialize(hero,i*.32f);
        }
    }
    void OnGUI()
    {
        if(Time.time>=noticeUntil || !hero || hero.IsDead || AadthiGameSettings.MenuVisible)return;
        float w=Mathf.Min(580f,Screen.width-20f);
        GUI.Box(new Rect((Screen.width-w)*.5f,Screen.height-155f,w,40f),"THE DEAD AWAKEN  •  E: DRAW KATANA  •  LEFT CLICK / J: ATTACK");
        GUI.Label(new Rect(12f,Screen.height-28f,650f,22f),"Rotwalker model: Sotudios (modified), CC BY 4.0 · See Third-Party Credits");
    }
}

[RequireComponent(typeof(CharacterController))]
public sealed class AadthiDreadwoodSkeleton : MonoBehaviour
{
    enum State { Rising, Chasing, Windup, Recovering, Dead }
    static readonly List<AadthiDreadwoodSkeleton> Active=new List<AadthiDreadwoodSkeleton>();
    const float MaximumHealth=75f, AttackDamage=15f;
    AadthiHeroMovement hero;JungleHealth heroHealth;CharacterController motor;
    Transform figure,torso,head,leftArm,rightArm,leftLeg,rightLeg,leftElbow,rightElbow,leftKnee,rightKnee,leftClaw,rightClaw;
    Canvas healthBarCanvas; RectTransform healthBarFill;
    static Mesh longBoneMesh;
    static Texture2D weatheredBoneTexture;
    static Material riseDustMaterial;
    static Material swordTrailMaterial;
    static AudioClip swordSwingClip;
    static int nextEyeColour;
    Material bone,dark,metal,eyeGlow;
    State state;float stateStarted,nextAttack,health=MaximumHealth,verticalSpeed,hitUntil;
    bool struck,riseStarted,mountainWarrior,attackSoundPlayed;
    float motionOffset, stridePhase, nextFootRattle, shockUntil;
    int riseRattleStep;
    int lastGroundedFoot;
    Transform warriorModel;
    TrailRenderer swordTrail;
    readonly List<WarriorBoneLink> warriorBones=new List<WarriorBoneLink>();
    readonly List<Material> warriorMaterials=new List<Material>();
    sealed class WarriorBoneLink
    {
        public Transform source, target;
        public Quaternion rest;
    }
    public bool IsDead=>state==State.Dead;
    public float Health=>health;
    public float MaxHealth=>MaximumHealth;
    public bool HasEmerged=>state!=State.Rising;

    public void Initialize(AadthiHeroMovement target,float riseDelay=0f,bool mountain=false)
    {
        hero=target;heroHealth=target?target.GetComponent<JungleHealth>():null;motor=GetComponent<CharacterController>();
        mountainWarrior=mountain;motionOffset=riseDelay*2.7f;stridePhase=riseDelay*2f;nextFootRattle=Time.time+riseDelay+3f;
        motor.height=1.9f;motor.radius=.27f;motor.center=Vector3.up*.95f;motor.stepOffset=.3f;motor.slopeLimit=50f;
        BuildFigure();BuildWarriorPreview();BuildRiseClaws();BuildHealthBar();figure.localPosition=Vector3.down*1.8f;state=State.Rising;stateStarted=Time.time+riseDelay;motor.detectCollisions=false;
        Active.Add(this);
    }
    void BuildHealthBar()
    {
        var bar=new GameObject("Skeleton health bar",typeof(RectTransform),typeof(Canvas));
        var rect=(RectTransform)bar.transform;rect.SetParent(figure,false);
        rect.localPosition=new Vector3(0,2.15f,0);rect.localScale=Vector3.one*.006f;rect.sizeDelta=new Vector2(110f,12f);
        healthBarCanvas=bar.GetComponent<Canvas>();healthBarCanvas.renderMode=RenderMode.WorldSpace;healthBarCanvas.sortingOrder=20;
        var background=new GameObject("Health border",typeof(RectTransform),typeof(UnityEngine.UI.Image));
        var backRect=(RectTransform)background.transform;backRect.SetParent(rect,false);backRect.anchorMin=Vector2.zero;backRect.anchorMax=Vector2.one;backRect.offsetMin=Vector2.zero;backRect.offsetMax=Vector2.zero;
        var backImage=background.GetComponent<UnityEngine.UI.Image>();backImage.color=new Color(.08f,.065f,.045f,.95f);backImage.raycastTarget=false;
        var fill=new GameObject("Health fill",typeof(RectTransform),typeof(UnityEngine.UI.Image));
        healthBarFill=(RectTransform)fill.transform;healthBarFill.SetParent(rect,false);healthBarFill.anchorMin=Vector2.zero;healthBarFill.anchorMax=Vector2.one;healthBarFill.offsetMin=new Vector2(2,2);healthBarFill.offsetMax=new Vector2(-2,-2);
        var fillImage=fill.GetComponent<UnityEngine.UI.Image>();fillImage.color=new Color(.85f,.23f,.12f,1);fillImage.raycastTarget=false;
        healthBarCanvas.enabled=false;
    }
    void LateUpdate()
    {
        AnimateWarriorPreview();
        if(!healthBarCanvas)return;
        bool visible=!IsDead && hero && !hero.IsDead && (state!=State.Rising || Time.time-stateStarted>.9f) && (hero.transform.position-transform.position).sqrMagnitude<900f;
        healthBarCanvas.enabled=visible;
        var camera=Camera.main;
        if(visible && camera)
        {
            healthBarCanvas.worldCamera=camera;
            Vector3 facing=healthBarCanvas.transform.position-camera.transform.position;
            if(facing.sqrMagnitude>.001f)healthBarCanvas.transform.rotation=Quaternion.LookRotation(facing,Vector3.up);
        }
    }
    // The original procedural pivots continue to drive the warrior's combat animations.
    void BuildWarriorPreview()
    {
        var prefab=Resources.Load<GameObject>("SkeletonWarrior/RealisticUndeadArmed");
        if(!prefab){Debug.LogWarning("Skeleton warrior preview model is missing; using the original skeleton.");return;}
        var model=Instantiate(prefab,figure,false);
        model.name="Armored skeleton preview";
        var transforms=model.GetComponentsInChildren<Transform>(true);
        var links=new (string name,Transform source)[] {
            ("Spine02",torso),("Head",head),
            ("LeftArm",leftArm),("LeftForeArm",leftElbow),
            ("RightArm",rightArm),("RightForeArm",rightElbow),
            ("LeftUpLeg",leftLeg),("LeftLeg",leftKnee),
            ("RightUpLeg",rightLeg),("RightLeg",rightKnee)
        };
        foreach(var link in links)
        {
            Transform target=null;
            foreach(var item in transforms)if(item.name==link.name){target=item;break;}
            if(!target)
            {
                Debug.LogWarning("Skeleton warrior preview rig is missing bone "+link.name+"; using the original skeleton.");
                warriorBones.Clear();Destroy(model);return;
            }
            warriorBones.Add(new WarriorBoneLink{source=link.source,target=target,rest=target.localRotation});
        }
        warriorModel=model.transform;
        foreach(var item in transforms)
        {
            if(item.name!="SwordTrailTip")continue;
            var shader=Shader.Find("Sprites/Default");
            if(!shader)break;
            if(!swordTrailMaterial)swordTrailMaterial=new Material(shader){name="Skeleton sword trail"};
            swordTrail=item.gameObject.AddComponent<TrailRenderer>();
            swordTrail.sharedMaterial=swordTrailMaterial;
            swordTrail.time=.20f;swordTrail.minVertexDistance=.025f;
            swordTrail.widthCurve=new AnimationCurve(new Keyframe(0f,.16f),new Keyframe(.5f,.11f),new Keyframe(1f,0f));
            swordTrail.colorGradient=new Gradient{colorKeys=new[]{new GradientColorKey(new Color(1f,.88f,.64f),0f),new GradientColorKey(new Color(.65f,.72f,.76f),1f)},alphaKeys=new[]{new GradientAlphaKey(.65f,0f),new GradientAlphaKey(0f,1f)}};
            swordTrail.numCornerVertices=2;swordTrail.numCapVertices=2;
            swordTrail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            swordTrail.receiveShadows=false;swordTrail.emitting=false;
            break;
        }
        foreach(var renderer in figure.GetComponentsInChildren<MeshRenderer>(true))
            if(!renderer.transform.IsChildOf(warriorModel))renderer.enabled=false;
        var lit=Shader.Find("Universal Render Pipeline/Lit");
        if(lit)foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            var oldMaterials=renderer.sharedMaterials;
            var skin=renderer as SkinnedMeshRenderer;
            bool bodyMesh=skin && skin.sharedMesh && skin.sharedMesh.vertexCount>20000;
            if(skin)skin.updateWhenOffscreen=true;
            for(int i=0;i<oldMaterials.Length;i++)
            {
                var original=oldMaterials[i];if(!original || !original.shader)continue;
                if(!bodyMesh && original.shader.name!="Standard" && original.shader.isSupported)continue;
                var replacement=new Material(lit){name=original.name+" (URP)",color=original.color,mainTexture=original.mainTexture};
                if(bodyMesh)
                {
                    var albedo=Resources.Load<Texture2D>("SkeletonWarrior/rotwalker_basecolor");
                    if(albedo){replacement.color=Color.white;replacement.mainTexture=albedo;}
                }
                if(replacement.HasProperty("_Smoothness"))replacement.SetFloat("_Smoothness",.12f);
                warriorMaterials.Add(replacement);oldMaterials[i]=replacement;
            }
            renderer.sharedMaterials=oldMaterials;
        }
    }
    void AnimateWarriorPreview()
    {
        foreach(var link in warriorBones)
        {
            if(!link.source || !link.target || !link.target.parent)continue;
            Quaternion worldDelta=link.source.parent.rotation*link.source.localRotation*Quaternion.Inverse(link.source.parent.rotation);
            Quaternion parentRotation=link.target.parent.rotation;
            link.target.localRotation=Quaternion.Inverse(parentRotation)*worldDelta*parentRotation*link.rest;
        }
        if(swordTrail)
        {
            float attackTime=Time.time-stateStarted;
            swordTrail.emitting=state==State.Windup && attackTime>=.51f && attackTime<.83f;
        }
    }
    IEnumerator FallWarriorPreview()
    {
        // Bake the currently posed skinned model before releasing its parts.
        // If a platform cannot read the mesh, keep the normal fall as a fallback.
        if(warriorModel && AadthiSkeletonFragments.TryCreate(warriorModel,transform,hero?hero.GetComponent<Collider>():null))
        {
            warriorModel.gameObject.SetActive(false);
            Destroy(gameObject,8f);
            yield break;
        }
        Vector3 start=figure.localPosition;Quaternion rotation=figure.localRotation;
        float elapsed=0f;
        while(elapsed<.8f)
        {
            elapsed+=Time.deltaTime;float t=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(elapsed/.8f));
            figure.localRotation=rotation*Quaternion.Euler(0f,0f,82f*t);
            figure.localPosition=start+Vector3.down*(.12f*t);yield return null;
        }
        yield return new WaitForSeconds(3f);
        Destroy(gameObject);
    }
    static Material Material(Color color)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
        if(!shader)shader=Shader.Find("Sprites/Default");
        var mat=new Material(shader){color=color};
        if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.08f);
        if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",0f);
        return mat;
    }
    static Texture2D WeatheredBoneTexture()
    {
        if(weatheredBoneTexture)return weatheredBoneTexture;
        const int size=96;
        weatheredBoneTexture=new Texture2D(size,size,TextureFormat.RGBA32,true){name="Weathered bone grain",wrapMode=TextureWrapMode.Repeat};
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            float grain=Mathf.PerlinNoise(x*.23f+8f,y*.23f+13f);
            float stain=Mathf.PerlinNoise(x*.052f+33f,y*.052f+71f);
            float tone=Mathf.Clamp01(.70f+.18f*grain+.12f*stain);
            pixels[y*size+x]=new Color(tone,tone*.98f,tone*.92f,1f);
        }
        weatheredBoneTexture.SetPixels32(pixels);weatheredBoneTexture.Apply(true,true);return weatheredBoneTexture;
    }
    Transform Pivot(string name,Transform parent,Vector3 pos)
    {var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=pos;return go.transform;}
    void Part(string name,Transform parent,PrimitiveType primitive,Vector3 pos,Vector3 scale,Material material,Quaternion rotation)
    {
        var go=GameObject.CreatePrimitive(primitive);go.name=name;go.transform.SetParent(parent,false);
        go.transform.localPosition=pos;go.transform.localRotation=rotation;go.transform.localScale=scale;
        var c=go.GetComponent<Collider>();if(c){c.enabled=false;Destroy(c);}go.GetComponent<Renderer>().sharedMaterial=material;
    }
    void Part(string n,Transform p,PrimitiveType t,Vector3 pos,Vector3 scale,Material m){Part(n,p,t,pos,scale,m,Quaternion.identity);}
    static Mesh LongBoneMesh()
    {
        if(longBoneMesh)return longBoneMesh;
        float[] radii={.32f,.57f,.49f,.37f,.33f,.34f,.39f,.50f,.58f,.32f};
        const int sides=10;var vertices=new Vector3[radii.Length*sides+2];var uv=new Vector2[vertices.Length];var triangles=new List<int>();
        for(int r=0;r<radii.Length;r++)for(int j=0;j<sides;j++)
        {
            float a=j*Mathf.PI*2f/sides,irregular=1f+.055f*Mathf.Sin(j*4.3f+r*2.1f);
            vertices[r*sides+j]=new Vector3(Mathf.Cos(a)*radii[r]*irregular,(float)r/(radii.Length-1)-.5f,Mathf.Sin(a)*radii[r]*irregular);
            uv[r*sides+j]=new Vector2((float)j/sides,(float)r/(radii.Length-1));
            if(r<radii.Length-1){int n=(j+1)%sides,v=r*sides+j,w=r*sides+n;triangles.Add(v);triangles.Add(v+sides);triangles.Add(w);triangles.Add(w);triangles.Add(v+sides);triangles.Add(w+sides);}
        }
        int bottom=vertices.Length-2,top=bottom+1;vertices[bottom]=Vector3.down*.5f;vertices[top]=Vector3.up*.5f;
        for(int j=0;j<sides;j++){int n=(j+1)%sides;triangles.Add(bottom);triangles.Add(j);triangles.Add(n);int v=(radii.Length-1)*sides;triangles.Add(top);triangles.Add(v+n);triangles.Add(v+j);}
        longBoneMesh=new Mesh{name="Weathered tapered bone"};longBoneMesh.vertices=vertices;longBoneMesh.uv=uv;longBoneMesh.triangles=triangles.ToArray();longBoneMesh.RecalculateNormals();longBoneMesh.RecalculateBounds();return longBoneMesh;
    }
    void Bone(string name,Transform parent,Vector3 a,Vector3 b,float width)
    {
        Vector3 d=b-a;var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=(a+b)*.5f;
        go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,d);go.transform.localScale=new Vector3(width,d.magnitude,width);
        go.AddComponent<MeshFilter>().sharedMesh=LongBoneMesh();go.AddComponent<MeshRenderer>().sharedMaterial=bone;
    }
    void BuildRiseClaws()
    {
        leftClaw=MakeRiseClaw(-1f);rightClaw=MakeRiseClaw(1f);
        leftClaw.gameObject.SetActive(false);rightClaw.gameObject.SetActive(false);
    }
    Transform MakeRiseClaw(float side)
    {
        var claw=Pivot("Hand pushing through earth",transform,new Vector3(.34f*side,-.28f,.25f));
        Bone("Emerging wrist",claw,new Vector3(0,-.15f,0),new Vector3(0,.08f,0),.065f);
        Bone("Emerging palm",claw,new Vector3(-.065f,.09f,0),new Vector3(.065f,.09f,0),.045f);
        for(int i=0;i<4;i++)
        {
            float x=(i-1.5f)*.04f;
            Bone("Emerging finger",claw,new Vector3(x,.09f,0),new Vector3(x,.20f,.055f),.022f);
        }
        Bone("Emerging thumb",claw,new Vector3(-.065f*side,.07f,0),new Vector3(-.12f*side,.14f,.05f),.025f);
        CombineParts(claw);return claw;
    }
    void EmitRiseDust()
    {
        if(!riseDustMaterial)
        {
            var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");if(!shader)return;
            var texture=new Texture2D(32,32,TextureFormat.RGBA32,false){name="Soft rising earth dust"};
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)
            {
                float dx=(x-15.5f)/15.5f,dy=(y-15.5f)/15.5f;
                float alpha=Mathf.Pow(Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy)),1.4f);
                texture.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            texture.Apply();riseDustMaterial=new Material(shader);
            if(riseDustMaterial.HasProperty("_BaseMap"))riseDustMaterial.SetTexture("_BaseMap",texture);
            if(riseDustMaterial.HasProperty("_Surface"))riseDustMaterial.SetFloat("_Surface",1f);
            if(riseDustMaterial.HasProperty("_SrcBlend"))riseDustMaterial.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if(riseDustMaterial.HasProperty("_DstBlend"))riseDustMaterial.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if(riseDustMaterial.HasProperty("_ZWrite"))riseDustMaterial.SetFloat("_ZWrite",0f);
            riseDustMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");riseDustMaterial.EnableKeyword("_ALPHABLEND_ON");riseDustMaterial.renderQueue=3000;
        }
        var obj=new GameObject("Earth disturbed by rising skeleton");obj.transform.position=transform.position+Vector3.up*.08f;
        obj.transform.rotation=Quaternion.Euler(-90f,0f,0f);
        var particles=obj.AddComponent<ParticleSystem>();particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=particles.main;main.loop=false;main.startLifetime=new ParticleSystem.MinMaxCurve(.5f,1.2f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.4f,1.7f);main.startSize=new ParticleSystem.MinMaxCurve(.12f,.38f);
        main.startColor=new Color(.38f,.31f,.22f,.48f);main.gravityModifier=.35f;main.maxParticles=24;
        var emission=particles.emission;emission.enabled=false;
        var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=50f;shape.radius=.4f;
        particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=riseDustMaterial;
        particles.Emit(18);Destroy(obj,2f);
    }
    void BuildFigure()
    {
        bone=Material(new Color(.60f,.60f,.56f));bone.mainTexture=WeatheredBoneTexture();
        dark=Material(new Color(.035f,.032f,.029f));metal=Material(new Color(.19f,.15f,.12f));
        var eyeShader=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Sprites/Default");
        if(eyeShader)
        {
            Color colour=(nextEyeColour++&1)==0?new Color(.95f,.065f,.025f):new Color(.04f,.38f,1f);
            eyeGlow=new Material(eyeShader){color=colour};
            if(eyeGlow.HasProperty("_BaseColor"))eyeGlow.SetColor("_BaseColor",colour);
        }
        figure=Pivot("Animated bones",transform,Vector3.zero);torso=Pivot("Spine",figure,new Vector3(0,1.0f,0));
        Bone("Spinal column",torso,new Vector3(0,-.06f,-.035f),new Vector3(0,.57f,-.035f),.06f);
        for(int v=0;v<7;v++)Part("Vertebra",torso,PrimitiveType.Sphere,new Vector3(0,.06f+v*.068f,-.035f),new Vector3(.09f,.05f,.075f),bone);
        for(int side=-1;side<=1;side+=2)
        {
            Bone("Hip crest",torso,new Vector3(.02f*side,.09f,-.02f),new Vector3(.21f*side,.10f,-.015f),.09f);
            Bone("Pelvis side",torso,new Vector3(.21f*side,.10f,-.015f),new Vector3(.13f*side,-.09f,.025f),.095f);
            Bone("Pelvis lower",torso,new Vector3(.13f*side,-.09f,.025f),new Vector3(.02f*side,-.06f,.07f),.06f);
            for(int i=0;i<5;i++)
            {
                float y=.19f+i*.068f,w=.245f-(4-i)*.012f;
                Vector3 back=new Vector3(.025f*side,y,-.07f),outer=new Vector3(w*side,y-.025f,-.015f),front=new Vector3(.075f*side,y-.075f,.12f);
                Bone("Curved rib back",torso,back,outer,.028f);Bone("Curved rib front",torso,outer,front,.024f);
            }
            Bone("Clavicle",torso,new Vector3(.02f*side,.53f,.03f),new Vector3(.29f*side,.50f,0),.045f);
            Part("Shoulder joint",torso,PrimitiveType.Sphere,new Vector3(.30f*side,.49f,0),new Vector3(.095f,.095f,.09f),bone);
        }
        Bone("Sternum",torso,new Vector3(0,.22f,.12f),new Vector3(0,.51f,.10f),.045f);
        Bone("Cervical spine",torso,new Vector3(0,.52f,-.025f),new Vector3(0,.69f,-.025f),.038f);
        for(int v=0;v<4;v++)Part("Neck vertebra",torso,PrimitiveType.Sphere,new Vector3(0,.55f+v*.036f,-.025f),new Vector3(.055f,.033f,.047f),bone);
        head=Pivot("Skull joint",torso,new Vector3(0,.62f,0));
        Part("Cranium",head,PrimitiveType.Sphere,new Vector3(0,.205f,-.015f),new Vector3(.25f,.30f,.235f),bone);
        Part("Face",head,PrimitiveType.Sphere,new Vector3(0,.135f,.055f),new Vector3(.205f,.15f,.165f),bone);
        Part("Lower jaw",head,PrimitiveType.Sphere,new Vector3(0,.040f,.055f),new Vector3(.19f,.065f,.15f),bone);
        for(int side=-1;side<=1;side+=2)
        {
            Part("Deep eye socket",head,PrimitiveType.Sphere,new Vector3(.061f*side,.185f,.132f),new Vector3(.059f,.047f,.008f),dark,Quaternion.Euler(0,0,side*16f));
            if(eyeGlow)Part("Glowing eye",head,PrimitiveType.Sphere,new Vector3(.061f*side,.183f,.140f),new Vector3(.010f,.010f,.007f),eyeGlow);
            Bone("Brow ridge",head,new Vector3(.022f*side,.228f,.132f),new Vector3(.102f*side,.215f,.112f),.015f);
            Bone("Cheekbone",head,new Vector3(.107f*side,.155f,.11f),new Vector3(.082f*side,.095f,.132f),.017f);
            Bone("Jaw side",head,new Vector3(.098f*side,.12f,.035f),new Vector3(.082f*side,.035f,.075f),.035f);
        }
        Part("Nasal opening",head,PrimitiveType.Sphere,new Vector3(0,.132f,.145f),new Vector3(.025f,.036f,.010f),dark);
        for(int tooth=0;tooth<8;tooth++)Part("Individual tooth",head,PrimitiveType.Cube,new Vector3((tooth-3.5f)*.018f,.066f,.138f),new Vector3(.014f,.023f,.018f),bone);
        leftArm=MakeArm("Left arm",torso,-1f,out leftElbow);rightArm=MakeArm("Right arm",torso,1f,out rightElbow);
        leftLeg=MakeLeg("Left leg",figure,-1f,out leftKnee);rightLeg=MakeLeg("Right leg",figure,1f,out rightKnee);
        Part("Rusty blade",rightElbow,PrimitiveType.Cube,new Vector3(.13f,-.54f,.22f),new Vector3(.055f,.49f,.10f),metal,Quaternion.Euler(35,0,0));
        Part("Worn waist binding",figure,PrimitiveType.Cube,new Vector3(0,1.04f,0),new Vector3(.35f,.065f,.20f),dark);
        Part("Tattered cloth left",figure,PrimitiveType.Cube,new Vector3(-.11f,.91f,-.005f),new Vector3(.12f,.24f,.13f),dark,Quaternion.Euler(0,0,-8));
        Part("Tattered cloth right",figure,PrimitiveType.Cube,new Vector3(.10f,.91f,-.015f),new Vector3(.10f,.20f,.13f),dark,Quaternion.Euler(0,0,12));
        foreach(var pivot in new[]{figure,torso,head,leftArm,rightArm,leftElbow,rightElbow,leftLeg,rightLeg,leftKnee,rightKnee})CombineParts(pivot);
    }
    void CombineParts(Transform pivot)
    {
        var groups=new Dictionary<Material,List<CombineInstance>>();var originals=new List<GameObject>();
        for(int i=0;i<pivot.childCount;i++)
        {
            var child=pivot.GetChild(i);var filter=child.GetComponent<MeshFilter>();var renderer=child.GetComponent<MeshRenderer>();
            if(!filter || !filter.sharedMesh || !renderer)continue;
            if(!groups.TryGetValue(renderer.sharedMaterial,out var list)){list=new List<CombineInstance>();groups.Add(renderer.sharedMaterial,list);}
            list.Add(new CombineInstance{mesh=filter.sharedMesh,transform=Matrix4x4.TRS(child.localPosition,child.localRotation,child.localScale)});originals.Add(child.gameObject);
        }
        foreach(var group in groups)
        {
            var mesh=new Mesh{name=pivot.name+" combined"};mesh.CombineMeshes(group.Value.ToArray(),true,true);
            var go=new GameObject("Combined anatomy");go.transform.SetParent(pivot,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=group.Key;
        }
        foreach(var original in originals){original.SetActive(false);Destroy(original);}
    }
    Transform MakeArm(string name,Transform parent,float side,out Transform elbow)
    {
        var arm=Pivot(name,parent,new Vector3(.30f*side,.49f,0));Bone("Humerus",arm,Vector3.zero,new Vector3(.08f*side,-.32f,0),.075f);
        elbow=Pivot(name+" elbow",arm,new Vector3(.08f*side,-.32f,0));
        Part("Elbow joint",elbow,PrimitiveType.Sphere,Vector3.zero,new Vector3(.085f,.09f,.075f),bone);
        Bone("Ulna",elbow,Vector3.zero,new Vector3(.025f*side,-.28f,.06f),.045f);Bone("Radius",elbow,new Vector3(.035f*side,-.015f,0),new Vector3(.07f*side,-.28f,.06f),.038f);
        Vector3 wrist=new Vector3(.05f*side,-.29f,.06f);Bone("Palm",elbow,wrist,wrist+new Vector3(0,-.10f,.025f),.055f);
        for(int f=0;f<4;f++){float x=(f-1.5f)*.022f;Bone("Finger",elbow,wrist+new Vector3(x,-.08f,.025f),wrist+new Vector3(x,-.155f,.043f),.012f);}
        Bone("Thumb",elbow,wrist+new Vector3(-.03f*side,-.035f,.01f),wrist+new Vector3(-.065f*side,-.09f,.04f),.014f);return arm;
    }
    Transform MakeLeg(string name,Transform parent,float side,out Transform knee)
    {
        var leg=Pivot(name,parent,new Vector3(.13f*side,.98f,0));Bone("Femur",leg,Vector3.zero,new Vector3(0,-.42f,0),.095f);
        knee=Pivot(name+" knee",leg,new Vector3(0,-.42f,0));Part("Kneecap",knee,PrimitiveType.Sphere,new Vector3(0,0,.045f),new Vector3(.08f,.10f,.05f),bone);
        Bone("Tibia",knee,Vector3.zero,new Vector3(0,-.42f,0),.07f);Bone("Fibula",knee,new Vector3(.04f*side,-.02f,-.015f),new Vector3(.035f*side,-.41f,0),.035f);
        Vector3 ankle=new Vector3(0,-.43f,0);for(int toe=0;toe<5;toe++){float x=(toe-2)*.022f;Bone("Foot and toe",knee,ankle+new Vector3(x,0,0),ankle+new Vector3(x,-.035f,.20f-Mathf.Abs(toe-2)*.015f),.019f);}return leg;
    }
    void Update()
    {
        if(state==State.Dead)return;
        if(!hero || !heroHealth || hero.IsDead){if(motor && motor.enabled)motor.Move(Vector3.zero);return;}
        float t=Time.time-stateStarted;
        if(state==State.Rising)
        {
            if(t<0f)return;
            if(!riseStarted)
            {
                riseStarted=true;leftClaw.gameObject.SetActive(true);rightClaw.gameObject.SetActive(true);
                AadthiEncounterAudio.Play(transform.position,AadthiEncounterAudio.Cue.BoneRise,.6f);EmitRiseDust();
            }
            // Preserve the newer bone sounds while restoring the original movement.
            if(riseRattleStep==0 && t>=.9f){riseRattleStep=1;AadthiEncounterAudio.Play(transform.position+Vector3.up*.3f,AadthiEncounterAudio.Cue.BoneHit,.26f);}
            if(riseRattleStep==1 && t>=1.8f){riseRattleStep=2;AadthiEncounterAudio.Play(transform.position+Vector3.up*.7f,AadthiEncounterAudio.Cue.BoneHit,.20f);}
            if (mountainWarrior) { AnimateMountainRise(t); return; }
            float hands=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.05f,.55f,t));
            float withdraw=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.65f,2.35f,t));
            float handY=-.28f+.43f*hands-.5f*withdraw;
            leftClaw.localPosition=new Vector3(-.34f,handY,.25f);rightClaw.localPosition=new Vector3(.34f,handY,.25f);
            leftClaw.localRotation=Quaternion.Euler(25f+18f*Mathf.Sin(t*7f),0f,20f);
            rightClaw.localRotation=Quaternion.Euler(30f+15f*Mathf.Sin(t*7f+1f),0f,-20f);
            float u=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.30f,2.4f,t));figure.localPosition=Vector3.down*(1.8f*(1f-u));
            torso.localRotation=Quaternion.Euler(42f*(1f-u),Mathf.Sin(t*4f)*6f*(1f-u),Mathf.Sin(t*6f)*5f*(1f-u));
            leftArm.localRotation=Quaternion.Euler(-95f*(1f-u),0,15f);rightArm.localRotation=Quaternion.Euler(-85f*(1f-u),0,-15f);
            leftLeg.localRotation=Quaternion.Euler(38f*(1f-u),0,0);rightLeg.localRotation=Quaternion.Euler(25f*(1f-u),0,0);
            leftKnee.localRotation=Quaternion.Euler(55f*(1f-u),0,0);rightKnee.localRotation=Quaternion.Euler(42f*(1f-u),0,0);
            if(t>=2.4f){leftClaw.gameObject.SetActive(false);rightClaw.gameObject.SetActive(false);motor.detectCollisions=true;state=State.Chasing;stateStarted=Time.time;nextAttack=Time.time+1.2f;}return;
        }
        Vector3 delta=hero.transform.position-transform.position;Vector3 flat=Vector3.ProjectOnPlane(delta,Vector3.up);float distance=flat.magnitude;
        if(flat.sqrMagnitude>.02f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(flat),300f*Time.deltaTime);
        if(state==State.Windup)
        {
            AnimateMountainAttack(t, distance, delta); return;
        }
        if(state==State.Recovering)
        {
            float u=Mathf.Clamp01(t/.55f);
            if(Time.time<shockUntil)
            {
                float shake=Mathf.Sin(Time.time*34f);torso.localRotation=Quaternion.Euler(-24f+shake*7f,0f,shake*5f);
                rightArm.localRotation=Quaternion.Euler(-45f+shake*10f,0f,-20f);leftArm.localRotation=Quaternion.Euler(-35f-shake*8f,0f,20f);
                head.localRotation=Quaternion.Euler(-12f,0f,shake*7f);
            }
            else {rightArm.localRotation=Quaternion.Slerp(rightArm.localRotation,Quaternion.identity,u*Time.deltaTime*8f);torso.localRotation=Quaternion.Slerp(torso.localRotation,Quaternion.identity,Time.deltaTime*5f);}
            if(t>=.55f){state=State.Chasing;stateStarted=Time.time;}ApplyGravity(Vector3.zero);return;
        }
        if(distance<1.45f && Mathf.Abs(delta.y)<1.7f && Time.time>=nextAttack)
        {state=State.Windup;stateStarted=Time.time;struck=false;attackSoundPlayed=false;if(swordTrail)swordTrail.Clear();ApplyGravity(Vector3.zero);return;}
        bool moving=distance>1.22f && distance<38f && Time.time>=hitUntil;
        AnimateMountainChase(moving,flat);
    }
    // A slow, weighted emergence: hands brace, shoulders lead, knees unfold,
    // and the final head movement finds the player after the body has risen.
    void AnimateMountainRise(float t)
    {
        const float duration=3.15f;
        float hands=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.08f,.60f,t));
        float withdraw=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.5f,2.45f,t));
        float handY=-.28f+.38f*hands-.48f*withdraw;
        leftClaw.localPosition=new Vector3(-.34f,handY,.25f);rightClaw.localPosition=new Vector3(.34f,handY,.25f);
        leftClaw.localRotation=Quaternion.Euler(12f+7f*Mathf.Sin(t*3.7f+motionOffset),0f,15f);
        rightClaw.localRotation=Quaternion.Euler(15f+6f*Mathf.Sin(t*3.2f+motionOffset),0f,-15f);
        float rise=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.35f,2.65f,t));
        float straighten=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.35f,duration,t));
        figure.localPosition=Vector3.down*(1.8f*(1f-rise));
        torso.localRotation=Quaternion.Euler(58f*(1f-straighten)+7f,5f*Mathf.Sin(t*2.1f+motionOffset)*(1f-straighten),0);
        head.localRotation=Quaternion.Euler(-18f*(1f-straighten),0,Mathf.Sin(t*1.6f+motionOffset)*4f*straighten);
        leftArm.localRotation=Quaternion.Euler(-75f*(1f-straighten)-15f,0,10f);
        rightArm.localRotation=Quaternion.Euler(-70f*(1f-straighten)-8f,0,-8f);
        leftElbow.localRotation=Quaternion.Euler(-35f*(1f-straighten)-12f,0,0);
        rightElbow.localRotation=Quaternion.Euler(-28f*(1f-straighten)-15f,0,0);
        leftLeg.localRotation=Quaternion.Euler(40f*(1f-straighten),0,0);rightLeg.localRotation=Quaternion.Euler(32f*(1f-straighten),0,0);
        leftKnee.localRotation=Quaternion.Euler(65f*(1f-straighten),0,0);rightKnee.localRotation=Quaternion.Euler(52f*(1f-straighten),0,0);
        if(t>=duration){leftClaw.gameObject.SetActive(false);rightClaw.gameObject.SetActive(false);motor.detectCollisions=true;state=State.Chasing;stateStarted=Time.time;nextAttack=Time.time+1.1f;}
    }
    void AnimateMountainAttack(float t,float distance,Vector3 delta)
    {
        float wind=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.52f,t));
        float swing=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.52f,.78f,t));
        float settle=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.78f,1.12f,t));
        Vector3 arm=Vector3.Lerp(new Vector3(-12f,0f,-8f),new Vector3(-105f,-16f,-27f),wind);
        arm=Vector3.Lerp(arm,new Vector3(45f,24f,32f),swing);
        arm=Vector3.Lerp(arm,new Vector3(-12f,0f,-8f),settle);
        rightArm.localRotation=Quaternion.Euler(arm);
        rightElbow.localRotation=Quaternion.Euler(Mathf.Lerp(-30f-45f*wind+40f*swing,-30f,settle),0,0);
        leftArm.localRotation=Quaternion.Euler(Mathf.Lerp(-15f-23f*wind+8f*swing,-15f,settle),0,10f);
        torso.localRotation=Quaternion.Euler(Mathf.Lerp(8f-10f*wind+16f*swing,8f,settle),Mathf.Lerp(25f*wind-45f*swing,0f,settle),Mathf.Lerp(4f*wind-7f*swing,0f,settle));
        head.localRotation=Quaternion.Euler(-4f, -12f*wind+12f*swing, 3f*Mathf.Sin(motionOffset));
        leftLeg.localRotation=Quaternion.Euler(-10f*wind+18f*swing,0,0);
        rightLeg.localRotation=Quaternion.Euler(8f*wind-8f*swing,0,0);
        leftKnee.localRotation=Quaternion.Euler(14f*wind+8f*swing,0,0);
        rightKnee.localRotation=Quaternion.Euler(10f*wind,0,0);
        if(!attackSoundPlayed && t>=.50f)
        {
            attackSoundPlayed=true;
            if(!swordSwingClip)swordSwingClip=Resources.Load<AudioClip>("RealisticSfx/SwordSwing");
            if(swordSwingClip)AudioSource.PlayClipAtPoint(swordSwingClip,transform.position+Vector3.up,.55f);
            AadthiEncounterAudio.Play(transform.position+Vector3.up,AadthiEncounterAudio.Cue.BoneHit,.20f);
        }
        if(!struck && t>=.67f){struck=true;if(distance<1.65f && Mathf.Abs(delta.y)<1.8f && !heroHealth.IsDefeated)heroHealth.Damage(AttackDamage);}
        if(settle>=1f){state=State.Recovering;stateStarted=Time.time;nextAttack=Time.time+1.45f;}
        ApplyGravity(Vector3.zero);
    }
    void AnimateMountainChase(bool moving,Vector3 flat)
    {
        if(moving)stridePhase+=Time.deltaTime*(6.1f+Mathf.Sin(motionOffset)*.3f);
        float gait=moving?Mathf.Sin(stridePhase):0f;
        float sway=moving?Mathf.Sin(stridePhase*2f)*2f:Mathf.Sin(Time.time*.85f+motionOffset)*2f;
        leftLeg.localRotation=Quaternion.Euler(gait*25f,0,0);rightLeg.localRotation=Quaternion.Euler(-gait*25f,0,0);
        leftKnee.localRotation=Quaternion.Euler(Mathf.Max(0f,-gait)*25f+4f,0,0);rightKnee.localRotation=Quaternion.Euler(Mathf.Max(0f,gait)*25f+4f,0,0);
        leftArm.localRotation=Quaternion.Euler(-15f-gait*15f,0,10f);rightArm.localRotation=Quaternion.Euler(-12f+gait*14f,0,-8f);
        leftElbow.localRotation=Quaternion.Euler(-25f,0,0);rightElbow.localRotation=Quaternion.Euler(-30f,0,0);
        torso.localRotation=Quaternion.Euler(8f, gait*4f, sway);
        head.localRotation=Quaternion.Euler(-4f,Mathf.Sin(Time.time*.8f+motionOffset)*4f,-sway*.5f);
        int foot=gait>=0f?1:-1;
        if(moving && foot!=lastGroundedFoot && Time.time>=nextFootRattle)
        {
            lastGroundedFoot=foot;nextFootRattle=Time.time+Random.Range(1.4f,2.3f);
            AadthiEncounterAudio.Play(transform.position,AadthiEncounterAudio.Cue.BoneHit,.12f);
        }
        ApplyGravity(moving?flat.normalized*(mountainWarrior?2.3f:2.65f):Vector3.zero);
    }
    void ApplyGravity(Vector3 velocity)
    {
        if(!motor || !motor.enabled)return;
        if(motor.isGrounded && verticalSpeed<0)verticalSpeed=-2f;
        verticalSpeed+=Physics.gravity.y*Time.deltaTime;
        motor.Move((velocity+Vector3.up*verticalSpeed)*Time.deltaTime);
    }
    public bool TakeHit(float damage)
    {
        if(IsDead || state==State.Rising || damage<=0f || float.IsNaN(damage))return false;
        AadthiEncounterAudio.Play(transform.position+Vector3.up,AadthiEncounterAudio.Cue.BoneHit,.8f);
        health=Mathf.Max(0f,health-damage);hitUntil=Time.time+.25f;
        if(healthBarFill)healthBarFill.anchorMax=new Vector2(health/MaximumHealth,1f);
        if(health<=0f && healthBarCanvas)healthBarCanvas.enabled=false;
        if(health<=0f){AadthiEncounterAudio.Play(transform.position+Vector3.up,AadthiEncounterAudio.Cue.BoneDeath,.85f);state=State.Dead;stateStarted=Time.time;if(motor)motor.enabled=false;if(warriorModel)StartCoroutine(FallWarriorPreview());else BreakApart();}
        else {state=State.Recovering;stateStarted=Time.time;nextAttack=Time.time+.7f;torso.localRotation=Quaternion.Euler(-20f,0,0);}
        return true;
    }
    public bool TakeLightningHit()
    {
        bool hit=TakeHit(MaximumHealth*.5f);
        if(hit && !IsDead)shockUntil=Time.time+.5f;
        return hit;
    }
    void BreakApart()
    {
        // Release the anatomical meshes at their current pose as separate pieces.
        var fragments=new List<Transform>();
        foreach(var filter in figure.GetComponentsInChildren<MeshFilter>())
            if(filter.name=="Combined anatomy" && filter.sharedMesh)fragments.Add(filter.transform);
        var colliders=new List<Collider>();
        for(int i=0;i<fragments.Count;i++)
        {
            var fragment=fragments[i];fragment.SetParent(transform,true);
            var bounds=fragment.GetComponent<MeshFilter>().sharedMesh.bounds;
            var collider=fragment.gameObject.AddComponent<SphereCollider>();
            collider.center=bounds.center;
            collider.radius=Mathf.Clamp(Mathf.Min(bounds.extents.x,Mathf.Min(bounds.extents.y,bounds.extents.z)),.035f,.18f);
            foreach(var other in colliders)if(other)Physics.IgnoreCollision(collider,other,true);
            colliders.Add(collider);
            var player=hero?hero.GetComponent<Collider>():null;
            if(player)Physics.IgnoreCollision(collider,player,true);
            var body=fragment.gameObject.AddComponent<Rigidbody>();
            body.mass=.3f;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            Vector3 outward=fragment.position-(transform.position+Vector3.up);outward.y=0f;
            if(outward.sqrMagnitude<.01f)outward=transform.right*(i%2==0?1f:-1f);
            body.linearVelocity=outward.normalized*(.55f+(i%3)*.15f)+Vector3.up*(.35f+(i%4)*.08f);
            body.angularVelocity=new Vector3((i%3-1)*2f,(i%5-2)*1.3f,(i%4-1.5f)*1.7f);
        }
        Destroy(gameObject,8f);
    }
    public static bool TryStrike(Transform attacker,float reach,float damage)
    {
        if(!attacker)return false;
        AadthiDreadwoodSkeleton best=null;float nearest=reach;
        for(int i=Active.Count-1;i>=0;i--)
        {
            var enemy=Active[i];if(!enemy){Active.RemoveAt(i);continue;}if(enemy.IsDead || !enemy.HasEmerged)continue;
            Vector3 delta=enemy.transform.position-attacker.position,flat=Vector3.ProjectOnPlane(delta,Vector3.up);
            float distance=flat.magnitude;if(Mathf.Abs(delta.y)>1.8f || distance>=nearest || Vector3.Angle(attacker.forward,flat)>62f)continue;
            Vector3 origin=attacker.position+Vector3.up*.85f,end=enemy.transform.position+Vector3.up*.85f;bool clear=true;
            foreach(var hit in Physics.RaycastAll(origin,(end-origin).normalized,Vector3.Distance(origin,end),~0,QueryTriggerInteraction.Ignore))
                if(!hit.collider.transform.IsChildOf(attacker) && !hit.collider.transform.IsChildOf(enemy.transform)){clear=false;break;}
            if(clear){nearest=distance;best=enemy;}
        }
        return best && best.TakeHit(damage);
    }
    void OnDestroy(){foreach(var material in warriorMaterials)if(material)Destroy(material);Active.Remove(this);foreach(var f in GetComponentsInChildren<MeshFilter>(true))if(f.sharedMesh && f.sharedMesh.name.EndsWith(" combined"))Destroy(f.sharedMesh);if(bone)Destroy(bone);if(dark)Destroy(dark);if(metal)Destroy(metal);if(eyeGlow)Destroy(eyeGlow);}
}

