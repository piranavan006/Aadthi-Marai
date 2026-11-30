using UnityEngine;
// Retire the temporary temple-side puzzles, restoring the original clue room.
public sealed class AadthiEscapePuzzles : MonoBehaviour
{
    void OnEnable()
    {
        var hero=FindFirstObjectByType<AadthiHeroMovement>();
        if(hero && hero.transform.position.x>1900f && hero.transform.position.y>50f)
        {
            var cc=hero.GetComponent<CharacterController>();bool was=cc && cc.enabled;
            if(was)cc.enabled=false;hero.transform.position=new Vector3(-104f,1.02f,515.5f);if(was)cc.enabled=true;
        }
        var chamber=FindFirstObjectByType<AadthiClueChamberDoor>();
        var north=chamber?chamber.transform.Find("North wall"):null;
        if(north){var r=north.GetComponent<Renderer>();if(r)r.enabled=true;var c=north.GetComponent<Collider>();if(c)c.enabled=true;}
        foreach(string name in new[]{"Collapse blocked route and side passage","Wind tunnels and two record rooms"})
        {
            var obj=GameObject.Find(name);if(obj){obj.SetActive(false);Destroy(obj);}
        }
        Physics.SyncTransforms();Destroy(gameObject);
    }
}
