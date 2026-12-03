using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Visual-only outfit pass. Existing humanoid animation and equipment stay in control.
public sealed class AadthiExplorerOutfit : MonoBehaviour
{
    readonly List<Material> ownedMaterials=new List<Material>();
    readonly List<Mesh> ownedMeshes=new List<Mesh>();
    Transform chest,hips,leftLeg,rightLeg;
    Material scarf,cloth,leather;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;}
    static void Install(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="JungleSanctuary_Temple")return;
        var obj=new GameObject("Explorer outfit setup");SceneManager.MoveGameObjectToScene(obj,scene);
        obj.AddComponent<AadthiExplorerOutfitInstaller>();
    }
    public static bool Attach(AadthiHeroMovement hero)
    {
        if(!hero)return false;
        if(hero.GetComponent<AadthiExplorerOutfit>())return true;
        var animator=hero.animator;
        if(!animator || !animator.isHuman || !animator.GetBoneTransform(HumanBodyBones.Neck) || !animator.GetBoneTransform(HumanBodyBones.Hips))return false;
        hero.gameObject.AddComponent<AadthiExplorerOutfit>();return true;
    }
    void Awake()
    {
        var hero=GetComponent<AadthiHeroMovement>();
        var animator=hero?hero.animator:null;if(!animator || !animator.isHuman){enabled=false;return;}
        chest=animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest);
        hips=animator.GetBoneTransform(HumanBodyBones.Hips);
        leftLeg=animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);rightLeg=animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        var neck=animator.GetBoneTransform(HumanBodyBones.Neck);
        if(!chest || !hips || !neck){enabled=false;return;}
        Material reference=null,leatherReference=null;
        foreach(var renderer in GetComponentsInChildren<Renderer>(true))
        {
            var mats=renderer.sharedMaterials;bool changed=false;
            if(renderer.name=="Ivory shirt and riding trousers")
            {
                if(mats.Length>0 && mats[0]){reference=mats[0];mats[0]=Tint(mats[0],new Color(.28f,.25f,.23f),"Explorer dark shirt");changed=true;}
                if(mats.Length>1 && mats[1]){mats[1]=Tint(mats[1],new Color(.28f,.25f,.22f),"Explorer trousers");changed=true;}
            }
            else if(renderer.name=="Open front leather waistcoat")
            {
                if(mats.Length>0 && mats[0]){leatherReference=mats[0];mats[0]=Tint(mats[0],new Color(.38f,.28f,.22f),"Explorer leather vest");changed=true;}
            }
            if(changed)renderer.sharedMaterials=mats;
        }
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
        if(!shader)return;
        scarf=MakeFabric(reference,shader,new Color(.27f,.23f,.20f),"Explorer scarf fabric");
        cloth=MakeFabric(reference,shader,new Color(.27f,.20f,.16f),"Explorer waist fabric");
        leather=MakeFabric(leatherReference,shader,new Color(.42f,.32f,.24f),"Explorer pouch leather");
        BuildScarf(neck);
    }
    Material Tint(Material old,Color tint,string label)
    {
        var m=new Material(old){name=label};m.color=tint;ownedMaterials.Add(m);return m;
    }
    Material MakeFabric(Material reference,Shader shader,Color color,string name)
    {
        var m=reference?new Material(reference):new Material(shader);m.name=name;m.color=color;
        if(m.HasProperty("_Cull"))m.SetFloat("_Cull",0f);
        if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.1f);
        ownedMaterials.Add(m);return m;
    }
    // Folded, tapered cloth bands wrap the neck and shoulders and follow the chest.
    void BuildScarf(Transform neck)
    {
        Vector3 centre=transform.InverseTransformPoint(neck.position);
        var vertices=new List<Vector3>();var uvs=new List<Vector2>();var triangles=new List<int>();
        const int sides=64,rows=17;
        for(int r=0;r<rows;r++)for(int i=0;i<=sides;i++)
        {
            float v=(float)r/(rows-1),a=2f*Mathf.PI*i/sides;
            float folds=.004f*Mathf.Sin(a*3f+v*17f)+.003f*Mathf.Sin(a*7f-v*13f);
            float rx=Mathf.Lerp(.104f,.177f,v)+folds,rz=Mathf.Lerp(.092f,.153f,v)+folds;
            float front=Mathf.Pow(Mathf.Max(0,Mathf.Cos(a)),1.6f);
            float drape=front*v*v*.105f;
            float y=centre.y-.015f-v*.09f-drape+Mathf.Sin(a*2f+v*12f)*.004f;
            Vector3 local=centre+new Vector3(Mathf.Sin(a)*rx,y-centre.y,Mathf.Cos(a)*rz);
            vertices.Add(chest.InverseTransformPoint(transform.TransformPoint(local)));
            uvs.Add(new Vector2((float)i/sides*2f,v));
            if(r>0 && i>0)
            {
                int d=r*(sides+1)+i,c=d-1,b=d-(sides+1),a0=b-1;
                triangles.AddRange(new[]{a0,c,b,c,d,b});
            }
        }
        var mesh=new Mesh{name="Layered explorer scarf"};mesh.SetVertices(vertices);mesh.SetUVs(0,uvs);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();ownedMeshes.Add(mesh);
        var obj=new GameObject("Layered explorer scarf");obj.transform.SetParent(chest,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=scarf;
    }
    // Separate tapered front and side panels carry weights from hips to thighs.
    void BuildWaistLayers()
    {
        Vector3 centre=transform.InverseTransformPoint(hips.position);
        var verts=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();var weights=new List<BoneWeight>();
        AddPanel(centre,-.075f,.22f,.26f,.38f,1,verts,uv,triangles,weights);
        AddPanel(centre,.09f,.19f,.25f,.33f,2,verts,uv,triangles,weights);
        var mesh=new Mesh{name="Layered explorer waist cloth"};mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
        mesh.boneWeights=weights.ToArray();mesh.bindposes=new[]{hips.worldToLocalMatrix*transform.localToWorldMatrix,leftLeg.worldToLocalMatrix*transform.localToWorldMatrix,rightLeg.worldToLocalMatrix*transform.localToWorldMatrix};
        mesh.RecalculateNormals();mesh.RecalculateBounds();ownedMeshes.Add(mesh);
        var obj=new GameObject("Layered explorer waist cloth");obj.transform.SetParent(transform,false);
        var renderer=obj.AddComponent<SkinnedMeshRenderer>();renderer.sharedMesh=mesh;renderer.bones=new[]{hips,leftLeg,rightLeg};renderer.rootBone=hips;
        renderer.sharedMaterial=cloth;renderer.updateWhenOffscreen=true;
    }
    static void AddPanel(Vector3 centre,float offset,float width,float depth,float length,int leg,List<Vector3> verts,List<Vector2> uv,List<int> triangles,List<BoneWeight> weights)
    {
        const int cols=8,rows=9;int start=verts.Count;
        for(int r=0;r<rows;r++)for(int c=0;c<cols;c++)
        {
            float v=(float)r/(rows-1),u=(float)c/(cols-1),taper=Mathf.Lerp(1f,.75f,v);
            float x=offset+(u-.5f)*width*taper;
            float z=depth+Mathf.Sin(u*Mathf.PI*4f+v)*.008f*(.35f+v)-v*.018f;
            float y=.105f-v*length-(r==rows-1?(1f-Mathf.Abs(u-.5f)*2f)*.055f:0f);
            verts.Add(centre+new Vector3(x,y,z));uv.Add(new Vector2(u,v));
            float legWeight=Mathf.SmoothStep(0f,.65f,v);
            weights.Add(new BoneWeight{boneIndex0=0,weight0=1f-legWeight,boneIndex1=leg,weight1=legWeight});
            if(r>0 && c>0){int d=start+r*cols+c,a=d-cols-1,b=d-cols,cc=d-1;triangles.AddRange(new[]{a,cc,b,cc,d,b});}
        }
    }
    void OnDestroy(){foreach(var m in ownedMaterials)if(m)Destroy(m);foreach(var m in ownedMeshes)if(m)Destroy(m);}
}
public sealed class AadthiExplorerOutfitInstaller : MonoBehaviour
{
    IEnumerator Start()
    {
        while(true)
        {
            var hero=FindAnyObjectByType<AadthiHeroMovement>();
            if(hero && AadthiExplorerOutfit.Attach(hero)){Destroy(gameObject);yield break;}
            yield return new WaitForSeconds(.5f);
        }
    }
}
