using System.Collections.Generic;
using UnityEngine;

// Runtime costume around the existing animated stone guardian. The original
// carved head and animated legs remain in place; no imported asset is modified.
[DisallowMultipleComponent]
public sealed class GuardianArmorAppearance : MonoBehaviour
{
    readonly List<Mesh> meshes = new List<Mesh>();
    readonly List<Material> materials = new List<Material>();
    readonly List<Renderer> hiddenCrown = new List<Renderer>();
    readonly Dictionary<Renderer, MaterialPropertyBlock> previousTint = new Dictionary<Renderer, MaterialPropertyBlock>();
    Transform costume;

    void Start()
    {
        var eyeParts = new List<Renderer>();
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r.name.StartsWith("Stone eye")) eyeParts.Add(r);
            // Replace the old tiered crown, while leaving the stone face and
            // original eyes visible for the battle's red-eye cue.
            if (r.name.StartsWith("Crown tier") || r.name.StartsWith("Crown bead band") || r.name.StartsWith("Crown finial") ||
                r.name.StartsWith("Carved moustache") || r.name.StartsWith("Mouth line") || r.name.StartsWith("Ear ornament") ||
                r.name.StartsWith("Carved neck torque") || r.name.StartsWith("Sacred medallion") || r.name.StartsWith("Carved pectoral") ||
                r.name.StartsWith("Warrior chest sash") || r.name.StartsWith("Second chest sash") || r.name.StartsWith("Chest armour border") ||
                r.name.StartsWith("Shoulder boss") || r.name.StartsWith("Nose bridge") || r.name.StartsWith("Heavy brow") ||
                r.name.StartsWith("Eye recess") || r.name.StartsWith("Carved hairline") || r.name.StartsWith("Carved hair lock"))
            { if (r.enabled) { hiddenCrown.Add(r); r.enabled = false; } }
            // Tone the original stone body down so bright temple light does not
            // make the old pale face and exposed limbs dominate the armor.
            if (!r.name.StartsWith("Stone eye"))
            {
                var tint = new MaterialPropertyBlock();
                r.GetPropertyBlock(tint);
                var oldTint = new MaterialPropertyBlock();
                r.GetPropertyBlock(oldTint);
                previousTint[r] = oldTint;
                tint.SetColor("_BaseColor", new Color(.23f,.21f,.25f));
                tint.SetColor("_Color", new Color(.23f,.21f,.25f));
                r.SetPropertyBlock(tint);
            }
        }
        if (eyeParts.Count < 2) return;
        Vector3 a = transform.InverseTransformPoint(eyeParts[0].bounds.center);
        Vector3 b = transform.InverseTransformPoint(eyeParts[1].bounds.center);
        Vector3 eyes = (a + b) * .5f;
        float cx = eyes.x, ez = eyes.z;
        // FBX source has Z up and +Y forward. Build in that local frame.
        float front = eyes.y + .02f;
        costume = new GameObject("Guardian angular armor").transform;
        costume.SetParent(transform, false);
        // The temple uses warm lighting; high metallic values reflected it as
        // orange. Dark rough surfaces keep the armor charcoal-violet in situ.
        var dark = MakeMaterial("Aged charcoal violet armor", new Color(.065f,.052f,.10f), .12f, .09f);
        var edge = MakeMaterial("Worn graphite armor edges", new Color(.15f,.125f,.19f), .15f, .12f);
        var inlay = MakeMaterial("Dark violet armor inset", new Color(.035f,.027f,.06f), .08f, .07f);

        // Tall faceted crown with a deliberate opening over the eyes and face.
        Plate("Crown central crest", dark, front-.18f, front-.95f,
            P(cx-.63f,ez+.29f), P(cx-.65f,ez+1.62f), P(cx,ez+1.98f), P(cx+.65f,ez+1.62f), P(cx+.63f,ez+.29f));
        Plate("Crown front inset", inlay, front-.10f, front-.20f,
            P(cx-.45f,ez+.35f), P(cx-.44f,ez+1.42f), P(cx,ez+1.68f), P(cx+.44f,ez+1.42f), P(cx+.45f,ez+.35f));
        Plate("Crown brow", edge, front+.04f, front-.13f,
            P(cx-.80f,ez+.31f), P(cx-.60f,ez+.52f), P(cx,ez+.61f), P(cx+.60f,ez+.52f), P(cx+.80f,ez+.31f), P(cx+.66f,ez+.20f), P(cx,ez+.34f), P(cx-.66f,ez+.20f));
        // Cover the carved smiling mouth with a severe lower face guard while
        // leaving both original attack eyes visible above its upper edge.
        Plate("Stern lower face guard", dark, front+.32f, front-.10f,
            P(cx-.60f,ez-.25f), P(cx-.44f,ez-.19f), P(cx,ez-.36f), P(cx+.44f,ez-.19f),
            P(cx+.60f,ez-.25f), P(cx+.52f,ez-.83f), P(cx,ez-1.08f), P(cx-.52f,ez-.83f));
        Plate("Face guard ridge", edge, front+.34f, front+.30f,
            P(cx-.42f,ez-.61f), P(cx,ez-.73f), P(cx+.42f,ez-.61f), P(cx+.33f,ez-.76f), P(cx,ez-.91f), P(cx-.33f,ez-.76f));
        Plate("Nose guard", dark, front+.37f, front+.27f,
            P(cx-.15f,ez+.12f), P(cx+.15f,ez+.12f), P(cx+.22f,ez-.39f), P(cx,ez-.54f), P(cx-.22f,ez-.39f));
        for (int sign = -1; sign <= 1; sign += 2)
        {
            float s = sign;
            // Open angular horns follow the wide silhouette in the reference.
            Plate("Swept helmet horn", dark, front-.10f, front-.47f,
                P(cx+s*.59f,ez+.33f), P(cx+s*1.10f,ez+.08f), P(cx+s*2.08f,ez+1.23f),
                P(cx+s*1.72f,ez+1.67f), P(cx+s*1.45f,ez+1.40f), P(cx+s*1.68f,ez+1.19f),
                P(cx+s*1.03f,ez+.48f), P(cx+s*.69f,ez+.73f));
            Plate("Horn ridge", edge, front-.075f, front-.11f,
                P(cx+s*1.08f,ez+.17f), P(cx+s*2.02f,ez+1.24f), P(cx+s*1.91f,ez+1.34f), P(cx+s*1.04f,ez+.31f));
            Plate("Helmet cheek guard", dark, front-.10f, front-.48f,
                P(cx+s*.69f,ez+.31f), P(cx+s*.93f,ez+.16f), P(cx+s*.89f,ez-.82f),
                P(cx+s*.57f,ez-1.10f), P(cx+s*.52f,ez-.83f), P(cx+s*.67f,ez-.54f));
        }

        float armorFront = Mathf.Min(front - .04f, 1.15f);
        // Separate shaped plates keep the silhouette substantial rather than
        // hiding the moving legs under a rigid full-body object.
        Plate("Broad breastplate", dark, armorFront, armorFront-.35f,
            P(cx-1.30f,ez-2.14f), P(cx-.82f,ez-1.70f), P(cx,ez-1.96f), P(cx+.82f,ez-1.70f),
            P(cx+1.30f,ez-2.14f), P(cx+1.05f,ez-3.46f), P(cx,ez-3.85f), P(cx-1.05f,ez-3.46f));
        Plate("Breastplate inset", inlay, armorFront+.035f, armorFront-.02f,
            P(cx-1.02f,ez-2.22f), P(cx-.72f,ez-1.98f), P(cx,ez-2.18f), P(cx+.72f,ez-1.98f),
            P(cx+1.02f,ez-2.22f), P(cx+.82f,ez-3.25f), P(cx,ez-3.58f), P(cx-.82f,ez-3.25f));
        Plate("Lower torso armor", dark, armorFront-.03f, armorFront-.30f,
            P(cx-1.02f,ez-3.35f), P(cx,ez-3.65f), P(cx+1.02f,ez-3.35f),
            P(cx+.88f,ez-4.16f), P(cx,ez-4.42f), P(cx-.88f,ez-4.16f));
        Ellipsoid("Chest medallion", edge, new Vector3(cx,armorFront+.08f,ez-2.45f), new Vector3(.65f,.08f,.65f));
        Ellipsoid("Chest medallion inset", inlay, new Vector3(cx,armorFront+.13f,ez-2.45f), new Vector3(.44f,.05f,.44f));
        for (int sign = -1; sign <= 1; sign += 2)
        {
            float s = sign;
            Plate("Angular shoulder pauldron", dark, armorFront+.10f, armorFront-.40f,
                P(cx+s*.80f,ez-1.95f), P(cx+s*1.12f,ez-1.63f), P(cx+s*1.74f,ez-1.63f),
                P(cx+s*2.08f,ez-1.94f), P(cx+s*1.97f,ez-2.36f), P(cx+s*1.28f,ez-2.49f), P(cx+s*.98f,ez-2.32f));
            Plate("Shoulder plate raised edge", edge, armorFront+.13f, armorFront+.09f,
                P(cx+s*1.02f,ez-1.91f), P(cx+s*1.19f,ez-1.75f), P(cx+s*1.68f,ez-1.75f),
                P(cx+s*1.89f,ez-1.98f), P(cx+s*1.76f,ez-2.01f), P(cx+s*1.62f,ez-1.89f), P(cx+s*1.23f,ez-1.89f), P(cx+s*1.13f,ez-2.03f));
            Plate("Chest edge", edge, armorFront+.045f, armorFront-.02f,
                P(cx+s*.90f,ez-2.18f), P(cx+s*1.12f,ez-2.27f), P(cx+s*.93f,ez-3.29f), P(cx+s*.73f,ez-3.31f));
        }
    }
    static Vector2 P(float x,float z) => new Vector2(x,z);
    Material MakeMaterial(string name, Color color, float metallic, float smoothness)
    {
        // Keep color readable under the extremely bright warm temple lights.
        // Separate darker and lighter shapes preserve a faceted appearance.
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) shader = Shader.Find("Unlit/Color");
        if (!shader) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = name };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor",color);
        if (material.HasProperty("_Color")) material.SetColor("_Color",color);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic",metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness",smoothness);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness",smoothness);
        materials.Add(material); return material;
    }
    void Ellipsoid(string label, Material material, Vector3 pos, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = label; go.transform.SetParent(costume,false);
        go.transform.localPosition = pos; go.transform.localScale = scale;
        var col = go.GetComponent<Collider>(); if (col) Destroy(col);
        go.GetComponent<Renderer>().sharedMaterial = material;
    }
    void Plate(string label, Material material, float yFront, float yBack, params Vector2[] points)
    {
        // Extruded polygon; triangulate concave horn outlines rather than
        // filling their intentional open center with a triangle fan.
        int n = points.Length;
        var vertices = new Vector3[n*2];
        for (int i=0;i<n;i++) { vertices[i]=new Vector3(points[i].x,yFront,points[i].y); vertices[n+i]=new Vector3(points[i].x,yBack,points[i].y); }
        float signedArea=0f; for(int i=0;i<n;i++) { var a=points[i];var b=points[(i+1)%n];signedArea+=a.x*b.y-b.x*a.y; }
        var indices=new List<int>(); for(int i=0;i<n;i++) indices.Add(signedArea>0f ? i : n-1-i);
        var tris = new List<int>();
        int safety=n*n;
        while(indices.Count>2 && safety-- > 0)
        {
            bool found=false;
            for(int j=0;j<indices.Count;j++)
            {
                int a=indices[(j+indices.Count-1)%indices.Count],b=indices[j],c=indices[(j+1)%indices.Count];
                if(Cross(points[a],points[b],points[c])<=.00001f) continue;
                bool contains=false;
                foreach(int k in indices) if(k!=a && k!=b && k!=c && InTriangle(points[k],points[a],points[b],points[c])) { contains=true;break; }
                if(contains) continue;
                tris.Add(a);tris.Add(c);tris.Add(b); // X/Z anticlockwise points toward -Y
                tris.Add(n+a);tris.Add(n+b);tris.Add(n+c);
                indices.RemoveAt(j); found=true; break;
            }
            if(!found) break;
        }
        for(int i=0;i<n;i++) { int a=signedArea>0f?i:n-1-i; int b=signedArea>0f?(i+1)%n:(n-2-i+n)%n; tris.Add(a);tris.Add(b);tris.Add(n+b);tris.Add(a);tris.Add(n+b);tris.Add(n+a); }
        var mesh=new Mesh { name=label+" mesh" }; mesh.vertices=vertices; mesh.triangles=tris.ToArray(); mesh.RecalculateNormals(); mesh.RecalculateBounds(); meshes.Add(mesh);
        var go=new GameObject(label);go.transform.SetParent(costume,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
    }
    static float Cross(Vector2 a,Vector2 b,Vector2 c) => (b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
    static bool InTriangle(Vector2 p,Vector2 a,Vector2 b,Vector2 c) => Cross(a,b,p)>=0f && Cross(b,c,p)>=0f && Cross(c,a,p)>=0f;
    void OnDestroy()
    {
        foreach(var r in hiddenCrown) if(r) r.enabled=true;
        foreach(var pair in previousTint) if(pair.Key) pair.Key.SetPropertyBlock(pair.Value);
        if(costume) Destroy(costume.gameObject);
        foreach(var mesh in meshes) if(mesh) Destroy(mesh);
        foreach(var material in materials) if(material) Destroy(material);
    }
}
