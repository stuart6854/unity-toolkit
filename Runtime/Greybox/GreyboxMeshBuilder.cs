using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StuMillman.Toolkit.Greybox
{
    /// <summary>
    /// Small mesh builder for greybox geometry. Flat faces are oriented automatically using a point
    /// inside the solid, so callers don't need to worry about winding order.
    /// </summary>
    internal sealed class GreyboxMeshBuilder
    {
        readonly List<Vector3> _vertices = new();
        readonly List<Vector3> _normals = new();
        readonly List<Vector2> _uvs = new();
        readonly List<int> _triangles = new();

        /// <summary>Applied to every point added. Should be rigid (rotation + translation).</summary>
        public Matrix4x4 Matrix = Matrix4x4.identity;

        public void Clear()
        {
            _vertices.Clear();
            _normals.Clear();
            _uvs.Clear();
            _triangles.Clear();
            Matrix = Matrix4x4.identity;
        }

        public void ApplyTo(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = _vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        }

        // ---------- Flat faces ----------

        public void Box(Vector3 min, Vector3 max)
        {
            if (max.x - min.x <= 1e-5f || max.y - min.y <= 1e-5f || max.z - min.z <= 1e-5f) return;

            var c = (min + max) * 0.5f;
            Vector3 P(float x, float y, float z) => new(x, y, z);
            var a = P(min.x, min.y, min.z); var b = P(max.x, min.y, min.z);
            var d = P(min.x, min.y, max.z); var e = P(max.x, min.y, max.z);
            var f = P(min.x, max.y, min.z); var g = P(max.x, max.y, min.z);
            var h = P(min.x, max.y, max.z); var i = P(max.x, max.y, max.z);

            Quad(a, b, e, d, c); // bottom
            Quad(f, g, i, h, c); // top
            Quad(a, b, g, f, c); // -Z
            Quad(d, e, i, h, c); // +Z
            Quad(a, d, h, f, c); // -X
            Quad(b, e, i, g, c); // +X
        }

        /// <summary>Adds a quad (points in order around it, either winding) facing away from <paramref name="inside"/>.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
        {
            a = Matrix.MultiplyPoint3x4(a); b = Matrix.MultiplyPoint3x4(b);
            c = Matrix.MultiplyPoint3x4(c); d = Matrix.MultiplyPoint3x4(d);
            inside = Matrix.MultiplyPoint3x4(inside);

            var n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(c - a, d - a);
            if (n.sqrMagnitude < 1e-12f) return;

            if (Vector3.Dot(n, (a + b + c + d) * 0.25f - inside) < 0f)
            {
                (b, d) = (d, b);
                n = -n;
            }

            n.Normalize();
            var start = _vertices.Count;
            AddFlat(a, n); AddFlat(b, n); AddFlat(c, n); AddFlat(d, n);
            AddTriangleIfValid(start, start + 1, start + 2);
            AddTriangleIfValid(start, start + 2, start + 3);
        }

        /// <summary>Adds a triangle facing away from <paramref name="inside"/>.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            a = Matrix.MultiplyPoint3x4(a); b = Matrix.MultiplyPoint3x4(b); c = Matrix.MultiplyPoint3x4(c);
            inside = Matrix.MultiplyPoint3x4(inside);

            var n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f)
            {
                (b, c) = (c, b);
                n = -n;
            }

            n.Normalize();
            var start = _vertices.Count;
            AddFlat(a, n); AddFlat(b, n); AddFlat(c, n);
            _triangles.Add(start); _triangles.Add(start + 1); _triangles.Add(start + 2);
        }

        /// <summary>
        /// A curved slab segment. <paramref name="map"/> turns (radius, angle in radians, height) into a point.
        /// Bottom/top heights can differ at each end (for ramps). Split into <paramref name="subdivisions"/> pieces.
        /// </summary>
        public void Sector(System.Func<float, float, float, Vector3> map, float r0, float r1, float a0, float a1,
            float bottom0, float top0, float bottom1, float top1, int subdivisions, bool capStart, bool capEnd)
        {
            subdivisions = Mathf.Max(1, subdivisions);
            for (var s = 0; s < subdivisions; s++)
            {
                var t0 = (float)s / subdivisions;
                var t1 = (float)(s + 1) / subdivisions;
                var aa = Mathf.Lerp(a0, a1, t0);
                var ab = Mathf.Lerp(a0, a1, t1);
                var ba = Mathf.Lerp(bottom0, bottom1, t0);
                var bb = Mathf.Lerp(bottom0, bottom1, t1);
                var ta = Mathf.Lerp(top0, top1, t0);
                var tb = Mathf.Lerp(top0, top1, t1);

                var ib = map(r0, aa, ba); var ob = map(r1, aa, ba);
                var it = map(r0, aa, ta); var ot = map(r1, aa, ta);
                var ib2 = map(r0, ab, bb); var ob2 = map(r1, ab, bb);
                var it2 = map(r0, ab, tb); var ot2 = map(r1, ab, tb);
                var inside = (ib + ob + it + ot + ib2 + ob2 + it2 + ot2) / 8f;

                Quad(ib, ob, ob2, ib2, inside); // bottom
                Quad(it, ot, ot2, it2, inside); // top
                Quad(ib, ib2, it2, it, inside); // inner
                Quad(ob, ob2, ot2, ot, inside); // outer
                if (s == 0 && capStart) Quad(ib, ob, ot, it, inside);
                if (s == subdivisions - 1 && capEnd) Quad(ib2, ob2, ot2, it2, inside);
            }
        }

        // ---------- Smooth surfaces of revolution ----------

        /// <summary>
        /// Revolves profile strips around the Y axis. Profile points are (radius, height) in a local space
        /// where radius 1 is the outer edge; <paramref name="scale"/> stretches that space to metres.
        /// Each strip is smooth; separate strips give hard edges. Normals are (radial, y) in local space.
        /// </summary>
        public void Revolve(List<(Vector2 point, Vector2 normal)[]> strips, int segments, Vector3 scale, Vector3 offset)
        {
            segments = Mathf.Max(3, segments);
            foreach (var strip in strips)
            {
                var start = _vertices.Count;
                var rows = strip.Length;
                for (var i = 0; i < rows; i++)
                {
                    var (p, n) = strip[i];
                    for (var j = 0; j <= segments; j++)
                    {
                        var theta = j * Mathf.PI * 2f / segments;
                        var cos = Mathf.Cos(theta);
                        var sin = Mathf.Sin(theta);
                        var pos = new Vector3(cos * p.x * scale.x, p.y * scale.y, sin * p.x * scale.z) + offset;
                        var nl = new Vector3(cos * n.x, n.y, sin * n.x);
                        var nw = new Vector3(nl.x / scale.x, nl.y / scale.y, nl.z / scale.z).normalized;

                        pos = Matrix.MultiplyPoint3x4(pos);
                        nw = Matrix.MultiplyVector(nw).normalized;
                        _vertices.Add(pos);
                        _normals.Add(nw);
                        _uvs.Add(new Vector2((float)j / segments, (float)i / Mathf.Max(1, rows - 1)));
                    }
                }

                var stride = segments + 1;
                for (var i = 0; i < rows - 1; i++)
                for (var j = 0; j < segments; j++)
                {
                    var a = start + i * stride + j;
                    var b = a + stride;
                    SmoothTri(a, b, b + 1);
                    SmoothTri(a, b + 1, a + 1);
                }
            }
        }

        // ---------- Internals ----------

        void AddFlat(Vector3 p, Vector3 n)
        {
            _vertices.Add(p);
            _normals.Add(n);
            var ax = Mathf.Abs(n.x);
            var ay = Mathf.Abs(n.y);
            var az = Mathf.Abs(n.z);
            _uvs.Add(ax >= ay && ax >= az ? new Vector2(p.z, p.y) : ay >= az ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y));
        }

        void AddTriangleIfValid(int a, int b, int c)
        {
            if (Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]).sqrMagnitude < 1e-12f) return;
            _triangles.Add(a); _triangles.Add(b); _triangles.Add(c);
        }

        /// <summary>Adds a triangle wound to agree with its vertex normals. Skips degenerate triangles (poles).</summary>
        void SmoothTri(int a, int b, int c)
        {
            var n = Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]);
            if (n.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(n, _normals[a] + _normals[b] + _normals[c]) < 0f)
                (b, c) = (c, b);
            _triangles.Add(a); _triangles.Add(b); _triangles.Add(c);
        }
    }
}
