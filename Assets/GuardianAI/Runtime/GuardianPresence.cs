using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AadthiMarai.GuardianAI
{
    public sealed class GuardianPresence : MonoBehaviour
    {
        public GuardianConversationUI conversation;
        Material bronze,glow;
        void Start()
        {
            if(transform.Find("GuardianVisual"))return;
            var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
            bronze=new Material(shader){color=new Color(.45f,.30f,.12f)};
            glow=new Material(Shader.Find("Sprites/Default")){color=new Color(1f,.67f,.20f,.8f)};
            var visual=new GameObject("GuardianVisual").transform;visual.SetParent(transform,false);
            var prefab=Resources.Load<GameObject>("RoyalRoom/Guardian");
            if(prefab)
            {
                var body=Instantiate(prefab,visual,false);body.name="Ancient King stone guardian";
                foreach(var c in body.GetComponentsInChildren<Collider>(true))Destroy(c);
                var renderers=body.GetComponentsInChildren<Renderer>();
                if(renderers.Length>0)
                {
                    var b=renderers[0].bounds;for(int i=1;i<renderers.Length;i++)b.Encapsulate(renderers[i].bounds);
                    float scale=2.5f/Mathf.Max(.1f,b.size.y);body.transform.localScale*=scale;
                    var bottom=new Vector3(b.center.x,b.min.y,b.center.z);body.transform.position+=transform.position+(Vector3.up*.22f)-bottom;
                    // Recompute after uniform scaling so the model's feet sit on the plinth.
                    b=renderers[0].bounds;for(int i=1;i<renderers.Length;i++)b.Encapsulate(renderers[i].bounds);
                    body.transform.position+=transform.position+Vector3.up*.22f-new Vector3(b.center.x,b.min.y,b.center.z);
                }
            }
            else
            {
                var body=GameObject.CreatePrimitive(PrimitiveType.Capsule);body.name="Guardian silhouette";body.transform.SetParent(visual,false);body.transform.localPosition=Vector3.up*1.45f;body.GetComponent<Renderer>().sharedMaterial=bronze;Destroy(body.GetComponent<Collider>());
            }
            var plinth=GameObject.CreatePrimitive(PrimitiveType.Cylinder);plinth.name="Bronze guardian plinth";plinth.transform.SetParent(visual,false);plinth.transform.localPosition=Vector3.up*.1f;plinth.transform.localScale=new Vector3(1.45f,.1f,1.45f);plinth.GetComponent<Renderer>().sharedMaterial=bronze;
            var halo=new GameObject("Royal memory halo").AddComponent<LineRenderer>();halo.transform.SetParent(visual,false);halo.useWorldSpace=false;halo.loop=true;halo.positionCount=80;halo.startWidth=halo.endWidth=.023f;halo.sharedMaterial=glow;
            for(int i=0;i<80;i++){float a=i*Mathf.PI*2/80;halo.SetPosition(i,new Vector3(Mathf.Cos(a)*.56f,2.35f+Mathf.Sin(a)*.56f,.16f));}
            var lightObject=new GameObject("Guardian ember light");lightObject.transform.SetParent(visual,false);lightObject.transform.localPosition=new Vector3(0,2f,-.8f);
            var lamp=lightObject.AddComponent<Light>();lamp.type=LightType.Point;lamp.color=new Color(1f,.58f,.22f);lamp.intensity=2.3f;lamp.range=5f;lamp.shadows=LightShadows.None;
            var blocker=gameObject.AddComponent<CapsuleCollider>();blocker.radius=.42f;blocker.height=2.6f;blocker.center=Vector3.up*1.3f;
        }
        void OnDestroy(){if(bronze)Destroy(bronze);if(glow)Destroy(glow);}
    }

    public sealed class GuardianTempleInstaller : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.name!="JungleSanctuary_Temple")return;
            var settings=Resources.Load<GuardianSettings>("GuardianAI/GuardianSettings");
            if(!settings || !settings.installInTemple || Object.FindAnyObjectByType<GuardianTempleInstaller>())return;
            var host=new GameObject("AADTHI - Ancient King conversation");SceneManager.MoveGameObjectToScene(host,scene);host.AddComponent<GuardianTempleInstaller>();
        }
        IEnumerator Start()
        {
            // Allow the gate's Start to finish building its puzzle pillars.
            yield return null;
            AadthiTempleDoor door=null;
            for(int attempt=0;attempt<40;attempt++)
            {
                foreach(var candidate in Object.FindObjectsByType<AadthiTempleDoor>())if(candidate.GetComponent<AadthiTempleOuterGatePuzzle>()){door=candidate;break;}
                if(door)break;yield return new WaitForSeconds(.25f);
            }
            if(!door)yield break;
            var prefab=Resources.Load<GameObject>("GuardianAI/GuardianConversation");if(!prefab)yield break;
            // Keep the 3.2 m talk zone clear of the gate's 1.65 m pillar zone.
            Vector3 p=door.transform.TransformPoint(new Vector3(-door.halfWidth*.6f,0,-11f));
            if(!Physics.Raycast(p+Vector3.up*8f,Vector3.down,out var ground,30f,~0,QueryTriggerInteraction.Ignore) || ground.normal.y<.7f || Mathf.Abs(ground.point.y-door.transform.position.y)>2.5f)yield break;
            p.y=ground.point.y;
            var npc=new GameObject("Ancient King Guardian");npc.transform.SetParent(transform,false);npc.transform.position=p;npc.transform.rotation=door.transform.rotation*Quaternion.Euler(0,180f,0);
            var root=Instantiate(prefab,transform,false);var ui=root.GetComponent<GuardianConversationUI>();ui.guardian=npc.transform;
            var presence=npc.AddComponent<GuardianPresence>();presence.conversation=ui;
        }
    }
}
