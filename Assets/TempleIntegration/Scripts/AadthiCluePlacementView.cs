using System.Collections.Generic;
using UnityEngine;

// One camera owner spans the hand placement, wall reaction and central reveal.
// The follow camera stays enabled and resumes from the final, safe viewpoint.
public sealed class AadthiCluePlacementView
{
    readonly Camera camera;
    readonly Transform hero, relic;
    readonly Vector3 socket, centre, heroStart, startPosition;
    readonly Quaternion startRotation;
    readonly float startFov,followHeight;
    readonly Vector3[] approach, revealPath;
    readonly List<Bounds> scenery=new List<Bounds>();
    Vector3[] returnPath;
    Vector3 wallShot, revealShot, returnPosition;
    Quaternion returnRotation;

    public AadthiCluePlacementView(Camera camera, Transform hero, Transform relic, Vector3 socket, Vector3 centre)
    {
        this.camera=camera;this.hero=hero;this.relic=relic;this.socket=socket;this.centre=centre;
        heroStart=hero.position;startPosition=camera.transform.position;startRotation=camera.transform.rotation;startFov=camera.fieldOfView;
        var follow=camera.GetComponent<AadthiFollowCamera>();
        followHeight=follow && follow.target==hero ? follow.targetHeight*Mathf.Abs(hero.lossyScale.y) : 1.3f;
        // Decorative chairs and tables do not all have physics colliders.
        // Their visible bounds must still keep the lens and the shot clear.
        foreach(var renderer in Object.FindObjectsByType<MeshRenderer>())
        {
            if(!renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.transform.IsChildOf(hero) || renderer.transform.IsChildOf(relic))continue;
            var bounds=renderer.bounds;
            if(bounds.SqrDistance(centre)>400f || (bounds.size.x>8f && bounds.size.z>8f))continue;
            scenery.Add(bounds);
        }
        // View the placing hand from the side of the recess inside the room.
        wallShot=ChooseShot(socket,new[]{new Vector3(-2.8f,1.2f,-2.6f),new Vector3(-2.8f,1.2f,2.6f),new Vector3(-1.6f,.35f,-3f),new Vector3(-1.6f,.35f,3f),new Vector3(-3.6f,1.6f,-2.6f)},true);
        // The carving faces west. Finish on that side so the relief is visible.
        revealShot=ChooseShot(centre+Vector3.up*.65f,new[]{new Vector3(-4f,1.6f,-1.3f),new Vector3(-4.3f,1.5f,1.4f),new Vector3(-3.5f,2.1f,0f)});
        approach=Route(IsClear(startPosition)?startPosition:wallShot,wallShot);
        revealPath=Route(wallShot,revealShot);
    }

    public void ShowInsertion(float time)
    {
        if(!camera || !hero)return;
        float t=Ease(0f,.75f,time);
        Vector3 position=Sample(approach,t);
        Quaternion rotation=Quaternion.Slerp(startRotation,Look(position,socket-Vector3.up*.08f),t);
        // A clipped starting view is abandoned before the hands begin moving.
        if(!IsClear(startPosition))rotation=Look(position,socket-Vector3.up*.08f);
        Apply(position,rotation,Mathf.Lerp(startFov,43f,t));
    }

    public void ShowReveal(float time,float duration)
    {
        if(!camera || !hero)return;
        float pan=Ease(1.35f,4.4f,time);
        Vector3 position=Sample(revealPath,pan);
        Vector3 focus=Vector3.Lerp(socket-Vector3.up*.08f,centre+Vector3.up*.65f,pan);
        Quaternion rotation=Look(position,focus);
        float fov=Mathf.Lerp(43f,49f,pan);
        float back=Ease(duration-1.45f,duration,time);
        if(back>0f)
        {
            if(returnPath==null)PlanReturn();
            position=Sample(returnPath,back);
            rotation=Quaternion.Slerp(rotation,returnRotation,back);
            fov=Mathf.Lerp(fov,startFov,back);
        }
        // A restrained rumble does not move the lens through a nearby surface.
        float shake=Ease(2.3f,3.2f,time)*(1f-Ease(8.1f,9.4f,time));
        Quaternion tremor=Quaternion.Euler(Mathf.Sin(time*19f)*.16f*shake,0f,Mathf.Sin(time*23f)*.12f*shake);
        Apply(position,rotation*tremor,fov);
    }

    public void Restore(AadthiFollowCamera follow)
    {
        if(!camera)return;
        if(!hero){camera.fieldOfView=startFov;return;}
        if(returnPath==null)PlanReturn();
        Apply(returnPosition,returnRotation,startFov);
        if(follow)follow.ResumeCinematicView(returnPosition,returnRotation);
    }

    void PlanReturn()
    {
        Vector3 delta=hero?hero.position-heroStart:Vector3.zero;
        returnPosition=startPosition+delta;
        Vector3 focus=hero.position+Vector3.up*followHeight;
        if(!IsClear(returnPosition))
        {
            returnPosition=ChooseShot(focus,new[]{new Vector3(-3f,1.4f,-2f),new Vector3(-3f,1.4f,2f),new Vector3(-4f,1.6f,0f)});
        }
        returnRotation=Look(returnPosition,focus);
        returnPath=Route(revealShot,returnPosition);
    }

    void Apply(Vector3 position,Quaternion rotation,float fov)
    {
        camera.transform.SetPositionAndRotation(position,rotation);camera.fieldOfView=fov;
    }
    static Quaternion Look(Vector3 position,Vector3 focus)=>Quaternion.LookRotation((focus-position).normalized,Vector3.up);
    static float Ease(float a,float b,float time)=>Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,time));

    Vector3 ChooseShot(Vector3 focus,Vector3[] offsets,bool showHand=false)
    {
        foreach(Vector3 offset in offsets)
        {
            Vector3 position=focus+offset;
            if(IsClear(position) && AimClear(position,focus) && (!showHand || HandVisible(position,focus)))return position;
        }
        // Search the open central aisle if furniture occupies a preferred shot.
        for(int i=0;i<12;i++)
        {
            Vector3 position=focus+Quaternion.Euler(0f,i*30f,0f)*new Vector3(-3f,1.5f,0f);
            if(IsClear(position) && AimClear(position,focus) && (!showHand || HandVisible(position,focus)))return position;
        }
        return focus+Vector3.left*2f+Vector3.up*2f;
    }

    bool HandVisible(Vector3 position,Vector3 focus)
    {
        for(int i=1;i<20;i++)
        {
            Vector3 point=Vector3.Lerp(position,focus,i/20f);
            Vector3 body=hero.position+Vector3.up*Mathf.Clamp(point.y-hero.position.y,.4f,1.8f);
            if(Vector3.Distance(point,body)<.48f)return false;
        }
        return true;
    }

    bool Ignore(Collider collider)=>!collider || (hero && collider.transform.IsChildOf(hero)) || (relic && collider.transform.IsChildOf(relic));
    bool AimClear(Vector3 position,Vector3 focus)
    {
        // The recess sits on the wall surface: its supporting wall is the
        // intended end of the view, rather than an intervening obstruction.
        Vector3 delta=focus-position;
        return GeometryClear(position,focus-delta.normalized*Mathf.Min(.22f,delta.magnitude),.08f);
    }
    bool GeometryClear(Vector3 a,Vector3 b,float radius)
    {
        Vector3 delta=b-a;if(delta.sqrMagnitude<.0001f)return true;
        foreach(var hit in Physics.SphereCastAll(a,radius,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore))
            if(!Ignore(hit.collider))return false;
        var ray=new Ray(a,delta.normalized);
        foreach(var original in scenery){var bounds=original;bounds.Expand(radius*2f);if(bounds.IntersectRay(ray,out float entry) && entry<delta.magnitude)return false;}
        return true;
    }
    public bool IsClear(Vector3 position)
    {
        if(hero)
        {
            Vector3 feet=hero.position;
            Vector3 closest=feet+Vector3.up*Mathf.Clamp(position.y-feet.y,.35f,2.2f);
            if(Vector3.Distance(position,closest)<.85f)return false;
        }
        foreach(var collider in Physics.OverlapSphere(position,.25f,~0,QueryTriggerInteraction.Ignore))
            if(!Ignore(collider))return false;
        foreach(var original in scenery){var bounds=original;bounds.Expand(.5f);if(bounds.Contains(position))return false;}
        return true;
    }
    bool PathClear(Vector3 a,Vector3 b)
    {
        if(!IsClear(a) || !IsClear(b) || !GeometryClear(a,b,.25f))return false;
        int samples=Mathf.CeilToInt(Vector3.Distance(a,b)/.2f);
        for(int i=1;i<samples;i++)if(!IsClear(Vector3.Lerp(a,b,(float)i/samples)))return false;
        return true;
    }
    Vector3[] Route(Vector3 start,Vector3 end)
    {
        if(PathClear(start,end))return new[]{start,end};
        // Visibility graph confined to the aisle between the pillar rows.
        var nodes=new List<Vector3>{start,end};
        foreach(float x in new[]{-95f,-100f,-105f,-109f})
            foreach(float z in new[]{513f,517f,521f})
            {
                Vector3 node=new Vector3(x,4.3f,z);
                if(IsClear(node))nodes.Add(node);
            }
        int count=nodes.Count;var cost=new float[count];var previous=new int[count];var visited=new bool[count];
        for(int i=0;i<count;i++){cost[i]=float.PositiveInfinity;previous[i]=-1;}cost[0]=0f;
        for(int iteration=0;iteration<count;iteration++)
        {
            int current=-1;float best=float.PositiveInfinity;
            for(int i=0;i<count;i++)if(!visited[i] && cost[i]<best){current=i;best=cost[i];}
            if(current<0 || current==1)break;visited[current]=true;
            for(int next=0;next<count;next++)
            {
                float candidate=cost[current]+Vector3.Distance(nodes[current],nodes[next]);
                if(visited[next] || candidate>=cost[next] || !PathClear(nodes[current],nodes[next]))continue;
                cost[next]=candidate;previous[next]=current;
            }
        }
        // An obstructed route uses a safe cut instead of crossing solid geometry.
        if(previous[1]<0)return new[]{end};
        var route=new List<Vector3>();for(int at=1;at>=0;at=previous[at])route.Add(nodes[at]);route.Reverse();return route.ToArray();
    }
    static Vector3 Sample(Vector3[] path,float t)
    {
        if(path.Length==1)return path[0];
        float total=0f;for(int i=1;i<path.Length;i++)total+=Vector3.Distance(path[i-1],path[i]);
        float remaining=Mathf.Clamp01(t)*total;
        for(int i=1;i<path.Length;i++)
        {
            float length=Vector3.Distance(path[i-1],path[i]);
            if(remaining<=length)return Vector3.Lerp(path[i-1],path[i],length>.001f?remaining/length:1f);
            remaining-=length;
        }
        return path[path.Length-1];
    }
}
