using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>
    /// รายการที่สร้างแถวจากแถวต้นแบบ (ใช้ซ้ำแถวเดิม ไม่สร้างใหม่ทุกครั้ง)
    /// วิธีใช้ในโค้ด: Begin() แล้ว Next() ทีละแถว แล้ว End()
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PhoneList : MonoBehaviour
    {
        [SerializeField, Tooltip("ที่วางแถว (มักเป็น Content ของ ScrollView)")] private RectTransform content;
        [SerializeField, Tooltip("แถวต้นแบบหลัก (ปิดไว้ใน Prefab)")] private PhoneRow template;
        [SerializeField, Tooltip("ข้อความตอนรายการว่าง (ไม่ใส่ก็ได้)")] private GameObject emptyState;

        private readonly Dictionary<PhoneRow, List<PhoneRow>> pools = new Dictionary<PhoneRow, List<PhoneRow>>();
        private readonly Dictionary<PhoneRow, int> used = new Dictionary<PhoneRow, int>();
        private int count;

        public PhoneRow Template => template;

        public void Begin()
        {
            count = 0;
            used.Clear();
        }

        public PhoneRow Next() => Next(template);

        public PhoneRow Next(PhoneRow from)
        {
            if (!from || !content) return null;
            if (!pools.TryGetValue(from, out var pool)) pools[from] = pool = new List<PhoneRow>();
            used.TryGetValue(from, out int index);
            if (index >= pool.Count)
            {
                var row = Instantiate(from, content);
                row.name = from.name + " " + pool.Count;
                pool.Add(row);
            }
            var result = pool[index];
            used[from] = index + 1;
            if (!result.gameObject.activeSelf) result.gameObject.SetActive(true);
            result.transform.SetSiblingIndex(count++);
            return result;
        }

        public void End()
        {
            foreach (var pair in pools)
            {
                used.TryGetValue(pair.Key, out int keep);
                for (int i = keep; i < pair.Value.Count; i++)
                    if (pair.Value[i].gameObject.activeSelf) pair.Value[i].gameObject.SetActive(false);
            }
            if (emptyState) emptyState.SetActive(count == 0);
        }
    }
}
