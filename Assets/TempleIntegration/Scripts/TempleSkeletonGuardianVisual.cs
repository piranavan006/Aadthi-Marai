using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Owns the new animated model separately from the shattered stone shell.
public sealed class TempleSkeletonGuardianVisual : MonoBehaviour
{
    const string ModelPath = "TempleSkeletonGuardian/TempleSkeletonGuardian";
    AadthiHeroMovement hero;
    GameObject figure;
    PlayableGraph graph;
    AnimationClip idle, strike;
    readonly List<Material> materials = new List<Material>();
    float attackEnd;
    float attackStarted;
    bool heavyAttack, rightCut;
    Transform swordArm, swordForearm, swordHand, shieldArm, leftLeg, rightLeg, leftShin, rightShin, leftFoot, rightFoot;
    Quaternion leftLegRest, rightLegRest, leftShinRest, rightShinRest, leftFootRest, rightFootRest, swordArmRest, swordForearmRest, swordHandRest, shieldArmRest;
    Vector3 previousWalkPosition;
    bool hasWalkPosition;
    float walkPhase, walkBlend;
    struct StepState { public bool initialized, stance; public Vector3 plant, swingStart; }
    StepState leftStep, rightStep;
    Vector3 finalFigurePosition;
    float emergenceStarted;
    public float Height { get; private set; }
    public Bounds CombatBounds => new Bounds(transform.position + Vector3.up * (Height * .5f), new Vector3(Height * .38f, Height, Height * .38f));

    public static bool Available => Resources.Load<GameObject>(ModelPath);

    public void Initialize(Transform source, Vector3 feet, AadthiHeroMovement player, float desiredHeight)
    {
        hero = player;
        Height = desiredHeight;
        transform.position = feet;
        figure = Instantiate(Resources.Load<GameObject>(ModelPath), transform);
        figure.name = "Armoured temple skeleton";
        var renderers = figure.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        // Renderer bounds are in world space. Convert them to the guardian's
        // local frame before scaling the centering and ground offsets.
        Vector3 localCenter = transform.InverseTransformPoint(bounds.center);
        float localBottom = transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z)).y;
        float scale = desiredHeight / Mathf.Max(.01f, bounds.size.y);
        figure.transform.localScale = Vector3.one * scale;
        finalFigurePosition = new Vector3(-localCenter.x * scale, -localBottom * scale, -localCenter.z * scale);
        figure.transform.localPosition = finalFigurePosition - Vector3.up * (desiredHeight * .30f);
        emergenceStarted = Time.time;
        ApplyTextures(renderers);
        EnsureAnimation();
    }

    void EnsureAnimation()
    {
        if (graph.IsValid()) return;
        if (!figure)
        {
            foreach (Transform child in transform)
                if (child.name == "Armoured temple skeleton") { figure = child.gameObject; break; }
        }
        if (!figure) return;
        var animator = figure.GetComponent<Animator>();
        if (!animator) animator = figure.AddComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var bone in figure.GetComponentsInChildren<Transform>(true))
        {
            if (bone.name == "arm_sword") swordArm = bone;
            else if (bone.name == "forearm_sword") swordForearm = bone;
            else if (bone.name == "hand_sword") swordHand = bone;
            else if (bone.name == "arm_shield") shieldArm = bone;
            else if (bone.name == "leg_left") leftLeg = bone;
            else if (bone.name == "leg_right") rightLeg = bone;
            else if (bone.name == "shin_left") leftShin = bone;
            else if (bone.name == "shin_right") rightShin = bone;
            else if (bone.name == "foot_left") leftFoot = bone;
            else if (bone.name == "foot_right") rightFoot = bone;
        }
        // Capture the imported neutral pose, not the current animated pose:
        // the graph can be rebuilt in the middle of a step after a reload.
        var prefab = Resources.Load<GameObject>(ModelPath);
        if (prefab)
        {
            foreach (var bone in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == "leg_left") leftLegRest = bone.localRotation;
                else if (bone.name == "leg_right") rightLegRest = bone.localRotation;
                else if (bone.name == "shin_left") leftShinRest = bone.localRotation;
                else if (bone.name == "shin_right") rightShinRest = bone.localRotation;
                else if (bone.name == "foot_left") leftFootRest = bone.localRotation;
                else if (bone.name == "foot_right") rightFootRest = bone.localRotation;
                else if (bone.name == "arm_sword") swordArmRest = bone.localRotation;
                else if (bone.name == "forearm_sword") swordForearmRest = bone.localRotation;
                else if (bone.name == "hand_sword") swordHandRest = bone.localRotation;
                else if (bone.name == "arm_shield") shieldArmRest = bone.localRotation;
            }
        }
        foreach (var clip in Resources.LoadAll<AnimationClip>(ModelPath))
        {
            if (clip.name == "Guardian Idle") idle = clip;
            else if (clip.name == "Sword Strike") strike = clip;
        }
        graph = PlayableGraph.Create("Temple skeleton animation");
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        var output = AnimationPlayableOutput.Create(graph, "Skeleton", animator);
        if (idle) { var playable = AnimationClipPlayable.Create(graph, idle); output.SetSourcePlayable(playable); }
        graph.Play();
        previousWalkPosition = transform.position;
        hasWalkPosition = true;
    }

    void ApplyTextures(Renderer[] renderers)
    {
        var armor = Resources.Load<Texture2D>("TempleSkeletonGuardian/TempleKnightArmour");
        var skull = Resources.Load<Texture2D>("TempleSkeletonGuardian/TempleKnightSkull");
        var blade = Resources.Load<Texture2D>("TempleSkeletonGuardian/TempleKnightSword");
        foreach (var renderer in renderers)
        {
            var array = renderer.sharedMaterials;
            for (int i = 0; i < array.Length; i++)
            {
                var original = array[i]; if (!original) continue;
                Texture2D tex = original.name.StartsWith("Material_0.001", StringComparison.Ordinal) ? skull :
                    original.name == "Material_0" ? armor : original.name.StartsWith("Weathered dark forged steel", StringComparison.Ordinal) ? blade : null;
                if (!tex) continue;
                var copy = new Material(original); copy.mainTexture = tex;
                if (copy.HasProperty("_BaseMap")) copy.SetTexture("_BaseMap", tex);
                if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", Color.white);
                materials.Add(copy); array[i] = copy;
            }
            renderer.sharedMaterials = array;
        }
    }

    public void Attack(bool heavy = false)
    {
        EnsureAnimation();
        if (!graph.IsValid() || !strike) return;
        Play(strike, false); heavyAttack = heavy; rightCut = !rightCut; attackStarted = Time.time; attackEnd = Time.time + (heavy ? 2.15f : 1.75f);
    }
    void Play(AnimationClip clip, bool loop)
    {
        var output = (AnimationPlayableOutput)graph.GetOutput(0);
        var old = output.GetSourcePlayable();
        var next = AnimationClipPlayable.Create(graph, clip);
        output.SetSourcePlayable(next);
        if (old.IsValid()) graph.DestroyPlayable(old);
    }
    void LateUpdate()
    {
        EnsureAnimation();
        if (figure)
        {
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.time - emergenceStarted) / .9f));
            figure.transform.localPosition = finalFigurePosition - Vector3.up * (Height * .30f * (1f - rise));
        }
        if (hero)
        {
            Vector3 direction = Vector3.ProjectOnPlane(hero.transform.position - transform.position, Vector3.up);
            if (direction.sqrMagnitude > .01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 160f * Time.deltaTime);
        }
        Vector3 movement = transform.position - previousWalkPosition;
        previousWalkPosition = transform.position;
        movement.y = 0f;
        float distance = hasWalkPosition ? movement.magnitude : 0f;
        hasWalkPosition = true;
        // A teleport is not a step. Drive the stride by distance so the feet
        // move at the same pace as the guardian instead of looping in place.
        if (distance > Mathf.Max(1f, Height)) distance = 0f;
        UpdateWalk(distance, Time.deltaTime);
        if (figure)
        {
            float elapsed = Time.time - attackStarted;
            float impact = heavyAttack ? 1.28f : .94f, duration = heavyAttack ? 2.15f : 1.75f;
            float progress = elapsed < impact ? .49f * Mathf.Clamp01(elapsed / impact) : .49f + .51f * Mathf.Clamp01((elapsed - impact) / (duration - impact));
            float weight = Mathf.SmoothStep(0f, 1f, progress / .14f) * (1f - Mathf.SmoothStep(0f, 1f, (progress - .80f) / .20f));
            float side = rightCut ? 1f : -1f;
            float turn = side * (Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.10f, .48f, progress)) * 2f - 1f) * Mathf.Sin(Mathf.PI * progress) * weight;
            figure.transform.localRotation = Quaternion.Euler(4f * Mathf.Sin(Mathf.PI * progress) * weight, 11f * turn, 0f);
            if (attackEnd > 0f)
            {
                ApplyHeroStyleCut(progress, weight);
            }
        }
        if (attackEnd > 0f && Time.time >= attackEnd) { attackEnd = 0f; if (idle) Play(idle, true); }
        if (attackEnd == 0f && idle && graph.IsValid())
        {
            var source = graph.GetOutput(0).GetSourcePlayable();
            if (source.IsValid() && source.GetTime() >= idle.length) source.SetTime(source.GetTime() % idle.length);
        }
    }

    // Follow the same wind-up, crossing cut and follow-through used by the
    // hero's AadthiKatanaReach.ApplyCombatCut, adapted to this generic rig.
    void ApplyHeroStyleCut(float progress, float weight)
    {
        if (!swordArm || !swordForearm || !swordHand) return;
        swordArm.localRotation = swordArmRest;
        swordForearm.localRotation = swordForearmRest;
        swordHand.localRotation = swordHandRest;
        Vector3 shoulder = swordArm.position;
        float upper = Vector3.Distance(shoulder, swordForearm.position);
        float lower = Vector3.Distance(swordForearm.position, swordHand.position);
        float length = upper + lower;
        if (upper < .001f || lower < .001f) return;
        Vector3 side = transform.right, up = transform.up, forward = transform.forward;
        Vector3 wind, strikePoint, finish;
        if (heavyAttack)
        {
            wind = shoulder + side * (length * .20f) + up * (length * .72f) - forward * (length * .16f);
            strikePoint = shoulder + side * (length * .12f) - up * (length * .22f) + forward * (length * .80f);
            finish = shoulder + side * (length * .20f) - up * (length * .63f) + forward * (length * .48f);
        }
        else
        {
            float direction = rightCut ? 1f : -1f;
            wind = shoulder + side * (length * .45f * direction) + up * (length * .42f) - forward * (length * .12f);
            strikePoint = shoulder + forward * (length * .78f) - up * (length * .05f);
            finish = shoulder - side * (length * .48f * direction) - up * (length * .42f) + forward * (length * .34f);
        }
        float prepare = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.02f, .24f, progress));
        float cut = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.24f, .56f, progress));
        Vector3 palm = Vector3.Lerp(Vector3.Lerp(swordHand.position, wind, prepare), strikePoint, cut);
        palm = Vector3.Lerp(palm, finish, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.56f, .76f, progress)));
        Vector3 elbowHint = shoulder + side * (length * .50f) - up * (length * .20f) + forward * (length * .14f);
        Vector3 axis = palm - shoulder;
        float distance = Mathf.Clamp(axis.magnitude, Mathf.Abs(upper - lower) + .002f, length * .995f);
        if (axis.sqrMagnitude < .000001f) return;
        axis.Normalize();
        float along = (upper * upper - lower * lower + distance * distance) / (2f * distance);
        float bend = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
        Vector3 bendDirection = Vector3.ProjectOnPlane(elbowHint - shoulder, axis).normalized;
        if (bendDirection.sqrMagnitude < .001f) bendDirection = Vector3.ProjectOnPlane(side, axis).normalized;
        Vector3 elbow = shoulder + axis * along + bendDirection * bend;
        Quaternion upperBefore = swordArm.localRotation, lowerBefore = swordForearm.localRotation;
        swordArm.rotation = Quaternion.FromToRotation(swordForearm.position - shoulder, elbow - shoulder) * swordArm.rotation;
        swordForearm.rotation = Quaternion.FromToRotation(swordHand.position - swordForearm.position, shoulder + axis * distance - swordForearm.position) * swordForearm.rotation;
        Quaternion upperAfter = swordArm.localRotation, lowerAfter = swordForearm.localRotation;
        swordArm.localRotation = Quaternion.Slerp(upperBefore, upperAfter, weight);
        swordForearm.localRotation = Quaternion.Slerp(lowerBefore, lowerAfter, weight);
        // The sword remains attached to the existing hand bone throughout.
        swordHand.localRotation = swordHandRest;
    }

    void UpdateWalk(float distance, float deltaTime)
    {
        if (deltaTime <= 0f) return;
        if (attackEnd > 0f) { walkBlend = 0f; leftStep.initialized = rightStep.initialized = false; return; }
        bool walking = distance / deltaTime > .05f;
        bool wasWalking = walkBlend > 0f;
        walkBlend = Mathf.MoveTowards(walkBlend, walking ? 1f : 0f, deltaTime * 5f);
        float legLength = leftLeg && leftShin && leftFoot ? Vector3.Distance(leftLeg.position, leftShin.position) + Vector3.Distance(leftShin.position, leftFoot.position) : Height * .32f;
        float cycleDistance = Mathf.Max(.6f, legLength * 1.2f);
        if (walking) walkPhase += distance * (Mathf.PI * 2f / cycleDistance);
        float stride = Mathf.Sin(walkPhase) * walkBlend;
        // Reset the gait joints before applying this frame's pose. Some graph
        // states do not rewrite every bone each frame, so additive rotation
        // alone would accumulate and twist the legs around.
        if (leftLeg) leftLeg.localRotation = leftLegRest;
        if (rightLeg) rightLeg.localRotation = rightLegRest;
        if (leftShin) leftShin.localRotation = leftShinRest;
        if (rightShin) rightShin.localRotation = rightShinRest;
        if (leftFoot) leftFoot.localRotation = leftFootRest;
        if (rightFoot) rightFoot.localRotation = rightFootRest;
        if (walking || wasWalking)
        {
            if (swordArm) swordArm.localRotation = swordArmRest;
            if (shieldArm) shieldArm.localRotation = shieldArmRest;
        }
        float crouch = Height * .025f * walkBlend;
        if (figure) figure.transform.localPosition -= Vector3.up * crouch;
        if (walkBlend > .001f && Time.time - emergenceStarted > .85f)
        {
            float phase = Mathf.Repeat(walkPhase / (Mathf.PI * 2f), 1f);
            PoseStep(leftLeg, leftShin, leftFoot, phase, cycleDistance, crouch, ref leftStep);
            PoseStep(rightLeg, rightShin, rightFoot, Mathf.Repeat(phase + .5f, 1f), cycleDistance, crouch, ref rightStep);
        }
        else if (walkBlend <= .001f) leftStep.initialized = rightStep.initialized = false;
        if (swordArm) swordArm.rotation = Quaternion.AngleAxis(-4f * stride, transform.right) * swordArm.rotation;
        if (shieldArm) shieldArm.rotation = Quaternion.AngleAxis(4f * stride, transform.right) * shieldArm.rotation;
    }

    void PoseStep(Transform thigh, Transform shin, Transform foot, float phase, float cycleDistance, float crouch, ref StepState state)
    {
        if (!thigh || !shin || !foot) return;
        Vector3 neutral = foot.position + Vector3.up * crouch;
        Quaternion neutralFoot = foot.rotation;
        bool stance = phase < .58f;
        if (!state.initialized)
        {
            state.initialized = true; state.stance = stance;
            state.plant = state.swingStart = neutral;
        }
        if (stance != state.stance)
        {
            if (stance) { state.plant = neutral + transform.forward * (cycleDistance * .21f); GuardianStoneAudio.Play(transform, GuardianStoneAudio.Cue.Footstep); }
            else state.swingStart = state.plant;
            state.stance = stance;
        }
        Vector3 goal;
        if (stance) goal = state.plant;
        else
        {
            float t = Mathf.Clamp01((phase - .58f) / .42f);
            float smooth = t * t * (3f - 2f * t);
            Vector3 ahead = neutral + transform.forward * (cycleDistance * .21f);
            goal = Vector3.Lerp(state.swingStart, ahead, smooth) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * Height * .035f);
        }
        goal = Vector3.Lerp(neutral, goal, walkBlend);
        Vector3 hip = thigh.position, knee = shin.position, ankle = foot.position;
        float upper = Vector3.Distance(hip, knee), lower = Vector3.Distance(knee, ankle);
        Vector3 toGoal = goal - hip;
        float distance = Mathf.Clamp(toGoal.magnitude, .01f, Mathf.Max(.02f, upper + lower - .005f));
        Vector3 direction = toGoal.sqrMagnitude > .0001f ? toGoal.normalized : Vector3.down;
        float along = (upper * upper - lower * lower + distance * distance) / (2f * distance);
        float bend = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, direction).normalized;
        Vector3 targetKnee = hip + direction * along + forward * bend;
        thigh.rotation = Quaternion.FromToRotation(knee - hip, targetKnee - hip) * thigh.rotation;
        shin.rotation = Quaternion.FromToRotation(foot.position - shin.position, goal - shin.position) * shin.rotation;
        foot.rotation = Quaternion.Slerp(foot.rotation, neutralFoot, walkBlend);
    }
    void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
        foreach (var material in materials) if (material) Destroy(material);
    }
}
