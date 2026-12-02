using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// The main mandapam is a ruined shelter: small roof breaches admit daylight.
public sealed class AadthiTempleRuinAtmosphere : MonoBehaviour
{
    const string RootName="AADTHI - ruined temple daylight";
    static readonly Vector3[] Breaches={new Vector3(-260f,0f,301f),new Vector3(-255f,0f,322f),new Vector3(-265f,0f,345f),new Vector3(-273f,0f,309f),new Vector3(-247f,0f,313f),new Vector3(-275f,0f,338f),new Vector3(-246f,0f,348f)};
    readonly List<Light> sceneLamps=new List<Light>();
    readonly List<Light> suns=new List<Light>();
    readonly List<float> sunLevels=new List<float>();
    readonly List<Mesh> generatedMeshes=new List<Mesh>();
    readonly List<Vector3> openings=new List<Vector3>();
    readonly List<Renderer> openedRoofRenderers=new List<Renderer>();
    readonly List<Collider> openedRoofColliders=new List<Collider>();
    readonly Mesh[] rockMeshes=new Mesh[4];
    readonly List<Renderer> hallTinted=new List<Renderer>();
    readonly List<MaterialPropertyBlock> hallOriginalBlocks=new List<MaterialPropertyBlock>();
    readonly List<Color> hallColors=new List<Color>();
    readonly List<Renderer> visionHidden=new List<Renderer>();
    readonly List<Renderer> brokenOriginalRenderers=new List<Renderer>();
    readonly List<Collider> brokenOriginalColliders=new List<Collider>();
    readonly List<Renderer> existingRuinRenderers=new List<Renderer>();
    readonly List<Collider> visionHiddenColliders=new List<Collider>();
    bool visionActive;
    Transform ruinedArchitecture;
    Material crackMaterial;
    Mesh brokenColumnMesh;
    AadthiHeroMovement hero;
    Material beamMaterial;
    Texture2D beamTexture;
    Material lightPoolMaterial;
    Texture2D lightPoolTexture;
    bool darkening;
    AmbientMode originalAmbientMode;
    Color originalAmbient,originalSky,originalEquator,originalGround;
    float originalIntensity;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;}
    static void Install(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="JungleSanctuary_Temple")return;
        foreach(var root in scene.GetRootGameObjects())if(root.name==RootName)return;
        var go=new GameObject(RootName);SceneManager.MoveGameObjectToScene(go,scene);
        go.AddComponent<AadthiTempleRuinAtmosphere>();
    }
    void Start()
    {
        hero=FindAnyObjectByType<AadthiHeroMovement>();
        var area=GameObject.Find("Temple_Area");
        var roof=area?area.transform.Find("Complete stone roof - sealed halls and cloisters"):null;
        if(!roof){Debug.LogWarning("Temple ruin daylight: main roof not found.");return;}
        var used=new HashSet<Transform>();
        Material stone=null;
        foreach(var target in Breaches)
        {
            Transform nearest=null;float distance=float.PositiveInfinity;
            foreach(Transform slab in roof)
            {
                if(slab.name!="Main mandapam continuous fitted stone slab" || used.Contains(slab))continue;
                Vector3 p=slab.position;float d=(new Vector2(p.x-target.x,p.z-target.z)).sqrMagnitude;
                if(d<distance){distance=d;nearest=slab;}
            }
            if(!nearest || distance>80f)continue;
            used.Add(nearest);
            var renderer=nearest.GetComponent<Renderer>();
            if(renderer){if(!stone)stone=renderer.sharedMaterial;renderer.enabled=false;openedRoofRenderers.Add(renderer);}
            var collider=nearest.GetComponent<Collider>();if(collider)collider.enabled=false;
            Vector3 opening=nearest.position;
            openings.Add(opening);
            AddDaylight(opening);
            AddBrokenRim(opening,stone,used.Count);
        }
        Physics.SyncTransforms();
        OpenOverlappingRoofLayers();
        if(stone){AddFallenStone(stone);AddBrokenColumns(stone);BuildDamagedHall(area,stone);}
        FindExistingRuins(area);
        TintHallSurfaces(area);
        // Only old, stationary lights in this hall are extinguished. The hero's
        // carried torch is outside this set and continues to work normally.
        foreach(var lamp in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if(lamp.type==LightType.Directional || lamp.transform.IsChildOf(transform))continue;
            if(hero && lamp.transform.IsChildOf(hero.transform))continue;
            Vector3 p=lamp.transform.position;
            if(p.x>-304f && p.x<-216f && p.z>279f && p.z<390f && p.y<18f && lamp.enabled)
            {lamp.enabled=false;sceneLamps.Add(lamp);}
        }
    }
    void TintHallSurfaces(GameObject area)
    {
        if(!area)return;
        foreach(var renderer in area.GetComponentsInChildren<MeshRenderer>(false))
        {
            var bounds=renderer.bounds;var p=bounds.center;
            if(!renderer.enabled || p.x<=-286f || p.x>=-234f || p.z<=284f || p.z>=370f || p.y>=16f || bounds.size.x>70f || bounds.size.z>70f)continue;
            if(renderer.sharedMaterials.Length!=1)continue;
            var mat=renderer.sharedMaterial;
            if(!mat || !mat.HasProperty("_BaseColor"))continue;
            var before=new MaterialPropertyBlock();renderer.GetPropertyBlock(before);
            Color source=before.GetColor("_BaseColor");if(source.a<=0f)source=mat.GetColor("_BaseColor");
            hallTinted.Add(renderer);hallOriginalBlocks.Add(before);hallColors.Add(source);
        }
        ApplyHallTint(true);
    }
    void ApplyHallTint(bool dark)
    {
        for(int i=0;i<hallTinted.Count;i++)
        {
            var renderer=hallTinted[i];if(!renderer)continue;
            if(!dark){renderer.SetPropertyBlock(hallOriginalBlocks[i]);continue;}
            var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);
            Color colour=hallColors[i];colour.r*=.60f;colour.g*=.60f;colour.b*=.60f;
            block.SetColor("_BaseColor",colour);block.SetColor("_Color",colour);renderer.SetPropertyBlock(block);
        }
    }
    public void SetPastVision(bool active)
    {
        if(active==visionActive)return;visionActive=active;
        ApplyHallTint(!active);
        if(active)
        {
            visionHidden.Clear();
            if(ruinedArchitecture)ruinedArchitecture.gameObject.SetActive(false);
            foreach(var r in brokenOriginalRenderers)if(r)r.enabled=true;
            foreach(var c in brokenOriginalColliders)if(c)c.enabled=true;
            foreach(var r in GetComponentsInChildren<MeshRenderer>(true))
                if(r.enabled && (r.name=="Weathered fallen temple stone" || r.name=="Fallen weathered column fragment" || r.name=="Surviving broken roof" || r.name=="Dusty sun shaft" || r.name=="Sunlight across temple floor")){r.enabled=false;visionHidden.Add(r);}
            visionHiddenColliders.Clear();
            var seen=new HashSet<Collider>();
            foreach(var r in existingRuinRenderers)
            {
                if(!r || !r.enabled)continue;
                r.enabled=false;visionHidden.Add(r);
                foreach(var c in r.GetComponents<Collider>())
                    if(c && c.enabled && seen.Add(c)){c.enabled=false;visionHiddenColliders.Add(c);}
            }
            foreach(var r in openedRoofRenderers)if(r)r.enabled=true;
        }
        else
        {
            foreach(var r in openedRoofRenderers)if(r)r.enabled=false;
            foreach(var r in visionHidden)if(r)r.enabled=true;
            visionHidden.Clear();
            foreach(var c in visionHiddenColliders)if(c)c.enabled=true;
            visionHiddenColliders.Clear();
            foreach(var r in brokenOriginalRenderers)if(r)r.enabled=false;
            foreach(var c in brokenOriginalColliders)if(c)c.enabled=false;
            if(ruinedArchitecture)ruinedArchitecture.gameObject.SetActive(true);
        }
        Physics.SyncTransforms();
    }
    void Update()
    {
        // The vision owns its own temporary lighting until it has finished.
        // Entering the hall during it must not replace that with ruin lighting.
        if(visionActive)return;
        if(!hero)hero=FindAnyObjectByType<AadthiHeroMovement>();
        Vector3 p=hero?hero.transform.position:Vector3.zero;
        bool inside=hero && p.x>-304f && p.x<-216f && p.z>279f && p.z<390f && p.y<15f;
        if(inside && !darkening)EnterHall();
        else if(!inside && darkening)RestoreEnvironment();
    }
    void EnterHall()
    {
        originalAmbientMode=RenderSettings.ambientMode;originalAmbient=RenderSettings.ambientLight;
        originalSky=RenderSettings.ambientSkyColor;originalEquator=RenderSettings.ambientEquatorColor;
        originalGround=RenderSettings.ambientGroundColor;originalIntensity=RenderSettings.ambientIntensity;
        suns.Clear();sunLevels.Clear();
        foreach(var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if(light.type==LightType.Directional){suns.Add(light);sunLevels.Add(light.intensity);light.intensity*=.38f;}
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.30f,.28f,.25f,1f);
        RenderSettings.ambientIntensity=1f;darkening=true;
    }
    void RestoreEnvironment()
    {
        if(!darkening)return;
        for(int i=0;i<suns.Count;i++)if(suns[i])suns[i].intensity=sunLevels[i];
        RenderSettings.ambientMode=originalAmbientMode;RenderSettings.ambientIntensity=originalIntensity;
        RenderSettings.ambientLight=originalAmbient;RenderSettings.ambientSkyColor=originalSky;
        RenderSettings.ambientEquatorColor=originalEquator;RenderSettings.ambientGroundColor=originalGround;
        darkening=false;
    }
    void AddDaylight(Vector3 opening)
    {
        var obj=new GameObject("Daylight through broken roof");obj.transform.SetParent(transform,false);
        obj.transform.position=new Vector3(opening.x,opening.y-.8f,opening.z);
        obj.transform.rotation=Quaternion.Euler(90f,0f,0f);
        var light=obj.AddComponent<Light>();light.type=LightType.Spot;
        light.color=new Color(1f,.88f,.68f);light.intensity=25f;light.range=18f;
        light.spotAngle=38f;light.shadows=LightShadows.None;
        AddShaft(obj.transform.position);
        AddLightPool(new Vector3(opening.x,2.895f,opening.z));
    }
    void AddLightPool(Vector3 position)
    {
        if(!lightPoolMaterial)
        {
            var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");if(!shader)return;
            lightPoolMaterial=new Material(shader){name="Diffuse sunlight on old stone"};
            lightPoolTexture=new Texture2D(64,64,TextureFormat.RGBA32,false){name="Soft broken sunlight"};
            var pixels=new Color[64*64];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {
                float dx=(x-31.5f)/31.5f,dz=(y-31.5f)/31.5f;
                float edge=Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dz*dz));
                float alpha=Mathf.SmoothStep(0f,1f,edge)*.24f;
                pixels[y*64+x]=new Color(1f,.86f,.62f,alpha);
            }
            lightPoolTexture.SetPixels(pixels);lightPoolTexture.Apply();
            if(lightPoolMaterial.HasProperty("_BaseMap"))lightPoolMaterial.SetTexture("_BaseMap",lightPoolTexture);
            if(lightPoolMaterial.HasProperty("_MainTex"))lightPoolMaterial.SetTexture("_MainTex",lightPoolTexture);
            if(lightPoolMaterial.HasProperty("_Surface"))lightPoolMaterial.SetFloat("_Surface",1f);
            if(lightPoolMaterial.HasProperty("_SrcBlend"))lightPoolMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            if(lightPoolMaterial.HasProperty("_DstBlend"))lightPoolMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            if(lightPoolMaterial.HasProperty("_ZWrite"))lightPoolMaterial.SetFloat("_ZWrite",0f);
            if(lightPoolMaterial.HasProperty("_Cull"))lightPoolMaterial.SetFloat("_Cull",0f);
            lightPoolMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");lightPoolMaterial.renderQueue=(int)RenderQueue.Transparent;
        }
        var mesh=new Mesh{name="Diffuse sunlight pool"};
        mesh.vertices=new[]{new Vector3(-3f,0,-3f),new Vector3(3f,0,-3f),new Vector3(-3f,0,3f),new Vector3(3f,0,3f)};
        mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};
        mesh.colors=new[]{Color.white,Color.white,Color.white,Color.white};mesh.triangles=new[]{0,2,1,1,2,3};mesh.RecalculateBounds();generatedMeshes.Add(mesh);
        var go=new GameObject("Sunlight across temple floor");go.transform.SetParent(transform,false);go.transform.position=position;
        go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=lightPoolMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
    }
    void OpenOverlappingRoofLayers()
    {
        // The scene has an older roof and moss layer above the newer slabs.
        // Split only the pieces over the selected openings so that the sky is
        // actually visible, retaining the rest of the roof and its collision.
        var layers=new Dictionary<Collider,List<Vector3>>();
        foreach(var opening in openings)
        {
            foreach(var hit in Physics.RaycastAll(opening-Vector3.up*2f,Vector3.up,12f,~0,QueryTriggerInteraction.Ignore))
            {
                var c=hit.collider;
                if(c.name!="Ancient mandapam roof slab" && c.name!="Moss-covered roof layer")continue;
                if(!layers.TryGetValue(c,out var holes)){holes=new List<Vector3>();layers.Add(c,holes);}
                holes.Add(opening);
            }
        }
        foreach(var pair in layers)
        {
            var original=pair.Key;var renderer=original.GetComponent<Renderer>();
            if(!renderer || !renderer.sharedMaterial)continue;
            Bounds bounds=original.bounds;
            if(bounds.size.x<1f || bounds.size.z<1f || bounds.size.y>6f)continue;
            var xs=new List<float>{bounds.min.x,bounds.max.x};var zs=new List<float>{bounds.min.z,bounds.max.z};
            const float halfOpening=2.5f;
            foreach(var hole in pair.Value)
            {
                xs.Add(Mathf.Clamp(hole.x-halfOpening,bounds.min.x,bounds.max.x));
                xs.Add(Mathf.Clamp(hole.x+halfOpening,bounds.min.x,bounds.max.x));
                zs.Add(Mathf.Clamp(hole.z-halfOpening,bounds.min.z,bounds.max.z));
                zs.Add(Mathf.Clamp(hole.z+halfOpening,bounds.min.z,bounds.max.z));
            }
            xs.Sort();zs.Sort();
            for(int x=0;x<xs.Count-1;x++)for(int z=0;z<zs.Count-1;z++)
            {
                float width=xs[x+1]-xs[x],depth=zs[z+1]-zs[z];if(width<.03f || depth<.03f)continue;
                float cx=(xs[x]+xs[x+1])*.5f,cz=(zs[z]+zs[z+1])*.5f;bool gap=false;
                foreach(var hole in pair.Value)if(Mathf.Abs(cx-hole.x)<halfOpening && Mathf.Abs(cz-hole.z)<halfOpening){gap=true;break;}
                if(gap)continue;
                var piece=GameObject.CreatePrimitive(PrimitiveType.Cube);piece.name="Surviving broken roof";
                piece.transform.SetParent(transform,false);piece.transform.position=new Vector3(cx,bounds.center.y,cz);
                piece.transform.localScale=new Vector3(width,bounds.size.y,depth);piece.layer=original.gameObject.layer;
                piece.GetComponent<Renderer>().sharedMaterial=renderer.sharedMaterial;
            }
            original.enabled=false;renderer.enabled=false;openedRoofColliders.Add(original);openedRoofRenderers.Add(renderer);
        }
    }
    void AddShaft(Vector3 top)
    {
        if(!beamMaterial)
        {
            var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if(!shader)return;
            beamMaterial=new Material(shader){name="Soft dusty daylight"};
            beamTexture=new Texture2D(64,128,TextureFormat.RGBA32,false){name="Soft daylight falloff"};
            var pixels=new Color[64*128];
            for(int y=0;y<128;y++)for(int x=0;x<64;x++)
            {
                float edge=1f-Mathf.Abs((x-31.5f)/31.5f);
                float height=1f-y/127f;
                float a=Mathf.SmoothStep(0f,1f,edge)*Mathf.SmoothStep(0f,.3f,height)*.12f;
                pixels[y*64+x]=new Color(1f,.9f,.72f,a);
            }
            beamTexture.SetPixels(pixels);beamTexture.Apply();
            if(beamMaterial.HasProperty("_BaseMap"))beamMaterial.SetTexture("_BaseMap",beamTexture);
            if(beamMaterial.HasProperty("_MainTex"))beamMaterial.SetTexture("_MainTex",beamTexture);
            if(beamMaterial.HasProperty("_Surface"))beamMaterial.SetFloat("_Surface",1f);
            if(beamMaterial.HasProperty("_SrcBlend"))beamMaterial.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            if(beamMaterial.HasProperty("_DstBlend"))beamMaterial.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            if(beamMaterial.HasProperty("_ZWrite"))beamMaterial.SetFloat("_ZWrite",0f);
            if(beamMaterial.HasProperty("_Cull"))beamMaterial.SetFloat("_Cull",0f);
            beamMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");beamMaterial.renderQueue=(int)RenderQueue.Transparent;
        }
        var mesh=new Mesh{name="Soft light shaft"};
        mesh.vertices=new[]{new Vector3(-1.2f,0,0),new Vector3(1.2f,0,0),new Vector3(-2.8f,-10.8f,0),new Vector3(2.8f,-10.8f,0)};
        mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};
        mesh.colors=new[]{Color.white,Color.white,Color.white,Color.white};mesh.triangles=new[]{0,1,2,1,3,2};mesh.RecalculateBounds();generatedMeshes.Add(mesh);
        for(int i=0;i<2;i++)
        {
            var go=new GameObject("Dusty sun shaft");go.transform.SetParent(transform,false);go.transform.position=top;
            go.transform.rotation=Quaternion.Euler(0f,i*90f,0f);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=beamMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
    }
    void AddBrokenRim(Vector3 opening,Material stone,int seed)
    {
        if(!stone)return;
        var random=new System.Random(381+seed);
        for(int i=0;i<9;i++)
        {
            float angle=i*Mathf.PI*2f/9f;
            Vector3 pos=opening+new Vector3(Mathf.Cos(angle)*2.9f,-.15f,Mathf.Sin(angle)*2.9f);
            AddRock(pos,new Vector3(.65f+(float)random.NextDouble(),.4f,.55f+(float)random.NextDouble()),stone,random);
        }
    }
    void AddFallenStone(Material stone)
    {
        var random=new System.Random(7843);
        for(int group=0;group<10;group++)
        {
            float x=-260f+(group%2==0?-1f:1f)*(11f+(group%3)*7f);
            float z=292f+(group/2)*12f;
            for(int i=0;i<5;i++)
            {
                Vector3 p=new Vector3(x+((float)random.NextDouble()-.5f)*2.5f,3.03f,z+((float)random.NextDouble()-.5f)*2.5f);
                float size=.3f+(float)random.NextDouble()*.55f;
                AddRock(p,new Vector3(size,size*.5f,size*.8f),stone,random);
            }
        }
    }
    void AddBrokenColumns(Material stone)
    {
        for(int i=0;i<4;i++)
        {
            float side=i%2==0?-1f:1f;
            var column=GameObject.CreatePrimitive(PrimitiveType.Cylinder);column.name="Fallen weathered column fragment";
            column.transform.SetParent(transform,false);
            column.transform.position=new Vector3(-260f+side*(13f+(i/2)*6f),3.12f,307f+(i/2)*27f);
            column.transform.rotation=Quaternion.Euler(88f,side*28f,0f);
            column.transform.localScale=new Vector3(.62f,1.35f,.62f);
            column.GetComponent<Renderer>().sharedMaterial=stone;
            var collider=column.GetComponent<Collider>();if(collider)Destroy(collider);
        }
    }
    void FindExistingRuins(GameObject area)
    {
        if(!area)return;
        var oldDamage=area.transform.Find("ANCIENT RUIN DAMAGE • fallen masonry and surface fractures");
        var dressing=area.transform.Find("ABANDONED TEMPLE DRESSING • roots leaves and fallen stone");
        foreach(var r in area.GetComponentsInChildren<MeshRenderer>(false))
        {
            if((oldDamage&&r.transform.IsChildOf(oldDamage)) || (dressing&&r.transform.IsChildOf(dressing)) || r.name=="Weathered fallen temple block")
                existingRuinRenderers.Add(r);
        }
    }
    void HideBrokenOriginal(Renderer renderer)
    {
        if(!renderer || !renderer.enabled)return;
        renderer.enabled=false;brokenOriginalRenderers.Add(renderer);
        foreach(var c in renderer.GetComponents<Collider>())
            if(c&&c.enabled){c.enabled=false;brokenOriginalColliders.Add(c);}
    }
    void BuildDamagedHall(GameObject area,Material stone)
    {
        ruinedArchitecture=new GameObject("Present day fractured hall").transform;
        ruinedArchitecture.SetParent(transform,false);
        brokenColumnMesh=CreateBrokenColumnMesh();
        var damagedPositions=new List<Vector3>();
        var random=new System.Random(24173);
        var renderers=area.GetComponentsInChildren<MeshRenderer>(false);
        foreach(var r in renderers)
        {
            if(r.name!="Ancient ring-carved granite pillar" || !r.enabled)continue;
            Vector3 p=r.bounds.center;
            if(p.x< -280f||p.x> -240f||p.z<294f||p.z>360f)continue;
            int row=Mathf.RoundToInt((p.z-296.2f)/8.8f);
            int col=p.x< -273f?0:p.x< -260f?1:p.x< -247f?2:3;
            bool damaged=col==1?row%2==0:col==2?row%2==1:(row+col)%3!=1;
            if(!damaged)continue;
            float bottom=r.bounds.min.y;
            damagedPositions.Add(p);HideBrokenOriginal(r);
            float height=1.55f+(float)random.NextDouble()*2.5f;
            var stump=new GameObject("Broken standing temple column",typeof(MeshFilter),typeof(MeshRenderer),typeof(CapsuleCollider));
            stump.transform.SetParent(ruinedArchitecture,false);stump.transform.position=new Vector3(p.x,bottom,p.z);
            stump.transform.rotation=Quaternion.Euler(0f,(float)random.NextDouble()*360f,0f);
            stump.transform.localScale=new Vector3(1.5f,height,1.5f);
            stump.GetComponent<MeshFilter>().sharedMesh=brokenColumnMesh;stump.GetComponent<Renderer>().sharedMaterial=stone;
            var c=stump.GetComponent<CapsuleCollider>();c.center=new Vector3(0f,.46f,0f);c.radius=.42f;c.height=.92f;
            float outward=p.x< -260f?-1f:1f;
            var fallen=new GameObject("Broken fallen temple column",typeof(MeshFilter),typeof(MeshRenderer));
            fallen.transform.SetParent(ruinedArchitecture,false);
            fallen.transform.position=new Vector3(p.x+outward*1.6f,3.35f,p.z+.45f);
            fallen.transform.rotation=Quaternion.Euler(0f,(float)random.NextDouble()*35f,-90f*outward);
            fallen.transform.localScale=new Vector3(1.15f,2.6f+(float)random.NextDouble()*1.8f,1.15f);
            fallen.GetComponent<MeshFilter>().sharedMesh=brokenColumnMesh;fallen.GetComponent<Renderer>().sharedMaterial=stone;
            for(int k=0;k<4;k++)
            {
                Vector3 pos=new Vector3(p.x+outward*(.8f+(float)random.NextDouble()*3f),2.98f,p.z+((float)random.NextDouble()-.5f)*3.2f);
                float size=.45f+(float)random.NextDouble()*.7f;
                AddRock(pos,new Vector3(size,size*.55f,size*.8f),stone,random,ruinedArchitecture);
            }
        }
        // A destroyed column cannot leave its carved capital floating above it.
        foreach(var r in renderers)
        {
            if(r.name!="Lotus corbel capital"||!r.enabled)continue;
            var p=r.bounds.center;
            foreach(var column in damagedPositions)
                if(Mathf.Abs(p.x-column.x)<1.1f&&Mathf.Abs(p.z-column.z)<1.1f){HideBrokenOriginal(r);break;}
        }
        AddFloorCracks(stone);
    }
    Mesh CreateBrokenColumnMesh()
    {
        const int sides=12;
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
        var random=new System.Random(8371);
        for(int i=0;i<sides;i++)
        {
            float a=i*Mathf.PI*2f/sides;float top=.72f+(float)random.NextDouble()*.28f;
            vertices.Add(new Vector3(Mathf.Cos(a)*.5f,0,Mathf.Sin(a)*.5f));
            vertices.Add(new Vector3(Mathf.Cos(a)*.5f,top,Mathf.Sin(a)*.5f));
            uv.Add(new Vector2(i/(float)sides,0));uv.Add(new Vector2(i/(float)sides,1));
        }
        int middle=vertices.Count;vertices.Add(new Vector3(0,.76f,0));uv.Add(new Vector2(.5f,.5f));
        for(int i=0;i<sides;i++)
        {
            int a=i*2,b=((i+1)%sides)*2;
            triangles.Add(a);triangles.Add(a+1);triangles.Add(b);triangles.Add(b);triangles.Add(a+1);triangles.Add(b+1);
            triangles.Add(middle);triangles.Add(b+1);triangles.Add(a+1);
        }
        var mesh=new Mesh{name="Jagged fractured stone column"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();generatedMeshes.Add(mesh);return mesh;
    }
    void AddFloorCracks(Material stone)
    {
        crackMaterial=new Material(stone){name="Dark weathered stone fractures"};
        var color=new Color(.065f,.055f,.045f,1f);crackMaterial.color=color;
        if(crackMaterial.HasProperty("_BaseColor"))crackMaterial.SetColor("_BaseColor",color);
        var vertices=new List<Vector3>();var indices=new List<int>();var uv=new List<Vector2>();var random=new System.Random(9471);
        for(int i=0;i<24;i++)
        {
            float x=-260f+(i%2==0?-1f:1f)*(5f+(i%4)*5.2f);
            Vector3 point=new Vector3(x,2.90f,291f+(i/2)*5.5f);
            float heading=(float)random.NextDouble()*Mathf.PI*2f;
            for(int segment=0;segment<5;segment++)
            {
                heading+=((float)random.NextDouble()-.5f)*.9f;
                Vector3 next=point+new Vector3(Mathf.Cos(heading),0,Mathf.Sin(heading))*(.45f+(float)random.NextDouble()*.65f);
                Vector3 side=Vector3.Cross(Vector3.up,(next-point).normalized)*(.025f+(float)random.NextDouble()*.035f);
                int n=vertices.Count;vertices.Add(point-side);vertices.Add(point+side);vertices.Add(next-side);vertices.Add(next+side);
                uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.up);uv.Add(Vector2.one);
                indices.Add(n);indices.Add(n+1);indices.Add(n+2);indices.Add(n+2);indices.Add(n+1);indices.Add(n+3);point=next;
            }
        }
        var mesh=new Mesh{name="Irregular cracks in the ancient floor"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();generatedMeshes.Add(mesh);
        var go=new GameObject("Cracked temple floor",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(ruinedArchitecture,false);
        go.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=crackMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;
    }
    void AddRock(Vector3 pos,Vector3 scale,Material stone,System.Random random,Transform parent=null)
    {
        int variant=random.Next(rockMeshes.Length);
        if(!rockMeshes[variant])rockMeshes[variant]=CreateRockMesh(variant);
        var go=new GameObject("Weathered fallen temple stone",typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(parent?parent:transform,false);go.transform.position=pos;go.transform.localScale=scale;
        go.transform.rotation=Quaternion.Euler((float)random.NextDouble()*35f,(float)random.NextDouble()*180f,(float)random.NextDouble()*25f);
        go.GetComponent<MeshFilter>().sharedMesh=rockMeshes[variant];
        go.GetComponent<Renderer>().sharedMaterial=stone;
    }
    Mesh CreateRockMesh(int seed)
    {
        var random=new System.Random(418+seed*91);var points=new Vector3[8];
        points[0]=new Vector3(-.5f,0,0);points[1]=new Vector3(.5f,0,0);
        for(int i=0;i<6;i++)
        {
            float angle=i*Mathf.PI/3f,radius=.4f+(float)random.NextDouble()*.13f;
            points[i+2]=new Vector3(((float)random.NextDouble()-.5f)*.16f,Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius);
        }
        var vertices=new Vector3[36];var triangles=new int[36];var uv=new Vector2[36];int n=0;
        for(int i=0;i<6;i++)for(int end=0;end<2;end++)
        {
            Vector3 a=points[end],b=points[2+i],c=points[2+(i+1)%6];
            if(Vector3.Dot(Vector3.Cross(b-a,c-a),(a+b+c)/3f)<0f){var swap=b;b=c;c=swap;}
            vertices[n]=a;vertices[n+1]=b;vertices[n+2]=c;
            uv[n]=Vector2.zero;uv[n+1]=Vector2.right;uv[n+2]=Vector2.up;
            triangles[n]=n;triangles[n+1]=n+1;triangles[n+2]=n+2;n+=3;
        }
        var mesh=new Mesh{name="Chipped temple stone"};mesh.vertices=vertices;mesh.triangles=triangles;mesh.uv=uv;
        mesh.RecalculateNormals();mesh.RecalculateBounds();generatedMeshes.Add(mesh);return mesh;
    }
    void OnDestroy()
    {
        if(visionActive)SetPastVision(false);
        ApplyHallTint(false);
        RestoreEnvironment();foreach(var lamp in sceneLamps)if(lamp)lamp.enabled=true;
        foreach(var r in openedRoofRenderers)if(r)r.enabled=true;
        foreach(var c in openedRoofColliders)if(c)c.enabled=true;
        foreach(var r in brokenOriginalRenderers)if(r)r.enabled=true;
        foreach(var c in brokenOriginalColliders)if(c)c.enabled=true;
        if(beamMaterial)Destroy(beamMaterial);if(beamTexture)Destroy(beamTexture);
        if(lightPoolMaterial)Destroy(lightPoolMaterial);if(lightPoolTexture)Destroy(lightPoolTexture);
        if(crackMaterial)Destroy(crackMaterial);
        foreach(var mesh in generatedMeshes)if(mesh)Destroy(mesh);
    }
}
