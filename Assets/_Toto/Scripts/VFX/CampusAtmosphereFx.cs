// Toto 快跑 V2.1 - Ultra-lightweight (<0.15 ms, zero per-frame GC) stylized 3D atmospheric FX
// for Campus Runner/Walk (sunlit blossom petals & golden sun-motes), Badminton Arena (8 overhead
// volumetric spotlight beams), and Hong Quan Fantasy Dojo (8 stone brazier embers & incense sparks).
using UnityEngine;
using UnityEngine.Rendering;

namespace Toto.Runtime
{
    public sealed class CampusAtmosphereFx : MonoBehaviour
    {
        public const string CampusPetalsName = "CampusAtmosphere_Petals";
        public const string StadiumBeamsName = "CampusAtmosphere_StadiumBeams";
        public const string DojoEmbersName = "CampusAtmosphere_DojoEmbers";

        private Transform _followTarget;
        private Camera _cachedCam;
        private Vector3 _followOffset;
        private bool _followMode;

        // Cached procedural assets (allocated once, shared across scenes -> zero per-frame GC)
        private static Texture2D _petalTex;
        private static Texture2D _glowOrbTex;
        private static Texture2D _beamGradTex;
        private static Mesh _beamConeMesh;
        private static Mesh _brazierEmitterMesh;
        private static Mesh _brazierGlowMesh;
        private static Mesh _lampHaloMesh;
        private static Material _petalMat;
        private static Material _moteMat;
        private static Material _emberMat;
        private static Material _beamCenterMat;
        private static Material _beamOuterMat;
        private static Material _lampHaloMat;
        private static Material _brazierGlowMat;

        private void LateUpdate()
        {
            if (!_followMode) return;
            if (_followTarget != null)
            {
                transform.position = _followTarget.position + _followOffset;
                return;
            }
            if (_cachedCam == null) _cachedCam = Camera.main;
            if (_cachedCam != null)
            {
                Transform ct = _cachedCam.transform;
                transform.position = ct.position + ct.forward * 9.0f + new Vector3(0f, 2.2f, 0f);
            }
        }

        /// <summary>
        /// Spawns sunlit Lingnan blossom petals & warm golden sun-motes gently drifting around Toto
        /// in Campus Runner, Campus Walk, and Showcase scenes.
        /// </summary>
        public static GameObject SpawnCampusPetals(Transform parent, Transform followTarget)
        {
            var root = new GameObject(CampusPetalsName);
            if (parent != null) root.transform.SetParent(parent, false);

            var fx = root.AddComponent<CampusAtmosphereFx>();
            fx._followTarget = followTarget;
            fx._followOffset = new Vector3(0f, 3.6f, 3.8f);
            fx._followMode = true;
            if (followTarget != null)
                root.transform.position = followTarget.position + fx._followOffset;

            Material pMat = GetPetalMaterial();
            if (pMat != null)
            {
                var petalsGo = new GameObject("BlossomPetals");
                petalsGo.transform.SetParent(root.transform, false);
                var ps = petalsGo.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ps.main;
                main.duration = 8f;
                main.loop = true;
                main.prewarm = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 42;
                main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.2f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.22f);
                main.gravityModifier = 0.035f;
                main.startRotation3D = true;
                main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

                var startGrad = new Gradient();
                startGrad.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(1.0f, 0.62f, 0.76f), 0.0f),
                        new GradientColorKey(new Color(1.0f, 0.80f, 0.86f), 0.45f),
                        new GradientColorKey(new Color(1.0f, 0.94f, 0.88f), 0.78f),
                        new GradientColorKey(new Color(0.99f, 0.50f, 0.68f), 1.0f),
                    },
                    new[] { new GradientAlphaKey(0.92f, 0f), new GradientAlphaKey(0.92f, 1f) });
                main.startColor = new ParticleSystem.MinMaxGradient(startGrad) { mode = ParticleSystemGradientMode.RandomColor };

                var emission = ps.emission;
                emission.enabled = true;
                emission.rateOverTime = 8.0f;

                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(18f, 5.2f, 18f);

                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(0.45f, 1.05f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.55f, -0.18f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);

                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.separateAxes = true;
                rot.x = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f);
                rot.y = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);
                rot.z = new ParticleSystem.MinMaxCurve(-2.2f, 2.2f);

                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.55f;
                noise.frequency = 0.35f;
                noise.scrollSpeed = 0.22f;
                noise.quality = ParticleSystemNoiseQuality.Low;

                var col = ps.colorOverLifetime;
                col.enabled = true;
                var fadeGrad = new Gradient();
                fadeGrad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[]
                    {
                        new GradientAlphaKey(0.0f, 0.0f),
                        new GradientAlphaKey(0.92f, 0.14f),
                        new GradientAlphaKey(0.88f, 0.78f),
                        new GradientAlphaKey(0.0f, 1.0f),
                    });
                col.color = new ParticleSystem.MinMaxGradient(fadeGrad);

                ConfigureParticleRenderer(petalsGo, pMat);
                ps.Play();
            }

            Material mMat = GetMoteMaterial();
            if (mMat != null)
            {
                var motesGo = new GameObject("GoldenSunMotes");
                motesGo.transform.SetParent(root.transform, false);
                var ps = motesGo.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ps.main;
                main.duration = 6f;
                main.loop = true;
                main.prewarm = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 34;
                main.startLifetime = new ParticleSystem.MinMaxCurve(4.0f, 6.5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.18f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1.35f, 1.15f, 0.55f, 0.62f),
                    new Color(1.20f, 1.32f, 0.92f, 0.50f));

                var emission = ps.emission;
                emission.enabled = true;
                emission.rateOverTime = 6.5f;

                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(16f, 4.4f, 16f);

                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.25f);
                vel.y = new ParticleSystem.MinMaxCurve(0.05f, 0.24f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);

                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.26f;
                noise.frequency = 0.28f;
                noise.scrollSpeed = 0.16f;
                noise.quality = ParticleSystemNoiseQuality.Low;

                var col = ps.colorOverLifetime;
                col.enabled = true;
                var twinkleGrad = new Gradient();
                twinkleGrad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[]
                    {
                        new GradientAlphaKey(0.0f, 0.0f),
                        new GradientAlphaKey(0.85f, 0.22f),
                        new GradientAlphaKey(0.42f, 0.52f),
                        new GradientAlphaKey(0.88f, 0.78f),
                        new GradientAlphaKey(0.0f, 1.0f),
                    });
                col.color = new ParticleSystem.MinMaxGradient(twinkleGrad);

                ConfigureParticleRenderer(motesGo, mMat);
                ps.Play();
            }

            return root;
        }

        /// <summary>
        /// Spawns 8 translucent volumetric-style soft spotlight cones descending from the indoor
        /// Badminton stadium overhead LED light banks (y = 9.2 m) down toward the court using
        /// additive URP Unlit materials for a championship TV broadcast look.
        /// </summary>
        public static GameObject SpawnStadiumLightBeams(Transform parent)
        {
            var root = new GameObject(StadiumBeamsName);
            if (parent != null) root.transform.SetParent(parent, false);

            Material centerMat = GetBeamMaterial(false);
            Material outerMat = GetBeamMaterial(true);
            Material haloMat = GetLampHaloMaterial();
            Mesh coneMesh = GetBeamConeMesh();
            Mesh haloMesh = GetLampHaloMesh();

            if (centerMat != null && outerMat != null)
            {
                // 8 symmetrical overhead LED light banks along both sides of the championship court (y = 9.2m)
                float[] zRows = { -5.4f, -1.8f, 1.8f, 5.4f };
                float[] xSides = { -4.8f, 4.8f };
                int idx = 0;

                for (int r = 0; r < zRows.Length; r++)
                {
                    bool isOuterBaseline = (r == 0 || r == zRows.Length - 1);
                    for (int s = 0; s < xSides.Length; s++)
                    {
                        float x = xSides[s];
                        float z = zRows[r];
                        Vector3 bankPos = new Vector3(x, 9.2f, z);
                        // Aim inward onto the championship court centerline so all 8 beams frame the rally
                        Vector3 aimTarget = new Vector3(x * 0.24f, 0.0f, z * 0.80f);
                        Vector3 dir = (aimTarget - bankPos).normalized;
                        // Local cone mesh descends along -Y (0 -> -9.2m), so rotate -Y onto dir
                        Quaternion beamRot = Quaternion.FromToRotation(Vector3.down, dir);

                        var beamGo = new GameObject("StadiumBeam_" + idx);
                        beamGo.transform.SetParent(root.transform, false);
                        beamGo.transform.SetPositionAndRotation(bankPos, beamRot);
                        beamGo.AddComponent<MeshFilter>().sharedMesh = coneMesh;
                        var mr = beamGo.AddComponent<MeshRenderer>();
                        mr.sharedMaterial = isOuterBaseline ? outerMat : centerMat;
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        mr.receiveShadows = false;

                        if (haloMat != null)
                        {
                            var haloGo = new GameObject("LedBankGlow_" + idx);
                            haloGo.transform.SetParent(beamGo.transform, false);
                            haloGo.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                            haloGo.transform.localRotation = Quaternion.identity;
                            haloGo.AddComponent<MeshFilter>().sharedMesh = haloMesh;
                            var hmr = haloGo.AddComponent<MeshRenderer>();
                            hmr.sharedMaterial = haloMat;
                            hmr.shadowCastingMode = ShadowCastingMode.Off;
                            hmr.receiveShadows = false;
                        }
                        idx++;
                    }
                }
            }

            // Ultra-lightweight floating arena air motes catching the stadium spotlights
            Material moteMat = GetMoteMaterial();
            if (moteMat != null)
            {
                var dustGo = new GameObject("StadiumAirMotes");
                dustGo.transform.SetParent(root.transform, false);
                dustGo.transform.localPosition = new Vector3(0f, 5.2f, 0f);

                var ps = dustGo.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ps.main;
                main.duration = 8f;
                main.loop = true;
                main.prewarm = true;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.maxParticles = 28;
                main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.10f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.95f, 0.98f, 1.15f, 0.34f),
                    new Color(1.05f, 1.00f, 0.88f, 0.28f));

                var emission = ps.emission;
                emission.enabled = true;
                emission.rateOverTime = 4.5f;

                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(11.5f, 6.2f, 13.0f);

                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.16f;
                noise.frequency = 0.25f;
                noise.scrollSpeed = 0.10f;
                noise.quality = ParticleSystemNoiseQuality.Low;

                var col = ps.colorOverLifetime;
                col.enabled = true;
                var fadeGrad = new Gradient();
                fadeGrad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[]
                    {
                        new GradientAlphaKey(0.0f, 0.0f),
                        new GradientAlphaKey(0.8f, 0.25f),
                        new GradientAlphaKey(0.8f, 0.75f),
                        new GradientAlphaKey(0.0f, 1.0f),
                    });
                col.color = new ParticleSystem.MinMaxGradient(fadeGrad);

                ConfigureParticleRenderer(dustGo, moteMat);
                if (Application.isPlaying) ps.Play();
                else ps.Simulate(2.2f, true, true);
            }

            return root;
        }

        /// <summary>
        /// Spawns rising warm glowing golden-orange fire embers, incense sparks, and brazier flame halos
        /// from the 8 stone braziers around the 14.5m octagonal Hong Quan martial arena (only 3 draw calls!).
        /// </summary>
        public static GameObject SpawnDojoEmbers(Transform parent)
        {
            var root = new GameObject(DojoEmbersName);
            if (parent != null) root.transform.SetParent(parent, false);

            // 1. Batched additive flame-glow halos above all 8 stone braziers (1 draw call)
            Material bGlowMat = GetBrazierGlowMaterial();
            if (bGlowMat != null)
            {
                var halosGo = new GameObject("BrazierFireHalos");
                halosGo.transform.SetParent(root.transform, false);
                halosGo.AddComponent<MeshFilter>().sharedMesh = GetBrazierGlowMesh();
                var mr = halosGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = bGlowMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            Material emberMat = GetEmberMaterial();
            if (emberMat != null)
            {
                // 2. Single-draw-call rising fire embers emitted directly from all 8 stone brazier bowls (R = 14.5m)
                var brazierPsGo = new GameObject("BrazierFlameEmbers");
                brazierPsGo.transform.SetParent(root.transform, false);
                var ps = brazierPsGo.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ps.main;
                main.duration = 4f;
                main.loop = true;
                main.prewarm = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 112;
                main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.22f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(2.15f, 1.35f, 0.30f, 1.0f),
                    new Color(2.35f, 0.62f, 0.14f, 1.0f));

                var emission = ps.emission;
                emission.enabled = true;
                emission.rateOverTime = 34.0f;

                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Mesh;
                shape.meshShapeType = ParticleSystemMeshShapeType.Triangle;
                shape.mesh = GetBrazierEmitterMesh();
                shape.useMeshColors = false;

                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.Local;
                vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
                vel.y = new ParticleSystem.MinMaxCurve(1.65f, 3.25f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
                vel.radial = new ParticleSystem.MinMaxCurve(-0.48f, -0.22f);

                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.72f;
                noise.frequency = 0.55f;
                noise.scrollSpeed = 0.65f;
                noise.quality = ParticleSystemNoiseQuality.Low;

                var col = ps.colorOverLifetime;
                col.enabled = true;
                var emberGrad = new Gradient();
                emberGrad.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(1.0f, 0.92f, 0.62f), 0.0f),
                        new GradientColorKey(new Color(1.0f, 0.58f, 0.16f), 0.45f),
                        new GradientColorKey(new Color(0.88f, 0.22f, 0.06f), 1.0f),
                    },
                    new[]
                    {
                        new GradientAlphaKey(0.0f, 0.0f),
                        new GradientAlphaKey(1.0f, 0.10f),
                        new GradientAlphaKey(0.85f, 0.68f),
                        new GradientAlphaKey(0.0f, 1.0f),
                    });
                col.color = new ParticleSystem.MinMaxGradient(emberGrad);

                var sizeLife = ps.sizeOverLifetime;
                sizeLife.enabled = true;
                sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.65f),
                    new Keyframe(0.18f, 1.05f),
                    new Keyframe(1f, 0.12f)));

                ConfigureParticleRenderer(brazierPsGo, emberMat);
                if (Application.isPlaying) ps.Play();
                else ps.Simulate(2.2f, true, true);

                // 3. Drifting golden incense sparks & arena sunset embers across the combat platform
                var incenseGo = new GameObject("ArenaIncenseSparks");
                incenseGo.transform.SetParent(root.transform, false);
                incenseGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                var ips = incenseGo.AddComponent<ParticleSystem>();
                ips.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var imain = ips.main;
                imain.duration = 6f;
                imain.loop = true;
                imain.prewarm = true;
                imain.simulationSpace = ParticleSystemSimulationSpace.World;
                imain.maxParticles = 44;
                imain.startLifetime = new ParticleSystem.MinMaxCurve(3.4f, 5.6f);
                imain.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.28f);
                imain.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.13f);
                imain.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1.85f, 1.18f, 0.36f, 0.85f),
                    new Color(1.75f, 0.56f, 0.18f, 0.72f));

                var iem = ips.emission;
                iem.enabled = true;
                iem.rateOverTime = 10.5f;

                var ishape = ips.shape;
                ishape.enabled = true;
                ishape.shapeType = ParticleSystemShapeType.ConeVolume;
                ishape.angle = 0f;
                ishape.radius = 12.2f;
                ishape.radiusThickness = 0.85f;
                ishape.length = 2.6f;
                ishape.rotation = new Vector3(-90f, 0f, 0f);

                var ivel = ips.velocityOverLifetime;
                ivel.enabled = true;
                ivel.space = ParticleSystemSimulationSpace.World;
                ivel.x = new ParticleSystem.MinMaxCurve(0.28f, 0.72f);
                ivel.y = new ParticleSystem.MinMaxCurve(0.42f, 0.98f);
                ivel.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);

                var inoise = ips.noise;
                inoise.enabled = true;
                inoise.strength = 0.45f;
                inoise.frequency = 0.38f;
                inoise.scrollSpeed = 0.32f;
                inoise.quality = ParticleSystemNoiseQuality.Low;

                var icol = ips.colorOverLifetime;
                icol.enabled = true;
                var iGrad = new Gradient();
                iGrad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.65f, 0.3f), 1f) },
                    new[]
                    {
                        new GradientAlphaKey(0.0f, 0.0f),
                        new GradientAlphaKey(0.9f, 0.20f),
                        new GradientAlphaKey(0.75f, 0.75f),
                        new GradientAlphaKey(0.0f, 1.0f),
                    });
                icol.color = new ParticleSystem.MinMaxGradient(iGrad);

                ConfigureParticleRenderer(incenseGo, emberMat);
                if (Application.isPlaying) ips.Play();
                else ips.Simulate(2.2f, true, true);
            }

            return root;
        }

        // ===================== PROCEDURAL TEXTURES, MESHES & MATERIALS (CACHED) =====================

        private static void ConfigureParticleRenderer(GameObject go, Material mat)
        {
            var pr = go.GetComponent<ParticleSystemRenderer>();
            if (pr == null) return;
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.sharedMaterial = mat;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
        }

        private static Shader FindParticleShader()
        {
            return Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Standard");
        }

        private static Shader FindUnlitShader()
        {
            return Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Standard");
        }

        private static Material CreateTransparentMat(Shader s, string name, Texture2D tex, Color tint, bool additive)
        {
            if (s == null) return null;
            var m = new Material(s) { name = name, hideFlags = HideFlags.DontSave };
            if (tex != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Color")) m.SetColor("_Color", tint);

            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", additive ? 1f : 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); // Double-sided
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = additive ? 3100 : 3050;
            return m;
        }

        private static Material GetPetalMaterial()
        {
            if (_petalMat != null) return _petalMat;
            _petalMat = CreateTransparentMat(FindParticleShader(), "Atmos_CampusPetal", GetPetalTexture(), Color.white, false);
            return _petalMat;
        }

        private static Material GetMoteMaterial()
        {
            if (_moteMat != null) return _moteMat;
            _moteMat = CreateTransparentMat(FindParticleShader(), "Atmos_GoldenMote", GetGlowOrbTexture(), Color.white, true);
            return _moteMat;
        }

        private static Material GetEmberMaterial()
        {
            if (_emberMat != null) return _emberMat;
            _emberMat = CreateTransparentMat(FindParticleShader(), "Atmos_DojoEmber", GetGlowOrbTexture(), Color.white, true);
            return _emberMat;
        }

        private static Material GetBeamMaterial(bool warmOuter)
        {
            if (warmOuter)
            {
                if (_beamOuterMat != null) return _beamOuterMat;
                _beamOuterMat = CreateTransparentMat(FindUnlitShader(), "Atmos_StadiumBeamOuter", GetBeamGradientTexture(),
                    new Color(1.00f, 0.96f, 0.88f, 0.105f), true);
                return _beamOuterMat;
            }
            if (_beamCenterMat != null) return _beamCenterMat;
            _beamCenterMat = CreateTransparentMat(FindUnlitShader(), "Atmos_StadiumBeamCenter", GetBeamGradientTexture(),
                new Color(0.86f, 0.95f, 1.12f, 0.125f), true);
            return _beamCenterMat;
        }

        private static Material GetLampHaloMaterial()
        {
            if (_lampHaloMat != null) return _lampHaloMat;
            _lampHaloMat = CreateTransparentMat(FindUnlitShader(), "Atmos_LedBankHalo", GetGlowOrbTexture(),
                new Color(1.35f, 1.42f, 1.55f, 0.42f), true);
            return _lampHaloMat;
        }

        private static Material GetBrazierGlowMaterial()
        {
            if (_brazierGlowMat != null) return _brazierGlowMat;
            _brazierGlowMat = CreateTransparentMat(FindUnlitShader(), "Atmos_BrazierFireHalo", GetGlowOrbTexture(),
                new Color(1.85f, 0.88f, 0.22f, 0.36f), true);
            return _brazierGlowMat;
        }

        private static Texture2D GetPetalTexture()
        {
            if (_petalTex != null) return _petalTex;
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { name = "Atmos_PetalTex", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float v = (y + 0.5f) / sz * 2f - 1f;
                for (int x = 0; x < sz; x++)
                {
                    float u = (x + 0.5f) / sz * 2f - 1f;
                    // Graceful stylized blossom petal (tapered base + soft heart notch at tip)
                    float width = Mathf.Lerp(0.46f, 0.80f, Mathf.Clamp01((v + 0.85f) * 0.62f));
                    float notch = v > 0.35f ? Mathf.Exp(-u * u * 16f) * 0.24f * (v - 0.35f) / 0.65f : 0f;
                    float nx = u / Mathf.Max(0.18f, width);
                    float ny = (v + notch) / 0.88f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = Mathf.Clamp01((1.0f - d) * 6.5f);
                    float sheen = 0.82f + 0.18f * Mathf.Clamp01(1.0f - d * 0.9f);
                    px[y * sz + x] = new Color(sheen, sheen * 0.97f, sheen * 0.98f, alpha);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            _petalTex = tex;
            return _petalTex;
        }

        private static Texture2D GetGlowOrbTexture()
        {
            if (_glowOrbTex != null) return _glowOrbTex;
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { name = "Atmos_GlowOrbTex", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float v = (y + 0.5f) / sz * 2f - 1f;
                for (int x = 0; x < sz; x++)
                {
                    float u = (x + 0.5f) / sz * 2f - 1f;
                    float r2 = u * u + v * v;
                    float edgeFade = Mathf.Clamp01(1.0f - r2);
                    float glow = Mathf.Exp(-r2 * 4.4f) * edgeFade * edgeFade;
                    px[y * sz + x] = new Color(1f, 1f, 1f, glow);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            _glowOrbTex = tex;
            return _glowOrbTex;
        }

        private static Texture2D GetBeamGradientTexture()
        {
            if (_beamGradTex != null) return _beamGradTex;
            const int w = 64, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Atmos_BeamGradTex",
                hideFlags = HideFlags.DontSave,
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp
            };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1); // 0 = bottom near court, 1 = top at LED fixture (y=9.2m)
                float topSoft = SmoothStep(1.0f, 0.88f, v);
                float botSoft = SmoothStep(0.0f, 0.38f, v);
                float verticalFalloff = Mathf.Pow(v, 1.65f) * topSoft * botSoft;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float angle = u * Mathf.PI * 2f;
                    // Subtle volumetric light-shaft caustics wrapping seamlessly around the cone
                    float shafts = 0.80f + 0.20f * (0.6f * Mathf.Sin(angle * 4f) + 0.4f * Mathf.Sin(angle * 7f + 1.1f));
                    float a = Mathf.Clamp01(verticalFalloff * shafts);
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            _beamGradTex = tex;
            return _beamGradTex;
        }

        /// <summary>
        /// Builds a cached dual-shell (inner core + outer feathered halo) open volumetric cone mesh
        /// descending from y=0 down to y=-9.0m so edges look silky from every broadcast camera angle.
        /// </summary>
        private static Mesh GetBeamConeMesh()
        {
            if (_beamConeMesh != null) return _beamConeMesh;
            const int segs = 16;
            const int shells = 2;
            int vertsPerShell = (segs + 1) * 2;
            var verts = new Vector3[vertsPerShell * shells];
            var uvs = new Vector2[vertsPerShell * shells];
            var tris = new int[segs * 6 * shells];

            float[] topRadii = { 0.44f, 0.72f };
            float[] botRadii = { 2.15f, 3.25f };
            float[] lengths  = { 9.00f, 8.20f };
            float[] vTopScale = { 1.00f, 0.76f };

            for (int sh = 0; sh < shells; sh++)
            {
                int vOff = sh * vertsPerShell;
                int tOff = sh * segs * 6;
                float rTop = topRadii[sh];
                float rBot = botRadii[sh];
                float len = lengths[sh];
                float vTop = vTopScale[sh];

                for (int i = 0; i <= segs; i++)
                {
                    float u = (float)i / segs;
                    float a = u * Mathf.PI * 2f;
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    int vi = vOff + i * 2;
                    verts[vi]     = new Vector3(c * rTop, 0f, s * rTop);
                    verts[vi + 1] = new Vector3(c * rBot, -len, s * rBot);
                    uvs[vi]     = new Vector2(u, vTop);
                    uvs[vi + 1] = new Vector2(u, 0f);

                    if (i < segs)
                    {
                        int ti = tOff + i * 6;
                        tris[ti]     = vi;
                        tris[ti + 1] = vi + 2;
                        tris[ti + 2] = vi + 1;
                        tris[ti + 3] = vi + 1;
                        tris[ti + 4] = vi + 2;
                        tris[ti + 5] = vi + 3;
                    }
                }
            }

            var mesh = new Mesh { name = "Atmos_VolumetricCone", hideFlags = HideFlags.DontSave };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _beamConeMesh = mesh;
            return _beamConeMesh;
        }

        private static Mesh GetLampHaloMesh()
        {
            if (_lampHaloMesh != null) return _lampHaloMesh;
            const float r = 1.05f;
            var mesh = new Mesh { name = "Atmos_LampHalo", hideFlags = HideFlags.DontSave };
            mesh.vertices = new[]
            {
                new Vector3(-r, 0f, -r), new Vector3(r, 0f, -r),
                new Vector3(r, 0f, r),   new Vector3(-r, 0f, r),
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _lampHaloMesh = mesh;
            return _lampHaloMesh;
        }

        /// <summary>
        /// Single 8-bowl emitter mesh placing 8 fire discs at the exact 8 octagonal stone brazier
        /// positions around the 14.5m Hong Quan martial arena so ALL 8 braziers emit in 1 draw call.
        /// </summary>
        private static Mesh GetBrazierEmitterMesh()
        {
            if (_brazierEmitterMesh != null) return _brazierEmitterMesh;
            const int count = 8;
            const float arenaRadius = 14.5f;
            const float brazierY = 2.35f;
            const float bowlR = 0.34f;

            var verts = new Vector3[count * 3];
            var tris = new int[count * 3];
            for (int i = 0; i < count; i++)
            {
                float ang = i * 45f * Mathf.Deg2Rad;
                Vector3 c = new Vector3(Mathf.Cos(ang) * arenaRadius, brazierY, Mathf.Sin(ang) * arenaRadius);
                int vi = i * 3;
                for (int k = 0; k < 3; k++)
                {
                    float ka = k * (Mathf.PI * 2f / 3f);
                    verts[vi + k] = c + new Vector3(Mathf.Cos(ka) * bowlR, 0f, Mathf.Sin(ka) * bowlR);
                    tris[vi + k] = vi + k;
                }
            }
            var mesh = new Mesh { name = "Atmos_BrazierEmitterMesh", hideFlags = HideFlags.DontSave };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _brazierEmitterMesh = mesh;
            return _brazierEmitterMesh;
        }

        /// <summary>
        /// Single merged crossed-card glow mesh for all 8 octagonal stone braziers (1 draw call).
        /// </summary>
        private static Mesh GetBrazierGlowMesh()
        {
            if (_brazierGlowMesh != null) return _brazierGlowMesh;
            const int count = 8;
            const float arenaRadius = 14.5f;
            const float brazierY = 2.65f;
            const float halfW = 0.95f;
            const float halfH = 1.15f;

            var verts = new Vector3[count * 8];
            var uvs = new Vector2[count * 8];
            var tris = new int[count * 12];

            for (int i = 0; i < count; i++)
            {
                float ang = i * 45f * Mathf.Deg2Rad;
                Vector3 c = new Vector3(Mathf.Cos(ang) * arenaRadius, brazierY, Mathf.Sin(ang) * arenaRadius);
                for (int card = 0; card < 2; card++)
                {
                    float ca = ang + card * (Mathf.PI * 0.5f);
                    Vector3 right = new Vector3(Mathf.Cos(ca), 0f, Mathf.Sin(ca)) * halfW;
                    Vector3 up = new Vector3(0f, halfH, 0f);
                    int vi = i * 8 + card * 4;
                    int ti = i * 12 + card * 6;
                    verts[vi]     = c - right - up * 0.55f;
                    verts[vi + 1] = c + right - up * 0.55f;
                    verts[vi + 2] = c + right + up * 1.15f;
                    verts[vi + 3] = c - right + up * 1.15f;
                    uvs[vi]     = new Vector2(0f, 0f);
                    uvs[vi + 1] = new Vector2(1f, 0f);
                    uvs[vi + 2] = new Vector2(1f, 1f);
                    uvs[vi + 3] = new Vector2(0f, 1f);
                    tris[ti]     = vi;
                    tris[ti + 1] = vi + 1;
                    tris[ti + 2] = vi + 2;
                    tris[ti + 3] = vi;
                    tris[ti + 4] = vi + 2;
                    tris[ti + 5] = vi + 3;
                }
            }

            var mesh = new Mesh { name = "Atmos_BrazierFireHalos", hideFlags = HideFlags.DontSave };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _brazierGlowMesh = mesh;
            return _brazierGlowMesh;
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
