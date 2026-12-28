// Toto 快跑 V2.1 - High-impact cartoon VFX factory (punch wind arcs, smash rings, sparks, block domes, telegraphs, confetti).
using System.Collections.Generic;
using UnityEngine;

namespace Toto.Runtime
{
    public sealed class TotoVfxSystem : MonoBehaviour
    {
        private sealed class ActiveVfx
        {
            public GameObject Go;
            public Transform Tr;
            public Renderer Rend;
            public Material Mat;
            public float Age;
            public float Duration;
            public Vector3 Vel;
            public Vector3 StartScale;
            public Vector3 EndScale;
            public Vector3 SpinDeg;
            public Color BaseColor;
            public float Gravity;
        }

        private readonly List<ActiveVfx> _pool = new List<ActiveVfx>(128);
        private static Mesh _ringMesh;
        private static Mesh _arcMesh;
        private static Mesh _sparkMesh;
        private static Mesh _sphereMesh;
        private static Shader _unlitShader;

        public static TotoVfxSystem Create(string name = "TotoVfxSystem")
        {
            var go = new GameObject(name);
            return go.AddComponent<TotoVfxSystem>();
        }

        private static Shader GetFxShader()
        {
            if (_unlitShader != null) return _unlitShader;
            _unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            return _unlitShader;
        }

        private static Material MakeGlowMat(Color hdrColor)
        {
            var m = new Material(GetFxShader());
            m.SetColor("_BaseColor", hdrColor);
            m.color = hdrColor;
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 1f); // Additive
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f); // Double-sided
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3100;
            return m;
        }

        private static Mesh GetRingMesh()
        {
            if (_ringMesh != null) return _ringMesh;
            const int segs = 28;
            var verts = new Vector3[segs * 2];
            var tris = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * 0.72f, 0f, s * 0.72f);
                verts[i * 2 + 1] = new Vector3(c * 1.0f, 0f, s * 1.0f);
                int ni = (i + 1) % segs;
                int t = i * 6;
                tris[t] = i * 2; tris[t + 1] = i * 2 + 1; tris[t + 2] = ni * 2 + 1;
                tris[t + 3] = i * 2; tris[t + 4] = ni * 2 + 1; tris[t + 5] = ni * 2;
            }
            _ringMesh = new Mesh { name = "VfxRing" };
            _ringMesh.vertices = verts;
            _ringMesh.triangles = tris;
            _ringMesh.RecalculateNormals();
            return _ringMesh;
        }

        private static Mesh GetArcMesh()
        {
            if (_arcMesh != null) return _arcMesh;
            const int segs = 14;
            var verts = new Vector3[(segs + 1) * 2];
            var tris = new int[segs * 6];
            for (int i = 0; i <= segs; i++)
            {
                float u = (float)i / segs;
                float a = Mathf.Lerp(-75f, 75f, u) * Mathf.Deg2Rad;
                float thickness = Mathf.Sin(u * Mathf.PI) * 0.42f + 0.04f;
                float rIn = 1.0f - thickness;
                float rOut = 1.0f;
                verts[i * 2] = new Vector3(Mathf.Sin(a) * rIn, 0f, Mathf.Cos(a) * rIn);
                verts[i * 2 + 1] = new Vector3(Mathf.Sin(a) * rOut, 0f, Mathf.Cos(a) * rOut);
                if (i < segs)
                {
                    int t = i * 6;
                    tris[t] = i * 2; tris[t + 1] = i * 2 + 1; tris[t + 2] = (i + 1) * 2 + 1;
                    tris[t + 3] = i * 2; tris[t + 4] = (i + 1) * 2 + 1; tris[t + 5] = (i + 1) * 2;
                }
            }
            _arcMesh = new Mesh { name = "VfxSlashArc" };
            _arcMesh.vertices = verts;
            _arcMesh.triangles = tris;
            _arcMesh.RecalculateNormals();
            return _arcMesh;
        }

        private static Mesh GetSparkMesh()
        {
            if (_sparkMesh != null) return _sparkMesh;
            _sparkMesh = ProceduralMeshUtil.CreateBoxMesh("VfxSpark", new Vector3(0.08f, 0.08f, 0.42f));
            return _sparkMesh;
        }

        private static Mesh GetSphereMesh()
        {
            if (_sphereMesh != null) return _sphereMesh;
            _sphereMesh = ProceduralMeshUtil.CreateFacetedSphere("VfxSphere", Vector3.one * 0.5f, 12, 8);
            return _sphereMesh;
        }

        private void SpawnItem(Mesh mesh, Vector3 pos, Quaternion rot, Color hdrCol, Vector3 startScale, Vector3 endScale, float duration, Vector3 vel, Vector3 spinDeg, float gravity = 0f)
        {
            var go = new GameObject("Vfx");
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = startScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = go.AddComponent<MeshRenderer>();
            var mat = MakeGlowMat(hdrCol);
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            _pool.Add(new ActiveVfx
            {
                Go = go,
                Tr = go.transform,
                Rend = rend,
                Mat = mat,
                Age = 0f,
                Duration = Mathf.Max(0.05f, duration),
                Vel = vel,
                StartScale = startScale,
                EndScale = endScale,
                SpinDeg = spinDeg,
                BaseColor = hdrCol,
                Gravity = gravity,
            });
        }

        /// <summary>Expanding shockwave ring (used for Badminton smash, Minotaur stomp, heavy punch impact).</summary>
        public void SpawnShockwave(Vector3 pos, Color hdrColor, float startRadius, float endRadius, float duration = 0.36f, Quaternion? orientation = null)
        {
            SpawnItem(GetRingMesh(), pos, orientation ?? Quaternion.identity, hdrColor,
                new Vector3(startRadius, 1f, startRadius), new Vector3(endRadius, 1f, endRadius),
                duration, Vector3.zero, new Vector3(0f, 140f, 0f));
        }

        /// <summary>Sweeping glowing punch-wind / racket-swing slash arc!</summary>
        public void SpawnSlashArc(Vector3 pos, Quaternion rot, Color hdrColor, float scale = 1.4f, float duration = 0.22f)
        {
            SpawnItem(GetArcMesh(), pos, rot, hdrColor,
                Vector3.one * (scale * 0.55f), Vector3.one * (scale * 1.25f),
                duration, rot * Vector3.forward * 1.8f, new Vector3(0f, 180f, 0f));
        }

        /// <summary>Directional spark burst + central flash on hit or smash!</summary>
        public void SpawnHitSparks(Vector3 pos, Color hdrColor, int count = 12, float speed = 7.5f, float duration = 0.32f)
        {
            SpawnItem(GetSphereMesh(), pos, Quaternion.identity, hdrColor * 1.4f,
                Vector3.one * 0.25f, Vector3.one * 1.15f, duration * 0.45f, Vector3.zero, Vector3.zero);
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = new Vector3(Random.Range(-1f, 1f), Random.Range(0.15f, 1.1f), Random.Range(-1f, 1f)).normalized;
                Quaternion r = Quaternion.LookRotation(dir);
                float spd = speed * Random.Range(0.6f, 1.35f);
                SpawnItem(GetSparkMesh(), pos, r, hdrColor,
                    Vector3.one * Random.Range(0.8f, 1.4f), Vector3.one * 0.1f,
                    duration * Random.Range(0.75f, 1.15f), dir * spd, Vector3.zero, 12f);
            }
        }

        /// <summary>Jade-gold bridging block shield dome + shockwave ring!</summary>
        public void SpawnBlockShield(Vector3 pos, Vector3 forward)
        {
            Color jade = new Color(0.25f, 1.45f, 1.15f, 0.9f);
            SpawnItem(GetSphereMesh(), pos, Quaternion.identity, jade,
                Vector3.one * 0.6f, Vector3.one * 1.75f, 0.28f, Vector3.zero, new Vector3(0f, 220f, 0f));
            SpawnShockwave(pos, new Color(1.6f, 1.2f, 0.35f, 0.95f), 0.3f, 2.2f, 0.26f,
                Quaternion.LookRotation(forward) * Quaternion.Euler(90f, 0f, 0f));
            SpawnHitSparks(pos, jade, 10, 6f, 0.26f);
        }

        /// <summary>Dust puff ring on horse stance, dodge, jump or Boss stomp.</summary>
        public void SpawnDustBurst(Vector3 pos, float radius = 1.6f)
        {
            Color dust = new Color(0.95f, 0.85f, 0.66f, 0.55f);
            SpawnShockwave(pos + Vector3.up * 0.06f, dust, radius * 0.3f, radius * 1.35f, 0.42f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0.32f, Mathf.Sin(a));
                SpawnItem(GetSphereMesh(), pos + d * (radius * 0.35f), Quaternion.identity, dust,
                    Vector3.one * 0.35f, Vector3.one * 0.95f, 0.38f, d * 2.4f, Vector3.zero, -0.5f);
            }
        }

        /// <summary>Celebratory victory burst (golden + crimson + cyan sparks rising like fireworks!).</summary>
        public void SpawnVictoryBurst(Vector3 center)
        {
            Color[] cols =
            {
                new Color(1.9f, 1.45f, 0.25f, 1f),
                new Color(1.8f, 0.35f, 0.45f, 1f),
                new Color(0.30f, 1.6f, 1.9f, 1f),
                new Color(0.45f, 1.7f, 0.65f, 1f),
            };
            SpawnShockwave(center + Vector3.up * 0.15f, cols[0], 0.4f, 4.5f, 0.65f);
            for (int i = 0; i < 28; i++)
            {
                Vector3 dir = new Vector3(Random.Range(-1f, 1f), Random.Range(0.7f, 1.8f), Random.Range(-1f, 1f)).normalized;
                SpawnItem(GetSparkMesh(), center + Vector3.up * 1.1f, Quaternion.LookRotation(dir),
                    cols[i % cols.Length], Vector3.one * 1.3f, Vector3.one * 0.2f,
                    Random.Range(0.65f, 1.15f), dir * Random.Range(5f, 10f), new Vector3(120f, 220f, 90f), 9.5f);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            for (int i = _pool.Count - 1; i >= 0; i--)
            {
                var fx = _pool[i];
                fx.Age += dt;
                float t = Mathf.Clamp01(fx.Age / fx.Duration);
                if (t >= 1f || fx.Go == null)
                {
                    if (fx.Mat != null) Destroy(fx.Mat);
                    if (fx.Go != null) Destroy(fx.Go);
                    _pool.RemoveAt(i);
                    continue;
                }
                fx.Vel.y -= fx.Gravity * dt;
                fx.Tr.position += fx.Vel * dt;
                if (fx.SpinDeg.sqrMagnitude > 0.01f) fx.Tr.Rotate(fx.SpinDeg * dt, Space.Self);
                float ease = 1f - (1f - t) * (1f - t);
                fx.Tr.localScale = Vector3.Lerp(fx.StartScale, fx.EndScale, ease);
                Color c = fx.BaseColor;
                c.a = fx.BaseColor.a * (1f - t);
                c.r *= (1f - t * 0.65f);
                c.g *= (1f - t * 0.65f);
                c.b *= (1f - t * 0.65f);
                fx.Mat.SetColor("_BaseColor", c);
                fx.Mat.color = c;
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                if (_pool[i].Mat != null) Destroy(_pool[i].Mat);
                if (_pool[i].Go != null) Destroy(_pool[i].Go);
            }
            _pool.Clear();
        }
    }
}
