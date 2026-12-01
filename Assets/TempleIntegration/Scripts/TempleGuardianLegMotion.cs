using UnityEngine;

// The guardian artwork is one static mesh. At runtime give only its lower
// half a small two-leg rig; keep the original renderer for hit-test bounds.
[DisallowMultipleComponent]
public sealed class TempleGuardianLegMotion : MonoBehaviour
{
    MeshRenderer source;
    SkinnedMeshRenderer skinned;
    Mesh runtimeMesh;
    Transform leftThigh, rightThigh, leftShin, rightShin, leftFoot, rightFoot;
    Transform leftArm, rightArm, leftElbow, rightElbow;
    bool weaponOnRight;
    float attackPose, attackBend;
    Vector3 previousPosition;
    float stride = .35f, movementBlend, ankleHeight;
    const float hipHeight = 3.35f, kneeHeight = 1.65f, cycleDistance = 1.7f;

    void Awake()
    {
        source = GetComponent<MeshRenderer>();
        var filter = GetComponent<MeshFilter>();
        if (!source || !filter || !filter.sharedMesh || !filter.sharedMesh.isReadable) return;

        var original = filter.sharedMesh;
        runtimeMesh = Instantiate(original);
        runtimeMesh.name = original.name + " (runtime leg rig)";
        var holder = new GameObject("Guardian animated legs");
        holder.transform.SetParent(transform, false);
        skinned = holder.AddComponent<SkinnedMeshRenderer>();
        skinned.sharedMaterials = source.sharedMaterials;
        skinned.shadowCastingMode = source.shadowCastingMode;
        skinned.receiveShadows = source.receiveShadows;
        skinned.updateWhenOffscreen = true;

        // In the source FBX, Z is vertical and X runs between the feet.
        var root = NewBone("Stone torso", holder.transform, Vector3.zero);
        const float centreX = .78f;
        ankleHeight = Mathf.Clamp(original.bounds.min.z + .28f, .1f, .55f);
        leftThigh = NewBone("Left hip", root, new Vector3(centreX-.52f, 0f, hipHeight));
        rightThigh = NewBone("Right hip", root, new Vector3(centreX+.52f, 0f, hipHeight));
        // The carved legs slope outwards; place joints through their actual centres.
        leftShin = NewBone("Left knee", leftThigh, new Vector3(-.16f, 0f, kneeHeight-hipHeight));
        rightShin = NewBone("Right knee", rightThigh, new Vector3(.16f, 0f, kneeHeight-hipHeight));
        leftFoot = NewBone("Left ankle", leftShin, new Vector3(-.10f, 0f, ankleHeight-kneeHeight));
        rightFoot = NewBone("Right ankle", rightShin, new Vector3(.10f, 0f, ankleHeight-kneeHeight));
        leftArm = NewBone("Left stone shoulder", root, new Vector3(centreX-1.30f, 0f, 6.55f));
        rightArm = NewBone("Right stone shoulder", root, new Vector3(centreX+1.30f, 0f, 6.55f));
        leftElbow = NewBone("Left stone elbow", leftArm, new Vector3(-.58f,.16f,-.85f));
        rightElbow = NewBone("Right stone elbow", rightArm, new Vector3(.58f,.16f,-.85f));
        // The ankle rings are separate decorative meshes; keep them attached
        // to the same lower leg as the skinned stone foot.
        foreach (var detail in GetComponentsInChildren<MeshRenderer>(true))
        {
            if (detail.transform.parent != transform || !detail.name.StartsWith("Carved ankle ring")) continue;
            var detailTransform = detail.transform;
            float x = transform.InverseTransformPoint(detailTransform.position).x;
            detailTransform.SetParent(x < centreX ? leftShin : rightShin, true);
        }
        var bones = new[] { root, leftThigh, rightThigh, leftShin, rightShin, leftFoot, rightFoot, leftArm, rightArm, leftElbow, rightElbow };
        var bindposes = new Matrix4x4[bones.Length];
        for (int i = 0; i < bones.Length; i++)
            bindposes[i] = bones[i].worldToLocalMatrix * holder.transform.localToWorldMatrix;
        runtimeMesh.bindposes = bindposes;

        var vertices = runtimeMesh.vertices;
        var weights = new BoneWeight[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            var p = vertices[i];
            // The imported feet are almost spheres. Shape the lower part into
            // a flatter foot with a short, narrow heel and a longer forefoot.
            // Z is up and local +Y points toward the front of the guardian.
            float shape = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, .72f, p.z));
            float footCentre = p.x < centreX ? 0f : 1.56f;
            float toe = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.35f, .45f, p.y));
            float width = Mathf.Lerp(.64f, .82f, toe);
            p.x = Mathf.Lerp(p.x, footCentre + (p.x - footCentre) * width, shape);
            float footY = p.y < 0f ? p.y * .53f : p.y * 1.12f;
            p.y = Mathf.Lerp(p.y, footY, shape);
            float sole = original.bounds.min.z;
            p.z = Mathf.Lerp(p.z, sole + (p.z - sole) * .55f, shape);
            vertices[i] = p;
            float leg = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.05f, 3.9f, p.z));
            float shin = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.35f, 1.95f, p.z));
            // Feet are well separated; a narrow blend avoids a seam at the pelvis.
            float right = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(centreX-.10f, centreX+.10f, p.x));
            float left = 1f-right;
            // The original foot and shin are overlapping surfaces, not a
            // continuous ankle. Keep both on the shin to avoid opening a gap.
            bool isRight = right > left;
            // Fade into the shoulders to keep the carved chest and arm joined.
            float side = Mathf.Abs(p.x-centreX);
            float arm = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.02f,1.65f,side)) *
                        Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(4.25f,4.90f,p.z)) *
                        (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(7.15f,7.70f,p.z)));
            if (arm > .001f && leg < .001f)
            {
                float forearm=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(5.25f,5.95f,p.z));
                weights[i]=new BoneWeight { boneIndex0=0,weight0=1f-arm,
                    boneIndex1=isRight?8:7,weight1=arm*(1f-forearm),
                    boneIndex2=isRight?10:9,weight2=arm*forearm };
            }
            else weights[i] = new BoneWeight {
                boneIndex0 = 0, weight0 = (1f-leg)*(1f-arm),
                boneIndex1 = isRight ? 2 : 1, weight1 = leg*(1f-shin),
                boneIndex2 = isRight ? 4 : 3, weight2 = leg*shin,
                boneIndex3 = isRight ? 8 : 7, weight3 = (1f-leg)*arm
            };
        }
        runtimeMesh.vertices = vertices;
        // Keep the sculpt's imported normals: recalculating at split FBX
        // vertices introduces harsh dark seams across its stone surfaces.
        runtimeMesh.RecalculateBounds();
        runtimeMesh.boneWeights = weights;
        skinned.bones = bones;
        skinned.rootBone = root;
        skinned.sharedMesh = runtimeMesh;
        var bounds = original.bounds;
        bounds.Expand(2f);
        skinned.localBounds = bounds;
        source.enabled = false;
        previousPosition = transform.position;
    }

    static Transform NewBone(string name, Transform parent, Vector3 localPosition)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = localPosition;
        return t;
    }

    // Keep the separate mace meshes attached to the sculpted weapon hand.
    public void AttachMace(Transform mace)
    {
        if (!mace || !leftArm || !rightArm) return;
        weaponOnRight = transform.InverseTransformPoint(mace.position).x >= .78f;
        mace.SetParent(weaponOnRight ? rightElbow : leftElbow, true);
    }

    public void SetAttackPose(float angle, float elbowBend = 0f) { attackPose = angle; attackBend = elbowBend; }

    void LateUpdate()
    {
        if (!skinned) return;
        var delta = transform.position - previousPosition;
        previousPosition = transform.position;
        delta.y = 0f;
        float speed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;
        float target = speed > .08f && speed < 5f ? 1f : 0f;
        movementBlend = Mathf.MoveTowards(movementBlend, target, Time.deltaTime * 3f);
        float previousStride = stride;
        if (target > 0f) stride += delta.magnitude / cycleDistance;
        // One foot is on the ground while the other lifts and swings forward.
        // Progress follows actual travelled distance, not time spent blocked.
        AnimateLeg(leftThigh, leftShin, leftFoot, Mathf.Repeat(stride, 1f));
        AnimateLeg(rightThigh, rightShin, rightFoot, Mathf.Repeat(stride + .5f, 1f));
        float walk = Mathf.Sin(stride * Mathf.PI * 2f) * 16f * movementBlend;
        leftArm.localRotation = Quaternion.Euler(-walk + (weaponOnRight ? -attackPose*.25f : attackPose), 0f, 0f);
        rightArm.localRotation = Quaternion.Euler(walk + (weaponOnRight ? attackPose : -attackPose*.25f), 0f, 0f);
        leftElbow.localRotation = Quaternion.Euler(weaponOnRight ? -walk*.12f : attackBend-walk*.12f, 0f, 0f);
        rightElbow.localRotation = Quaternion.Euler(weaponOnRight ? attackBend+walk*.12f : walk*.12f, 0f, 0f);
        if (target > 0f && movementBlend > .25f)
        {
            if (Mathf.FloorToInt(stride + .38f) > Mathf.FloorToInt(previousStride + .38f))
                AadthiEncounterAudio.Play(leftFoot.position, AadthiEncounterAudio.Cue.StoneTurn, .28f);
            if (Mathf.FloorToInt(stride + .88f) > Mathf.FloorToInt(previousStride + .88f))
                AadthiEncounterAudio.Play(rightFoot.position, AadthiEncounterAudio.Cue.StoneTurn, .28f);
            if (Mathf.FloorToInt(stride) > Mathf.FloorToInt(previousStride))
                GuardianStoneAudio.Play(leftFoot, GuardianStoneAudio.Cue.Footstep);
            if (Mathf.FloorToInt(stride + .5f) > Mathf.FloorToInt(previousStride + .5f))
                GuardianStoneAudio.Play(rightFoot, GuardianStoneAudio.Cue.Footstep);
        }
    }

    void AnimateLeg(Transform thigh, Transform shin, Transform foot, float phase)
    {
        const float stance = .62f;
        float along, lift;
        if (phase < stance)
        {
            along = Mathf.Lerp(.5f, -.5f, phase / stance);
            lift = 0f;
        }
        else
        {
            float swing = (phase - stance) / (1f - stance);
            along = Mathf.Lerp(-.5f, .5f, Mathf.SmoothStep(0f, 1f, swing));
            lift = Mathf.Sin(swing * Mathf.PI) * .52f;
        }
        float localForwardScale = transform.TransformVector(Vector3.up).magnitude;
        float localVerticalScale = transform.TransformVector(Vector3.forward).magnitude;
        if (localForwardScale < .0001f || localVerticalScale < .0001f) return;
        float targetY = along * cycleDistance * .62f * movementBlend / localForwardScale;
        float targetZ = -(hipHeight - ankleHeight) + lift * movementBlend / localVerticalScale;
        float upper = hipHeight - kneeHeight, lower = kneeHeight - ankleHeight;
        float distance = Mathf.Clamp(Mathf.Sqrt(targetY * targetY + targetZ * targetZ), .001f, upper + lower - .0001f);
        float toTarget = Mathf.Atan2(targetY, -targetZ);
        float hipOffset = Mathf.Acos(Mathf.Clamp((upper * upper + distance * distance - lower * lower) / (2f * upper * distance), -1f, 1f));
        float bend = Mathf.PI - Mathf.Acos(Mathf.Clamp((upper * upper + lower * lower - distance * distance) / (2f * upper * lower), -1f, 1f));
        float hip = (toTarget + hipOffset) * Mathf.Rad2Deg;
        float knee = -bend * Mathf.Rad2Deg;
        thigh.localRotation = Quaternion.Euler(hip, 0f, 0f);
        shin.localRotation = Quaternion.Euler(knee, 0f, 0f);
        foot.localRotation = Quaternion.Euler(-hip - knee, 0f, 0f);
    }

    void OnDestroy()
    {
        // The ankle details belong to the runtime rig. During a scene reload
        // the guardian itself is being destroyed, so reparenting them to it
        // is invalid; destroying the holder disposes of them with the rig.
        if (source) source.enabled = true;
        if (skinned) Destroy(skinned.gameObject);
        if (runtimeMesh) Destroy(runtimeMesh);
    }
}
