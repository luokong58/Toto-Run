// Toto 快跑 - shared URP-compatible procedural low-poly mesh & material helpers.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Toto.Runtime
{
    public static class ProceduralMeshUtil
    {
        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();

        private static Shader _cachedToonShader;

        public static Shader FindLitShader()
        {
            Shader toon = FindToonLitShader();
            if (toon != null) return toon;
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s != null) return s;
            s = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (s != null) return s;
            return Shader.Find("Standard");
        }

        private static Shader FindToonLitShader()
        {
            if (_cachedToonShader != null) return _cachedToonShader;
            Shader s = Shader.Find("Toto/ToonLit");
            if (s == null)
            {
                var campusMat = Resources.Load<Material>("Art/Materials/Campus");
                if (campusMat != null && campusMat.shader != null && campusMat.shader.name == "Toto/ToonLit")
                    s = campusMat.shader;
            }
            if (s != null) _cachedToonShader = s;
            return s;
        }

        private static Material _templateLit;

        public static Material GetMaterial(string key, Color color, float smoothness = 0.2f, float metallic = 0f, bool transparent = false, Color? emission = null)
        {
            Material m;
            if (MaterialCache.TryGetValue(key, out m) && m != null) return m;

            Shader toon = FindToonLitShader();
            bool usingToon = toon != null;
            if (usingToon)
            {
                m = new Material(toon);
            }
            else
            {
                if (_templateLit == null)
                    _templateLit = Resources.Load<Material>("Materials/URP_Lit_Template");
                m = _templateLit != null ? new Material(_templateLit) : new Material(FindLitShader());
            }

            m.name = "Mat_" + key;
            // Unity 6 URP 17 uses SRP Batcher by default; disabling legacy GPU instancing avoids per-material color collapse
            m.enableInstancing = false;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);

            if (usingToon)
            {
                bool isFlatSurface = !string.IsNullOrEmpty(key) && (
                    key.StartsWith("Ground_") || key.StartsWith("Area_") || key.StartsWith("Route_") ||
                    key.StartsWith("Off_") || key.Contains("Road") || key.Contains("Floor") || key.Contains("Court"));
                // Warm sunlit rim highlight + rich warm-tinted shadow fill matching Toto/ToonLit art direction
                if (m.HasProperty("_RimColor")) m.SetColor("_RimColor", new Color(1.0f, 0.96f, 0.85f, 1.0f));
                if (m.HasProperty("_RimPower")) m.SetFloat("_RimPower", isFlatSurface ? 3.8f : 3.2f);
                if (m.HasProperty("_RimStrength")) m.SetFloat("_RimStrength", isFlatSurface ? 0.20f : 0.34f);
                if (m.HasProperty("_ShadowTint")) m.SetColor("_ShadowTint", isFlatSurface
                    ? new Color(0.58f, 0.56f, 0.68f, 1.0f)
                    : new Color(0.55f, 0.52f, 0.64f, 1.0f));
            }

            if (transparent)
            {
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = 3000;
                m.SetShaderPassEnabled("ShadowCaster", false);
            }

            if (emission.HasValue && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }

            MaterialCache[key] = m;
            return m;
        }

        public static void ClearCache()
        {
            MaterialCache.Clear();
            _cachedToonShader = null;
        }

        /// <summary>Converts an indexed mesh into crisp flat-shaded low-poly triangles with UVs.</summary>
        public static Mesh BuildFlatShadedMesh(string name, List<Vector3> srcVerts, List<int> srcTris)
        {
            int triVerts = srcTris.Count;
            var verts = new Vector3[triVerts];
            var norms = new Vector3[triVerts];
            var uvs = new Vector2[triVerts];
            var tris = new int[triVerts];

            for (int i = 0; i + 2 < triVerts; i += 3)
            {
                Vector3 a = srcVerts[srcTris[i]];
                Vector3 b = srcVerts[srcTris[i + 1]];
                Vector3 c = srcVerts[srcTris[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                if (n.sqrMagnitude < 1e-6f) n = Vector3.up;

                verts[i] = a; verts[i + 1] = b; verts[i + 2] = c;
                norms[i] = n; norms[i + 1] = n; norms[i + 2] = n;
                uvs[i] = new Vector2(a.x,a.z)*.25f;
                uvs[i+1] = new Vector2(b.x,b.z)*.25f;
                uvs[i+2] = new Vector2(c.x,c.z)*.25f;
                tris[i] = i; tris[i + 1] = i + 1; tris[i + 2] = i + 2;
            }

            var mesh = new Mesh { name = name };
            if (triVerts > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateBoxMesh(string name, Vector3 size, float taperTopX = 1f, float taperTopZ = 1f)
        {
            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
            var v = new List<Vector3>
            {
                new Vector3(-hx, -hy, -hz), new Vector3(hx, -hy, -hz), new Vector3(hx, -hy, hz), new Vector3(-hx, -hy, hz),
                new Vector3(-hx * taperTopX, hy, -hz * taperTopZ), new Vector3(hx * taperTopX, hy, -hz * taperTopZ),
                new Vector3(hx * taperTopX, hy, hz * taperTopZ), new Vector3(-hx * taperTopX, hy, hz * taperTopZ),
            };
            var t = new List<int>
            {
                0, 1, 2, 0, 2, 3,   // bottom
                4, 6, 5, 4, 7, 6,   // top
                0, 4, 5, 0, 5, 1,   // back -z
                2, 6, 7, 2, 7, 3,   // front +z
                1, 5, 6, 1, 6, 2,   // right +x
                3, 7, 4, 3, 4, 0,   // left -x
            };
            return BuildFlatShadedMesh(name, v, t);
        }

        public static Mesh CreateFacetedSphere(string name, Vector3 radii, int segs = 8, int rings = 5)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            v.Add(new Vector3(0, -radii.y, 0));
            for (int r = 1; r < rings; r++)
            {
                float phi = -Mathf.PI * 0.5f + Mathf.PI * r / rings;
                float y = Mathf.Sin(phi) * radii.y;
                float cr = Mathf.Cos(phi);
                for (int s = 0; s < segs; s++)
                {
                    float ang = (s + 0.5f) * Mathf.PI * 2f / segs;
                    v.Add(new Vector3(Mathf.Sin(ang) * radii.x * cr, y, Mathf.Cos(ang) * radii.z * cr));
                }
            }
            int topIdx = v.Count;
            v.Add(new Vector3(0, radii.y, 0));

            for (int s = 0; s < segs; s++)
            {
                int sn = (s + 1) % segs;
                t.Add(0); t.Add(1 + sn); t.Add(1 + s);
            }
            for (int r = 0; r < rings - 2; r++)
            {
                int rowA = 1 + r * segs;
                int rowB = 1 + (r + 1) * segs;
                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    t.Add(rowA + s); t.Add(rowA + sn); t.Add(rowB + sn);
                    t.Add(rowA + s); t.Add(rowB + sn); t.Add(rowB + s);
                }
            }
            int lastRow = 1 + (rings - 2) * segs;
            for (int s = 0; s < segs; s++)
            {
                int sn = (s + 1) % segs;
                t.Add(topIdx); t.Add(lastRow + s); t.Add(lastRow + sn);
            }
            return BuildFlatShadedMesh(name, v, t);
        }

        public static Mesh CreateTotoHeadMesh(string name, float rx = 0.48f, float ry = 0.41f, float rz = 0.42f)
        {
            float[] yk = { -1.00f, -0.82f, -0.32f, 0.36f, 0.80f, 1.00f };
            float[] sx = {  0.00f,  0.58f,  0.94f, 1.00f, 0.72f, 0.00f };
            float[] sz = {  0.00f,  0.56f,  0.90f, 0.96f, 0.74f, 0.00f };
            const int nseg = 8;

            var v = new List<Vector3>();
            var t = new List<int>();
            var rings = new List<int[]>();
            for (int r = 0; r < yk.Length; r++)
            {
                if (sx[r] == 0f)
                {
                    rings.Add(new[] { v.Count });
                    v.Add(new Vector3(0f, yk[r] * ry, 0f));
                }
                else
                {
                    var ids = new int[nseg];
                    for (int k = 0; k < nseg; k++)
                    {
                        float ang = (k + 0.5f) * Mathf.PI * 2f / nseg;
                        float x = Mathf.Sin(ang) * rx * sx[r];
                        float z = Mathf.Cos(ang) * rz * sz[r];
                        z *= (z > 0f) ? 0.90f : 1.12f;
                        ids[k] = v.Count;
                        v.Add(new Vector3(x, yk[r] * ry, z));
                    }
                    rings.Add(ids);
                }
            }
            int bot = rings[0][0];
            for (int k = 0; k < nseg; k++) { t.Add(bot); t.Add(rings[1][(k + 1) % nseg]); t.Add(rings[1][k]); }
            for (int r = 1; r < rings.Count - 2; r++)
            {
                for (int k = 0; k < nseg; k++)
                {
                    int kn = (k + 1) % nseg;
                    t.Add(rings[r][k]); t.Add(rings[r][kn]); t.Add(rings[r + 1][kn]);
                    t.Add(rings[r][k]); t.Add(rings[r + 1][kn]); t.Add(rings[r + 1][k]);
                }
            }
            int top = rings[rings.Count - 1][0];
            int[] rt = rings[rings.Count - 2];
            for (int k = 0; k < nseg; k++) { t.Add(top); t.Add(rt[k]); t.Add(rt[(k + 1) % nseg]); }
            return BuildFlatShadedMesh(name, v, t);
        }

        public static Mesh CreateStarMesh(string name, float rOuter, float rInner, float depth)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            int cf = v.Count; v.Add(new Vector3(0, 0, depth));
            int cb = v.Count; v.Add(new Vector3(0, 0, 0));
            var vf = new int[10];
            var vb = new int[10];
            for (int i = 0; i < 10; i++)
            {
                float ang = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float r = (i % 2 == 0) ? rOuter : rInner;
                float x = Mathf.Cos(ang) * r, y = Mathf.Sin(ang) * r;
                vf[i] = v.Count; v.Add(new Vector3(x, y, depth));
                vb[i] = v.Count; v.Add(new Vector3(x, y, 0));
            }
            for (int i = 0; i < 10; i++)
            {
                int j = (i + 1) % 10;
                t.Add(cf); t.Add(vf[j]); t.Add(vf[i]);
                t.Add(cb); t.Add(vb[i]); t.Add(vb[j]);
                t.Add(vb[i]); t.Add(vf[j]); t.Add(vb[j]);
                t.Add(vb[i]); t.Add(vf[i]); t.Add(vf[j]);
            }
            return BuildFlatShadedMesh(name, v, t);
        }

        public static Mesh CreateCylinderMesh(string name, float rBottom, float rTop, float height, int segs = 10)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            float hy = height * 0.5f;
            int cb = v.Count; v.Add(new Vector3(0, -hy, 0));
            int ct = v.Count; v.Add(new Vector3(0, hy, 0));
            int bStart = v.Count;
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                v.Add(new Vector3(Mathf.Cos(a) * rBottom, -hy, Mathf.Sin(a) * rBottom));
            }
            int tStart = v.Count;
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                v.Add(new Vector3(Mathf.Cos(a) * rTop, hy, Mathf.Sin(a) * rTop));
            }
            for (int i = 0; i < segs; i++)
            {
                int j = (i + 1) % segs;
                t.Add(cb); t.Add(bStart + i); t.Add(bStart + j);
                t.Add(ct); t.Add(tStart + j); t.Add(tStart + i);
                t.Add(bStart + i); t.Add(tStart + i); t.Add(tStart + j);
                t.Add(bStart + i); t.Add(tStart + j); t.Add(bStart + j);
            }
            return BuildFlatShadedMesh(name, v, t);
        }

        /// <summary>Extrudes a CCW 2D polygon on the XZ plane from y=baseY to y=baseY+height (ear-clipping roof).</summary>
        public static Mesh CreateExtrudedPolygonMesh(string name, IList<Vector2> poly, float baseY, float height)
        {
            int n = poly.Count;
            if (n < 3) return new Mesh { name = name };

            // Ensure CCW winding
            double area = 0;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % n];
                area += (double)a.x * b.y - (double)b.x * a.y;
            }
            var pts = new List<Vector2>(poly);
            if (area < 0) pts.Reverse();

            var verts = new List<Vector3>();
            var tris = new List<int>();

            // Side walls
            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % n];
                int idx = verts.Count;
                verts.Add(new Vector3(a.x, baseY, a.y));
                verts.Add(new Vector3(b.x, baseY, b.y));
                verts.Add(new Vector3(b.x, baseY + height, b.y));
                verts.Add(new Vector3(a.x, baseY + height, a.y));
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
            }

            // Roof via ear-clipping triangulation (handles non-convex U/H/L campus buildings!)
            var roofTris = TriangulateSimplePolygon(pts);
            int roofBase = verts.Count;
            for (int i = 0; i < n; i++)
                verts.Add(new Vector3(pts[i].x, baseY + height, pts[i].y));
            for (int i = 0; i + 2 < roofTris.Count; i += 3)
            {
                // Facing +Y
                tris.Add(roofBase + roofTris[i]);
                tris.Add(roofBase + roofTris[i + 2]);
                tris.Add(roofBase + roofTris[i + 1]);
            }

            return BuildFlatShadedMesh(name, verts, tris);
        }

        public static Mesh CreateFlatPolygonMesh(string name, IList<Vector2> poly, float y)
        {
            int n = poly.Count;
            if (n < 3) return new Mesh { name = name };
            double area = 0;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % n];
                area += (double)a.x * b.y - (double)b.x * a.y;
            }
            var pts = new List<Vector2>(poly);
            if (area < 0) pts.Reverse();

            var verts = new List<Vector3>(n);
            for (int i = 0; i < n; i++) verts.Add(new Vector3(pts[i].x, y, pts[i].y));
            var idx = TriangulateSimplePolygon(pts);
            var tris = new List<int>(idx.Count);
            for (int i = 0; i + 2 < idx.Count; i += 3)
            {
                tris.Add(idx[i]); tris.Add(idx[i + 2]); tris.Add(idx[i + 1]);
            }
            return BuildFlatShadedMesh(name, verts, tris);
        }

        /// <summary>Ear-clipping triangulator for arbitrary simple CCW 2D polygons.</summary>
        private static List<int> TriangulateSimplePolygon(List<Vector2> pts)
        {
            var result = new List<int>();
            int n = pts.Count;
            if (n < 3) return result;
            var rem = new List<int>(n);
            for (int i = 0; i < n; i++) rem.Add(i);

            int guard = n * n + 10;
            while (rem.Count > 3 && guard-- > 0)
            {
                bool clipped = false;
                for (int i = 0; i < rem.Count; i++)
                {
                    int iPrev = rem[(i - 1 + rem.Count) % rem.Count];
                    int iCur = rem[i];
                    int iNext = rem[(i + 1) % rem.Count];
                    Vector2 a = pts[iPrev], b = pts[iCur], c = pts[iNext];
                    if (Cross2(b - a, c - b) <= 1e-6f) continue; // reflex vertex

                    bool containsAny = false;
                    for (int k = 0; k < rem.Count; k++)
                    {
                        int vi = rem[k];
                        if (vi == iPrev || vi == iCur || vi == iNext) continue;
                        if (PointInTri(pts[vi], a, b, c)) { containsAny = true; break; }
                    }
                    if (containsAny) continue;

                    result.Add(iPrev); result.Add(iCur); result.Add(iNext);
                    rem.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) break;
            }
            if (rem.Count == 3)
            {
                result.Add(rem[0]); result.Add(rem[1]); result.Add(rem[2]);
            }
            else if (rem.Count > 3)
            {
                for (int i = 1; i + 1 < rem.Count; i++)
                {
                    result.Add(rem[0]); result.Add(rem[i]); result.Add(rem[i + 1]);
                }
            }
            return result;
        }

        private static float Cross2(Vector2 a, Vector2 b) { return a.x * b.y - a.y * b.x; }

        private static bool PointInTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float c1 = Cross2(b - a, p - a);
            float c2 = Cross2(c - b, p - b);
            float c3 = Cross2(a - c, p - c);
            return c1 >= -1e-5f && c2 >= -1e-5f && c3 >= -1e-5f;
        }

        public static GameObject CreatePart(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Vector3 localEuler)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }
    }
}
