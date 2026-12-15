using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>
    /// กันข้อศอกยุบ/แบนเวลางอแขน: เพิ่มกระดูกช่วย (Elbow helper) ที่หมุนครึ่งหนึ่งของปลายแขน
    /// แล้วแบ่งน้ำหนักผิวรอบข้อศอกให้กระดูกช่วย ทำตอนเริ่มเกม ไม่แก้ไฟล์โมเดลต้นฉบับ
    /// </summary>
    [DefaultExecutionOrder(1000)]
    [DisallowMultipleComponent]
    public sealed class ElbowHelperBones : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private SkinnedMeshRenderer body;
        [SerializeField, Range(0f, 1f), Tooltip("กระดูกช่วยหมุนตามปลายแขนกี่ส่วน (0.5 = ครึ่งหนึ่ง)")] private float follow = .5f;
        [SerializeField, Range(.1f, 1.5f), Tooltip("ความกว้างช่วงผิวรอบข้อศอกที่ได้รับผล (เทียบกับความยาวปลายแขน)")] private float width = .55f;
        [SerializeField, Range(0f, 1f), Tooltip("ความแรงของผล 0 = ปิด")] private float strength = 1f;

        private Transform[] helpers = new Transform[2];
        private Transform[] forearms = new Transform[2];

        private void Awake()
        {
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (!body) body = FindBody();
            if (!animator || !animator.isHuman || !body || !body.sharedMesh) { enabled = false; return; }
            Build();
        }

        private SkinnedMeshRenderer FindBody()
        {
            SkinnedMeshRenderer best = null;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.sharedMesh && (!best || r.sharedMesh.vertexCount > best.sharedMesh.vertexCount)) best = r;
            return best;
        }

        private void Build()
        {
            var bones = body.bones;
            var source = body.sharedMesh;
            var mesh = Instantiate(source);
            mesh.name = source.name + " (Elbow Helpers)";
            var binds = new System.Collections.Generic.List<Matrix4x4>(source.bindposes);
            var boneList = new System.Collections.Generic.List<Transform>(bones);
            var weights = mesh.boneWeights;
            var verts = mesh.vertices;

            for (int side = 0; side < 2; side++)
            {
                var upper = animator.GetBoneTransform(side == 0 ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
                var fore = animator.GetBoneTransform(side == 0 ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
                var hand = animator.GetBoneTransform(side == 0 ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                int ui = boneList.IndexOf(upper), fi = boneList.IndexOf(fore), hi = boneList.IndexOf(hand);
                if (ui < 0 || fi < 0 || hi < 0) continue;

                // ตำแหน่งข้อต่อใน mesh space จาก bindpose
                Vector3 pu = binds[ui].inverse.MultiplyPoint3x4(Vector3.zero);
                Vector3 pe = binds[fi].inverse.MultiplyPoint3x4(Vector3.zero);
                Vector3 ph = binds[hi].inverse.MultiplyPoint3x4(Vector3.zero);
                Vector3 ua = (pe - pu).normalized, fa = (ph - pe).normalized;
                float w = Mathf.Max(.0001f, (ph - pe).magnitude * width);

                // กระดูกช่วย: ลูกของต้นแขน วางตรงข้อศอก ทิศเดียวกับปลายแขนตอน bind
                var helper = new GameObject(fore.name + "_ElbowHelper").transform;
                helper.SetParent(upper, false);
                helper.localPosition = fore.localPosition;
                helper.localRotation = fore.localRotation;
                helper.localScale = Vector3.one;
                int ei = boneList.Count;
                boneList.Add(helper);
                binds.Add(binds[fi]);
                helpers[side] = helper; forearms[side] = fore;

                for (int v = 0; v < weights.Length; v++)
                {
                    var bw = weights[v];
                    float wu = Get(bw, ui), wf = Get(bw, fi), s = wu + wf;
                    if (s < .01f) continue;
                    Vector3 p = verts[v] - pe;
                    float x = Mathf.Abs(Vector3.Dot(p, fa) > 0f ? Vector3.Dot(p, fa) : Vector3.Dot(p, ua));
                    float b = Mathf.Clamp01(1f - x / w); b = b * b * (3f - 2f * b) * strength;
                    if (b <= 0f) continue;
                    weights[v] = Rebuild(bw, ui, wu * (1f - b), fi, wf * (1f - b), ei, s * b);
                }
            }

            mesh.boneWeights = weights;
            mesh.bindposes = binds.ToArray();
            body.bones = boneList.ToArray();
            body.sharedMesh = mesh;
        }

        private static float Get(BoneWeight b, int i)
        {
            float w = 0f;
            if (b.boneIndex0 == i) w += b.weight0;
            if (b.boneIndex1 == i) w += b.weight1;
            if (b.boneIndex2 == i) w += b.weight2;
            if (b.boneIndex3 == i) w += b.weight3;
            return w;
        }

        private static BoneWeight Rebuild(BoneWeight b, int ui, float wu, int fi, float wf, int ei, float we)
        {
            var idx = new System.Collections.Generic.List<int>();
            var wts = new System.Collections.Generic.List<float>();
            System.Action<int, float> add = (i, w) =>
            {
                if (w <= 0f) return;
                int k = idx.IndexOf(i);
                if (k >= 0) wts[k] += w; else { idx.Add(i); wts.Add(w); }
            };
            int[] oi = { b.boneIndex0, b.boneIndex1, b.boneIndex2, b.boneIndex3 };
            float[] ow = { b.weight0, b.weight1, b.weight2, b.weight3 };
            for (int k = 0; k < 4; k++) if (oi[k] != ui && oi[k] != fi) add(oi[k], ow[k]);
            add(ui, wu); add(fi, wf); add(ei, we);
            // เก็บ 4 อันที่หนักสุด แล้ว normalize
            while (idx.Count > 4)
            {
                int m = 0; for (int k = 1; k < wts.Count; k++) if (wts[k] < wts[m]) m = k;
                idx.RemoveAt(m); wts.RemoveAt(m);
            }
            float sum = 0f; foreach (var w in wts) sum += w;
            for (int k = 0; k < wts.Count; k++) wts[k] /= Mathf.Max(sum, 1e-6f);
            // เรียงจากมากไปน้อย
            for (int a = 0; a < wts.Count; a++) for (int c = a + 1; c < wts.Count; c++)
                if (wts[c] > wts[a]) { var t = wts[a]; wts[a] = wts[c]; wts[c] = t; var ti = idx[a]; idx[a] = idx[c]; idx[c] = ti; }
            var r = new BoneWeight();
            if (idx.Count > 0) { r.boneIndex0 = idx[0]; r.weight0 = wts[0]; }
            if (idx.Count > 1) { r.boneIndex1 = idx[1]; r.weight1 = wts[1]; }
            if (idx.Count > 2) { r.boneIndex2 = idx[2]; r.weight2 = wts[2]; }
            if (idx.Count > 3) { r.boneIndex3 = idx[3]; r.weight3 = wts[3]; }
            return r;
        }

        private void LateUpdate()
        {
            for (int i = 0; i < 2; i++)
            {
                if (!helpers[i] || !forearms[i]) continue;
                // forearm.localRotation อยู่ใน space ของต้นแขน เหมือนกระดูกช่วย
                helpers[i].localPosition = forearms[i].localPosition;
                helpers[i].localRotation = Quaternion.Slerp(restLocal(i), forearms[i].localRotation, follow);
            }
        }

        private Quaternion[] rest;
        private Quaternion restLocal(int i)
        {
            if (rest == null)
            {
                rest = new Quaternion[2];
                var sk = animator.avatar.humanDescription.skeleton;
                for (int s = 0; s < 2; s++)
                {
                    rest[s] = forearms[s] ? forearms[s].localRotation : Quaternion.identity;
                    if (forearms[s]) foreach (var b in sk) if (b.name == forearms[s].name) { rest[s] = b.rotation; break; }
                }
            }
            return rest[i];
        }
    }
}
