using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-300)]
[RequireComponent(typeof(JungleHealth))]
public sealed class AadthiPlayerLife : MonoBehaviour
{
    public Transform startingPoint;
    public AadthiHeroMovement movement;
    public AadthiFollowCamera follow;
    public AadthiMapController map;
    public AadthiHealthHud hud;
    [Min(0f)] public float deathAnimationSeconds = 1.15f;
    [Min(.1f)] public float fadeSeconds = .35f;
    public bool IsDead { get; private set; }
    public bool Restarting { get; private set; }
    public string StartingScenePath { get; private set; }
    public Vector3 StartingPosition { get; private set; }
    JungleHealth health;
    void Awake()
    {
        health = GetComponent<JungleHealth>();
        // Existing scenes may still contain the older, longer serialized waits.
        deathAnimationSeconds = Mathf.Clamp(deathAnimationSeconds, 0f, 1.15f);
        fadeSeconds = Mathf.Clamp(fadeSeconds, .1f, .35f);
        StartingScenePath = gameObject.scene.path;
        StartingPosition = startingPoint ? startingPoint.position : transform.position;
        var controller = GetComponent<CharacterController>();
        bool enabledBefore = controller && controller.enabled;
        if (controller) controller.enabled = false;
        transform.SetPositionAndRotation(StartingPosition, startingPoint ? startingPoint.rotation : transform.rotation);
        if (controller) controller.enabled = enabledBefore;
    }
    void OnEnable() { if (health) health.onDefeated.AddListener(Die); }
    void OnDisable() { if (health) health.onDefeated.RemoveListener(Die); }
    void Die()
    {
        if (IsDead) return;
        IsDead = true;
        if (map) { map.Close(); map.enabled = false; }
        if (movement) movement.EnterDeathState();
        if (follow) follow.UiInputBlocked = true;
        var controller = GetComponent<CharacterController>();
        if (controller) controller.enabled = false;
        var recovery = GetComponent<AadthiTreeRecovery>();
        if (recovery) recovery.enabled = false;
        if (movement && movement.animator)
        {
            var a = movement.animator;
            foreach (var p in a.parameters) if (p.type == AnimatorControllerParameterType.Trigger) a.ResetTrigger(p.nameHash);
            for (int layer = 1; layer < a.layerCount; layer++) a.SetLayerWeight(layer, 0f);
            a.SetBool("IsDead", true);
            a.CrossFadeInFixedTime("Base Layer.Death", .08f, 0);
        }
        StartCoroutine(DeathAndRestart());
    }
    IEnumerator DeathAndRestart()
    {
        int index = SceneUtility.GetBuildIndexByScenePath(StartingScenePath);
        AsyncOperation load = null;
        if (index >= 0)
        {
            // Load behind the death animation, but keep the current scene alive
            // until the fade is complete so no frame of the new scene flashes.
            load = SceneManager.LoadSceneAsync(index, LoadSceneMode.Single);
            if (load != null) load.allowSceneActivation = false;
        }
        yield return new WaitForSecondsRealtime(deathAnimationSeconds);
        float began = Time.unscaledTime;
        while (Time.unscaledTime-began < fadeSeconds)
        {
            if (hud) hud.SetDeathFade((Time.unscaledTime-began)/fadeSeconds);
            yield return null;
        }
        if (hud) hud.SetDeathFade(1f, true);
        Restarting = true;
        Time.timeScale = 1f;
        if (load != null) load.allowSceneActivation = true;
        else if (index >= 0) SceneManager.LoadSceneAsync(index, LoadSceneMode.Single);
#if UNITY_EDITOR
        else UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(StartingScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
        else Debug.LogError("The starting scene is missing from the build scene list: " + StartingScenePath);
#endif
    }
}
