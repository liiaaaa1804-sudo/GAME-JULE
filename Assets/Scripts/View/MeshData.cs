using System;
using System.Collections.Generic;

namespace ChessMaster.View
{
    /// <summary>Titik 3D sederhana agar pembuatan geometri dapat diuji di luar Unity.</summary>
    public struct V3
    {
        public float x, y, z;
        public V3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static V3 operator +(V3 a, V3 b) { return new V3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static V3 operator -(V3 a, V3 b) { return new V3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static V3 operator *(V3 a, float s) { return new V3(a.x * s, a.y * s, a.z * s); }
        public static V3 Cross(V3 a, V3 b) { return new V3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
        public static float Dot(V3 a, V3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
        public V3 Normalized
        {
            get
            {
                float m = (float)Math.Sqrt(x * x + y * y + z * z);
                return m < 1e-8f ? new V3(0, 1, 0) : this * (1f / m);
            }
        }
    }

    /// <summary>Kumpulan simpul dan segitiga (urutan searah jarum jam = sisi depan di Unity).</summary>
    public sealed class MeshData
    {
        public readonly List<V3> Vertices = new List<V3>();
        public readonly List<V3> Normals = new List<V3>();
        public readonly List<int> Triangles = new List<int>();

        private int Add(V3 p, V3 n)
        {
            Vertices.Add(p);
            Normals.Add(n);
            return Vertices.Count - 1;
        }

        /// <summary>Segitiga yang urutannya disesuaikan otomatis dengan arah normal.</summary>
        private void Tri(int a, int b, int c)
        {
            V3 face = V3.Cross(Vertices[b] - Vertices[a], Vertices[c] - Vertices[a]);
            if (V3.Dot(face, face) < 1e-12f) return;
            V3 wanted = Normals[a] + Normals[b] + Normals[c];
            Triangles.Add(a);
            if (V3.Dot(face, wanted) >= 0) { Triangles.Add(b); Triangles.Add(c); }
            else { Triangles.Add(c); Triangles.Add(b); }
        }

        private void FlatTri(V3 a, V3 b, V3 c, V3 outward)
        {
            V3 n = V3.Cross(b - a, c - a).Normalized;
            if (V3.Dot(n, outward) < 0) n = n * -1f;
            Tri(Add(a, n), Add(b, n), Add(c, n));
        }

        private void FlatQuad(V3 a, V3 b, V3 c, V3 d, V3 outward)
        {
            FlatTri(a, b, c, outward);
            FlatTri(a, c, d, outward);
        }

        /// <summary>Benda putar: profil berupa pasangan (radius, tinggi) dari bawah ke atas.</summary>
        public void Lathe(float[] profile, int sides = 36, float cx = 0, float cz = 0)
        {
            int points = profile.Length / 2;
            var segR = new float[points - 1];
            var segY = new float[points - 1];
            for (int i = 0; i < points - 1; i++)
            {
                float dr = profile[2 * i + 2] - profile[2 * i];
                float dy = profile[2 * i + 3] - profile[2 * i + 1];
                float len = (float)Math.Sqrt(dr * dr + dy * dy);
                if (len < 1e-6f) len = 1;
                segR[i] = dy / len;   // komponen radial normal
                segY[i] = -dr / len;  // komponen vertikal normal
            }

            for (int i = 0; i < points - 1; i++)
            {
                int start = Vertices.Count;
                for (int end = 0; end < 2; end++)
                {
                    float nr = segR[i], ny = segY[i];
                    int other = end == 0 ? i - 1 : i + 1;
                    // Haluskan sambungan yang sudutnya landai, biarkan tajam bila tidak.
                    if (other >= 0 && other < points - 1 && nr * segR[other] + ny * segY[other] > 0.75f)
                    {
                        nr += segR[other];
                        ny += segY[other];
                    }
                    float r = profile[2 * (i + end)], y = profile[2 * (i + end) + 1];
                    for (int s = 0; s <= sides; s++)
                    {
                        double a = 2 * Math.PI * s / sides;
                        float c = (float)Math.Cos(a), sn = (float)Math.Sin(a);
                        Add(new V3(cx + r * c, y, cz + r * sn), new V3(nr * c, ny, nr * sn).Normalized);
                    }
                }
                for (int s = 0; s < sides; s++)
                {
                    int a = start + s, b = start + s + 1, c = start + sides + 1 + s, d = c + 1;
                    Tri(a, c, d);
                    Tri(a, d, b);
                }
            }
        }

        public void Sphere(float cx, float cy, float cz, float radius, int sides = 16, int rings = 10)
        {
            var profile = new float[(rings + 1) * 2];
            for (int i = 0; i <= rings; i++)
            {
                double a = -Math.PI / 2 + Math.PI * i / rings;
                profile[2 * i] = (float)(radius * Math.Cos(a));
                profile[2 * i + 1] = cy + (float)(radius * Math.Sin(a));
            }
            Lathe(profile, sides, cx, cz);
        }

        public void Box(float cx, float cy, float cz, float sx, float sy, float sz)
        {
            var p = new V3[8];
            for (int i = 0; i < 8; i++)
                p[i] = new V3(cx + ((i & 1) != 0 ? sx : -sx) / 2, cy + ((i & 2) != 0 ? sy : -sy) / 2, cz + ((i & 4) != 0 ? sz : -sz) / 2);
            FlatQuad(p[0], p[2], p[6], p[4], new V3(-1, 0, 0));
            FlatQuad(p[1], p[5], p[7], p[3], new V3(1, 0, 0));
            FlatQuad(p[0], p[4], p[5], p[1], new V3(0, -1, 0));
            FlatQuad(p[2], p[3], p[7], p[6], new V3(0, 1, 0));
            FlatQuad(p[0], p[1], p[3], p[2], new V3(0, 0, -1));
            FlatQuad(p[4], p[6], p[7], p[5], new V3(0, 0, 1));
        }

        /// <summary>Potongan cincin tebal (untuk gerigi benteng).</summary>
        public void ArcBlock(float inner, float outer, float y0, float y1, float fromDeg, float toDeg, int steps = 5)
        {
            for (int i = 0; i < steps; i++)
            {
                double a0 = (fromDeg + (toDeg - fromDeg) * i / steps) * Math.PI / 180;
                double a1 = (fromDeg + (toDeg - fromDeg) * (i + 1) / steps) * Math.PI / 180;
                var d0 = new V3((float)Math.Cos(a0), 0, (float)Math.Sin(a0));
                var d1 = new V3((float)Math.Cos(a1), 0, (float)Math.Sin(a1));
                var lo = new V3(0, y0, 0);
                var hi = new V3(0, y1, 0);
                V3 mid = (d0 + d1).Normalized;
                FlatQuad(d0 * outer + lo, d1 * outer + lo, d1 * outer + hi, d0 * outer + hi, mid);
                FlatQuad(d0 * inner + lo, d1 * inner + lo, d1 * inner + hi, d0 * inner + hi, mid * -1f);
                FlatQuad(d0 * inner + hi, d1 * inner + hi, d1 * outer + hi, d0 * outer + hi, new V3(0, 1, 0));
                if (i == 0) FlatQuad(d0 * inner + lo, d0 * outer + lo, d0 * outer + hi, d0 * inner + hi, V3.Cross(d0, new V3(0, 1, 0)));
                if (i == steps - 1) FlatQuad(d1 * inner + lo, d1 * outer + lo, d1 * outer + hi, d1 * inner + hi, V3.Cross(new V3(0, 1, 0), d1));
            }
        }

        /// <summary>Poligon 2D (bidang XY) yang ditebalkan pada sumbu Z dengan tepi miring.</summary>
        public void Extrude(float[] outline, float halfDepth, float bevel)
        {
            int n = outline.Length / 2;
            float area = 0;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                area += outline[2 * i] * outline[2 * j + 1] - outline[2 * j] * outline[2 * i + 1];
            }
            var full = new V3[n];
            for (int i = 0; i < n; i++)
            {
                int k = area > 0 ? i : n - 1 - i; // jadikan berlawanan arah jarum jam
                full[i] = new V3(outline[2 * k], outline[2 * k + 1], 0);
            }

            var inset = new V3[n];
            var edgeOut = new V3[n];
            for (int i = 0; i < n; i++)
            {
                V3 d = full[(i + 1) % n] - full[i];
                edgeOut[i] = new V3(d.y, -d.x, 0).Normalized;
            }
            for (int i = 0; i < n; i++)
            {
                V3 a = edgeOut[(i + n - 1) % n], b = edgeOut[i];
                float k = bevel / Math.Max(0.5f, 1 + V3.Dot(a, b));
                inset[i] = full[i] - (a + b) * k;
            }

            var z0 = new V3(0, 0, halfDepth);
            var z1 = new V3(0, 0, halfDepth - bevel);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                FlatQuad(full[i] - z1, full[j] - z1, full[j] + z1, full[i] + z1, edgeOut[i]);
                FlatQuad(full[i] + z1, full[j] + z1, inset[j] + z0, inset[i] + z0, edgeOut[i] + new V3(0, 0, 1));
                FlatQuad(full[i] - z1, full[j] - z1, inset[j] - z0, inset[i] - z0, edgeOut[i] - new V3(0, 0, 1));
            }

            foreach (var t in Triangulate(inset))
            {
                FlatTri(inset[t[0]] + z0, inset[t[1]] + z0, inset[t[2]] + z0, new V3(0, 0, 1));
                FlatTri(inset[t[0]] - z0, inset[t[1]] - z0, inset[t[2]] - z0, new V3(0, 0, -1));
            }
        }

        private static List<int[]> Triangulate(V3[] p)
        {
            var result = new List<int[]>();
            var idx = new List<int>();
            for (int i = 0; i < p.Length; i++) idx.Add(i);
            int guard = 0;
            while (idx.Count > 3 && guard++ < 1000)
            {
                for (int i = 0; i < idx.Count; i++)
                {
                    int a = idx[(i + idx.Count - 1) % idx.Count], b = idx[i], c = idx[(i + 1) % idx.Count];
                    if (Area(p[a], p[b], p[c]) <= 0) continue;
                    bool contains = false;
                    foreach (int q in idx)
                    {
                        if (q == a || q == b || q == c) continue;
                        if (Area(p[a], p[b], p[q]) >= 0 && Area(p[b], p[c], p[q]) >= 0 && Area(p[c], p[a], p[q]) >= 0) { contains = true; break; }
                    }
                    if (contains) continue;
                    result.Add(new[] { a, b, c });
                    idx.RemoveAt(i);
                    break;
                }
            }
            if (idx.Count == 3) result.Add(new[] { idx[0], idx[1], idx[2] });
            return result;
        }

        private static float Area(V3 a, V3 b, V3 c)
        {
            return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        }
    }
}
