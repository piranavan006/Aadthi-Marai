using UnityEngine;
using UnityEngine.SceneManagement;

// Keep the mountain pass enclosed after the bear opens its two gate leaves.
public sealed class AadthiMountainGateEnclosure : MonoBehaviour
{
    const string RootName="AADTHI - complete mountain gateway";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;}
    static void Install(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="JungleSanctuary_Temple")return;
        foreach(var root in scene.GetRootGameObjects())if(root.name==RootName)return;
        var go=new GameObject(RootName);SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<AadthiMountainGateEnclosure>();
    }
    void Start()
    {
        var encounter=FindAnyObjectByType<MountainBoarEncounter>();
        if(!encounter||!encounter.gateVisual||!encounter.gateVisualRight||!encounter.passBarrier)return;
        var barrier=encounter.passBarrier.GetComponent<BoxCollider>();if(!barrier)return;
        var sample=encounter.gateVisual.GetComponentInChildren<Renderer>(true);if(!sample||!sample.sharedMaterial)return;
        Material wood=sample.sharedMaterial;
        Vector3 left=encounter.gateVisual.position,right=encounter.gateVisualRight.position;
        if(left.x>right.x){var swap=left;left=right;right=swap;}
        float z=(left.z+right.z)*.5f, gateBase=(left.y+right.y)*.5f;
        // A lintel and solid timber side fences make the opening clear from both sides.
        Timber("Mountain gate overhead beam",new Vector3((left.x+right.x)*.5f,gateBase+4.7f,z),new Vector3(right.x-left.x+1.0f,.45f,.65f),wood);
        Fence(left.x,-1,z,gateBase,wood);Fence(right.x,1,z,gateBase,wood);
        // Match the original locked barrier's world span, but leave the two leaves'
        // central opening free when the bear has been defeated.
        var tr=barrier.transform;Vector3 c=tr.TransformPoint(barrier.center);
        float scaleX=Mathf.Abs(tr.lossyScale.x),scaleY=Mathf.Abs(tr.lossyScale.y),scaleZ=Mathf.Abs(tr.lossyScale.z);
        float min=c.x-barrier.size.x*scaleX*.5f,max=c.x+barrier.size.x*scaleX*.5f;
        float leftEnd=left.x-.30f,rightStart=right.x+.30f;
        AddSideCollider("Mountain gate left boundary",min,leftEnd,c.y,c.z,barrier.size.y*scaleY,barrier.size.z*scaleZ);
        AddSideCollider("Mountain gate right boundary",rightStart,max,c.y,c.z,barrier.size.y*scaleY,barrier.size.z*scaleZ);
    }
    void Fence(float start,int direction,float z,float fallback,Material wood)
    {
        const int count=38;const float spacing=.57f;
        for(int i=1;i<=count;i++)
        {
            float x=start+direction*i*spacing;float y=GroundHeight(x,z,fallback);
            float height=4.2f+(i%4)*.08f;
            Timber("Mountain palisade stake",new Vector3(x,y+height*.5f,z),new Vector3(.30f,height,.36f),wood);
        }
        for(int section=0;section<4;section++)
        {
            float x0=start+direction*(section*count*spacing/4f),x1=start+direction*((section+1)*count*spacing/4f);
            float mid=(x0+x1)*.5f,y=GroundHeight(mid,z,fallback);
            for(int rail=0;rail<2;rail++)Timber("Mountain palisade cross rail",new Vector3(mid,y+.95f+rail*2.1f,z-.23f),new Vector3(Mathf.Abs(x1-x0)+.2f,.20f,.22f),wood);
        }
    }
    static float GroundHeight(float x,float z,float fallback)
    {
        var hits=Physics.RaycastAll(new Vector3(x,60f,z),Vector3.down,100f,~0,QueryTriggerInteraction.Ignore);
        float best=float.NegativeInfinity;
        foreach(var hit in hits)
            if((hit.collider is TerrainCollider || hit.collider.name=="Closed walking mountain collision")&&hit.point.y>best)best=hit.point.y;
        return float.IsNegativeInfinity(best)?fallback:best;
    }
    void Timber(string name,Vector3 position,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(transform,false);
        go.transform.position=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;
        Destroy(go.GetComponent<Collider>());
    }
    void AddSideCollider(string name,float min,float max,float y,float z,float height,float depth)
    {
        if(max<=min)return;
        var go=new GameObject(name,typeof(BoxCollider));go.transform.SetParent(transform,false);
        go.transform.position=new Vector3((min+max)*.5f,y,z);
        go.GetComponent<BoxCollider>().size=new Vector3(max-min,height,Mathf.Max(.55f,depth));
    }
}
