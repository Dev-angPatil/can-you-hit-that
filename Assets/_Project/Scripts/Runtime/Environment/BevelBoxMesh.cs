using System.Collections.Generic;
using UnityEngine;

namespace CanYouHitThat.Environment
{
    /// <summary>
    /// Procedural box with rounded (bevelled) edges and corners. Bevels catch the light and are most of
    /// what makes simple blockout geometry read as "stylised tactical shooter" instead of "grey cubes".
    /// UVs are in metres (1 UV unit = 1 m) so textures keep the same scale on every piece.
    /// </summary>
    public static class BevelBoxMesh
    {
        static readonly Dictionary<(Vector3, float, int), Mesh> Cache = new Dictionary<(Vector3, float, int), Mesh>();

        public static Mesh Get(Vector3 size, float radius, int segments = 2)
        {
            float maxR = 0.5f * Mathf.Min(size.x, Mathf.Min(size.y, size.z)) - 1e-3f;
            radius = Mathf.Clamp(radius, 0f, Mathf.Max(0f, maxR));
            if (radius <= 0f) segments = 0;

            var key = (size, radius, segments);
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            var b = new Builder(size * 0.5f, radius, segments);
            b.Face(Vector3.right, Vector3.up, Vector3.forward);
            b.Face(Vector3.left, Vector3.forward, Vector3.up);
            b.Face(Vector3.up, Vector3.forward, Vector3.right);
            b.Face(Vector3.down, Vector3.right, Vector3.forward);
            b.Face(Vector3.forward, Vector3.right, Vector3.up);
            b.Face(Vector3.back, Vector3.up, Vector3.right);

            var mesh = b.ToMesh($"BevelBox {size.x:0.##}x{size.y:0.##}x{size.z:0.##} r{radius:0.###}");
            Cache[key] = mesh;
            return mesh;
        }

        sealed class Builder
        {
            readonly Vector3 _half, _inner;
            readonly float _r;
            readonly int _seg;
            readonly List<Vector3> _v = new List<Vector3>();
            readonly List<Vector3> _n = new List<Vector3>();
            readonly List<Vector2> _uv = new List<Vector2>();
            readonly List<int> _t = new List<int>();

            public Builder(Vector3 half, float r, int seg)
            {
                _half = half;
                _r = r;
                _seg = seg;
                _inner = half - Vector3.one * r;
            }

            /// <summary>Face with outward normal n; u × v = n so triangles (a, a+u, a+v) face outward in Unity.</summary>
            public void Face(Vector3 n, Vector3 u, Vector3 v)
            {
                float hn = Vector3.Dot(_half, Abs(n));
                float[] cu = Coords(Vector3.Dot(_half, Abs(u)));
                float[] cv = Coords(Vector3.Dot(_half, Abs(v)));
                int start = _v.Count;

                for (int i = 0; i < cu.Length; i++)
                for (int j = 0; j < cv.Length; j++)
                {
                    Vector3 p = n * hn + u * cu[i] + v * cv[j];
                    Vector3 normal = n;
                    if (_r > 0f)
                    {
                        Vector3 inner = new Vector3(
                            Mathf.Clamp(p.x, -_inner.x, _inner.x),
                            Mathf.Clamp(p.y, -_inner.y, _inner.y),
                            Mathf.Clamp(p.z, -_inner.z, _inner.z));
                        normal = (p - inner).normalized;
                        p = inner + normal * _r;
                    }
                    _v.Add(p);
                    _n.Add(normal);
                    _uv.Add(new Vector2(cu[i], cv[j]));
                }

                int nv = cv.Length;
                for (int i = 0; i < cu.Length - 1; i++)
                for (int j = 0; j < nv - 1; j++)
                {
                    int a = start + i * nv + j, au = a + nv, av = a + 1, auv = au + 1;
                    _t.Add(a); _t.Add(au); _t.Add(av);
                    _t.Add(au); _t.Add(auv); _t.Add(av);
                }
            }

            /// <summary>Grid coordinates along one axis: dense inside the bevel band, flat in the middle.</summary>
            float[] Coords(float half)
            {
                if (_seg == 0) return new[] { -half, half };
                var c = new List<float>();
                for (int i = 0; i <= _seg; i++) c.Add(-half + _r * i / _seg);
                for (int i = 0; i <= _seg; i++) c.Add(half - _r + _r * i / _seg);
                return c.ToArray();
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (_v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(_v);
                m.SetNormals(_n);
                m.SetUVs(0, _uv);
                m.SetTriangles(_t, 0);
                m.RecalculateBounds();
                m.RecalculateTangents();
                return m;
            }

            static Vector3 Abs(Vector3 a) => new Vector3(Mathf.Abs(a.x), Mathf.Abs(a.y), Mathf.Abs(a.z));
        }
    }
}
