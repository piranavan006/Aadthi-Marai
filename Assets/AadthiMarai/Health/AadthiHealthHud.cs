using UnityEngine;
using TMPro;

[DefaultExecutionOrder(-250)]
public sealed class AadthiHealthHud : MonoBehaviour
{
    public JungleHealth health;
    public RectTransform fill;
    public UnityEngine.UI.Image fillImage, damageFlash;
    public TMP_Text valueLabel, stateLabel, damageLabel;
    public GameObject deathRoot;
    public CanvasGroup deathFade;
    public TMP_Text restartLabel;
    float shown = 1f, hitUntil, flashUntil;
    public float DeathOpacity => deathFade ? deathFade.alpha : 0f;
    void OnEnable()
    {
        if (!health) return;
        health.HealthChanged += Refresh;
        health.onDamaged.AddListener(OnHit);
        Refresh(health.CurrentHealth, health.maximumHealth);
    }
    void OnDisable()
    {
        if (!health) return;
        health.HealthChanged -= Refresh;
        health.onDamaged.RemoveListener(OnHit);
    }
    void OnHit()
    {
        hitUntil = Time.unscaledTime + 1.1f;
        flashUntil = Time.unscaledTime + .28f;
        if (damageLabel) { damageLabel.text = ""; damageLabel.gameObject.SetActive(false); }
    }
    void Refresh(float current, float maximum)
    {
        if (valueLabel) { valueLabel.text = ""; valueLabel.gameObject.SetActive(false); }
        if (stateLabel) stateLabel.text = current <= 0 ? "DEAD" : current <= maximum * .25f ? "LOW HEALTH" : "HEALTH";
    }
    void Update()
    {
        if (!health) return;
        float target = Mathf.Clamp01(health.CurrentHealth / Mathf.Max(1f, health.maximumHealth));
        shown = health.IsDefeated ? 0f : Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 2f);
        if (fill) fill.anchorMax = new Vector2(shown, 1f);
        bool low = target > 0f && target <= .25f;
        if (fillImage) fillImage.color = low ? new Color(.8f,.19f,.14f) : new Color(.43f,.61f,.34f);
        if (damageLabel) damageLabel.gameObject.SetActive(false);
        if (damageFlash)
        {
            float hit = Mathf.Clamp01((flashUntil-Time.unscaledTime)/.28f) * .20f;
            float pulse = low ? .025f + .02f * (.5f + .5f * Mathf.Sin(Time.unscaledTime*4f)) : 0f;
            damageFlash.color = new Color(.55f,.025f,.015f,Mathf.Max(hit,pulse));
        }
    }
    public void SetDeathFade(float alpha, bool loading = false)
    {
        if (deathRoot) deathRoot.SetActive(true);
        if (deathFade) { deathFade.alpha = Mathf.Clamp01(alpha); deathFade.blocksRaycasts = true; }
        if (restartLabel) restartLabel.text = loading ? "STARTING AGAIN…" : "RETURNING TO THE TRAIL ENTRANCE";
    }
}
