using System.Collections.Generic;
using UnityEngine;

namespace Emperor.NonogramDuel
{
    /// <summary>
    /// 100% Collider-Free, Zero-PhysicsModule Procedural 3D Primitive Mesh Library.
    /// Safe under Unity 6.3 WebGL `stripEngineCode = true` & Android IL2CPP Medium stripping
    /// (never invokes `GameObject.CreatePrimitive` which pulls stripped 3D PhysX colliders).
    /// </summary>
    public static class ProceduralMeshKit
    {
        private static Mesh _sphere;
        private static Mesh _capsule;
        private static Mesh _cylinder;
        private static Mesh _cube;
        private static Mesh _cone;

        public static Mesh Sphere => _sphere != null ? _sphere : (_sphere = BuildSphere(18, 12));
        public static Mesh Capsule => _capsule != null ? _capsule : (_capsule = BuildCapsule(14, 6));
        public static Mesh Cylinder => _cylinder != null ? _cylinder : (_cylinder = BuildCylinder(22));
        public static Mesh Cube => _cube != null ? _cube : (_cube = BuildCube());
        public static Mesh Cone => _cone != null ? _cone : (_cone = BuildCone(16));

        private static Mesh BuildSphere(int lonSeg, int latSeg)
        {
            var m = new Mesh { name = "KitSphere" };
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();

            for (int lat = 0; lat <= latSeg; lat++)
            {
                float a1 = Mathf.PI * lat / latSeg;
                float sin1 = Mathf.Sin(a1);
                float cos1 = Mathf.Cos(a1);
                for (int lon = 0; lon <= lonSeg; lon++)
                {
                    float a2 = 2f * Mathf.PI * lon / lonSeg;
                    Vector3 n = new Vector3(sin1 * Mathf.Cos(a2), cos1, sin1 * Mathf.Sin(a2));
                    verts.Add(n * 0.5f);
                    norms.Add(n);
                }
            }

            int row = lonSeg + 1;
            for (int lat = 0; lat < latSeg; lat++)
            {
                for (int lon = 0; lon < lonSeg; lon++)
                {
                    int cur = lat * row + lon;
                    int next = cur + row;
                    tris.Add(cur); tris.Add(cur + 1); tris.Add(next);
                    tris.Add(next); tris.Add(cur + 1); tris.Add(next + 1);
                }
            }

            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildCapsule(int lonSeg, int halfLat)
        {
            var m = new Mesh { name = "KitCapsule" };
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();

            float r = 0.5f;
            float halfBody = 0.5f; // Total height = 2.0 (matching Unity default Capsule proportions!)
            int totalRings = halfLat * 2 + 1;

            for (int ring = 0; ring <= totalRings; ring++)
            {
                bool topHalf = ring <= halfLat;
                float frac = topHalf
                    ? (ring / (float)halfLat) * (Mathf.PI * 0.5f)
                    : (Mathf.PI * 0.5f) + ((ring - halfLat - 1) / (float)halfLat) * (Mathf.PI * 0.5f);
                float yOff = topHalf ? halfBody : -halfBody;
                float sinA = Mathf.Sin(frac);
                float cosA = Mathf.Cos(frac);

                for (int lon = 0; lon <= lonSeg; lon++)
                {
                    float a2 = 2f * Mathf.PI * lon / lonSeg;
                    Vector3 n = new Vector3(sinA * Mathf.Cos(a2), cosA, sinA * Mathf.Sin(a2));
                    verts.Add(new Vector3(n.x * r, n.y * r + yOff, n.z * r));
                    norms.Add(n);
                }
            }

            int row = lonSeg + 1;
            for (int ring = 0; ring < totalRings; ring++)
            {
                for (int lon = 0; lon < lonSeg; lon++)
                {
                    int cur = ring * row + lon;
                    int next = cur + row;
                    tris.Add(cur); tris.Add(cur + 1); tris.Add(next);
                    tris.Add(next); tris.Add(cur + 1); tris.Add(next + 1);
                }
            }

            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildCylinder(int seg)
        {
            var m = new Mesh { name = "KitCylinder" };
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            float r = 0.5f, hh = 1.0f; // Height 2.0 (matching Unity Cylinder!)

            // Top cap
            int tc = verts.Count;
            verts.Add(new Vector3(0f, hh, 0f)); norms.Add(Vector3.up);
            int tr = verts.Count;
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                verts.Add(new Vector3(Mathf.Cos(a) * r, hh, Mathf.Sin(a) * r));
                norms.Add(Vector3.up);
            }
            for (int i = 0; i < seg; i++)
            {
                tris.Add(tc); tris.Add(tr + (i + 1) % seg); tris.Add(tr + i);
            }

            // Bottom cap
            int bc = verts.Count;
            verts.Add(new Vector3(0f, -hh, 0f)); norms.Add(Vector3.down);
            int br = verts.Count;
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                verts.Add(new Vector3(Mathf.Cos(a) * r, -hh, Mathf.Sin(a) * r));
                norms.Add(Vector3.down);
            }
            for (int i = 0; i < seg; i++)
            {
                tris.Add(bc); tris.Add(br + i); tris.Add(br + (i + 1) % seg);
            }

            // Smooth side wall
            int sw = verts.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = (i % seg) * Mathf.PI * 2f / seg;
                Vector3 n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                verts.Add(new Vector3(n.x * r, hh, n.z * r)); norms.Add(n);
                verts.Add(new Vector3(n.x * r, -hh, n.z * r)); norms.Add(n);
            }
            for (int i = 0; i < seg; i++)
            {
                int k = sw + i * 2;
                tris.Add(k); tris.Add(k + 2); tris.Add(k + 1);
                tris.Add(k + 1); tris.Add(k + 2); tris.Add(k + 3);
            }

            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildCube()
        {
            var m = new Mesh { name = "KitCube" };
            Vector3[] p =
            {
                // Front (+Z)
                new Vector3(-0.5f,-0.5f, 0.5f), new Vector3( 0.5f,-0.5f, 0.5f), new Vector3( 0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f),
                // Back (-Z)
                new Vector3( 0.5f,-0.5f,-0.5f), new Vector3(-0.5f,-0.5f,-0.5f), new Vector3(-0.5f, 0.5f,-0.5f), new Vector3( 0.5f, 0.5f,-0.5f),
                // Left (-X)
                new Vector3(-0.5f,-0.5f,-0.5f), new Vector3(-0.5f,-0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f,-0.5f),
                // Right (+X)
                new Vector3( 0.5f,-0.5f, 0.5f), new Vector3( 0.5f,-0.5f,-0.5f), new Vector3( 0.5f, 0.5f,-0.5f), new Vector3( 0.5f, 0.5f, 0.5f),
                // Top (+Y)
                new Vector3(-0.5f, 0.5f, 0.5f), new Vector3( 0.5f, 0.5f, 0.5f), new Vector3( 0.5f, 0.5f,-0.5f), new Vector3(-0.5f, 0.5f,-0.5f),
                // Bottom (-Y)
                new Vector3(-0.5f,-0.5f,-0.5f), new Vector3( 0.5f,-0.5f,-0.5f), new Vector3( 0.5f,-0.5f, 0.5f), new Vector3(-0.5f,-0.5f, 0.5f)
            };
            Vector3[] n =
            {
                Vector3.forward,Vector3.forward,Vector3.forward,Vector3.forward,
                Vector3.back,Vector3.back,Vector3.back,Vector3.back,
                Vector3.left,Vector3.left,Vector3.left,Vector3.left,
                Vector3.right,Vector3.right,Vector3.right,Vector3.right,
                Vector3.up,Vector3.up,Vector3.up,Vector3.up,
                Vector3.down,Vector3.down,Vector3.down,Vector3.down
            };
            int[] t = new int[36];
            for (int f = 0; f < 6; f++)
            {
                int v = f * 4, k = f * 6;
                t[k] = v; t[k + 1] = v + 2; t[k + 2] = v + 1;
                t[k + 3] = v; t[k + 4] = v + 3; t[k + 5] = v + 2;
            }
            m.vertices = p;
            m.normals = n;
            m.triangles = t;
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildCone(int segs)
        {
            var mesh = new Mesh { name = "KitCone" };
            var verts = new Vector3[segs + 2];
            var norms = new Vector3[segs + 2];
            var tris = new int[segs * 6];
            verts[0] = new Vector3(0f, 0.5f, 0f); norms[0] = Vector3.up;
            verts[segs + 1] = new Vector3(0f, -0.5f, 0f); norms[segs + 1] = Vector3.down;
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float x = Mathf.Cos(a) * 0.5f, z = Mathf.Sin(a) * 0.5f;
                verts[i + 1] = new Vector3(x, -0.5f, z);
                norms[i + 1] = new Vector3(x, 0.35f, z).normalized;
                int next = (i + 1) % segs + 1;
                int t = i * 6;
                tris[t] = 0; tris[t + 1] = next; tris[t + 2] = i + 1;
                tris[t + 3] = segs + 1; tris[t + 4] = i + 1; tris[t + 5] = next;
            }
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
