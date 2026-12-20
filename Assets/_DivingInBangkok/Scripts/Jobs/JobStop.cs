using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>
    /// จุดรับส่งผู้โดยสาร วางริมถนนได้ทุกที่ ระบบงานจะสุ่มคู่จุดเอง
    /// ตัวจุด = ที่จอดรถ (ในเลนริมฟุตบาท), Passenger Anchor = ที่ผู้โดยสารยืนรอบนฟุตบาท
    /// </summary>
    public sealed class JobStop : MonoBehaviour
    {
        [SerializeField, Tooltip("ชื่อที่แสดงในเกม (ไทย)")] private string thaiName = "จุดรับส่ง";
        [SerializeField, Tooltip("ชื่อที่แสดงในเกม (อังกฤษ)")] private string englishName = "Stop";
        [SerializeField, Min(2f), Tooltip("รถต้องจอดห่างจุดนี้ไม่เกินกี่เมตร")] private float radius = 7f;
        [SerializeField, Tooltip("ที่ผู้โดยสารยืนรอ (เว้นว่าง = ตัวจุดเอง)")] private Transform passengerAnchor;
        [SerializeField, Tooltip("ปิด = ไม่สุ่มจุดนี้")] private bool usable = true;

        public string DisplayName => Loc.IsThai || string.IsNullOrEmpty(englishName) ? thaiName : englishName;
        public Transform PassengerAnchor => passengerAnchor ? passengerAnchor : transform;
        public float Radius => radius;
        public bool Usable => usable && isActiveAndEnabled;

        public bool Contains(Vector3 world)
        {
            Vector3 d = world - transform.position;
            d.y = 0f;
            return d.sqrMagnitude <= radius * radius;
        }

        public void Configure(string thai, string english, Transform anchor, float stopRadius)
        {
            thaiName = thai;
            englishName = english;
            passengerAnchor = anchor;
            radius = stopRadius;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, .78f, .1f, .9f);
            Gizmos.DrawWireSphere(transform.position, radius);
            if (passengerAnchor)
            {
                Gizmos.DrawLine(transform.position, passengerAnchor.position);
                Gizmos.DrawSphere(passengerAnchor.position, .35f);
            }
        }
    }
}
