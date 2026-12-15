using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>
    /// มือถือ 3D ที่ติดกับกล้องคนขับ: เมื่อเปิด มือจะหยิบเครื่องจากแถวเอวขึ้นมาตรงหน้าเพื่อดูหน้าจอ
    /// เมื่อปิด จะเก็บกลับลงไปที่เอว ปรับตำแหน่ง/หมุน/จังหวะได้ใน Inspector
    /// (ตัวปรับมีสองท่า: Waist = ท่าเก็บ, View = ท่าดูหน้าจอ ค่าเป็นตำแหน่งเทียบกับกล้อง หน่วยเมตร)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PhoneViewmodel : MonoBehaviour
    {
        [Header("อ้างอิง")]
        [SerializeField, Tooltip("ตัวที่ขยับ (เครื่อง + มือ + แขนเสื้อ)")] private Transform pivot;
        [SerializeField, Tooltip("ตัวที่เปิด/ปิดทั้งชุด (ต้องเป็นตัวเดียวกับ Overlay ของ DriverInfoMenuController)")] private GameObject visualRoot;
        [SerializeField, Tooltip("กลุ่มหน้าจอ UI ใช้ล็อกการกดตอนมือกำลังเคลื่อนที่")] private CanvasGroup screen;

        [Header("ท่าเก็บ (แถวเอว)")]
        [SerializeField] private Vector3 waistPosition = new Vector3(0.14f, -0.52f, 0.30f);
        [SerializeField] private Vector3 waistEuler = new Vector3(72f, 0f, 14f);

        [Header("ท่าดูหน้าจอ")]
        [SerializeField] private Vector3 viewPosition = new Vector3(0.03f, -0.055f, 0.26f);
        [SerializeField] private Vector3 viewEuler = new Vector3(-6f, 0f, 0f);

        [Header("จังหวะ")]
        [SerializeField, Min(.1f)] private float raiseSeconds = .65f;
        [SerializeField, Min(.1f)] private float lowerSeconds = .45f;
        [SerializeField, Range(0f, .1f), Tooltip("ยกโค้งขึ้นเล็กน้อยระหว่างทาง")] private float arcLift = .04f;
        [SerializeField, Range(0f, .01f), Tooltip("มือสั่นเบาๆ ตอนถือค้าง")] private float idleSway = .002f;

        private float progress;      // 0 = เก็บที่เอว, 1 = ดูหน้าจอ
        private bool wantOpen;

        [SerializeField, Tooltip("จุดที่มือขวาของตัวละครจับเครื่อง (ลูกของ Pivot)")] private Transform grip;

        [SerializeField, Tooltip("หมุนมือของตัวละครเทียบกับจุดจับ (องศา) ใช้ปรับให้ฝ่ามือหันเข้าหาหลังเครื่อง")] private Vector3 handEuler = Vector3.zero;

        public Transform Grip => grip;
        public Vector3 HandEuler { get => handEuler; set => handEuler = value; }
        public Quaternion HandRotation => grip ? grip.rotation * Quaternion.Euler(handEuler) : Quaternion.identity;
        /// <summary>0 = มือไปจับพวงมาลัยตามปกติ, 1 = มือจับมือถือเต็มที่</summary>
        public float HandWeight => Mathf.SmoothStep(0f, 1f, progress);
        public bool IsRaised => wantOpen && progress >= 1f;

        private void Awake() => Apply();

        public void Raise()
        {
            if (visualRoot) visualRoot.SetActive(true);
            wantOpen = true;
            SetScreenInteractive(false);
        }

        public void Lower()
        {
            wantOpen = false;
            SetScreenInteractive(false);
        }

        private void Update()
        {
            if (!visualRoot || !visualRoot.activeSelf) return;
            float duration = wantOpen ? raiseSeconds : lowerSeconds;
            progress = Mathf.MoveTowards(progress, wantOpen ? 1f : 0f, Time.unscaledDeltaTime / duration);
            Apply();
            if (wantOpen && progress >= 1f) SetScreenInteractive(true);
            else if (!wantOpen && progress <= 0f) visualRoot.SetActive(false);
        }

        private void Apply()
        {
            if (!pivot) return;
            float move = Mathf.SmoothStep(0f, 1f, progress);
            float turn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress * 1.2f));
            Vector3 position = Vector3.Lerp(waistPosition, viewPosition, move) + Vector3.up * (Mathf.Sin(move * Mathf.PI) * arcLift);
            if (progress >= 1f && idleSway > 0f)
            {
                float t = Time.unscaledTime;
                position += new Vector3(Mathf.PerlinNoise(t * .6f, 0f) - .5f, Mathf.PerlinNoise(0f, t * .6f) - .5f, 0f) * (idleSway * 2f);
            }
            pivot.localPosition = position;
            pivot.localRotation = Quaternion.Slerp(Quaternion.Euler(waistEuler), Quaternion.Euler(viewEuler), turn);
        }

        private void SetScreenInteractive(bool value)
        {
            if (!screen) return;
            screen.interactable = value;
            screen.blocksRaycasts = value;
        }
    }
}
