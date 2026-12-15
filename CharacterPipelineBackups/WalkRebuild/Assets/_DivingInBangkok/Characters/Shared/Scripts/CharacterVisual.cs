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
        public float ActualSpeed { get; private set; }
        Vector3 lastPosition;
        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Rate = Animator.StringToHash("WalkRate");

        void OnEnable() { lastPosition = transform.position; ActualSpeed = 0; Initialize(); }
        void Initialize()
        {
            if (!animator) return;
            animator.applyRootMotion = false;
            animator.SetFloat(Speed, 0);
            animator.SetFloat(Rate, 1);
            if (animator.isActiveAndEnabled && animator.runtimeAnimatorController) {
                animator.Play("Locomotion", 0, 0); animator.Update(0);
            }
        }
        void LateUpdate()
        {
            var delta = transform.position - lastPosition; lastPosition = transform.position;
            var flat = Vector3.ProjectOnPlane(delta, Vector3.up);
            float measured = Time.deltaTime > 0 && flat.magnitude < 2 ? flat.magnitude / Time.deltaTime : 0;
            filteredSpeed=Mathf.Lerp(filteredSpeed,measured,1-Mathf.Exp(-12*Time.deltaTime));
            ActualSpeed=vehicleControlled?0:(filteredSpeed<.015f?0:filteredSpeed);
            if (!animator || !animator.isActiveAndEnabled || Time.deltaTime <= 0) return;
            animator.SetFloat(Speed, ActualSpeed, .10f, Time.deltaTime);
            animator.SetFloat(Rate, ActualSpeed < .025f ? 1 : Mathf.Clamp(ActualSpeed / referenceWalkSpeed, .2f, 1.6f));
            if (!vehicleControlled && faceMovement && flat.sqrMagnitude > .000001f && visualRoot)
                visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, Quaternion.LookRotation(flat), 1 - Mathf.Exp(-18 * Time.deltaTime));
            if(!vehicleControlled && footContacts && Vector3.Dot(transform.up,Vector3.up)>.95f) {
                float ground=transform.position.y;float distance=float.MaxValue;
                int hits=Physics.RaycastNonAlloc(transform.position+Vector3.up*.35f,Vector3.down,groundHits,1.0f,~0,QueryTriggerInteraction.Ignore);
                for(int i=0;i<hits;i++) if(!groundHits[i].transform.IsChildOf(transform)&&Vector3.Dot(groundHits[i].normal,Vector3.up)>.5f&&groundHits[i].distance<distance){distance=groundHits[i].distance;ground=groundHits[i].point.y;}
                ApplyFootContacts(ground);
            }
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