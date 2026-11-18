using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Re-run after placing more jungle trees. Only known solid source meshes qualify;
// transparent canopy cards, undergrowth, water and hazard triggers never qualify.
public static class JungleCollisionRules
{
    const string Folder="Assets/JungleEnvironment/CollisionRules";
    const string Child="Solid geometry - jungle collision rule";
    public static bool IsTree(MeshFilter f)
    {
        string asset=AssetDatabase.GetAssetPath(f.sharedMesh);
        return (asset.EndsWith("/ForestTree.fbx")&&f.sharedMesh.name=="BaseBark_diffuse")
            ||asset.EndsWith("/ButtressTreeTrunk.fbx")||asset.EndsWith("/BanyanTreeTrunk.fbx")
            ||(asset.StartsWith("Assets/JungleEnvironment/")&&f.sharedMesh.name.StartsWith("TwistedTree"));
    }
    static Mesh Reduced(Mesh source)
    {
        string path=Folder+"/"+source.name+"_solid.asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing)return existing;
        // Editor access keeps source imports/readability and all visual meshes unchanged.
        var vertices=source.vertices;var triangles=source.triangles;
        var lookup=new Dictionary<Vector3Int,int>();var welded=new List<Vector3>();var map=new int[vertices.Length];
        const float cell=.055f;
        for(int i=0;i<vertices.Length;i++){
            var v=vertices[i];var key=new Vector3Int(Mathf.RoundToInt(v.x/cell),Mathf.RoundToInt(v.y/cell),Mathf.RoundToInt(v.z/cell));
            if(!lookup.TryGetValue(key,out int index)){index=welded.Count;lookup.Add(key,index);welded.Add(v);}map[i]=index;
        }
        var faces=new List<int>();var unique=new HashSet<(int,int,int)>();
        for(int i=0;i<triangles.Length;i+=3){int a=map[triangles[i]],b=map[triangles[i+1]],c=map[triangles[i+2]];
            if(a==b||b==c||a==c||Vector3.Cross(welded[b]-welded[a],welded[c]-welded[a]).sqrMagnitude<1e-10f)continue;
            if(!unique.Add((a,b,c)))continue;faces.Add(a);faces.Add(b);faces.Add(c);
        }
        var result=new Mesh{name=source.name+" solid collision",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        result.SetVertices(welded);result.SetTriangles(faces,0);result.RecalculateBounds();
        AssetDatabase.CreateAsset(result,path);return result;
    }
    [MenuItem("Aadthi Marai/Collision/Apply jungle solid geometry rules")]
    public static string Main()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play before saving collision rules.");
        var scene=EditorSceneManager.GetActiveScene();if(!scene.path.EndsWith("JungleSanctuary.unity"))throw new Exception("Open JungleSanctuary first.");
        Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
        string backup=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"ChatGPT/game develop/JungleCollision/Backup");
        Directory.CreateDirectory(backup);string backupFile=Path.Combine(backup,"JungleSanctuary_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity");
        File.Copy(scene.path,backupFile,false);
        Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Fit solid jungle collision to trunks and roots");
        int added=0,disabled=0,rocks=0;var cache=new Dictionary<Mesh,Mesh>();
        var filters=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f=>f.gameObject.scene==scene&&f.sharedMesh&&!f.GetComponentInParent<CharacterController>()).ToArray();
        foreach(var f in filters){
            bool tree=IsTree(f);string asset=AssetDatabase.GetAssetPath(f.sharedMesh);
            bool rock=asset.EndsWith("/JungleRocks.fbx");
            bool log=asset.StartsWith("Assets/JungleEnvironment/Meshes/FallenTrunk");
            if(!tree&&!rock&&!log)continue;
            if(f.GetComponentInParent<Rigidbody>())continue;
            if(rock&&f.GetComponents<Collider>().Any(c=>c.enabled&&!c.isTrigger))continue;
            var child=f.transform.Find(Child);
            if(!child){var go=new GameObject(Child);Undo.RegisterCreatedObjectUndo(go,"Create solid jungle shape");go.layer=f.gameObject.layer;go.transform.SetParent(f.transform,false);child=go.transform;}
            var collider=child.GetComponent<MeshCollider>();if(!collider){collider=Undo.AddComponent<MeshCollider>(child.gameObject);added++;}
            Mesh mesh=f.sharedMesh;
            if(tree&&mesh.vertexCount>20000){if(!cache.TryGetValue(mesh,out var reduced)){reduced=Reduced(mesh);cache.Add(mesh,reduced);}mesh=reduced;}
            Undo.RecordObject(collider,"Fit solid shape");collider.sharedMesh=mesh;collider.convex=false;collider.isTrigger=false;collider.enabled=true;
            // Disable only obsolete trunk capsules, preserving them for Undo/inspection.
            if(tree){var root=asset.EndsWith("/ForestTree.fbx")?f.transform.parent:f.transform;
                foreach(var old in root.GetComponents<CapsuleCollider>())if(old.enabled&&!old.isTrigger){Undo.RecordObject(old,"Preserve old narrow trunk capsule");old.enabled=false;disabled++;}}
            if(rock)rocks++;
        }
        Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        return Newtonsoft.Json.JsonConvert.SerializeObject(new{addedSolidShapes=added,oldNarrowCapsulesDisabled=disabled,missingRockShapesAdded=rocks,meshReduction=cache.Select(k=>new{mesh=k.Key.name,sourceTriangles=k.Key.triangles.Length/3,solidTriangles=k.Value.triangles.Length/3}),backup=backupFile});
    }
}
