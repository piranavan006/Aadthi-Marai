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
    static bool restartLoadingPriorityRaised;
    static UnityEngine.ThreadPriority previousLoadingPriority;

    // The death screen hides gameplay, so prioritize loading just as the
    // main-menu adventure loader does, then restore the player's setting.
    static void PrioritizeRestartLoading()
    {
        if (!restartLoadingPriorityRaised)
        {
            previousLoadingPriority = Application.backgroundLoadingPriority;
            restartLoadingPriorityRaised = true;
        }
        SceneManager.sceneLoaded -= FinishRestartLoading;
        SceneManager.sceneLoaded += FinishRestartLoading;
        Application.backgroundLoadingPriority = UnityEngine.ThreadPriority.High;
    }
    static void FinishRestartLoading(Scene scene, LoadSceneMode mode) { RestoreRestartLoadingPriority(); }
    static void RestoreRestartLoadingPriority()
    {
        SceneManager.sceneLoaded -= FinishRestartLoading;
        if (!restartLoadingPriorityRaised) return;
        Application.backgroundLoadingPriority = previousLoadingPriority;
        restartLoadingPriorityRaised = false;
    }
    void Awake()
    {
        health = GetComponent<JungleHealth>();
        StartingScenePath = gameObject.scene.path;
        StartingPosition = startingPoint ? startingPoint.position : transform.position;
        Quaternion startingRotation=startingPoint ? startingPoint.rotation : transform.rotation;
        // New adventures and death restarts begin on the western Lost Village road.
        // Sample the actual terrain so the player stands at ground level.
        if (gameObject.scene.name == "JungleSanctuary_Temple")
        {
            var village = GameObject.Find("Lost village forest terrain");
            var terrain = village ? village.GetComponent<Terrain>() : null;
            if (terrain && terrain.terrainData)
            {
                Vector3 road = new Vector3(-672f,0f,20f);
                road.y = terrain.transform.position.y + terrain.SampleHeight(road) + .08f;
                StartingPosition=road;startingRotation=Quaternion.Euler(0f,90f,0f);
            }
            else Debug.LogWarning("Lost Village terrain not found; using the scene's original starting point.");
        }
        var controller = GetComponent<CharacterController>();
        bool enabledBefore = controller && controller.enabled;
        if (controller) controller.enabled = false;
        transform.SetPositionAndRotation(StartingPosition, startingRotation);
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
        // Begin the transition immediately, regardless of any older scene's
        // serialized death animation and fade durations.
        Restarting = true;
        Time.timeScale = 1f;
        if (hud) hud.SetDeathFade(1f, true);
        StartCoroutine(DeathAndRestart());
    }
    IEnumerator DeathAndRestart()
    {
        // Let all health defeat listeners finish before clearing mission state.
        yield return null;
        var checkpoint = GetComponent<AadthiMarai.Royal.RoyalAdventureCheckpoint>();
        ResetAdventureAfterDeath();
        if (checkpoint) checkpoint.PrepareDeathRestart();
        int index = SceneUtility.GetBuildIndexByScenePath(StartingScenePath);
        if (index >= 0)
        {
            PrioritizeRestartLoading();
            AsyncOperation loading = null;
            try { loading = SceneManager.LoadSceneAsync(index, LoadSceneMode.Single); }
            catch (System.Exception error) { RestoreRestartLoadingPriority(); Debug.LogException(error); }
            if (loading == null) RestoreRestartLoadingPriority();
        }
#if UNITY_EDITOR
        else UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(StartingScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
        else Debug.LogError("The starting scene is missing from the build scene list: " + StartingScenePath);
#endif
    }
    static void ResetAdventureAfterDeath()
    {
        TempleGuardianMission.ResetAdventureProgress();
        AadthiMarai.Royal.RoyalAdventureSession.TakePendingLaunch();
        // Death restarts the current run, but must not erase the last saved
        // puzzle checkpoint. Only an explicit New Game replaces that save.
    }
}
