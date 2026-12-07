using System.Collections.Generic;
using UnityEngine;

namespace StuMillman.Toolkit.Greybox
{
    /// <summary>Mesh generation for each <see cref="GreyboxShapeType"/>.</summary>
    internal static class GreyboxMeshes
    {
        public static void Build(GreyboxShape s, GreyboxMeshBuilder b)
        {
            var size = new Vector3(Mathf.Max(0.01f, s.size.x), Mathf.Max(0.01f, s.size.y), Mathf.Max(0.01f, s.size.z));
            var x = size.x; var y = size.y; var z = size.z;
            var t = Mathf.Max(0.01f, s.thickness);
            var segments = Mathf.Clamp(s.segments, 3, 128);
            var steps = Mathf.Clamp(s.steps, 1, 256);

            switch (s.shape)
            {
                case GreyboxShapeType.Box:
                    b.Box(new Vector3(-x / 2, 0, -z / 2), new Vector3(x / 2, y, z / 2));
                    break;
                case GreyboxShapeType.Ramp:
                    Ramp(b, x, y, z);
                    break;
                case GreyboxShapeType.Cylinder:
                    Cylinder(b, size, segments);
                    break;
                case GreyboxShapeType.Cone:
                    Cone(b, size, segments);
                    break;
                case GreyboxShapeType.Sphere:
                    Sphere(b, size, segments);
                    break;
                case GreyboxShapeType.Capsule:
                    Capsule(b, size, segments, Vector3.zero);
                    break;
                case GreyboxShapeType.Torus:
                    Torus(b, size, t, segments);
                    break;
                case GreyboxShapeType.Stairs:
                    Stairs(b, x, y, z, steps);
                    break;
                case GreyboxShapeType.SpiralStairs:
                    SpiralStairs(b, x / 2, s.innerRadius, y, s.angle, steps);
                    break;
                case GreyboxShapeType.CurvedRamp:
                    CurvedRamp(b, x / 2, s.innerRadius, y, s.angle);
                    break;
                case GreyboxShapeType.Arch:
                    Arch(b, x, y, z, t, segments);
                    break;
                case GreyboxShapeType.DoorFrame:
                    t = Mathf.Min(t, x / 2 - 0.01f, y - 0.01f);
                    b.Box(new Vector3(-x / 2, 0, -z / 2), new Vector3(-x / 2 + t, y - t, z / 2));
                    b.Box(new Vector3(x / 2 - t, 0, -z / 2), new Vector3(x / 2, y - t, z / 2));
                    b.Box(new Vector3(-x / 2, y - t, -z / 2), new Vector3(x / 2, y, z / 2));
                    break;
                case GreyboxShapeType.Pillar:
                    Pillar(b, x, y, z);
                    break;
                case GreyboxShapeType.Wall:
                    Wall(b, x, y, z, s.openings);
                    break;
                case GreyboxShapeType.Floor:
                    b.Box(new Vector3(-x / 2, -y, -z / 2), new Vector3(x / 2, 0, z / 2));
                    break;
                case GreyboxShapeType.Room:
                    Room(b, x, y, z, t, s.capped, s.openings);
                    break;
                case GreyboxShapeType.CornerWall:
                    t = Mathf.Min(t, x, z);
                    b.Box(new Vector3(0, 0, 0), new Vector3(x, y, t));
                    b.Box(new Vector3(0, 0, t), new Vector3(t, y, z));
                    break;
                case GreyboxShapeType.TWall:
                    t = Mathf.Min(t, x, z);
                    b.Box(new Vector3(-x / 2, 0, 0), new Vector3(x / 2, y, t));
                    b.Box(new Vector3(-t / 2, 0, t), new Vector3(t / 2, y, z));
                    break;
                case GreyboxShapeType.ReferenceFigure:
                    Capsule(b, size, segments, Vector3.zero);
                    // Visor at eye height, sticking out towards +Z to show which way is forward.
                    b.Box(new Vector3(-x * 0.3f, y * 0.86f, 0f), new Vector3(x * 0.3f, y * 0.93f, z / 2 + 0.08f));
                    break;
                case GreyboxShapeType.JumpGauge:
                    JumpGauge(b, x, y, z, steps);
                    break;
                default:
                    b.Box(new Vector3(-x / 2, 0, -z / 2), new Vector3(x / 2, y, z / 2));
                    break;
            }
        }

        /// <summary>True for shapes whose collider is a BoxCollider matching their bounds.</summary>
        public static bool UsesBoxCollider(GreyboxShapeType shape) =>
            shape is GreyboxShapeType.Box or GreyboxShapeType.Floor;

        /// <summary>
        /// Where the pivot sits inside the size box, per axis: 0 = at the minimum, 0.5 = centred, 1 = at the maximum.
        /// Used by the resize handles.
        /// </summary>
        public static Vector3 PivotFraction(GreyboxShapeType shape) => shape switch
        {
            GreyboxShapeType.Floor => new Vector3(0.5f, 1f, 0.5f),
            GreyboxShapeType.CornerWall => new Vector3(0f, 0f, 0f),
            GreyboxShapeType.TWall => new Vector3(0.5f, 0f, 0f),
            _ => new Vector3(0.5f, 0f, 0.5f),
        };

        static void Ramp(GreyboxMeshBuilder b, float x, float y, float z)
        {
            var fl = new Vector3(-x / 2, 0, -z / 2); var fr = new Vector3(x / 2, 0, -z / 2);
            var bl = new Vector3(-x / 2, 0, z / 2); var br = new Vector3(x / 2, 0, z / 2);
            var tl = new Vector3(-x / 2, y, z / 2); var tr = new Vector3(x / 2, y, z / 2);
            var inside = new Vector3(0, y / 3, z / 6);

            b.Quad(fl, fr, br, bl, inside); // bottom
            b.Quad(bl, br, tr, tl, inside); // back
            b.Quad(fl, fr, tr, tl, inside); // slope
            b.Tri(fl, bl, tl, inside);
            b.Tri(fr, br, tr, inside);
        }

        static (Vector2, Vector2) P(float r, float h, float nr, float nh) => (new Vector2(r, h), new Vector2(nr, nh));

        static void Cylinder(GreyboxMeshBuilder b, Vector3 size, int segments)
        {
            var strips = new List<(Vector2, Vector2)[]>
            {
                new[] { P(0, 0, 0, -1), P(1, 0, 0, -1) },
                new[] { P(1, 0, 1, 0), P(1, 1, 1, 0) },
                new[] { P(1, 1, 0, 1), P(0, 1, 0, 1) },
            };
            b.Revolve(strips, segments, new Vector3(size.x / 2, size.y, size.z / 2), Vector3.zero);
        }

        static void Cone(GreyboxMeshBuilder b, Vector3 size, int segments)
        {
            var strips = new List<(Vector2, Vector2)[]>
            {
                new[] { P(0, 0, 0, -1), P(1, 0, 0, -1) },
                new[] { P(1, 0, 1, 1), P(0, 1, 1, 1) },
            };
            b.Revolve(strips, segments, new Vector3(size.x / 2, size.y, size.z / 2), Vector3.zero);
        }

        static void Sphere(GreyboxMeshBuilder b, Vector3 size, int segments)
        {
            var rings = Mathf.Max(2, segments / 2);
            var strip = new (Vector2, Vector2)[rings + 1];
            for (var i = 0; i <= rings; i++)
            {
                var phi = Mathf.Lerp(-Mathf.PI / 2, Mathf.PI / 2, (float)i / rings);
                strip[i] = P(Mathf.Cos(phi), Mathf.Sin(phi), Mathf.Cos(phi), Mathf.Sin(phi));
            }

            b.Revolve(new List<(Vector2, Vector2)[]> { strip }, segments,
                new Vector3(size.x / 2, size.y / 2, size.z / 2), new Vector3(0, size.y / 2, 0));
        }

        static void Capsule(GreyboxMeshBuilder b, Vector3 size, int segments, Vector3 offset)
        {
            // Local space: radius 1, hemispheres of radius 1, scaled so 1 unit in Y = the real radius.
            var radius = Mathf.Min(size.x, size.z) / 2;
            var localHeight = Mathf.Max(2f, size.y / radius);
            var quarter = Mathf.Max(2, segments / 4);
            var strip = new List<(Vector2, Vector2)>();
            for (var i = 0; i <= quarter; i++)
            {
                var phi = Mathf.Lerp(-Mathf.PI / 2, 0, (float)i / quarter);
                strip.Add(P(Mathf.Cos(phi), 1 + Mathf.Sin(phi), Mathf.Cos(phi), Mathf.Sin(phi)));
            }

            for (var i = 0; i <= quarter; i++)
            {
                var phi = Mathf.Lerp(0, Mathf.PI / 2, (float)i / quarter);
                strip.Add(P(Mathf.Cos(phi), localHeight - 1 + Mathf.Sin(phi), Mathf.Cos(phi), Mathf.Sin(phi)));
            }

            b.Revolve(new List<(Vector2, Vector2)[]> { strip.ToArray() }, segments,
                new Vector3(size.x / 2, size.y / localHeight, size.z / 2), offset);
        }

        static void Torus(GreyboxMeshBuilder b, Vector3 size, float thickness, int segments)
        {
            var tube = Mathf.Clamp(thickness / size.x, 0.01f, 0.5f); // tube radius in local units (outer radius = 1)
            var centre = 1f - tube;
            var strip = new (Vector2, Vector2)[segments + 1];
            for (var i = 0; i <= segments; i++)
            {
                var theta = i * Mathf.PI * 2f / segments;
                var cos = Mathf.Cos(theta);
                var sin = Mathf.Sin(theta);
                strip[i] = P(centre + tube * cos, sin, cos / tube, sin);
            }

            b.Revolve(new List<(Vector2, Vector2)[]> { strip }, segments,
                new Vector3(size.x / 2, size.y / 2, size.z / 2), new Vector3(0, size.y / 2, 0));
        }

        static void Stairs(GreyboxMeshBuilder b, float x, float y, float z, int steps)
        {
            var depth = z / steps;
            var rise = y / steps;
            for (var i = 0; i < steps; i++)
            {
                var z0 = -z / 2 + i * depth;
                b.Box(new Vector3(-x / 2, 0, z0), new Vector3(x / 2, (i + 1) * rise, z0 + depth));
            }
        }

        static Vector3 AroundY(float r, float a, float h) => new(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r);

        static void SpiralStairs(GreyboxMeshBuilder b, float outer, float inner, float height, float angle, int steps)
        {
            inner = Mathf.Clamp(inner, 0f, outer - 0.05f);
            var sweep = angle * Mathf.Deg2Rad;
            var stepAngle = sweep / steps;
            var rise = height / steps;
            var subdivisions = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(angle / steps) / 15f));
            for (var i = 0; i < steps; i++)
            {
                var top = (i + 1) * rise;
                b.Sector(AroundY, inner, outer, i * stepAngle, (i + 1) * stepAngle,
                    top - rise, top, top - rise, top, subdivisions, true, true);
            }
        }

        static void CurvedRamp(GreyboxMeshBuilder b, float outer, float inner, float height, float angle)
        {
            inner = Mathf.Clamp(inner, 0f, outer - 0.05f);
            var subdivisions = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(angle) / 7.5f));
            b.Sector(AroundY, inner, outer, 0f, angle * Mathf.Deg2Rad, 0f, 0f, 0f, height, subdivisions, true, true);
        }

        static void Arch(GreyboxMeshBuilder b, float x, float y, float z, float t, int segments)
        {
            var outer = x / 2;
            var inner = Mathf.Clamp(outer - t, 0.01f, outer - 0.01f);
            var spring = Mathf.Max(0f, y - outer);

            if (spring > 0f)
            {
                b.Box(new Vector3(-outer, 0, -z / 2), new Vector3(-inner, spring, z / 2));
                b.Box(new Vector3(inner, 0, -z / 2), new Vector3(outer, spring, z / 2));
            }

            Vector3 Map(float r, float a, float h) => new(Mathf.Cos(a) * r, spring + Mathf.Sin(a) * r, h);
            var caps = spring <= 0f;
            b.Sector(Map, inner, outer, 0f, Mathf.PI, -z / 2, z / 2, -z / 2, z / 2, Mathf.Max(4, segments / 2), caps, caps);
        }

        static void Pillar(GreyboxMeshBuilder b, float x, float y, float z)
        {
            var plinth = Mathf.Min(0.08f * y, 0.3f);
            var bx = x * 1.25f / 2;
            var bz = z * 1.25f / 2;
            b.Box(new Vector3(-bx, 0, -bz), new Vector3(bx, plinth, bz));
            b.Box(new Vector3(-x / 2, plinth, -z / 2), new Vector3(x / 2, y - plinth, z / 2));
            b.Box(new Vector3(-bx, y - plinth, -bz), new Vector3(bx, y, bz));
        }

        /// <summary>Wall along X (centred), thickness along Z (centred), with openings cut out.</summary>
        static void Wall(GreyboxMeshBuilder b, float length, float height, float thickness, List<GreyboxOpening> openings)
        {
            var z0 = -thickness / 2;
            var z1 = thickness / 2;
            var cursor = -length / 2;

            var sorted = new List<GreyboxOpening>();
            if (openings != null)
                sorted.AddRange(openings);
            sorted.Sort((a, c) => (a.position - a.width / 2).CompareTo(c.position - c.width / 2));

            foreach (var o in sorted)
            {
                var left = Mathf.Max(cursor, o.position - o.width / 2);
                var right = Mathf.Min(length / 2, o.position + o.width / 2);
                var bottom = Mathf.Clamp(o.sill, 0f, height);
                var top = Mathf.Clamp(o.sill + o.height, bottom, height);
                if (right - left < 0.01f || top - bottom < 0.01f) continue; // outside the wall, overlapping or empty

                b.Box(new Vector3(cursor, 0, z0), new Vector3(left, height, z1));
                b.Box(new Vector3(left, 0, z0), new Vector3(right, bottom, z1));
                b.Box(new Vector3(left, top, z0), new Vector3(right, height, z1));
                cursor = right;
            }

            b.Box(new Vector3(cursor, 0, z0), new Vector3(length / 2, height, z1));
        }

        static void Room(GreyboxMeshBuilder b, float x, float y, float z, float t, bool capped, List<GreyboxOpening> openings)
        {
            t = Mathf.Min(t, x / 2 - 0.01f, z / 2 - 0.01f);

            b.Box(new Vector3(-x / 2, -t, -z / 2), new Vector3(x / 2, 0, z / 2));
            if (capped)
                b.Box(new Vector3(-x / 2, y, -z / 2), new Vector3(x / 2, y + t, z / 2));

            var m = b.Matrix;
            b.Matrix = m * Matrix4x4.Translate(new Vector3(0, 0, -z / 2 + t / 2));
            Wall(b, x, y, t, openings); // front (-Z), with openings
            b.Matrix = m * Matrix4x4.Translate(new Vector3(0, 0, z / 2 - t / 2));
            Wall(b, x, y, t, null);
            b.Matrix = m * Matrix4x4.TRS(new Vector3(-x / 2 + t / 2, 0, 0), Quaternion.Euler(0, 90, 0), Vector3.one);
            Wall(b, z - 2 * t, y, t, null);
            b.Matrix = m * Matrix4x4.TRS(new Vector3(x / 2 - t / 2, 0, 0), Quaternion.Euler(0, 90, 0), Vector3.one);
            Wall(b, z - 2 * t, y, t, null);
            b.Matrix = m;
        }

        static void JumpGauge(GreyboxMeshBuilder b, float x, float y, float z, int steps)
        {
            var slot = x / steps;
            var gap = slot * 0.2f;
            for (var i = 0; i < steps; i++)
            {
                var x0 = -x / 2 + i * slot + gap / 2;
                b.Box(new Vector3(x0, 0, -z / 2), new Vector3(x0 + slot - gap, y * (i + 1) / steps, z / 2));
            }
        }
    }
}
