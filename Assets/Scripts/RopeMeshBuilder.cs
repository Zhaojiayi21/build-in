using System.Collections.Generic;
using UnityEngine;

namespace RopeParticleDemo
{
    /// <summary>
    /// Rebuilds a smooth tube mesh along the rope nodes. Broken constraints split the
    /// tube into independent runs with capped ends, so a cut is visible immediately.
    /// </summary>
    public static class RopeMeshBuilder
    {
        public static void Build(Mesh mesh, Vector3[] nodes, bool[] links, float rootRadius,
            float tipRadius, int sides)
        {
            if (mesh == null || nodes == null || nodes.Length < 2) return;
            sides = Mathf.Clamp(sides, 4, 12);

            var vertices = new List<Vector3>(nodes.Length * sides + 32);
            var normals = new List<Vector3>(vertices.Capacity);
            var uvs = new List<Vector2>(vertices.Capacity);
            var triangles = new List<int>(nodes.Length * sides * 6 + 64);

            int runStart = 0;
            float uvOffset = 0f;
            while (runStart < nodes.Length)
            {
                int runEnd = runStart;
                while (runEnd < nodes.Length - 1 && links[runEnd]) runEnd++;

                if (runEnd > runStart)
                {
                    AddRun(vertices, normals, uvs, triangles, nodes, runStart, runEnd,
                        rootRadius, tipRadius, sides, uvOffset);
                    for (int i = runStart; i < runEnd; i++)
                        uvOffset += Vector3.Distance(nodes[i], nodes[i + 1]);

                    // A run is a complete tube: cap both ends.
                    AddCap(vertices, normals, uvs, triangles, nodes, runStart, sides,
                        runStart == 0 ? rootRadius : tipRadius, false);
                    AddCap(vertices, normals, uvs, triangles, nodes, runEnd, sides,
                        tipRadius, true);
                }

                runStart = runEnd + 1;
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0, false);
            mesh.RecalculateBounds();
        }

        static void AddRun(List<Vector3> vertices, List<Vector3> normals,
            List<Vector2> uvs, List<int> triangles, Vector3[] nodes, int start, int end,
            float rootRadius, float tipRadius, int sides, float uvOffset)
        {
            int ringStart = vertices.Count;
            int nodeCount = end - start + 1;
            float distance = 0f;

            for (int i = start; i <= end; i++)
            {
                Vector3 tangent;
                if (i == start) tangent = nodes[i + 1] - nodes[i];
                else if (i == end) tangent = nodes[i] - nodes[i - 1];
                else tangent = nodes[i + 1] - nodes[i - 1];
                if (tangent.sqrMagnitude < 1e-8f) tangent = Vector3.down;
                tangent.Normalize();

                if (i > start) distance += Vector3.Distance(nodes[i - 1], nodes[i]);

                float t = (i - start) / (float)Mathf.Max(1, nodeCount - 1);
                float radius = Mathf.Lerp(rootRadius, tipRadius, Mathf.SmoothStep(0f, 1f, t));

                GetFrame(tangent, out Vector3 right, out Vector3 up);
                for (int j = 0; j < sides; j++)
                {
                    float a = j / (float)sides * Mathf.PI * 2f;
                    Vector3 radial = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                    vertices.Add(nodes[i] + radial * radius);
                    normals.Add(radial);
                    uvs.Add(new Vector2(j / (float)sides * 2f, (uvOffset + distance) * 1.8f));
                }
            }

            for (int i = 0; i < nodeCount - 1; i++)
            {
                int ringA = ringStart + i * sides;
                int ringB = ringStart + (i + 1) * sides;
                for (int j = 0; j < sides; j++)
                {
                    int j2 = (j + 1) % sides;
                    int a = ringA + j;
                    int b = ringA + j2;
                    int c = ringB + j2;
                    int d = ringB + j;

                    triangles.Add(a);
                    triangles.Add(d);
                    triangles.Add(c);

                    triangles.Add(a);
                    triangles.Add(c);
                    triangles.Add(b);
                }
            }
        }

        static void AddCap(List<Vector3> vertices, List<Vector3> normals,
            List<Vector2> uvs, List<int> triangles, Vector3[] nodes, int nodeIndex,
            int sides, float radius, bool endCap)
        {
            Vector3 tangent = nodeIndex == 0
                ? nodes[1] - nodes[0]
                : nodes[nodeIndex] - nodes[nodeIndex - 1];
            if (tangent.sqrMagnitude < 1e-8f) tangent = Vector3.down;
            tangent.Normalize();
            if (!endCap) tangent = -tangent;

            GetFrame(tangent, out Vector3 right, out Vector3 up);
            int center = vertices.Count;
            vertices.Add(nodes[nodeIndex]);
            normals.Add(tangent);
            uvs.Add(new Vector2(0.5f, 0.5f));

            int ringStart = vertices.Count;
            for (int j = 0; j < sides; j++)
            {
                float a = j / (float)sides * Mathf.PI * 2f;
                Vector3 radial = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                vertices.Add(nodes[nodeIndex] + radial * radius);
                normals.Add(tangent);
                uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
            }

            for (int j = 0; j < sides; j++)
            {
                int j2 = (j + 1) % sides;
                if (endCap)
                {
                    triangles.Add(center);
                    triangles.Add(ringStart + j2);
                    triangles.Add(ringStart + j);
                }
                else
                {
                    triangles.Add(center);
                    triangles.Add(ringStart + j);
                    triangles.Add(ringStart + j2);
                }
            }
        }

        static void GetFrame(Vector3 tangent, out Vector3 right, out Vector3 up)
        {
            Vector3 reference = Vector3.forward;
            right = Vector3.Cross(tangent, reference);
            if (right.sqrMagnitude < 1e-5f)
            {
                reference = Vector3.right;
                right = Vector3.Cross(tangent, reference);
            }
            right.Normalize();
            up = Vector3.Cross(right, tangent).normalized;
        }
    }
}
