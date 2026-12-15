using System.Collections.Generic;
using UnityEngine;

/// <summary>ส่วนสร้างทางแยก: รูปทรงตามถนนที่มาบรรจบ มุมโค้งมน ทางเท้าต่อกับถนนพอดี</summary>
public partial class CityRoadBuilder
{
    [Header("ทางแยก")]
    public Material junctionMaterial;
    [Tooltip("ทางแยกที่รัศมี >= ค่านี้ถือเป็นวงเวียน (ไม่สร้างรูปทรงให้)")] public float roundaboutRadius = 15f;
    [Tooltip("ยกพื้นทางแยกให้สูงกว่าถนนเล็กน้อยกันภาพกะพริบ")] public float junctionLift = 0.03f;
    [Tooltip("รัศมีโค้งมนของมุมทางแยกและทางเท้า (เมตร) ใส่ 0.5 ถ้าอยากได้มุมเหลี่ยม")] public float cornerRadius = 6f;

    [Header("ทางม้าลาย / เส้นหยุดรถ")]
    public Material markingMaterial;
    public bool crosswalks = true;
    [Tooltip("ความยาวทางม้าลาย (ตามแนวถนน)")] public float crosswalkLength = 3f;
    [Tooltip("ความกว้างแถบทางม้าลายแต่ละแถบ")] public float stripeWidth = 0.5f;
    public float markingLift = 0.03f;

    class Arm
    {
        public int road; public bool atStart;
        public Vector3 dir, left;
        public float w, ang, s;
        public Vector3 D, L, Q, cw, ccw;
    }

    class RF
    {
        public List<Vector3> s; public Vector3[] right, tan, pos; public float[] dist;
    }

    static Vector3 Flat(Vector3 v) { return new Vector3(v.x, 0f, v.z); }

    void Frames(RoadPath r, out List<Vector3> s, out Vector3[] right, out Vector3[] tan, out Vector3[] pos, out float[] dist)
    {
        s = Resample(r.points);
        int n = s.Count;
        right = new Vector3[n]; tan = new Vector3[n]; dist = new float[n]; pos = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            Vector3 d = s[Mathf.Min(i + 1, n - 1)] - s[Mathf.Max(i - 1, 0)];
            d.y = 0f;
            if (d.sqrMagnitude < 1e-6f) d = i > 0 ? tan[i - 1] : Vector3.forward;
            tan[i] = d.normalized;
            right[i] = Vector3.Cross(Vector3.up, tan[i]);
            pos[i] = new Vector3(s[i].x, s[i].y + roadHeight, s[i].z);
            if (i > 0) dist[i] = dist[i - 1] + Vector3.Distance(pos[i], pos[i - 1]);
        }
    }

    float[,] BuildJunctions(MD junc, MD walk, MD marks)
    {
        var stops = new float[roads.Count, 2];
        var cache = new Dictionary<int, RF>();
        foreach (var j in junctions)
        {
            var c = new Vector3(j.position.x, 0f, j.position.z);
            var arms = new List<Arm>();
            for (int ri = 0; ri < roads.Count; ri++)
            {
                var r = roads[ri];
                if (r.points == null || r.points.Length < 2) continue;
                for (int e = 0; e < 2; e++)
                {
                    bool atStart = e == 0;
                    Vector3 end = atStart ? r.points[0] : r.points[r.points.Length - 1];
                    if (Flat(end - c).magnitude > 2f) continue;
                    Vector3 far = end;
                    for (int k = 1; k < r.points.Length; k++)
                    {
                        far = atStart ? r.points[k] : r.points[r.points.Length - 1 - k];
                        if (Flat(far - c).magnitude >= 5f) break;
                    }
                    Vector3 d = Flat(far - c);
                    if (d.sqrMagnitude < 0.01f) continue;
                    d.Normalize();
                    arms.Add(new Arm { road = ri, atStart = atStart, dir = d, left = new Vector3(-d.z, 0f, d.x), w = r.halfWidth, ang = Mathf.Atan2(d.z, d.x) });
                }
            }
            if (arms.Count == 0) continue;
            if (j.radius >= roundaboutRadius)
            {
                foreach (var a in arms) stops[a.road, a.atStart ? 0 : 1] = j.radius + 0.5f;
                continue;
            }
            if (arms.Count < 2) continue;

            arms.Sort((a, b) => a.ang.CompareTo(b.ang));
            int n = arms.Count;
            var has = new bool[n];
            foreach (var a in arms) a.s = Mathf.Max(a.w, 4f);
            for (int i = 0; i < n; i++)
            {
                var A = arms[i]; var B = arms[(i + 1) % n];
                float gap = B.ang - A.ang; if (gap <= 0f) gap += 2f * Mathf.PI;
                float gd = gap * Mathf.Rad2Deg;
                if (gd >= 150f && gd <= 190f) continue;
                Vector3 rhs = -A.left * A.w - B.left * B.w;
                float det = -A.dir.x * B.dir.z + B.dir.x * A.dir.z;
                if (Mathf.Abs(det) < 0.05f) continue;
                float t = (rhs.x * (-B.dir.z) - (-B.dir.x) * rhs.z) / det;
                float u = (A.dir.x * rhs.z - A.dir.z * rhs.x) / det;
                if (Mathf.Abs(t) > 40f || Mathf.Abs(u) > 40f) continue;
                has[i] = true;
                A.s = Mathf.Max(A.s, t + cornerRadius); B.s = Mathf.Max(B.s, u + cornerRadius);
            }

            // หาจุดหยุดจริงบนถนน (ตรงกับตัวอย่างที่ทางเท้าเริ่มพอดี)
            foreach (var a in arms)
            {
                a.s = Mathf.Min(a.s, 35f);
                RF f;
                if (!cache.TryGetValue(a.road, out f))
                {
                    f = new RF();
                    Frames(roads[a.road], out f.s, out f.right, out f.tan, out f.pos, out f.dist);
                    cache[a.road] = f;
                }
                int m = f.pos.Length, k = -1;
                if (a.atStart) { for (int q = 0; q < m; q++) if (f.dist[q] >= a.s) { k = q; break; } }
                else { for (int q = m - 1; q >= 0; q--) if (f.dist[m - 1] - f.dist[q] >= a.s) { k = q; break; } }
                if (k < 0) k = a.atStart ? m - 1 : 0;
                a.D = Flat(a.atStart ? f.tan[k] : -f.tan[k]).normalized;
                a.L = new Vector3(-a.D.z, 0f, a.D.x);
                a.Q = Flat(f.pos[k]);
                a.cw = a.Q - a.L * a.w;
                a.ccw = a.Q + a.L * a.w;
                stops[a.road, a.atStart ? 0 : 1] = (a.atStart ? f.dist[k] : f.dist[m - 1] - f.dist[k]) - 0.001f;
            }

            if (crosswalks && n >= 3) foreach (var a in arms) AddCrosswalk(marks, a);

            // พื้นทางแยก (fan จากจุดกลาง)
            float py = roadHeight + junctionLift;
            var poly = new List<Vector3>();
            var paths = new List<Vector3>[n];
            for (int i = 0; i < n; i++)
            {
                var A = arms[i]; var B = arms[(i + 1) % n];
                paths[i] = CornerPath(A, B, has[i]);
                poly.Add(A.cw);
                poly.Add(A.ccw);
                for (int k = 1; k < paths[i].Count - 1; k++) poly.Add(paths[i][k]);
            }
            var cc = new Vector3(c.x, py, c.z);
            for (int k = 0; k < poly.Count; k++)
            {
                Vector3 a = poly[k]; a.y = py;
                Vector3 b = poly[(k + 1) % poly.Count]; b.y = py;
                Tri(junc, cc, a, b, Vector3.up);
            }

            // ทางเท้ารอบมุม
            for (int i = 0; i < n; i++) WalkPath(walk, c, paths[i]);
        }
        return stops;
    }

    void AddCrosswalk(MD m, Arm a)
    {
        float y = roadHeight + markingLift;
        Vector3 D = a.D, L = a.L;
        float x0 = 0.6f, margin = 0.6f;
        float span = a.w * 2f - margin * 2f;
        int count = Mathf.Max(1, Mathf.FloorToInt((span + stripeWidth) / (stripeWidth * 2f)));
        float total = count * stripeWidth * 2f - stripeWidth;
        float start = -total * 0.5f;
        for (int k = 0; k < count; k++)
        {
            float l0 = start + k * stripeWidth * 2f, l1 = l0 + stripeWidth;
            Quad(m, MP(a, x0, l0, y), MP(a, x0 + crosswalkLength, l0, y), MP(a, x0 + crosswalkLength, l1, y), MP(a, x0, l1, y), Vector3.up);
        }
        // เส้นหยุดรถ เฉพาะเลนขาเข้า (ขับชิดซ้าย)
        float sx = x0 + crosswalkLength + 0.7f;
        float inner = a.w >= majorHalfWidthThreshold ? -0.8f : -0.25f;
        Quad(m, MP(a, sx, -a.w + 0.15f, y), MP(a, sx + 0.4f, -a.w + 0.15f, y), MP(a, sx + 0.4f, inner, y), MP(a, sx, inner, y), Vector3.up);
    }

    static Vector3 MP(Arm a, float along, float lateral, float y)
    {
        Vector3 p = a.Q + a.D * along + a.L * lateral;
        p.y = y;
        return p;
    }

    List<Vector3> CornerPath(Arm A, Arm B, bool curved)
    {
        Vector3 T1 = A.ccw, T2 = B.cw;
        var l = new List<Vector3>();
        l.Add(T1);
        if (curved)
        {
            Vector3 rhs = T2 - T1;
            float det = -A.D.x * B.D.z + B.D.x * A.D.z;
            Vector3 C = (T1 + T2) * 0.5f;
            if (Mathf.Abs(det) >= 0.05f)
            {
                float t = (rhs.x * (-B.D.z) - (-B.D.x) * rhs.z) / det;
                if (Mathf.Abs(t) < 60f) C = T1 + A.D * t;
            }
            const int N = 6;
            for (int k = 1; k < N; k++)
            {
                float tau = (float)k / N, o = 1f - tau;
                l.Add(o * o * T1 + 2f * o * tau * C + tau * tau * T2);
            }
        }
        l.Add(T2);
        return l;
    }

    void WalkPath(MD walk, Vector3 c, List<Vector3> path)
    {
        for (int k = path.Count - 1; k > 0; k--)
            if (Flat(path[k] - path[k - 1]).magnitude < 0.05f) path.RemoveAt(k);
        int m = path.Count;
        if (m < 2) return;
        for (int k = 0; k < m; k++) path[k] = new Vector3(path[k].x, roadHeight, path[k].z);
        var nrm = new Vector3[m - 1];
        for (int k = 0; k < m - 1; k++)
        {
            Vector3 d = path[k + 1] - path[k];
            Vector3 nn = new Vector3(-d.z, 0f, d.x).normalized;
            if (Vector3.Dot(nn, (path[k] + path[k + 1]) * 0.5f - new Vector3(c.x, roadHeight, c.z)) < 0f) nn = -nn;
            nrm[k] = nn;
        }
        var off = new Vector3[m];
        for (int k = 0; k < m; k++)
        {
            if (k == 0) off[k] = nrm[0] * sidewalkWidth;
            else if (k == m - 1) off[k] = nrm[m - 2] * sidewalkWidth;
            else
            {
                Vector3 bis = (nrm[k - 1] + nrm[k]).normalized;
                off[k] = bis * (sidewalkWidth / Mathf.Max(0.4f, Vector3.Dot(bis, nrm[k])));
            }
        }
        Vector3 up = Vector3.up * curbHeight;
        for (int k = 0; k < m - 1; k++)
        {
            Vector3 inA = path[k], inB = path[k + 1], outA = path[k] + off[k], outB = path[k + 1] + off[k + 1];
            Vector3 nn = nrm[k];
            Quad(walk, inA, inA + up, inB + up, inB, -nn);
            Quad(walk, inA + up, outA + up, outB + up, inB + up, Vector3.up);
            Quad(walk, outA + up, outA, outB, outB + up, nn);
        }
    }

    static void Tri(MD m, Vector3 a, Vector3 b, Vector3 c, Vector3 hint)
    {
        int i = m.v.Count;
        m.v.Add(a); m.v.Add(b); m.v.Add(c);
        m.uv.Add(new Vector2(a.x / 9f, a.z / 9f)); m.uv.Add(new Vector2(b.x / 9f, b.z / 9f)); m.uv.Add(new Vector2(c.x / 9f, c.z / 9f));
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), hint) >= 0f) { m.t.Add(i); m.t.Add(i + 1); m.t.Add(i + 2); }
        else { m.t.Add(i); m.t.Add(i + 2); m.t.Add(i + 1); }
    }
}
