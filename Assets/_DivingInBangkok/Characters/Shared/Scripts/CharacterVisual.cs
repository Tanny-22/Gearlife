using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    // Gameplay owns this component; each replaceable visual owns its Animator.
    [DefaultExecutionOrder(100)]
    public sealed class CharacterVisual : MonoBehaviour
    {
        public Transform visualRoot;
        public Animator animator;
        public Renderer[] firstPersonHiddenRenderers = new Renderer[0];
        public float referenceWalkSpeed = .5f;
        public bool faceMovement = true;
        public bool footContacts = true;
        readonly RaycastHit[] groundHits = new RaycastHit[8];
        [System.NonSerialized] public bool vehicleControlled;
        float filteredSpeed;
        float walkGroundY, walkGroundVelocity; bool walkGroundInitialized;
        public float ActualSpeed { get; private set; }
        Vector3 lastPosition;
        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Rate = Animator.StringToHash("WalkRate");

        void OnEnable() { lastPosition = transform.position; filteredSpeed = 0; walkGroundInitialized = false; ActualSpeed = 0; Initialize(); }
        void Initialize()
        {
            if (!animator) return;
            animator.applyRootMotion = false;
            animator.SetFloat(Speed, 0);
            animator.SetFloat(Rate, 1);
            if (animator.isActiveAndEnabled && animator.runtimeAnimatorController) {
                animator.Play("Locomotion", 0, 0); animator.Update(0);
                if (animator.isHuman && visualRoot) { walkIdleRotations = new Quaternion[6]; for (int i=0;i<6;i++) walkIdleRotations[i] = Quaternion.Inverse(visualRoot.rotation) * animator.GetBoneTransform(WalkBoneIds[i]).rotation; }
            }
        }
        void LateUpdate()
        {
            var delta = transform.position - lastPosition; lastPosition = transform.position;
            var flat = Vector3.ProjectOnPlane(delta, Vector3.up);
            float measured = Time.deltaTime > 0 && flat.magnitude < 2 ? flat.magnitude / Time.deltaTime : 0;
            filteredSpeed=vehicleControlled?0:Mathf.Lerp(filteredSpeed,measured,1-Mathf.Exp(-12*Time.deltaTime));
            ActualSpeed=vehicleControlled?0:(filteredSpeed<.015f?0:filteredSpeed);
            if (vehicleControlled) walkGroundInitialized = false;
            if (!animator || !animator.isActiveAndEnabled || Time.deltaTime <= 0) return;
            animator.SetFloat(Speed, ActualSpeed, .10f, Time.deltaTime);
            animator.SetFloat(Rate, ActualSpeed < .015f && animator.GetFloat(Speed) < .005f ? 1 : Mathf.Clamp(ActualSpeed / referenceWalkSpeed, .05f, 1.6f));
            if (!vehicleControlled && faceMovement && flat.sqrMagnitude > .000001f && visualRoot)
                visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, Quaternion.LookRotation(flat), 1 - Mathf.Exp(-18 * Time.deltaTime));
            if(!vehicleControlled && footContacts && Vector3.Dot(transform.up,Vector3.up)>.95f) {
                float ground=transform.position.y;float distance=float.MaxValue;
                int hits=Physics.RaycastNonAlloc(transform.position+Vector3.up*.35f,Vector3.down,groundHits,1.0f,~0,QueryTriggerInteraction.Ignore);
                for(int i=0;i<hits;i++) if(!groundHits[i].transform.IsChildOf(transform)&&Vector3.Dot(groundHits[i].normal,Vector3.up)>.5f&&groundHits[i].distance<distance){distance=groundHits[i].distance;ground=groundHits[i].point.y;}
                if (!ApplyAuthoredWalkPose(ground)) ApplyFootContacts(ground);
            }
        }

        // Walk-only pose data bypasses Humanoid translation/twist changes on this rig.
        // The working vehicle clips and vehicle IK never use these channels.
        static readonly HumanBodyBones[] WalkBoneIds = { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot };
        static readonly string[] WalkCurveNames = { "WalkLU", "WalkLL", "WalkLF", "WalkRU", "WalkRL", "WalkRF" };
        Transform[] walkBones;
        Quaternion[] walkIdleRotations;
        Vector3[] walkBindPositions;
        Animator walkPoseAnimator;
        bool walkPoseConfigured;
        public bool ApplyAuthoredWalkPose(float groundY = float.NaN)
        {
            if (vehicleControlled || !animator || !animator.isHuman || !visualRoot) return false;
            if (walkPoseAnimator != animator) {
                walkPoseAnimator = animator; walkPoseConfigured = false;
                foreach (var parameter in animator.parameters) if (parameter.name == "WalkPoseWeight") walkPoseConfigured = true;
                if (walkPoseConfigured) {
                    walkBones = new Transform[6]; walkBindPositions = new Vector3[6];
                    var skeleton = animator.avatar.humanDescription.skeleton;
                    for (int i = 0; i < 6; i++) {
                        walkBones[i] = animator.GetBoneTransform(WalkBoneIds[i]);
                        if (!walkBones[i]) { walkPoseConfigured = false; break; }
                        walkBindPositions[i] = walkBones[i].localPosition;
                        foreach (var rest in skeleton) if (rest.name == walkBones[i].name) { walkBindPositions[i] = rest.position; break; }
                    }
                }
            }
            if (!walkPoseConfigured || !animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion")) return false;
            float weight = Mathf.Clamp01(animator.GetFloat("WalkPoseWeight"));
            if (weight < .0001f) { walkGroundInitialized = false; return false; }
            if (!float.IsNaN(groundY)) animator.GetBoneTransform(HumanBodyBones.Hips).position += Vector3.up * ((groundY - transform.position.y) * weight);
            for (int i = 0; i < 6; i++) {
                // These child offsets are constant; changing them was the source of the rubber-leg motion.
                if (i % 3 != 0) walkBones[i].localPosition = walkBindPositions[i];
                string prefix = WalkCurveNames[i];
                var q = new Quaternion(animator.GetFloat(prefix + "_0"), animator.GetFloat(prefix + "_1"), animator.GetFloat(prefix + "_2"), animator.GetFloat(prefix + "_3"));
                if (Quaternion.Dot(q, q) > .000001f) {
                    var idle = walkIdleRotations != null ? walkIdleRotations[i] : Quaternion.Inverse(visualRoot.rotation) * walkBones[i].rotation;
                    walkBones[i].rotation = visualRoot.rotation * Quaternion.Slerp(idle, q.normalized, weight);
                }
            }
            if (!float.IsNaN(groundY)) {
                var left = walkBones[2]; var right = walkBones[5];
                float leftHeight = animator.GetFloat("LeftFootHeight"), rightHeight = animator.GetFloat("RightFootHeight");
                float leftGround = WalkFootGround(left.position, groundY), rightGround = WalkFootGround(right.position, groundY);
                float targetGround = Mathf.Min(leftGround, rightGround);
                if (!walkGroundInitialized) { walkGroundY = targetGround; walkGroundVelocity = 0; walkGroundInitialized = true; }
                walkGroundY = Mathf.SmoothDamp(walkGroundY, targetGround, ref walkGroundVelocity, .10f, Mathf.Infinity, Mathf.Max(.0001f, Time.deltaTime));
                walkGroundY = Mathf.Min(walkGroundY, targetGround + .001f);
                animator.GetBoneTransform(HumanBodyBones.Hips).position += Vector3.up * ((walkGroundY - groundY) * weight);
                for (int side = 0; side < 2; side++) {
                    int i = side * 3; var foot = walkBones[i + 2];
                    float floor = side == 0 ? leftGround : rightGround;
                    if (Mathf.Abs(foot.position.y - (floor + (side == 0 ? leftHeight : rightHeight))) < .001f) continue;
                    var goal = foot.position; goal.y = floor + (side == 0 ? leftHeight : rightHeight);
                    CharacterLimbIK.Solve(animator, WalkBoneIds[i], WalkBoneIds[i + 1], WalkBoneIds[i + 2], goal, walkBones[i + 1].position, Vector3.up);
                }
            }
            return true;
        }
        float WalkFootGround(Vector3 foot, float fallback) {
            float highest = float.NegativeInfinity;
            for (int sample = -1; sample <= 1; sample++) {
                var origin = foot + visualRoot.forward * (sample * .055f) + Vector3.up * .35f;
                int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits, .8f, ~0, QueryTriggerInteraction.Ignore);
                float distance = float.MaxValue, height = fallback;
                for (int j = 0; j < count; j++) if (!groundHits[j].transform.GetComponentInParent<CharacterVisual>() && groundHits[j].normal.y > .5f && groundHits[j].distance < distance) { distance = groundHits[j].distance; height = groundHits[j].point.y; }
                highest = Mathf.Max(highest, height);
            }
            return highest;
        }

        public void ApplyFootContacts(float groundY) {
            if(!animator || !animator.isHuman || !animator.isInitialized || !visualRoot)return;
            for(int side=0;side<2;side++){
                bool left=side==0;var bone=animator.GetBoneTransform(left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);if(!bone)continue;
                var goal=bone.position;goal.y=groundY+animator.GetFloat(left?"LeftFootHeight":"RightFootHeight");
                CharacterLimbIK.Solve(animator,left?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg,left?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg,left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot,goal,transform.position+visualRoot.forward*.6f+visualRoot.right*(left?-.13f:.13f),Vector3.up);
            }
        }

        // Atomically replace a whole compatible visual, preserving gameplay and animation phase.
        public bool ReplaceVisual(GameObject prefab)
        {
            if (!prefab || !visualRoot) return false;
            var candidate = Instantiate(prefab, visualRoot);
            candidate.SetActive(false);
            var next = candidate.GetComponentInChildren<Animator>(true);
            if (!next || !next.avatar || !next.avatar.isValid ||
                (animator && animator.avatar && next.avatar.isHuman != animator.avatar.isHuman)) {
                Destroy(candidate); return false;
            }
            var old = animator;
            var state = old && old.isInitialized ? old.GetCurrentAnimatorStateInfo(0) : default;
            next.runtimeAnimatorController = old ? old.runtimeAnimatorController : next.runtimeAnimatorController;
            next.applyRootMotion = false;
            foreach (Transform child in visualRoot) if (child.gameObject != candidate) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            animator = next; firstPersonHiddenRenderers=candidate.GetComponentsInChildren<Renderer>(true); candidate.SetActive(true);
            if (next.isActiveAndEnabled && next.runtimeAnimatorController) { next.Play(state.fullPathHash != 0 ? state.fullPathHash : Animator.StringToHash("Base Layer.Locomotion"), 0, state.normalizedTime % 1); next.Update(0); }
            next.SetFloat(Speed, ActualSpeed);
            next.SetFloat(Rate, ActualSpeed < .025f ? 1 : ActualSpeed / referenceWalkSpeed);
            return true;
        }

        // For a mesh-only skin: resolve every bone before touching the renderer.
        public static bool RemapSkin(SkinnedMeshRenderer skin, Transform skeleton)
        {
            if (!skin || !skin.sharedMesh || !skeleton) return false;
            var map = new Dictionary<string, Transform>();
            foreach (var t in skeleton.GetComponentsInChildren<Transform>(true)) {
                if (map.ContainsKey(t.name)) return false;
                map.Add(t.name, t);
            }
            var bones = new Transform[skin.bones.Length];
            for (int i=0; i<bones.Length; i++)
                if (!skin.bones[i] || !map.TryGetValue(skin.bones[i].name, out bones[i])) return false;
            if (skin.sharedMesh.bindposes.Length != bones.Length) return false;
            Transform root = null;
            if (skin.rootBone && !map.TryGetValue(skin.rootBone.name, out root)) return false;
            skin.bones = bones; skin.rootBone = root; return true;
        }
        public void SetSharedMaterial(Material material)
        {
            if (!visualRoot || !material) return;
            foreach(var r in visualRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
                var mats = r.sharedMaterials;
                for(int i=0;i<mats.Length;i++) mats[i]=material;
                r.sharedMaterials=mats;
            }
        }
    }
    public static class CharacterLimbIK {
        public static void Solve(Animator animator,HumanBodyBones a,HumanBodyBones b,HumanBodyBones c,Vector3 goal,Vector3 pole,Vector3 up) {
            var upper=animator.GetBoneTransform(a);var lower=animator.GetBoneTransform(b);var end=animator.GetBoneTransform(c);if(!upper||!lower||!end)return;
            Quaternion endRotation=end.rotation;Vector3 origin=upper.position;
            float l1=Vector3.Distance(origin,lower.position),l2=Vector3.Distance(lower.position,end.position);
            Vector3 line=goal-origin;if(line.sqrMagnitude<.000001f)return;
            float distance=Mathf.Clamp(line.magnitude,Mathf.Abs(l1-l2)+.001f,l1+l2-.001f);var axis=line.normalized;
            Vector3 bend=Vector3.ProjectOnPlane(pole-origin,axis).normalized;if(bend.sqrMagnitude<.1f)bend=Vector3.ProjectOnPlane(up,axis).normalized;
            float along=(l1*l1-l2*l2+distance*distance)/(2*distance);float height=Mathf.Sqrt(Mathf.Max(0,l1*l1-along*along));
            var joint=origin+axis*along+bend*height;upper.rotation=Quaternion.FromToRotation(lower.position-origin,joint-origin)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(end.position-lower.position,goal-lower.position)*lower.rotation;end.rotation=endRotation;
        }
    }

}