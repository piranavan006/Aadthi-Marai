using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// A visual replacement only: the existing katana's grip, animations and combat remain authoritative.
public sealed class AadthiDarkKatanaVisual : MonoBehaviour
{
    const string ModelPath="DarkKatana/ChaosGameSword";
    Renderer[] originalParts;
    Renderer[] bladeParts;
    Transform modelRoot;
    AadthiHeroMovement owner;
    AadthiKatanaCombat combat;
    TrailRenderer attackTrail;
    Material bladeMaterial, skullMaterial, hornMaterial, emberMaterial;
    Material trailMaterial;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded-=Install;
        SceneManager.sceneLoaded+=Install;
    }
    static void Install(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="JungleSanctuary_Temple")return;
        var go=new GameObject("Dark katana visual setup");
        SceneManager.MoveGameObjectToScene(go,scene);
        go.AddComponent<DarkKatanaInstaller>();
    }

    public static bool Attach(Transform katana)
    {
        if(!katana || katana.GetComponent<AadthiDarkKatanaVisual>())return true;
        if(!Resources.Load<GameObject>(ModelPath) || !Resources.Load<Texture2D>("DarkKatana/ChaosBlade_Base") || !Resources.Load<Texture2D>("DarkKatana/SkullGuard_Base"))return false;
        katana.gameObject.AddComponent<AadthiDarkKatanaVisual>();return true;
    }
    void Awake()
    {
        var prefab=Resources.Load<GameObject>(ModelPath);
        var bladeTexture=Resources.Load<Texture2D>("DarkKatana/ChaosBlade_Base");
        var skullTexture=Resources.Load<Texture2D>("DarkKatana/SkullGuard_Base");
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if(!prefab || !bladeTexture || !skullTexture || !shader){enabled=false;return;}
        var old=new System.Collections.Generic.List<Renderer>();
        foreach(Transform child in transform)
        {
            if(child.name=="Dark Katana Model")continue;
            var renderer=child.GetComponent<Renderer>();
            if(renderer)old.Add(renderer);
        }
        originalParts=old.ToArray();
        var previous=transform.Find("Dark Katana Model");
        var model=previous?previous.gameObject:Instantiate(prefab,transform,false);
        model.name="Dark Katana Model";
        modelRoot=model.transform;
        modelRoot.localRotation=Quaternion.Euler(0f,180f,0f);
        owner=GetComponentInParent<AadthiHeroMovement>();
        if(owner)combat=owner.GetComponent<AadthiKatanaCombat>();
        bladeMaterial=new Material(shader){name="Dark blade",mainTexture=bladeTexture,color=new Color(.58f,.48f,.44f,1f)};
        skullMaterial=new Material(shader){name="Weathered skull guard",mainTexture=skullTexture,color=new Color(.52f,.36f,.25f,1f)};
        hornMaterial=new Material(shader){name="Blackened horn metal",color=new Color(.09f,.055f,.04f,1f)};
        emberMaterial=new Material(shader){name="Molten blade cracks",color=new Color(.85f,.12f,.025f,1f)};
        if(emberMaterial.HasProperty("_EmissionColor")){emberMaterial.EnableKeyword("_EMISSION");emberMaterial.SetColor("_EmissionColor",new Color(1.2f,.12f,.015f));}
        if(bladeMaterial.HasProperty("_Metallic"))bladeMaterial.SetFloat("_Metallic",.55f);
        if(bladeMaterial.HasProperty("_Smoothness"))bladeMaterial.SetFloat("_Smoothness",.28f);
        if(hornMaterial.HasProperty("_Metallic"))hornMaterial.SetFloat("_Metallic",.45f);
        var visibleBlade=new System.Collections.Generic.List<Renderer>();
        foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
        {
            bool blade=renderer.name.Contains("ChaosBlade") || renderer.name.Contains("BladeSpine") || renderer.name.Contains("EmberCrack");
            if(blade)visibleBlade.Add(renderer);
            renderer.sharedMaterial=renderer.name.Contains("SkullGuard")?skullMaterial:renderer.name.Contains("ChaosBlade") || renderer.name.Contains("ChaosHilt")?bladeMaterial:renderer.name.Contains("EmberCrack")?emberMaterial:hornMaterial;
        }
        bladeParts=visibleBlade.ToArray();
        if(owner)
        {
            var oldTrail=modelRoot.Find("Dark katana swing trail");
            var tip=oldTrail?oldTrail.gameObject:new GameObject("Dark katana swing trail");
            tip.transform.SetParent(modelRoot,false);tip.transform.localPosition=new Vector3(-.03f,.62f,0f);
            attackTrail=tip.GetComponent<TrailRenderer>();if(!attackTrail)attackTrail=tip.AddComponent<TrailRenderer>();
            var trailShader=Shader.Find("Sprites/Default");
            if(trailShader){trailMaterial=new Material(trailShader){name="Dark katana swing trail"};attackTrail.sharedMaterial=trailMaterial;}
            attackTrail.time=.16f;attackTrail.startWidth=.10f;attackTrail.endWidth=0f;attackTrail.minVertexDistance=.025f;
            attackTrail.startColor=new Color(1f,.28f,.055f,.42f);attackTrail.endColor=new Color(.35f,.035f,.005f,0f);
            attackTrail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;attackTrail.receiveShadows=false;attackTrail.emitting=false;
        }
        HideOriginal();
        UpdateVisual();
    }
    void HideOriginal(){if(originalParts!=null)foreach(var part in originalParts)if(part)part.enabled=false;}
    void UpdateVisual()
    {
        // The stowed sword remains parented to its backpack mount. The relic
        // and the sword in the player's hand use different parents.
        bool sheathed=transform.parent && transform.parent.name=="Visible Katana";
        if(bladeParts!=null)foreach(var part in bladeParts)if(part)part.enabled=!sheathed;
        if(emberMaterial && emberMaterial.HasProperty("_EmissionColor"))
        {
            float glow=.85f+.15f*Mathf.Sin(Time.time*2.4f);
            emberMaterial.SetColor("_EmissionColor",new Color(1.2f,.12f,.015f)*glow);
        }
        if(attackTrail)
        {
            float p=combat?combat.Progress:0f;
            float roll=combat && combat.IsAttacking ? 8f*Mathf.Sin(Mathf.PI*p)*Mathf.Sin(Mathf.PI*(p-.18f)) : 0f;
            modelRoot.localRotation=Quaternion.Euler(0f,180f+roll,0f);
            attackTrail.emitting=!sheathed && owner && owner.IsKatanaDrawn && combat && combat.IsAttacking && p>.28f && p<.76f;
        }
    }
    void LateUpdate(){HideOriginal();UpdateVisual();}
    void OnDestroy()
    {
        if(bladeMaterial)Destroy(bladeMaterial);
        if(skullMaterial)Destroy(skullMaterial);
        if(hornMaterial)Destroy(hornMaterial);
        if(emberMaterial)Destroy(emberMaterial);
        if(trailMaterial)Destroy(trailMaterial);
    }
}

public sealed class DarkKatanaInstaller : MonoBehaviour
{
    IEnumerator Start()
    {
        while(true)
        {
            var hero=FindAnyObjectByType<AadthiHeroMovement>();
            if(hero)foreach(var item in hero.GetComponentsInChildren<Transform>(true))
                if(item.name=="Drawn Katana" && AadthiDarkKatanaVisual.Attach(item)){Destroy(gameObject);yield break;}
            yield return new WaitForSeconds(.5f);
        }
    }
}
