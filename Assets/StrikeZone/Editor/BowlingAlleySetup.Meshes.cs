using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace StrikeZone.EditorTools
{
    /// <summary>
    /// Shapes the alley is made of: boxes with rounded edges, curved strips (gutters, divider caps) and
    /// turned objects (pins, balls, poles). They are saved together in Lane/Meshes/AlleyGeometry.asset and
    /// refreshed on every rebuild, so change them here and not in that file.
    /// </summary>
    public static partial class BowlingAlleySetup
    {
        const string GeometryPath = MeshDir + "/AlleyGeometry.asset";

        /// <summary>Collects triangles. Each one is turned to face the way its normals point.</summary>
        class MeshDraft
        {
            readonly List<Vector3> verts = new();
            readonly List<Vector3> normals = new();
            readonly List<Vector2> uvs = new();
            readonly List<int> tris = new();

            public int Add(Vector3 position, Vector3 normal, Vector2 uv)
            {
                verts.Add(position);
                normals.Add(normal.normalized);
                uvs.Add(uv);
                return verts.Count - 1;
            }

            public void Quad(int a, int b, int c, int d)
            {
                Triangle(a, b, c);
                Triangle(a, c, d);
            }

            void Triangle(int a, int b, int c)
            {
                var face = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
                if (face.sqrMagnitude < 1e-16f) return; // collapsed at a pole
                if (Vector3.Dot(face, normals[a] + normals[b] + normals[c]) < 0f) (b, c) = (c, b);
                tris.AddRange(new[] { a, b, c });
            }

            public Mesh Save(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(verts);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                return SaveGeometry(mesh);
            }
        }

        /// <summary>Updates the saved mesh of the same name, so links to it keep working, or adds a new one.</summary>
        static Mesh SaveGeometry(Mesh mesh)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(GeometryPath))
            {
                if (asset is not Mesh saved || saved.name != mesh.name) continue;
                EditorUtility.CopySerialized(mesh, saved);
                Object.DestroyImmediate(mesh);
                return saved;
            }
            if (AssetDatabase.LoadMainAssetAtPath(GeometryPath) == null) AssetDatabase.CreateAsset(mesh, GeometryPath);
            else AssetDatabase.AddObjectToAsset(mesh, GeometryPath);
            return mesh;
        }

        /// <summary>A box with rounded edges. Texture coordinates are in meters, with boards running along the length.</summary>
        static Mesh RoundedBox(Vector3 size, float radius)
        {
            const int steps = 4;
            var half = size / 2f;
            radius = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.98f);
            var draft = new MeshDraft();

            for (int axis = 0; axis < 3; axis++)
            for (int side = -1; side <= 1; side += 2)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                var us = Grid(half[u], radius, steps);
                var vs = Grid(half[v], radius, steps);
                var index = new int[us.Length, vs.Length];
                for (int i = 0; i < us.Length; i++)
                for (int j = 0; j < vs.Length; j++)
                {
                    // Take a point on the sharp box and pull it in to a ball of the given radius around the nearest core point.
                    var p = Vector3.zero;
                    p[axis] = side * half[axis];
                    p[u] = us[i];
                    p[v] = vs[j];
                    var core = Vector3.zero;
                    for (int k = 0; k < 3; k++) core[k] = Mathf.Clamp(p[k], -half[k] + radius, half[k] - radius);
                    var normal = (p - core).normalized;
                    var at = core + normal * radius;
                    var uv = axis == 1 ? new Vector2(at.x, at.z) : axis == 0 ? new Vector2(at.y, at.z) : new Vector2(at.y, at.x);
                    index[i, j] = draft.Add(at, normal, uv);
                }
                for (int i = 0; i < us.Length - 1; i++)
                for (int j = 0; j < vs.Length - 1; j++)
                    draft.Quad(index[i, j], index[i + 1, j], index[i + 1, j + 1], index[i, j + 1]);
            }
            return draft.Save($"Box {size.x:0.###} x {size.y:0.###} x {size.z:0.###} r{radius:0.####}");
        }

        /// <summary>Grid lines across one face: close together on the rounded edges, none across the flat middle.</summary>
        static float[] Grid(float half, float radius, int steps)
        {
            var lines = new float[steps * 2 + 2];
            for (int i = 0; i <= steps; i++)
            {
                float offset = half - radius + radius * Mathf.Tan(Mathf.PI / 4f * i / steps);
                lines[steps + 1 + i] = offset;
                lines[steps - i] = -offset;
            }
            return lines;
        }

        /// <summary>
        /// Pushes an outline along Z. List the outline left to right and the surface faces up. Corners sharper
        /// than 40 degrees stay sharp.
        /// </summary>
        static Mesh Extrude(string name, Vector2[] outline, float length)
        {
            var draft = new MeshDraft();
            int segments = outline.Length - 1;
            var facing = new Vector2[segments];
            for (int i = 0; i < segments; i++)
            {
                var along = (outline[i + 1] - outline[i]).normalized;
                facing[i] = new Vector2(-along.y, along.x);
            }
            float u = 0f;
            for (int i = 0; i < segments; i++)
            {
                var start = i > 0 && Vector2.Angle(facing[i - 1], facing[i]) < 40f ? facing[i - 1] + facing[i] : facing[i];
                var end = i < segments - 1 && Vector2.Angle(facing[i + 1], facing[i]) < 40f ? facing[i + 1] + facing[i] : facing[i];
                float next = u + Vector2.Distance(outline[i], outline[i + 1]);
                int a = draft.Add(outline[i], start, new Vector2(u, 0f));
                int b = draft.Add(outline[i + 1], end, new Vector2(next, 0f));
                int c = draft.Add((Vector3)outline[i + 1] + Vector3.forward * length, end, new Vector2(next, length));
                int d = draft.Add((Vector3)outline[i] + Vector3.forward * length, start, new Vector2(u, length));
                draft.Quad(a, b, c, d);
                u = next;
            }
            return draft.Save(name);
        }

        /// <summary>Spins an outline of (radius, height) points, bottom to top, around the vertical axis.</summary>
        static Mesh Lathe(string name, IReadOnlyList<Vector2> outline, int sides)
        {
            var draft = new MeshDraft();
            var index = new int[outline.Count, sides + 1];
            for (int i = 0; i < outline.Count; i++)
            {
                var along = outline[Mathf.Min(i + 1, outline.Count - 1)] - outline[Mathf.Max(i - 1, 0)];
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s * Mathf.PI * 2f / sides;
                    var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    index[i, s] = draft.Add(outward * outline[i].x + Vector3.up * outline[i].y,
                        outward * along.y - Vector3.up * along.x, new Vector2(s / (float)sides, outline[i].y));
                }
            }
            for (int i = 0; i < outline.Count - 1; i++)
            for (int s = 0; s < sides; s++)
                draft.Quad(index[i, s], index[i, s + 1], index[i + 1, s + 1], index[i + 1, s]);
            return draft.Save(name);
        }

        static Mesh Cylinder(string name, float radius, float length) => Lathe(name, new[]
        {
            new Vector2(0f, 0f), new Vector2(radius * 0.8f, 0f), new Vector2(radius, radius * 0.2f),
            new Vector2(radius, length - radius * 0.2f), new Vector2(radius * 0.8f, length), new Vector2(0f, length),
        }, 24);

        static GameObject Shape(string name, Transform parent, Vector3 position, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        // ---------- Pins and balls ----------

        /// <summary>Regulation pin outline: (radius, height) in meters. The head is added as a true half-ball.</summary>
        static readonly Vector2[] PinOutline =
        {
            new(0.0258f, 0f), new(0.0359f, 0.0191f), new(0.0496f, 0.0572f), new(0.0573f, 0.0857f), new(0.0605f, 0.1143f),
            new(0.0579f, 0.1492f), new(0.0470f, 0.1842f), new(0.0314f, 0.2191f), new(0.0250f, 0.2381f), new(0.0228f, 0.2540f),
            new(0.0238f, 0.2762f), new(0.0266f, 0.2985f), new(0.0306f, 0.3207f), new(0.0323f, 0.3429f),
        };

        static float PinRadius(float height)
        {
            int i = 0;
            while (i < PinOutline.Length - 2 && PinOutline[i + 1].y < height) i++;
            Vector2 p0 = PinOutline[Mathf.Max(i - 1, 0)], p1 = PinOutline[i], p2 = PinOutline[i + 1],
                p3 = PinOutline[Mathf.Min(i + 2, PinOutline.Length - 1)];
            // A smooth curve through the measured points, allowing for their uneven spacing.
            float span = p2.y - p1.y, t = Mathf.Clamp01((height - p1.y) / span);
            float m1 = (p2.x - p0.x) / Mathf.Max(p2.y - p0.y, 1e-5f) * span;
            float m2 = (p3.x - p1.x) / Mathf.Max(p3.y - p1.y, 1e-5f) * span;
            float t2 = t * t, t3 = t2 * t;
            return (2f * t3 - 3f * t2 + 1f) * p1.x + (t3 - 2f * t2 + t) * m1 + (3f * t2 - 2f * t3) * p2.x + (t3 - t2) * m2;
        }

        /// <summary>Puts the pin artwork on a "Visual" object: a smooth body and two painted neck bands.</summary>
        static void DressPin(Transform visual, Material white, Material red)
        {
            for (int i = visual.childCount - 1; i >= 0; i--) Object.DestroyImmediate(visual.GetChild(i).gameObject);

            const float shoulder = 0.3487f, head = 0.0323f;
            var body = new List<Vector2> { Vector2.zero };
            for (float y = 0f; y < 0.342f; y += 0.006f) body.Add(new Vector2(PinRadius(y), y));
            for (int i = 0; i <= 12; i++)
            {
                float angle = i / 12f * Mathf.PI / 2f;
                body.Add(new Vector2(head * Mathf.Cos(angle), shoulder + head * Mathf.Sin(angle)));
            }
            visual.GetComponent<MeshFilter>().sharedMesh = Lathe("Pin", body, 40);
            visual.GetComponent<MeshRenderer>().sharedMaterial = white;

            for (int band = 0; band < 2; band++)
            {
                float bottom = 0.238f + band * 0.02f;
                var strip = new List<Vector2>();
                for (int i = 0; i <= 5; i++)
                {
                    float y = bottom + i * 0.0022f;
                    strip.Add(new Vector2(PinRadius(y) + 0.0005f, y));
                }
                Shape("Stripe", visual, Vector3.zero, Lathe("Pin Band " + (band + 1), strip, 40), red);
            }
        }

        static Mesh BallMesh()
        {
            var arc = new List<Vector2>();
            for (int i = 0; i <= 32; i++)
            {
                float angle = (i / 32f - 0.5f) * Mathf.PI;
                arc.Add(new Vector2(Mathf.Max(0f, 0.5f * Mathf.Cos(angle)), 0.5f * Mathf.Sin(angle)));
            }
            return Lathe("Ball", arc, 64);
        }

        /// <summary>Smooth ball, with finger holes that sit flush instead of sticking out.</summary>
        static void DressBall(Transform visual, Material holeMaterial)
        {
            visual.Find("Body").GetComponent<MeshFilter>().sharedMesh = BallMesh();
            for (int i = visual.childCount - 1; i >= 0; i--)
                if (visual.GetChild(i).name == "Finger Hole") Object.DestroyImmediate(visual.GetChild(i).gameObject);

            foreach (var dir in new[] { new Vector3(-0.14f, 0.9f, 0.3f), new Vector3(0.14f, 0.9f, 0.3f), new Vector3(0f, 0.97f, -0.22f) })
            {
                var hole = Shape("Finger Hole", visual, dir.normalized * (BallRadius - 0.0007f), BallMesh(), holeMaterial);
                hole.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
                hole.transform.localScale = new Vector3(0.026f, 0.003f, 0.026f);
            }
        }
    }
}
