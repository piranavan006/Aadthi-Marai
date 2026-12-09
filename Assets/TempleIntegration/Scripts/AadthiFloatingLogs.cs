using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// New fallen trees enter upstream and leave downstream. Individual trees never
// jump back to the start; a player can remain aboard as they drift away.
[DefaultExecutionOrder(450)]
public sealed class AadthiFloatingLogs : MonoBehaviour
{
    const float Centre = -615f, CrossingZ = 20f, WaterY = .65f;
    const float SpawnZ = -42f, ExitZ = 82f, Speed = 1f;
    const float Spacing = 8.5f, GateZ = CrossingZ + 2.8f;
    static readonly float[] LaneOffsets = { -1.55f, 0f, 1.55f };

    sealed class FloatingTree
    {
        public Transform root, wake;
        public BoxCollider surface;
        public int lane, id;
        public float phase, length;
        public bool stopped;
    }
    readonly List<FloatingTree> trees = new List<FloatingTree>();
    readonly List<Material> barkMaterials = new List<Material>();
    readonly System.Random random = new System.Random();
    Material wakeMaterial;
    Transform handle, handleGrip, wheel, gate;
    LineRenderer liftChain;
    Vector3 handlePosition, wheelPosition;
    bool handleTaken, handleFitted, gateStarted, installing, turning, ownsMovement;
    float installElapsed, approachStarted, reachWeight;
    const float CrankRadius = .38f;
    const float WheelHeight = 1.75f;
    AadthiKatanaGrip wheelGrip;
    float wheelProgress, gateProgress, fittedAt;
    float nextTurnSound;
    AadthiForestRiver river;
    AadthiHeroMovement hero;
    CharacterController motor;
    int entrySide, nextId;
    public bool IsReady => trees.Count >= 3 && trees[0].root;
    int CollectedLanes()
    {
        bool[] collected=new bool[LaneOffsets.Length];
        foreach(var tree in trees)
            if(tree.root && tree.stopped && tree.root.position.z>CrossingZ-2f)collected[tree.lane]=true;
        int count=0;foreach(bool lane in collected)if(lane)count++;
        return count;
    }

    public void Initialize(AadthiForestRiver owner, Material bark, Material stone, Material iron)
    {
        river = owner;
        BuildLogGate(bark, stone, iron);
        var wakeShader = Shader.Find("Sprites/Default");
        if (wakeShader) wakeMaterial = new Material(wakeShader) { color = new Color(.74f, .88f, .85f, .34f) };
        if (bark)
        {
            Color baseColor = bark.color;
            foreach (float shade in new[] { .76f, .88f, 1f, 1.10f })
            {
                var variation = new Material(bark);
                variation.name = "Fallen tree bark variation";
                variation.color = new Color(baseColor.r * shade, baseColor.g * shade, baseColor.b * shade, baseColor.a);
                barkMaterials.Add(variation);
            }
        }
        // Seed an existing stream so the crossing works immediately on arrival.
        for (int lane = 0; lane < 3; lane++)
        {
            float z = SpawnZ + lane * 1.7f;
            while (z < ExitZ)
            {
                SpawnTree(lane, z);
                z += Spacing + NextFloat(-.8f, .8f);
            }
        }
    }

    // Lift a slotted stone rack from below the current: the open spaces
    // between the masonry bars let water pass but hold the wider trunks.
    void BuildLogGate(Material wood, Material stone, Material iron)
    {
        float gateX=RiverX(GateZ);
        gate=new GameObject("Rising slotted stone log barrier").transform;
        gate.SetParent(transform,false);gate.position=new Vector3(gateX,-2f,GateZ);
        for(int i=0;i<14;i++)
        {
            float x=-6.05f+i*.93f;
            var bar=Part("Weathered stone pier",PrimitiveType.Cube,gate,new Vector3(x,1.04f,0),new Vector3(.70f,2.08f,.50f),stone,true);
            bar.transform.localRotation=Quaternion.Euler(0,(i%3-1)*1.3f,0);
            var cap=Part("Carved stone cap",PrimitiveType.Cube,gate,new Vector3(x,2.11f,0),new Vector3(.76f,.16f,.58f),stone,false);
        }
        Part("Barrier top beam",PrimitiveType.Cube,gate,new Vector3(0,2.15f,0),new Vector3(12.8f,.18f,.58f),stone,false);
        // A hand wheel on the starting bank, with a clearly missing grip.
        float bankX=Centre-9.5f, bankZ=CrossingZ+4f;
        float bankY=GroundHeight(bankX,bankZ,1.15f);
        var baseRoot=new GameObject("Stone gate wheel mechanism").transform;
        baseRoot.SetParent(transform,false);baseRoot.position=new Vector3(bankX,bankY,bankZ);
        Part("Old stone winch pedestal",PrimitiveType.Cube,baseRoot,new Vector3(0,.48f,0),new Vector3(.85f,.96f,.75f),stone,true);
        Part("Winch mounting plate",PrimitiveType.Cube,baseRoot,new Vector3(0,1.02f,0),new Vector3(.94f,.15f,.78f),stone,false);
        Part("Raised winch support",PrimitiveType.Cube,baseRoot,new Vector3(0,1.25f,-.07f),new Vector3(.30f,.40f,.35f),stone,false);
        wheel=new GameObject("Turnable hand wheel").transform;wheel.SetParent(baseRoot,false);
        wheel.localPosition=new Vector3(0,WheelHeight,-.42f);wheelPosition=wheel.position;
        Part("Iron wheel hub",PrimitiveType.Sphere,wheel,Vector3.zero,new Vector3(.22f,.22f,.16f),iron,false);
        var socket=Part("Empty crank socket",PrimitiveType.Cylinder,wheel,new Vector3(CrankRadius,0,-.06f),new Vector3(.16f,.035f,.16f),iron,false);
        socket.transform.localRotation=Quaternion.Euler(90f,0,0);
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.PI*2f/12f;
            var rim=Part("Wooden wheel rim",PrimitiveType.Cube,wheel,new Vector3(Mathf.Cos(a)*.64f,Mathf.Sin(a)*.64f,0),new Vector3(.36f,.10f,.12f),wood,false);
            rim.transform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg+90f);
            if(i%2==0){var spoke=Part("Wheel spoke",PrimitiveType.Cube,wheel,new Vector3(Mathf.Cos(a)*.31f,Mathf.Sin(a)*.31f,0),new Vector3(.58f,.075f,.09f),wood,false);spoke.transform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg);}
        }
        // Rusted chain visually connects the wheel to the lifting rack.
        var chainObject=new GameObject("Chain from wheel to stone barrier",typeof(LineRenderer));chainObject.transform.SetParent(transform,false);
        var chain=chainObject.GetComponent<LineRenderer>();liftChain=chain;chain.sharedMaterial=iron;chain.startWidth=chain.endWidth=.055f;
        chain.positionCount=3;chain.useWorldSpace=true;
        chain.SetPosition(0,wheelPosition+Vector3.up*.35f);chain.SetPosition(1,new Vector3(Centre-7.0f,2.2f,GateZ));chain.SetPosition(2,new Vector3(gateX-6.0f,2.2f,GateZ));
        float hx=Centre-11.4f,hz=CrossingZ-5.6f,hy=GroundHeight(hx,hz,1.15f);
        handlePosition=new Vector3(hx,hy+.07f,hz);
        handle=new GameObject("Missing wheel crank handle").transform;handle.SetParent(transform,false);handle.position=handlePosition;
        handle.localRotation=Quaternion.Euler(0,0,90f);
        // A removable winch grip: shaped timber with metal collars and a
        // narrower mounting pin. Its centre is also the player's grip target.
        Part("Turned wooden grip",PrimitiveType.Cylinder,handle,new Vector3(0,-.03f,0),new Vector3(.125f,.145f,.125f),wood,false);
        Part("Rounded outer grip end",PrimitiveType.Sphere,handle,new Vector3(0,-.175f,0),new Vector3(.125f,.065f,.125f),wood,false);
        Part("Inner iron collar",PrimitiveType.Cylinder,handle,new Vector3(0,.12f,0),new Vector3(.15f,.025f,.15f),iron,false);
        Part("Outer iron collar",PrimitiveType.Cylinder,handle,new Vector3(0,-.145f,0),new Vector3(.145f,.018f,.145f),iron,false);
        Part("Wheel socket pin",PrimitiveType.Cylinder,handle,new Vector3(0,.21f,0),new Vector3(.075f,.075f,.075f),iron,false);
        handleGrip=new GameObject("Hand grip centre").transform;
        handleGrip.SetParent(handle,false);handleGrip.localPosition=new Vector3(0,-.03f,0);
    }
    GameObject Part(string name,PrimitiveType shape,Transform parent,Vector3 position,Vector3 scale,Material material,bool solid)
    {
        var obj=GameObject.CreatePrimitive(shape);obj.name=name;obj.transform.SetParent(parent,false);
        obj.transform.localPosition=position;obj.transform.localScale=scale;
        if(material)obj.GetComponent<Renderer>().sharedMaterial=material;
        if(!solid){var col=obj.GetComponent<Collider>();if(col)Destroy(col);}
        return obj;
    }
    static float GroundHeight(float x,float z,float fallback)
    {
        var hits=Physics.RaycastAll(new Vector3(x,30f,z),Vector3.down,45f,~0,QueryTriggerInteraction.Ignore);
        float best=float.NegativeInfinity;
        foreach(var hit in hits)if(hit.collider is TerrainCollider && hit.normal.y>.4f && hit.point.y>best)best=hit.point.y;
        return float.IsNegativeInfinity(best)?fallback:best;
    }
    static bool Pressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current!=null && Keyboard.current.fKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.F);
#else
        return false;
#endif
    }
    static bool Holding()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current!=null && Keyboard.current.fKey.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.F);
#else
        return false;
#endif
    }
    static bool Near(Vector3 a,Vector3 b,float range)
    {
        return Mathf.Abs(a.y-b.y)<2.4f && Vector3.ProjectOnPlane(a-b,Vector3.up).sqrMagnitude<range*range;
    }
    void ReleaseWheelMovement()
    {
        if(ownsMovement && hero) hero.CinematicMovementLocked=false;
        ownsMovement=false; turning=false;
    }
    bool ClaimWheelMovement()
    {
        if(!hero || !motor || !motor.enabled || hero.IsDead || hero.IsKatanaDrawn || hero.IsKatanaBusy) return false;
        if(hero.CinematicMovementLocked && !ownsMovement) return false;
        hero.CinematicMovementLocked=true; ownsMovement=true; return true;
    }
    bool ApproachWheel()
    {
        // Close enough that the hand can reach the full turning circle.
        Vector3 side=wheel.parent.right;
        Vector3 target=wheel.position-wheel.forward*.60f;
        // Let the body shift modestly as the grip travels around the wheel.
        // A fixed shoulder cannot reach every point of the circle naturally.
        if(turning && handleGrip && hero.animator && hero.animator.isHuman)
        {
            var shoulder=hero.animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if(shoulder)
            {
                float gripSide=Vector3.Dot(handleGrip.position-wheel.position,side);
                float shoulderSide=Vector3.Dot(shoulder.position-hero.transform.position,side);
                target+=side*Mathf.Clamp(gripSide-shoulderSide,-.75f,.75f);
            }
        }
        Vector3 delta=Vector3.ProjectOnPlane(target-hero.transform.position,Vector3.up);
        if(delta.magnitude>.03f) motor.Move(Vector3.ClampMagnitude(delta,Time.deltaTime*1.8f));
        Vector3 facing=Vector3.ProjectOnPlane(wheel.position-hero.transform.position,Vector3.up);
        if(facing.sqrMagnitude>.001f) hero.transform.rotation=Quaternion.RotateTowards(hero.transform.rotation,Quaternion.LookRotation(facing),Time.deltaTime*270f);
        return delta.magnitude<.11f && (facing.sqrMagnitude<.001f || Vector3.Angle(hero.transform.forward,facing)<12f);
    }
    void UpdateMechanism()
    {
        if(!hero || hero.IsDead || !river){installing=false;ReleaseWheelMovement();return;}
        if(river.IsSolved && !gateStarted)
        {
            gateStarted=true;gateProgress=1f;wheelProgress=1f;handleTaken=handleFitted=true;
            installing=false;ReleaseWheelMovement();if(handle)handle.gameObject.SetActive(false);
        }
        Vector3 p=hero.transform.position;
        bool canInteract=!hero.UiInputBlocked && !AadthiGameSettings.MenuVisible;
        if(canInteract && !handleTaken && Near(p,handlePosition,2f) && Pressed())
        {
            handleTaken=true;
            if(handle)handle.SetParent(transform,true);
            AadthiEncounterAudio.Play(handlePosition,AadthiEncounterAudio.Cue.WoodBreak,.25f);
        }
        else if(canInteract && !installing && handleTaken && !handleFitted && Near(p,wheelPosition,2.3f) && Pressed() && ClaimWheelMovement())
        {
            installing=true;installElapsed=0f;approachStarted=Time.time;
        }
        if(installing)
        {
            if(!canInteract || !motor || !motor.enabled || hero.IsKatanaDrawn || hero.IsKatanaBusy){installing=false;ReleaseWheelMovement();}
            else if(ApproachWheel())
            {
                installElapsed+=Time.deltaTime;
                if(installElapsed>=1.1f)
                {
                    handleFitted=true;fittedAt=Time.time;installing=false;
                    if(handle){handle.SetParent(wheel,false);handle.localPosition=new Vector3(CrankRadius,0,-.14f);handle.localRotation=Quaternion.Euler(90f,0,0);}
                    AadthiEncounterAudio.Play(wheelPosition,AadthiEncounterAudio.Cue.StoneTurn,.35f);ReleaseWheelMovement();
                }
            }
            else if(Time.time-approachStarted>3f){installing=false;ReleaseWheelMovement();}
        }
        bool wantsTurn=canInteract && handleFitted && !gateStarted && Time.time>fittedAt+.15f && Near(p,wheelPosition,2.3f) && Holding();
        bool ready=false;
        if(wantsTurn && ClaimWheelMovement())
        {
            if(!turning)approachStarted=Time.time;
            turning=true;ready=ApproachWheel();
            if(!ready && Time.time-approachStarted>3f) ReleaseWheelMovement();
            // First reach and close the hand; only then rotate the handle.
            if(ready && reachWeight>=.98f)
            {
                wheelProgress=Mathf.Min(1f,wheelProgress+Time.deltaTime/4f);wheel.Rotate(0,0,-90f*Time.deltaTime,Space.Self);
                if(Time.time>=nextTurnSound){nextTurnSound=Time.time+.8f;AadthiEncounterAudio.Play(wheelPosition,AadthiEncounterAudio.Cue.StoneTurn,.3f);}
                if(wheelProgress>=1f){gateStarted=true;ReleaseWheelMovement();}
            }
        }
        else if(turning) ReleaseWheelMovement();
        reachWeight=Mathf.MoveTowards(reachWeight,(installing && installElapsed>0f)||turning&&ready ? 1f:0f,Time.deltaTime*4f);
        ApplyWheelHand();
        if(gate)
        {
            gateProgress=Mathf.MoveTowards(gateProgress,wheelProgress,Time.deltaTime);
            var pos=gate.position;pos.y=Mathf.Lerp(-2f,.05f,Mathf.SmoothStep(0f,1f,gateProgress));gate.position=pos;
            if(liftChain)liftChain.SetPosition(2,gate.position+new Vector3(-6f,2.2f,0));
        }
    }
    void ApplyWheelHand()
    {
        if(!hero.animator || !hero.animator.isHuman) return;
        if(!wheelGrip) wheelGrip=hero.animator.GetComponent<AadthiKatanaGrip>();
        if(!wheelGrip) wheelGrip=hero.animator.gameObject.AddComponent<AadthiKatanaGrip>();
        bool hasGrip=wheelGrip.Bind(hero.animator);
        if(reachWeight>0f && handle && wheel)
        {
            var upper=hero.animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            var lower=hero.animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            var hand=hero.animator.GetBoneTransform(HumanBodyBones.RightHand);
            if(upper && lower && hand)
            {
                Vector3 target=installing ? wheel.TransformPoint(new Vector3(CrankRadius,0,-.17f)) : (handleGrip ? handleGrip.position : handle.position);
                // Recompute the palm offset after each arm adjustment so the
                // actual palm, not just the wrist, follows the rotating grip.
                for(int pass=0;pass<7;pass++)
                {
                    Vector3 wristTarget=target-(hasGrip ? wheelGrip.Center-hand.position : Vector3.zero);
                    Vector3 shoulder=upper.position,to=wristTarget-shoulder;
                    float l1=Vector3.Distance(shoulder,lower.position),l2=Vector3.Distance(lower.position,hand.position);
                    if(to.sqrMagnitude<.0001f || l1<.001f || l2<.001f) break;
                    float d=Mathf.Clamp(to.magnitude,.001f,l1+l2-.01f);Vector3 dir=to.normalized;
                    float along=(l1*l1-l2*l2+d*d)/(2f*d),bend=Mathf.Sqrt(Mathf.Max(0f,l1*l1-along*along));
                    Vector3 hint=Vector3.ProjectOnPlane(-hero.transform.up*.6f+hero.transform.right*.55f,dir).normalized;
                    if(hint.sqrMagnitude<.001f)hint=Vector3.ProjectOnPlane(hero.transform.forward,dir).normalized;
                    Vector3 elbow=shoulder+dir*along+hint*bend;
                    upper.rotation=Quaternion.Slerp(upper.rotation,Quaternion.FromToRotation(lower.position-shoulder,elbow-shoulder)*upper.rotation,reachWeight);
                    lower.rotation=Quaternion.Slerp(lower.rotation,Quaternion.FromToRotation(hand.position-lower.position,shoulder+dir*d-lower.position)*lower.rotation,reachWeight);
                    if(hasGrip)
                    {
                        Vector3 shaft=installing ? wheel.forward : handle.up;
                        if(Vector3.Dot(wheelGrip.Axis,shaft)<0f) shaft=-shaft;
                        Quaternion aligned=Quaternion.FromToRotation(wheelGrip.Axis,shaft)*hand.rotation;
                        hand.rotation=Quaternion.RotateTowards(hand.rotation,aligned,35f*reachWeight);
                    }
                }
            }
        }
        if(hasGrip && ((handleTaken&&!handleFitted&&!hero.IsKatanaDrawn)||turning)) wheelGrip.Apply(1f);
    }
    void UpdateCarriedHandle()
    {
        if(!handleTaken || handleFitted || !handle || !hero)return;
        if(wheelGrip && wheelGrip.Bind(hero.animator))
        {
            handle.rotation=wheelGrip.SwordRotation;
            handle.position=wheelGrip.Center-handle.rotation*new Vector3(0,-.03f,0);
        }
        else {handle.position=hero.transform.position+hero.transform.right*.42f+Vector3.up*1.05f;handle.rotation=hero.transform.rotation;}
    }
    float NextFloat(float min, float max) => min + (float)random.NextDouble() * (max - min);
    static float RiverX(float z) => Centre + 1.5f * Mathf.Sin((z - CrossingZ) * .025f);

    void SpawnTree(int lane, float z)
    {
        int id = ++nextId;
        float width = NextFloat(1.45f, 1.60f), length = NextFloat(2.3f, 2.8f);
        var root = new GameObject("Fallen tree " + id);
        root.transform.SetParent(transform, false);
        root.transform.position = new Vector3(RiverX(z) + LaneOffsets[lane], WaterY + .18f, z);
        var tree = new FloatingTree { root = root.transform, lane = lane, id = id, phase = NextFloat(0f, 6.28f), length = length };
        Material bark = barkMaterials.Count > 0 ? barkMaterials[random.Next(barkMaterials.Count)] : null;

        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Bark covered fallen trunk";
        trunk.transform.SetParent(root.transform, false);
        trunk.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        trunk.transform.localScale = new Vector3(width, length * .5f, width);
        if (bark) trunk.GetComponent<Renderer>().sharedMaterial = bark;
        Destroy(trunk.GetComponent<Collider>());

        // Vary each tree's length, thickness, bark shade, and broken branches.
        int branches = random.Next(1, 4);
        for (int stub = 0; stub < branches; stub++)
        {
            var limb = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            limb.name = "Broken branch stub";
            limb.transform.SetParent(root.transform, false);
            float side = (stub & 1) == 0 ? -1f : 1f;
            limb.transform.localPosition = new Vector3(side * width * .40f, .08f, NextFloat(-length * .35f, length * .35f));
            limb.transform.localRotation = Quaternion.Euler(NextFloat(-20f, 20f), 0f, side * -65f);
            limb.transform.localScale = new Vector3(.14f, NextFloat(.2f, .34f), .14f);
            if (bark) limb.GetComponent<Renderer>().sharedMaterial = bark;
            Destroy(limb.GetComponent<Collider>());
        }
        var surface = root.AddComponent<BoxCollider>();
        surface.center = new Vector3(0f, width * .25f, 0f);
        surface.size = new Vector3(width * .88f, width * .5f, length - .1f);
        tree.surface = surface;
        if (wakeMaterial)
        {
            var wake = new GameObject("Water wake around log");
            wake.transform.SetParent(root.transform, false);
            var line = wake.AddComponent<LineRenderer>();
            line.sharedMaterial = wakeMaterial;
            line.useWorldSpace = false; line.loop = true; line.positionCount = 40;
            line.widthMultiplier = .035f; line.startColor = line.endColor = new Color(.82f, .94f, .92f, .4f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows = false;
            for (int p = 0; p < line.positionCount; p++)
            {
                float a = p * Mathf.PI * 2f / line.positionCount;
                line.SetPosition(p, new Vector3(Mathf.Cos(a) * width * .60f, 0f, Mathf.Sin(a) * (length * .5f + .2f)));
            }
            tree.wake = wake.transform;
        }
        trees.Add(tree);
    }

    void LateUpdate()
    {
        if (!hero) { hero = FindAnyObjectByType<AadthiHeroMovement>(); if (hero) motor = hero.GetComponent<CharacterController>(); }
        if (!river) return;
        UpdateMechanism();
        UpdateCarriedHandle();
        if (hero && !hero.IsDead && entrySide == 0 && Mathf.Abs(hero.transform.position.z - CrossingZ) < 5f)
        {
            float dx = hero.transform.position.x - Centre;
            if (Mathf.Abs(dx) > 7.5f && Mathf.Abs(dx) < 14f) entrySide = dx < 0 ? -1 : 1;
        }
        float[] firstUpstream = { float.MaxValue, float.MaxValue, float.MaxValue };
        // Process downstream trees first so that an incoming tree can stop
        // against the tree immediately in front in the very same frame.
        trees.Sort((a, b) => (a.root ? a.root.position.z : float.MinValue).CompareTo(b.root ? b.root.position.z : float.MinValue));
        // The top beam starts below the stream. It begins catching trunks as
        // soon as it emerges through the water, not only when fully raised.
        bool barrierCatchesLogs = gate && gateProgress > 0f && gate.position.y + 2.24f >= WaterY;
        for (int i = trees.Count - 1; i >= 0; i--)
        {
            var tree = trees[i];
            if (!tree.root || !tree.surface) { trees.RemoveAt(i); continue; }
            bool occupied = IsStandingOn(tree.surface);
            Vector3 before = tree.root.position;
            Vector3 next = before;
            if (barrierCatchesLogs && !tree.stopped && before.z < GateZ)
            {
                // Account for the front face of the .58-wide top beam as well
                // as the visible length of the trunk.
                float limit=GateZ-tree.length*.5f-.30f;
                foreach(var other in trees)
                    if(other!=tree && other.root && other.stopped && other.lane==tree.lane && other.root.position.z>before.z)
                        limit=Mathf.Min(limit,other.root.position.z-(tree.length+other.length)*.5f-.03f);
                float moving=before.z+Speed*Time.deltaTime;
                if(moving>=limit){next.z=limit;tree.stopped=true;}
                else next.z=moving;
            }
            else if(!tree.stopped) next.z += Speed * Time.deltaTime;
            next.x = RiverX(next.z) + LaneOffsets[tree.lane];
            next.y = WaterY + .18f + Mathf.Sin(Time.time * 1.4f + tree.phase) * .035f;
            tree.root.position = next;
            if (tree.wake)
            {
                tree.wake.position = new Vector3(next.x, WaterY + .025f, next.z);
                float swell = 1f + .025f * Mathf.Sin(Time.time * 1.7f + tree.phase);
                tree.wake.localScale = new Vector3(swell, 1f, swell);
            }
            if (occupied && motor && motor.enabled) motor.Move(next - before);
            bool heroNearby = hero && Mathf.Abs(hero.transform.position.x - next.x) < 2f &&
                              Mathf.Abs(hero.transform.position.z - next.z) < 3f && hero.transform.position.y < WaterY + 4f;
            if (next.z > ExitZ && !occupied && !heroNearby)
            {
                Destroy(tree.root.gameObject);
                trees.RemoveAt(i);
            }
            else firstUpstream[tree.lane] = Mathf.Min(firstUpstream[tree.lane], next.z);
        }
        for (int lane = 0; lane < 3; lane++)
            if (firstUpstream[lane] > SpawnZ + Spacing) SpawnTree(lane, SpawnZ);

        if (hero && !hero.IsDead && entrySide != 0 && CollectedLanes()==LaneOffsets.Length && !river.IsSolved)
        {
            Vector3 p = hero.transform.position;
            if ((p.x - Centre) * entrySide < -7.6f && Mathf.Abs(p.z - CrossingZ) < 5f && p.y > WaterY + .2f)
                river.CompleteFloatingCrossing();
        }
    }

    bool IsStandingOn(BoxCollider surface)
    {
        if (!hero || hero.IsDead || !motor || !motor.enabled || !hero.HasGroundSupport) return false;
        Bounds foot = motor.bounds, deck = surface.bounds;
        float yGap = foot.min.y - deck.max.y;
        return yGap > -.08f && yGap < .16f && foot.center.x > deck.min.x - .1f && foot.center.x < deck.max.x + .1f &&
               foot.center.z > deck.min.z - .1f && foot.center.z < deck.max.z + .1f;
    }

    public string Hint
    {
        get
        {
            if(!hero)return "ஆற்றங்கரையில் உள்ள சக்கரத்தைக் கவனியுங்கள்.";
            Vector3 p=hero.transform.position;
            if(!handleTaken)return Near(p,handlePosition,2f)?"[F] சக்கரத்தின் கைப்பிடியை எடுங்கள்.":"சக்கரத்தில் கைப்பிடி இல்லை. அருகிலுள்ள பாதையில் அதைத் தேடுங்கள்.";
            if(installing)return "கைப்பிடியைச் சக்கரத்தில் பொருத்துகிறீர்கள்...";
            if(!handleFitted && hero.IsKatanaDrawn)return "கைப்பிடியைப் பொருத்த வாளை உறையில் வையுங்கள்.";
            if(!handleFitted)return Near(p,wheelPosition,2.3f)?"[F] கைப்பிடியைச் சக்கரத்தில் பொருத்துங்கள்.":"கைப்பிடியுடன் ஆற்றங்கரையிலுள்ள சக்கரத்திற்குச் செல்லுங்கள்.";
            if(!gateStarted)return Near(p,wheelPosition,2.3f)?"[F] அழுத்திப் பிடித்துச் சக்கரத்தைச் சுழற்றுங்கள். கல் தடுப்பு உயரும்.":"சக்கரத்தின் அருகில் சென்று [F] அழுத்திப் பிடித்துச் சுழற்றுங்கள்.";
            if(gateProgress<.8f)return "கல் தடுப்பு உயர்கிறது; நீர் அதன் இடைவெளிகளில் பாயும்.";
            int lanes=CollectedLanes();
            if(lanes<LaneOffsets.Length)return "தடுப்பில் மரக்கட்டைகள் சேருகின்றன ("+lanes+" / 3). சற்றுக் காத்திருங்கள்.";
            return "மரக்கட்டைகள் சேர்ந்துவிட்டன! அவற்றில் [SPACE] அழுத்தித் தாவி அக்கரையை அடையுங்கள்.";
        }
    }
    void OnDisable() { installing=false;ReleaseWheelMovement(); }
    void OnDestroy() { ReleaseWheelMovement();if (wakeMaterial) Destroy(wakeMaterial); foreach (var mat in barkMaterials) if (mat) Destroy(mat); }
}
