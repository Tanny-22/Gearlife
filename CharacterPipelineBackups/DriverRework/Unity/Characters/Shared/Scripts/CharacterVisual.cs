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
        public float referenceWalkSpeed = .5f;
        public bool faceMovement = true;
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
            ActualSpeed = Time.deltaTime > 0 && flat.magnitude < 2 ? flat.magnitude / Time.deltaTime : 0;
            if (!animator || !animator.isActiveAndEnabled || Time.deltaTime <= 0) return;
            animator.SetFloat(Speed, ActualSpeed, .10f, Time.deltaTime);
            animator.SetFloat(Rate, ActualSpeed < .025f ? 1 : Mathf.Clamp(ActualSpeed / referenceWalkSpeed, .1f, 8f));
            if (faceMovement && flat.sqrMagnitude > .000001f && visualRoot)
                visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, Quaternion.LookRotation(flat), 1 - Mathf.Exp(-18 * Time.deltaTime));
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
            animator = next; candidate.SetActive(true);
            if (next.isActiveAndEnabled && next.runtimeAnimatorController) { next.Play("Locomotion", 0, state.normalizedTime % 1); next.Update(0); }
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
}