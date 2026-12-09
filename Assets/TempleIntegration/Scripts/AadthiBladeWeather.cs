using UnityEngine;

// The ancient blade summons a storm that lasts until the scene is left.
public sealed class AadthiBladeWeather : MonoBehaviour
{
    Transform focus;
    Material originalSky, stormSky, rainMaterial, lightningMaterial;
    Texture2D rainTexture;
    Light sun;
    ParticleSystem rain;
    AudioSource wind, thunder, rainfall;
    AudioClip windClip, thunderClip, rainClip;
    LineRenderer lightning;
    readonly LineRenderer[] bladeBranches = new LineRenderer[3];
    Light bladeFlash;
    float bladeFlashUntil;
    bool originalFog, restoring, restored, destroying, persistent, sheltered;
    FogMode originalFogMode;
    Color originalFogColor, sunColor, skyTint;
    float originalFogDensity, originalAmbient, sunIntensity, skyExposure;
    float started, returnStarted, returnWeight, weight, lightningUntil, nextLightning, nextShelterCheck;
    int lightningCount;
    readonly RaycastHit[] shelterHits=new RaycastHit[32];

    public static AadthiBladeWeather Begin(Transform player)
    {
        var obj = new GameObject("Ancient blade - changing weather");
        var weather = obj.AddComponent<AadthiBladeWeather>();
        weather.Initialize(player);
        return weather;
    }

    void Initialize(Transform player)
    {
        focus = player;
        started = Time.time;
        originalSky = RenderSettings.skybox;
        originalFog = RenderSettings.fog;
        originalFogMode = RenderSettings.fogMode;
        originalFogColor = RenderSettings.fogColor;
        originalFogDensity = RenderSettings.fogDensity;
        originalAmbient = RenderSettings.ambientIntensity;
        sun = RenderSettings.sun;
        if (sun) { sunIntensity = sun.intensity; sunColor = sun.color; }
        if (originalSky)
        {
            stormSky = new Material(originalSky) { name = "Ancient blade storm sky (temporary)" };
            if (stormSky.HasProperty("_Exposure")) skyExposure = stormSky.GetFloat("_Exposure");
            if (stormSky.HasProperty("_SkyTint")) skyTint = stormSky.GetColor("_SkyTint");
            RenderSettings.skybox = stormSky;
        }
        BuildRain();
        BuildSound();
        BuildLightning();
        nextLightning = started + 1.6f;
    }

    void Update()
    {
        // A scene interruption cannot leave a permanent storm behind.
        if (!restoring && (!focus || (!persistent && Time.time - started > 9f))) Finish();
        if (restoring)
        {
            float t = Mathf.Clamp01((Time.time - returnStarted) / 4.5f);
            weight = returnWeight * (1f - Mathf.SmoothStep(0f, 1f, t));
            if (t >= 1f) { RestoreImmediately(); return; }
        }
        else weight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.time - started) / 3.1f));

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = Mathf.Lerp(originalFogDensity, .011f, weight);
        RenderSettings.fogColor = Color.Lerp(originalFogColor, new Color(.23f, .29f, .33f), weight);
        // The hall and its memory vision manage their own interior lighting.
        Vector3 p = focus ? focus.position : Vector3.zero;
        bool insideHall = focus && p.x > -304f && p.x < -216f && p.z > 279f && p.z < 390f && p.y < 15f;
        bool insideChamber=AadthiClueChamberDoor.ContainsPoint(p);
        if (!insideHall && !insideChamber) RenderSettings.ambientIntensity = Mathf.Lerp(originalAmbient, originalAmbient * .34f, weight);
        if (sun && !insideHall && !insideChamber)
        {
            sun.intensity = Mathf.Lerp(sunIntensity, sunIntensity * .20f, weight);
            sun.color = Color.Lerp(sunColor, new Color(.58f, .69f, .78f), weight);
        }
        if (stormSky)
        {
            float flash = Time.time < lightningUntil ? Mathf.Clamp01((lightningUntil-Time.time)/.22f) : 0f;
            if (stormSky.HasProperty("_Exposure")) stormSky.SetFloat("_Exposure", Mathf.Lerp(skyExposure, skyExposure * (.12f + .70f*flash), weight));
            if (stormSky.HasProperty("_SkyTint")) stormSky.SetColor("_SkyTint", Color.Lerp(skyTint, new Color(.18f, .22f, .27f), weight));
        }
        if (focus) transform.position = focus.position;
        if(focus && Time.time>=nextShelterCheck)
        {
            var camera=Camera.main;
            bool underRoof=insideChamber || HasRoof(focus.position+Vector3.up*1.3f) || (camera && HasRoof(camera.transform.position));
            if(underRoof!=sheltered && rain)
            {
                sheltered=underRoof;
                if(sheltered)rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                else rain.Play();
            }
            else sheltered=underRoof;
            nextShelterCheck=Time.time+.2f;
        }
        if (rain) { var emission = rain.emission; emission.rateOverTime = sheltered ? 0f : 240f * weight; }
        if (wind) wind.volume = .27f * weight;
        // The temple keeps the distant thunder but has no audible rainfall indoors.
        if (rainfall) rainfall.volume = insideHall ? 0f : (sheltered ? .22f : .35f) * weight;
        if (lightning) lightning.enabled = Time.time < lightningUntil && !restoring;
        float bladeFlashWeight = restoring ? 0f : Mathf.Clamp01((bladeFlashUntil - Time.time) / .55f);
        if (bladeFlash) { bladeFlash.enabled = bladeFlashWeight > 0f; bladeFlash.intensity = 4.5f * bladeFlashWeight; }
        for (int i = 0; i < bladeBranches.Length; i++) if (bladeBranches[i]) bladeBranches[i].enabled = bladeFlashWeight > .25f;
        if (!restoring && Time.time >= nextLightning && weight > .4f)
        {
            StrikeLightning();
            lightningCount++;
            nextLightning = Time.time + (lightningCount < 5 ? Random.Range(.95f,1.35f) : Random.Range(16f,24f));
        }
    }

    bool HasRoof(Vector3 origin)
    {
        int count=Physics.RaycastNonAlloc(origin,Vector3.up,shelterHits,35f,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)
        {
            var hit=shelterHits[i];
            if(!hit.collider || hit.distance<.45f || (focus && hit.collider.transform.IsChildOf(focus)))continue;
            if(hit.collider is CharacterController)continue;
            return true;
        }
        return false;
    }

    public void KeepStorm() { persistent = true; }

    // The relic ceremony targets the held weapon, not the distant background.
    public void StrikeBlade(Vector3 tip)
    {
        if (restoring || restored) return;
        lightningUntil = Time.time + .42f;
        bladeFlashUntil = Time.time + .55f;
        nextLightning = Time.time + 3f;
        if (lightning)
        {
            Vector3 top = tip + Vector3.up * 24f;
            for (int i = 0; i < lightning.positionCount; i++)
            {
                float t = (float)i / (lightning.positionCount - 1);
                float spread = Mathf.Sin(Mathf.PI * t) * .9f;
                lightning.SetPosition(i, Vector3.Lerp(top, tip, t) + new Vector3(Random.Range(-spread,spread),0f,Random.Range(-spread,spread)));
            }
            lightning.enabled = true;
        }
        if (!bladeFlash)
        {
            var glow = new GameObject("Blade lightning flash"); glow.transform.SetParent(transform, false);
            bladeFlash = glow.AddComponent<Light>(); bladeFlash.type = LightType.Point;
            bladeFlash.color = new Color(.55f, .72f, 1f); bladeFlash.range = 8f;
        }
        bladeFlash.transform.position = tip;
        bladeFlash.enabled = true; bladeFlash.intensity = 4.5f;
        for (int i = 0; i < bladeBranches.Length; i++)
        {
            if (!bladeBranches[i])
            {
                var branch = new GameObject("Blade lightning branch"); branch.transform.SetParent(transform, false);
                bladeBranches[i] = branch.AddComponent<LineRenderer>();
                bladeBranches[i].useWorldSpace = true; bladeBranches[i].positionCount = 3;
                bladeBranches[i].sharedMaterial = lightningMaterial;
                bladeBranches[i].startWidth = .12f; bladeBranches[i].endWidth = .025f;
                bladeBranches[i].startColor = bladeBranches[i].endColor = new Color(.65f,.82f,1f,.9f);
            }
            float angle = i * Mathf.PI * 2f / bladeBranches.Length;
            Vector3 side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            bladeBranches[i].SetPosition(0, tip + Vector3.up * (2.2f + i));
            bladeBranches[i].SetPosition(1, tip + Vector3.up * (1.4f + i * .5f) + side * .75f);
            bladeBranches[i].SetPosition(2, tip + Vector3.up * (.6f + i * .25f) + side * 1.1f);
            bladeBranches[i].enabled = true;
        }
        if (thunder && thunderClip) thunder.PlayOneShot(thunderClip,1f);
    }

    public void Finish()
    {
        if (restoring || restored) return;
        restoring = true; returnStarted = Time.time; returnWeight = weight;
    }

    public void RestoreImmediately()
    {
        if (restored) return;
        restored = true;
        if (RenderSettings.skybox == stormSky) RenderSettings.skybox = originalSky;
        RenderSettings.fog = originalFog;
        RenderSettings.fogMode = originalFogMode;
        RenderSettings.fogColor = originalFogColor;
        RenderSettings.fogDensity = originalFogDensity;
        RenderSettings.ambientIntensity = originalAmbient;
        if (sun) { sun.intensity = sunIntensity; sun.color = sunColor; }
        if (stormSky) Destroy(stormSky);
        if (rainMaterial) Destroy(rainMaterial);
        if (lightningMaterial) Destroy(lightningMaterial);
        if (rainTexture) Destroy(rainTexture);
        if (windClip) Destroy(windClip);
        if (thunderClip && thunderClip.name=="Blade storm thunder") Destroy(thunderClip);
        if (rainClip) Destroy(rainClip);
        if (!destroying) Destroy(gameObject);
    }

    void OnDestroy() { destroying = true; if (!restored) RestoreImmediately(); }

    void BuildRain()
    {
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (!shader) shader = Shader.Find("Particles/Standard Unlit");
        if (!shader) return;
        rainTexture = new Texture2D(8, 32, TextureFormat.RGBA32, false);
        for (int y = 0; y < 32; y++) for (int x = 0; x < 8; x++)
        {
            float alpha = Mathf.Clamp01(1f - Mathf.Abs(x - 3.5f) / 3.5f) * Mathf.Sin(Mathf.PI * y / 31f) * .42f;
            rainTexture.SetPixel(x, y, new Color(.67f, .76f, .82f, alpha));
        }
        rainTexture.Apply();
        rainMaterial = new Material(shader);
        if (rainMaterial.HasProperty("_BaseMap")) rainMaterial.SetTexture("_BaseMap", rainTexture);
        if (rainMaterial.HasProperty("_MainTex")) rainMaterial.SetTexture("_MainTex", rainTexture);
        if (rainMaterial.HasProperty("_Surface")) rainMaterial.SetFloat("_Surface", 1f);
        if (rainMaterial.HasProperty("_SrcBlend")) rainMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (rainMaterial.HasProperty("_DstBlend")) rainMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (rainMaterial.HasProperty("_ZWrite")) rainMaterial.SetInt("_ZWrite", 0);
        rainMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        rainMaterial.EnableKeyword("_ALPHABLEND_ON");
        rainMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        var drops = new GameObject("Wind-driven rain");
        drops.transform.SetParent(transform, false);
        drops.transform.localPosition = Vector3.up * 9f;
        rain = drops.AddComponent<ParticleSystem>();
        rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = rain.main;
        main.loop = true; main.startLifetime = 1.3f; main.startSpeed = 0f;
        main.startSize = .12f; main.maxParticles = 500;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var shape = rain.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(25f, .2f, 25f);
        var velocity = rain.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = 2.2f; velocity.y = -12f; velocity.z = .8f;
        var emission = rain.emission; emission.rateOverTime = 0f;
        var renderer = drops.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch; renderer.lengthScale = 1.8f; renderer.velocityScale = .06f;
        renderer.material = rainMaterial;
        rain.Play();
    }

    void BuildSound()
    {
        wind = gameObject.AddComponent<AudioSource>(); wind.playOnAwake = false; wind.loop = true; wind.spatialBlend = 0f;
        thunder = gameObject.AddComponent<AudioSource>(); thunder.playOnAwake = false; thunder.spatialBlend = 0f;
        rainfall = gameObject.AddComponent<AudioSource>(); rainfall.playOnAwake = false; rainfall.loop = true; rainfall.spatialBlend = 0f;
        windClip = MakeWeatherSound(false); thunderClip = Resources.Load<AudioClip>("RealisticSfx/Thunder") ?? MakeWeatherSound(true); rainClip = MakeRainSound();
        wind.clip = windClip; wind.volume = 0f; wind.Play();
        rainfall.clip = rainClip; rainfall.volume = 0f; rainfall.Play();
    }

    void BuildLightning()
    {
        var shader = Shader.Find("Sprites/Default");
        if (!shader) return;
        lightningMaterial = new Material(shader);
        var obj = new GameObject("Distant lightning"); obj.transform.SetParent(transform, false);
        lightning = obj.AddComponent<LineRenderer>(); lightning.useWorldSpace = true;
        lightning.positionCount = 9; lightning.startWidth = .6f; lightning.endWidth = .12f;
        lightning.startColor = new Color(.76f,.86f,1f,1f); lightning.endColor = new Color(.76f,.86f,1f,.5f);
        lightning.sharedMaterial = lightningMaterial; lightning.enabled = false;
    }

    void StrikeLightning()
    {
        lightningUntil = Time.time + .22f;
        if (lightning && focus)
        {
            var camera = Camera.main;
            Vector3 ahead = camera ? Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized : focus.forward;
            if (ahead.sqrMagnitude < .01f) ahead = Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up,ahead);
            Vector3 origin = focus.position + ahead * 65f + side * Random.Range(-18f,18f) + Vector3.up * 65f;
            for(int i=0;i<lightning.positionCount;i++)
                lightning.SetPosition(i,origin + Vector3.down*(i*5.3f) + side*(i==0 ? 0f : Random.Range(-2.7f,2.7f)));
            lightning.enabled = true;
        }
        if (thunder && thunderClip) thunder.PlayOneShot(thunderClip,1f);
    }

    static AudioClip MakeRainSound()
    {
        const int rate=22050, count=rate*5; var samples=new float[count];
        var random=new System.Random(4617); float low=0f;
        for(int i=0;i<count;i++)
        {
            float n=(float)(random.NextDouble()*2.0-1.0); low+=(n-low)*.22f;
            float fade=Mathf.Clamp01(Mathf.Min(i,count-1-i)/(rate*.15f));
            samples[i]=(n-low)*.16f*fade;
        }
        var clip=AudioClip.Create("Steady blade storm rain",count,1,rate,false);clip.SetData(samples,0);return clip;
    }

    static AudioClip MakeWeatherSound(bool rumble)
    {
        const int rate = 22050;
        float seconds = rumble ? 4.2f : 6f;
        var samples = new float[(int)(rate * seconds)];
        var random = new System.Random(rumble ? 3819 : 8274);
        float low = 0f, slower = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            low += (noise - low) * (rumble ? .035f : .09f);
            slower += (low - slower) * (rumble ? .014f : .02f);
            if (rumble)
            {
                float envelope = Mathf.Clamp01(t * 4f) * Mathf.Exp(-t * .8f);
                samples[i] = (low * .48f + slower * 2.1f) * envelope;
            }
            else
            {
                float loopFade = Mathf.Min(1f, Mathf.Min(t * 2f, (seconds - t) * 2f));
                samples[i] = (low * .45f + slower * .9f) * (.58f + .3f * Mathf.Sin(t * 1.2f)) * loopFade;
            }
        }
        var clip = AudioClip.Create(rumble ? "Blade storm thunder" : "Blade storm wind", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
