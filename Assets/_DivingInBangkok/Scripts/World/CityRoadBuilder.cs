using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// สร้างถนนโค้งต่อเนื่องจากเส้นทาง (Catmull-Rom spline) พร้อมทางเท้าและสะพาน
/// แก้จุดถนนใน Inspector แล้วคลิกขวาที่หัวคอมโพเนนต์ > "Rebuild Roads"
/// ความสูง (y) ของแต่ละจุดคือความสูงเพิ่มจากพื้น เช่น ช่วงสะพาน
/// </summary>
public partial class CityRoadBuilder : MonoBehaviour
{
    [System.Serializable]
    public class RoadPath
    {
        public string label;
        [Tooltip("ครึ่งหนึ่งของความกว้างถนน (เมตร)")] public float halfWidth = 3.5f;
        public bool sidewalks = true;
        [Tooltip("จุดกลางถนน (local space) y = ความสูงเพิ่มจากพื้น")] public Vector3[] points;
    }

    [System.Serializable]
    public class Junction
    {
        public Vector3 position;
        [Tooltip("รัศมีแผ่นทางแยก ทางเท้าจะหยุดก่อนถึงตรงนี้")] public float radius = 5.5f;
    }

    [Header("ข้อมูลถนน")]
    public List<RoadPath> roads = new List<RoadPath>();
    public List<Junction> junctions = new List<Junction>();

    [Header("ขนาด")]
    [Tooltip("ถนนที่ครึ่งกว้าง >= ค่านี้ใช้วัสดุถนนใหญ่")] public float majorHalfWidthThreshold = 5f;
    [Tooltip("ระยะห่างจุดที่สุ่มตามเส้นโค้ง ยิ่งน้อยยิ่งเนียน")] public float sampleSpacing = 2f;
    public float roadHeight = 0.10f;
    public float sidewalkWidth = 2f;
    public float curbHeight = 0.15f;
    [Tooltip("ความยาวเส้นแบ่งเลนหนึ่งรอบ (ต้องตรงกับ texture)")] public float markingLength = 9f;
    [Tooltip("ความหนาสูงสุดของพื้นสะพานด้านล่าง")] public float maxBridgeThickness = 1f;
    public bool addColliders = true;

    [Header("วัสดุ")]
    public Material majorRoadMaterial;
    public Material minorRoadMaterial;
    public Material sidewalkMaterial;

    class MD
    {
        public List<Vector3> v = new List<Vector3>();
        public List<Vector2> uv = new List<Vector2>();
        public List<int> t = new List<int>();
    }

    [ContextMenu("Rebuild Roads")]
    public void Rebuild()
    {
        var old = transform.Find("Generated");
        if (old != null)
        {
            if (Application.isPlaying) Destroy(old.gameObject); else DestroyImmediate(old.gameObject);
        }
        var holder = new GameObject("Generated");
        holder.transform.SetParent(transform, false);

        var major = new MD(); var minor = new MD(); var walk = new MD();
        var junc = new MD();
        var marks = new MD();
        float[,] stops = BuildJunctions(junc, walk, marks);
        for (int ri = 0; ri < roads.Count; ri++)
        {
            var r = roads[ri];
            if (r.points == null || r.points.Length < 2) continue;
            BuildRoad(r, r.halfWidth >= majorHalfWidthThreshold ? major : minor, walk, stops[ri, 0], stops[ri, 1]);
        }
        Emit(holder.transform, "Junctions", junc, junctionMaterial, addColliders);
        Emit(holder.transform, "Markings", marks, markingMaterial, false);
        Emit(holder.transform, "Asphalt_Major", major, majorRoadMaterial, addColliders);
        Emit(holder.transform, "Asphalt_Minor", minor, minorRoadMaterial, addColliders);
        Emit(holder.transform, "Sidewalks", walk, sidewalkMaterial, addColliders);
    }

    List<Vector3> Resample(Vector3[] p)
    {
        var res = new List<Vector3>();
        for (int i = 0; i < p.Length - 1; i++)
        {
            Vector3 p0 = p[Mathf.Max(i - 1, 0)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(i + 2, p.Length - 1)];
            int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(p1, p2) / Mathf.Max(0.5f, sampleSpacing)));
            for (int k = 0; k < n; k++)
            {
                float t = (float)k / n, t2 = t * t, t3 = t2 * t;
                res.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
            }
        }
        res.Add(p[p.Length - 1]);
        return res;
    }

    bool InJunction(Vector3 p)
    {
        for (int i = 0; i < junctions.Count; i++)
        {
            var j = junctions[i];
            float dx = p.x - j.position.x, dz = p.z - j.position.z;
            float r = j.radius + 0.5f;
            if (dx * dx + dz * dz < r * r) return true;
        }
        return false;
    }

    void BuildRoad(RoadPath r, MD asphalt, MD walk, float stopStart, float stopEnd)
    {
        List<Vector3> s; Vector3[] right, tan, pos; float[] dist;
        Frames(r, out s, out right, out tan, out pos, out dist);
        int n = s.Count;

        // พื้นถนน
        int b = asphalt.v.Count;
        for (int i = 0; i < n; i++)
        {
            float vv = dist[i] / markingLength;
            asphalt.v.Add(pos[i] - right[i] * r.halfWidth); asphalt.uv.Add(new Vector2(0f, vv));
            asphalt.v.Add(pos[i] + right[i] * r.halfWidth); asphalt.uv.Add(new Vector2(1f, vv));
        }
        for (int i = 0; i < n - 1; i++)
        {
            int l0 = b + i * 2, r0 = l0 + 1, l1 = l0 + 2, r1 = l0 + 3;
            asphalt.t.Add(l0); asphalt.t.Add(l1); asphalt.t.Add(r0);
            asphalt.t.Add(r0); asphalt.t.Add(l1); asphalt.t.Add(r1);
        }

        if (!r.sidewalks) return;

        var valid = new bool[n];
        for (int i = 0; i < n; i++) valid[i] = dist[i] >= stopStart && (dist[n - 1] - dist[i]) >= stopEnd;

        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < n - 1; i++)
            {
                if (!valid[i] || !valid[i + 1]) continue;
                Vector3 inA = pos[i] + right[i] * (side * r.halfWidth), inB = pos[i + 1] + right[i + 1] * (side * r.halfWidth);
                Vector3 outA = pos[i] + right[i] * (side * (r.halfWidth + sidewalkWidth)), outB = pos[i + 1] + right[i + 1] * (side * (r.halfWidth + sidewalkWidth));
                Vector3 up = Vector3.up * curbHeight;
                float dA = Mathf.Clamp(s[i].y, 0f, maxBridgeThickness), dB = Mathf.Clamp(s[i + 1].y, 0f, maxBridgeThickness);
                Vector3 toRoadA = -right[i] * side;
                // ผนังขอบทาง (หันเข้าหาถนน)
                Quad(walk, inA, inA + up, inB + up, inB, toRoadA);
                // พื้นทางเท้า
                Quad(walk, inA + up, outA + up, outB + up, inB + up, Vector3.up);
                // ผนังด้านนอก (ลงไปถึงใต้สะพาน)
                Quad(walk, outA + up, outA - Vector3.up * dA, outB - Vector3.up * dB, outB + up, -toRoadA);
            }
        }
        // ท้องสะพาน
        for (int i = 0; i < n - 1; i++)
        {
            if (!valid[i] || !valid[i + 1]) continue;
            float dA = Mathf.Clamp(s[i].y, 0f, maxBridgeThickness), dB = Mathf.Clamp(s[i + 1].y, 0f, maxBridgeThickness);
            if (dA < 0.02f && dB < 0.02f) continue;
            float w = r.halfWidth + sidewalkWidth;
            Vector3 la = pos[i] - right[i] * w - Vector3.up * dA, ra = pos[i] + right[i] * w - Vector3.up * dA;
            Vector3 lb = pos[i + 1] - right[i + 1] * w - Vector3.up * dB, rb = pos[i + 1] + right[i + 1] * w - Vector3.up * dB;
            Quad(walk, la, ra, rb, lb, Vector3.down);
        }
    }

    static void Quad(MD m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint)
    {
        int i = m.v.Count;
        m.v.Add(a); m.v.Add(b); m.v.Add(c); m.v.Add(d);
        for (int k = 0; k < 4; k++) m.uv.Add(Vector2.zero);
        bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), hint) < 0f;
        if (!flip) { m.t.Add(i); m.t.Add(i + 1); m.t.Add(i + 2); m.t.Add(i); m.t.Add(i + 2); m.t.Add(i + 3); }
        else { m.t.Add(i); m.t.Add(i + 2); m.t.Add(i + 1); m.t.Add(i); m.t.Add(i + 3); m.t.Add(i + 2); }
    }

    static void Emit(Transform parent, string name, MD d, Material mat, bool collider)
    {
        if (d.v.Count == 0) return;
        var mesh = new Mesh { name = name };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(d.v);
        mesh.SetUVs(0, d.uv);
        mesh.SetTriangles(d.t, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
    }
}
