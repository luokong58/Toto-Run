// Toto 快跑 V2.1 - Rigged 3D Minotaur Boss view: 17 skeletal states, dynamic Warning telegraphs, orbiting dizzy stars & hit-flash.
using System.Collections.Generic;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class MinotaurBossController : MonoBehaviour
    {
        private struct FlashMatEntry
        {
            public Material Mat;
            public Color BaseColor;
            public Color EmissionColor;
            public bool HasBaseColor;
            public bool HasEmissionColor;
        }

        public Animator Animator { get; private set; }
        public int CurrentAnimState { get; private set; }
        public Vector3 WorldPosition { get { return transform.position; } }
        public Vector3 ChestWorldPos { get { return transform.position + Vector3.up * (_visualHeight * 0.56f); } }
        public Vector3 HeadWorldPos { get { return transform.position + Vector3.up * (_visualHeight * 0.88f); } }

        private GameObject _modelRoot;
        private float _visualHeight = 2.75f;
        private readonly List<FlashMatEntry> _flashMats = new List<FlashMatEntry>(16);
        private float _hitFlashTimer;
        private float _hitFlashDuration = 0.12f;

        // Ground Warning Telegraphs (strictly visible ONLY during BossAiState.Warning!)
        private GameObject _telegraphRoot;
        private GameObject _ringGroup;
        private Transform _ringOuterTr;
        private Transform _ringFillTr;
        private Material _ringOuterMat;
        private Material _ringFillMat;

        private GameObject _laneGroup;
        private Transform _laneOuterTr;
        private Transform _laneFillTr;
        private Material _laneOuterMat;
        private Material _laneFillMat;

        private GameObject _fanGroup;
        private Transform _fanOuterTr;
        private Transform _fanFillTr;
        private Material _fanOuterMat;
        private Material _fanFillMat;

        // Orbiting golden cartoon dizzy stars (visible during Stun & Defeated)
        private GameObject _dizzyRoot;
        private readonly List<Transform> _dizzyStars = new List<Transform>(5);
        private Material _dizzyStarMat;
        private float _dizzyClock;

        // Defensive Guard Shield shimmer (visible during Block)
        private GameObject _guardIndicator;
        private Material _guardMat;

        private readonly List<Mesh> _ownedMeshes = new List<Mesh>(10);
        private readonly List<Material> _ownedMats = new List<Material>(24);

        public void Initialize(Vector3 startPos, float startYaw)
        {
            transform.position = new Vector3(startPos.x, 0f, startPos.z);
            transform.rotation = Quaternion.Euler(0f, startYaw, 0f);

            SpawnBossModel();
            BuildTelegraphSystem();
            BuildDizzyStars();
            BuildGuardIndicator();

            HideAllTelegraphs();
            if (_dizzyRoot != null) _dizzyRoot.SetActive(false);
            if (_guardIndicator != null) _guardIndicator.SetActive(false);
        }

        public void ResetVisuals(Vector3 startPos, float startYaw)
        {
            transform.position = new Vector3(startPos.x, 0f, startPos.z);
            transform.rotation = Quaternion.Euler(0f, startYaw, 0f);
            _hitFlashTimer = 0f;
            ApplyFlashAmount(0f);
            HideAllTelegraphs();
            if (_dizzyRoot != null) _dizzyRoot.SetActive(false);
            if (_guardIndicator != null) _guardIndicator.SetActive(false);
            CurrentAnimState = 0;
            if (Animator != null) Animator.SetInteger("AnimState", 0);
        }

        public void ApplyVisualVariant(int variant)
        {
            int v = Mathf.Clamp(variant, 0, 3);
            float scale = v == 0 ? 1.00f : (v == 1 ? 1.04f : (v == 2 ? 1.08f : 1.13f));
            if (_modelRoot != null) _modelRoot.transform.localScale = Vector3.one * scale;

            Color tint;
            Color rimEmit;
            switch (v)
            {
                case 1: // Elite: Cobalt Steel
                    tint = new Color(0.76f, 0.86f, 1.12f, 1f);
                    rimEmit = new Color(0.05f, 0.14f, 0.28f, 1f);
                    break;
                case 2: // Advanced: Crimson Flame
                    tint = new Color(1.16f, 0.78f, 0.68f, 1f);
                    rimEmit = new Color(0.28f, 0.08f, 0.04f, 1f);
                    break;
                case 3: // Final Boss: Imperial Obsidian & Gold
                    tint = new Color(0.95f, 0.84f, 0.62f, 1f);
                    rimEmit = new Color(0.24f, 0.16f, 0.04f, 1f);
                    break;
                default: // Normal: Classic Bronze
                    tint = Color.white;
                    rimEmit = Color.black;
                    break;
            }

            for (int i = 0; i < _flashMats.Count; i++)
            {
                var entry = _flashMats[i];
                if (entry.Mat == null) continue;
                Color tintedBase = entry.BaseColor * tint;
                tintedBase.a = entry.BaseColor.a;
                entry.BaseColor = tintedBase;
                entry.EmissionColor = rimEmit;
                if (entry.HasBaseColor) entry.Mat.SetColor("_BaseColor", tintedBase);
                if (entry.HasEmissionColor) entry.Mat.SetColor("_EmissionColor", rimEmit);
                _flashMats[i] = entry;
            }
        }

        public void TriggerHitFlash(bool heavy = false)
        {
            _hitFlashDuration = heavy ? 0.16f : 0.11f;
            _hitFlashTimer = _hitFlashDuration;
            ApplyFlashAmount(1f);
        }

        public void SyncFromSim(HongQuanCombatSim sim, float dt)
        {
            if (sim == null) return;

            // 1. Position & smooth facing
            Vector3 targetPos = new Vector3(sim.BossX, 0f, sim.BossZ);
            transform.position = targetPos;

            Vector3 facing = new Vector3(sim.BossFacingX, 0f, sim.BossFacingZ);
            if (facing.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(facing.normalized, Vector3.up);
                float turnSpeed = (sim.BossState == BossAiState.Attack || sim.BossState == BossAiState.Warning) ? 18f : 11f;
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-turnSpeed * Mathf.Max(0.001f, dt)));
            }

            // 2. Drive Animator integer AnimState (0..16)
            int animIdx = sim.GetBossAnimStateIndex();
            CurrentAnimState = animIdx;
            if (Animator != null)
            {
                Animator.SetInteger("AnimState", animIdx);
            }

            // 3. Dynamic Ground Warning Telegraphs (strictly Warning state only!)
            UpdateTelegraphs(sim, dt);

            // 4. Orbiting Cartoon Golden Dizzy Stars during Stun & Defeated
            bool showDizzy = (sim.BossState == BossAiState.Stun || sim.BossState == BossAiState.Defeated);
            if (_dizzyRoot != null)
            {
                if (_dizzyRoot.activeSelf != showDizzy) _dizzyRoot.SetActive(showDizzy);
                if (showDizzy)
                {
                    _dizzyClock += dt;
                    float yOff = sim.BossState == BossAiState.Defeated ? (_visualHeight * 0.48f) : (_visualHeight + 0.34f);
                    _dizzyRoot.transform.localPosition = new Vector3(0f, yOff, 0f);
                    _dizzyRoot.transform.localRotation = Quaternion.Euler(10f, _dizzyClock * 215f, Mathf.Sin(_dizzyClock * 3.5f) * 8f);
                    for (int i = 0; i < _dizzyStars.Count; i++)
                    {
                        float phase = _dizzyClock * 5.2f + i * 1.25f;
                        Vector3 lp = _dizzyStars[i].localPosition;
                        lp.y = Mathf.Sin(phase) * 0.10f;
                        _dizzyStars[i].localPosition = lp;
                        _dizzyStars[i].Rotate(0f, 260f * dt, 0f, Space.Self);
                    }
                }
            }

            // 5. Defensive Guard Shimmer during Block
            bool showGuard = (sim.BossState == BossAiState.Block);
            if (_guardIndicator != null)
            {
                if (_guardIndicator.activeSelf != showGuard) _guardIndicator.SetActive(showGuard);
                if (showGuard && _guardMat != null)
                {
                    float pulse = 0.38f + 0.18f * Mathf.Sin(Time.time * 10f);
                    Color c = new Color(1.0f, 0.72f, 0.20f, pulse);
                    _guardMat.SetColor("_BaseColor", c);
                    _guardMat.color = c;
                }
            }

            // 6. Emissive White-Gold Hit-Flash Decay
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - dt);
                float t = _hitFlashDuration > 0.001f ? (_hitFlashTimer / _hitFlashDuration) : 0f;
                ApplyFlashAmount(t);
            }
        }

        private void SpawnBossModel()
        {
            var prefab = Resources.Load<GameObject>("Art/Minotaur");
            if (prefab != null)
            {
                _modelRoot = Instantiate(prefab, transform, false);
                _modelRoot.name = "MinotaurModel";
                _modelRoot.transform.localPosition = Vector3.zero;
                _modelRoot.transform.localRotation = Quaternion.identity;
                Animator = _modelRoot.GetComponentInChildren<Animator>();
                if (Animator != null) Animator.applyRootMotion = false;
            }
            else
            {
                Debug.LogWarning("[HongQuan] Resources/Art/Minotaur not found; using stylized low-poly Minotaur fallback.");
                _modelRoot = BuildFallbackMinotaur(transform);
            }

            // Measure model height & clone materials for independent hit-flash
            float maxY = 0f;
            var renderers = _modelRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                maxY = Mathf.Max(maxY, r.bounds.max.y - transform.position.y);

                var shared = r.sharedMaterials;
                var instanced = new Material[shared.Length];
                for (int m = 0; m < shared.Length; m++)
                {
                    if (shared[m] == null) continue;
                    var clone = new Material(shared[m]);
                    clone.EnableKeyword("_EMISSION");
                    instanced[m] = clone;
                    _ownedMats.Add(clone);

                    bool hasBase = clone.HasProperty("_BaseColor");
                    bool hasEm = clone.HasProperty("_EmissionColor");
                    _flashMats.Add(new FlashMatEntry
                    {
                        Mat = clone,
                        BaseColor = hasBase ? clone.GetColor("_BaseColor") : Color.white,
                        EmissionColor = hasEm ? clone.GetColor("_EmissionColor") : Color.black,
                        HasBaseColor = hasBase,
                        HasEmissionColor = hasEm,
                    });
                }
                r.sharedMaterials = instanced;
            }

            _visualHeight = Mathf.Clamp(maxY > 1.5f ? maxY : 2.75f, 2.15f, 3.60f);
        }

        private void ApplyFlashAmount(float t)
        {
            Color flashEmit = new Color(1.35f, 1.12f, 0.65f, 1f) * t;
            Color flashWhite = new Color(1.0f, 0.96f, 0.84f, 1f);
            for (int i = 0; i < _flashMats.Count; i++)
            {
                var entry = _flashMats[i];
                if (entry.Mat == null) continue;
                if (entry.HasEmissionColor)
                    entry.Mat.SetColor("_EmissionColor", entry.EmissionColor + flashEmit);
                if (entry.HasBaseColor)
                    entry.Mat.SetColor("_BaseColor", Color.Lerp(entry.BaseColor, flashWhite, t * 0.65f));
            }
        }

        private void BuildTelegraphSystem()
        {
            _telegraphRoot = new GameObject("BossTelegraphs");
            _telegraphRoot.transform.position = Vector3.zero;

            // 1. Expanding Circle Ring + Inner Fill (HeavySlam / Stomp)
            _ringGroup = new GameObject("TelegraphCircle");
            _ringGroup.transform.SetParent(_telegraphRoot.transform, false);
            Mesh ringBorderMesh = CreateFlatRingMesh("TelegraphRingBorder", 0.86f, 1.0f, 36);
            Mesh ringFillMesh = CreateFlatDiscMesh("TelegraphRingFill", 1.0f, 36);
            _ringOuterMat = MakeTelegraphMat(new Color(1.0f, 0.25f, 0.12f, 0.85f));
            _ringFillMat = MakeTelegraphMat(new Color(1.0f, 0.52f, 0.14f, 0.34f));
            _ringOuterTr = CreateTelegraphPart(_ringGroup.transform, "OuterRing", ringBorderMesh, _ringOuterMat, 0.06f);
            _ringFillTr = CreateTelegraphPart(_ringGroup.transform, "InnerFill", ringFillMesh, _ringFillMat, 0.055f);

            // 2. Directional Charge Lane Rectangle (Charge)
            _laneGroup = new GameObject("TelegraphChargeLane");
            _laneGroup.transform.SetParent(_telegraphRoot.transform, false);
            Mesh laneBorderMesh = CreateChargeLaneBorderMesh("TelegraphLaneBorder");
            Mesh laneFillMesh = CreateForwardQuadMesh("TelegraphLaneFill");
            _laneOuterMat = MakeTelegraphMat(new Color(1.0f, 0.28f, 0.10f, 0.85f));
            _laneFillMat = MakeTelegraphMat(new Color(1.0f, 0.60f, 0.15f, 0.36f));
            _laneOuterTr = CreateTelegraphPart(_laneGroup.transform, "LaneBorder", laneBorderMesh, _laneOuterMat, 0.06f);
            _laneFillTr = CreateTelegraphPart(_laneGroup.transform, "LaneFill", laneFillMesh, _laneFillMat, 0.055f);

            // 3. Forward Fan Sector (Swipe / Combo)
            _fanGroup = new GameObject("TelegraphFan");
            _fanGroup.transform.SetParent(_telegraphRoot.transform, false);
            Mesh fanBorderMesh = CreateFanArcMesh("TelegraphFanBorder", 160f, 0.84f, 1.0f, 24);
            Mesh fanFillMesh = CreateFanArcMesh("TelegraphFanFill", 160f, 0.04f, 1.0f, 24);
            _fanOuterMat = MakeTelegraphMat(new Color(1.0f, 0.28f, 0.14f, 0.85f));
            _fanFillMat = MakeTelegraphMat(new Color(1.0f, 0.56f, 0.16f, 0.35f));
            _fanOuterTr = CreateTelegraphPart(_fanGroup.transform, "FanBorder", fanBorderMesh, _fanOuterMat, 0.06f);
            _fanFillTr = CreateTelegraphPart(_fanGroup.transform, "FanFill", fanFillMesh, _fanFillMat, 0.055f);
        }

        private void UpdateTelegraphs(HongQuanCombatSim sim, float dt)
        {
            if (sim.BossState != BossAiState.Warning || sim.BossAttack == BossAttackKind.None)
            {
                HideAllTelegraphs();
                return;
            }

            float prog = Mathf.Clamp01(sim.BossWarningProgress);
            float pulse = 0.82f + 0.18f * Mathf.Sin(Time.time * 16f);
            Color outerCol = Color.Lerp(new Color(1.0f, 0.58f, 0.14f, 0.82f), new Color(1.0f, 0.14f, 0.10f, 0.96f), prog);
            outerCol.a *= pulse;
            Color fillCol = Color.Lerp(new Color(1.0f, 0.66f, 0.18f, 0.22f), new Color(1.0f, 0.22f, 0.12f, 0.52f), prog);

            Vector3 dir = new Vector3(sim.BossTelegraphDirX, 0f, sim.BossTelegraphDirZ);
            Quaternion dirRot = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : transform.rotation;

            switch (sim.BossAttack)
            {
                case BossAttackKind.HeavySlam:
                case BossAttackKind.Stomp:
                    {
                        _ringGroup.SetActive(true);
                        _laneGroup.SetActive(false);
                        _fanGroup.SetActive(false);

                        float radius = sim.BossAttack == BossAttackKind.Stomp ? 4.8f : 3.4f;
                        Vector3 center = sim.BossAttack == BossAttackKind.Stomp
                            ? new Vector3(sim.BossX, 0f, sim.BossZ)
                            : new Vector3(sim.BossTelegraphTargetX, 0f, sim.BossTelegraphTargetZ);
                        _ringGroup.transform.position = center;
                        _ringOuterTr.localScale = new Vector3(radius, 1f, radius);
                        float fillR = Mathf.Lerp(radius * 0.16f, radius, prog);
                        _ringFillTr.localScale = new Vector3(fillR, 1f, fillR);

                        ApplyTelegraphColor(_ringOuterMat, outerCol);
                        ApplyTelegraphColor(_ringFillMat, fillCol);
                    }
                    break;

                case BossAttackKind.Charge:
                    {
                        _ringGroup.SetActive(false);
                        _laneGroup.SetActive(true);
                        _fanGroup.SetActive(false);

                        const float laneWidth = 3.3f;
                        const float laneLength = 8.6f;
                        _laneGroup.transform.SetPositionAndRotation(new Vector3(sim.BossX, 0f, sim.BossZ), dirRot);
                        _laneOuterTr.localScale = new Vector3(laneWidth, 1f, laneLength);
                        _laneFillTr.localScale = new Vector3(laneWidth * 0.92f, 1f, Mathf.Lerp(0.8f, laneLength, prog));

                        ApplyTelegraphColor(_laneOuterMat, outerCol);
                        ApplyTelegraphColor(_laneFillMat, fillCol);
                    }
                    break;

                case BossAttackKind.Swipe:
                case BossAttackKind.Combo:
                    {
                        _ringGroup.SetActive(false);
                        _laneGroup.SetActive(false);
                        _fanGroup.SetActive(true);

                        float range = sim.BossAttack == BossAttackKind.Combo ? 3.85f : 3.60f;
                        _fanGroup.transform.SetPositionAndRotation(new Vector3(sim.BossX, 0f, sim.BossZ), dirRot);
                        _fanOuterTr.localScale = new Vector3(range, 1f, range);
                        float fillScale = Mathf.Lerp(range * 0.18f, range, prog);
                        _fanFillTr.localScale = new Vector3(fillScale, 1f, fillScale);

                        ApplyTelegraphColor(_fanOuterMat, outerCol);
                        ApplyTelegraphColor(_fanFillMat, fillCol);
                    }
                    break;
            }
        }

        private void HideAllTelegraphs()
        {
            if (_ringGroup != null && _ringGroup.activeSelf) _ringGroup.SetActive(false);
            if (_laneGroup != null && _laneGroup.activeSelf) _laneGroup.SetActive(false);
            if (_fanGroup != null && _fanGroup.activeSelf) _fanGroup.SetActive(false);
        }

        private void BuildDizzyStars()
        {
            _dizzyRoot = new GameObject("DizzyStarsHalo");
            _dizzyRoot.transform.SetParent(transform, false);
            _dizzyRoot.transform.localPosition = new Vector3(0f, _visualHeight + 0.34f, 0f);

            Mesh starMesh = ProceduralMeshUtil.CreateStarMesh("BossDizzyStar", 0.21f, 0.09f, 0.06f);
            _ownedMeshes.Add(starMesh);
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            _dizzyStarMat = new Material(unlit);
            Color gold = new Color(1.45f, 1.18f, 0.22f, 1f);
            if (_dizzyStarMat.HasProperty("_BaseColor")) _dizzyStarMat.SetColor("_BaseColor", gold);
            _dizzyStarMat.color = gold;
            _ownedMats.Add(_dizzyStarMat);

            const int count = 5;
            const float orbitR = 0.72f;
            for (int i = 0; i < count; i++)
            {
                float ang = i * Mathf.PI * 2f / count;
                var starGo = new GameObject("Star_" + i);
                starGo.transform.SetParent(_dizzyRoot.transform, false);
                starGo.transform.localPosition = new Vector3(Mathf.Cos(ang) * orbitR, 0f, Mathf.Sin(ang) * orbitR);
                starGo.transform.localRotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
                starGo.AddComponent<MeshFilter>().sharedMesh = starMesh;
                var mr = starGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _dizzyStarMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _dizzyStars.Add(starGo.transform);
            }
        }

        private void BuildGuardIndicator()
        {
            _guardIndicator = new GameObject("BossGuardArc");
            _guardIndicator.transform.SetParent(transform, false);
            _guardIndicator.transform.localPosition = new Vector3(0f, 1.35f, 1.05f);
            _guardIndicator.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            Mesh shieldMesh = CreateFlatDiscMesh("BossGuardShield", 1.15f, 20);
            _guardMat = MakeTelegraphMat(new Color(1.0f, 0.74f, 0.20f, 0.44f));
            _guardIndicator.AddComponent<MeshFilter>().sharedMesh = shieldMesh;
            var mr = _guardIndicator.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _guardMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private Transform CreateTelegraphPart(Transform parent, string name, Mesh mesh, Material mat, float y)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        private Material MakeTelegraphMat(Color color)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            var m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            m.color = color;
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f); // Alpha blend
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3050;
            _ownedMats.Add(m);
            return m;
        }

        private static void ApplyTelegraphColor(Material mat, Color col)
        {
            if (mat == null) return;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            mat.color = col;
        }

        private Mesh CreateFlatDiscMesh(string name, float radius, int segs)
        {
            var verts = new Vector3[segs + 1];
            var tris = new int[segs * 3];
            verts[0] = Vector3.zero;
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                verts[i + 1] = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                int next = (i + 1) % segs;
                tris[i * 3] = 0;
                tris[i * 3 + 1] = next + 1;
                tris[i * 3 + 2] = i + 1;
            }
            var mesh = new Mesh { name = name, vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            _ownedMeshes.Add(mesh);
            return mesh;
        }

        private Mesh CreateFlatRingMesh(string name, float rIn, float rOut, int segs)
        {
            var verts = new Vector3[segs * 2];
            var tris = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * rIn, 0f, s * rIn);
                verts[i * 2 + 1] = new Vector3(c * rOut, 0f, s * rOut);
                int ni = (i + 1) % segs;
                int t = i * 6;
                tris[t] = i * 2; tris[t + 1] = ni * 2 + 1; tris[t + 2] = i * 2 + 1;
                tris[t + 3] = i * 2; tris[t + 4] = ni * 2; tris[t + 5] = ni * 2 + 1;
            }
            var mesh = new Mesh { name = name, vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            _ownedMeshes.Add(mesh);
            return mesh;
        }

        private Mesh CreateForwardQuadMesh(string name)
        {
            var verts = new[]
            {
                new Vector3(-0.5f, 0f, 0f),
                new Vector3( 0.5f, 0f, 0f),
                new Vector3( 0.5f, 0f, 1f),
                new Vector3(-0.5f, 0f, 1f),
            };
            var tris = new[] { 0, 2, 1, 0, 3, 2 };
            var mesh = new Mesh { name = name, vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            _ownedMeshes.Add(mesh);
            return mesh;
        }

        private Mesh CreateChargeLaneBorderMesh(string name)
        {
            // Hollow rectangular border from x=[-0.5..0.5], z=[0..1]
            const float bw = 0.08f;
            const float bd = 0.035f;
            var verts = new[]
            {
                // Outer 0..3
                new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f),
                new Vector3( 0.5f, 0f, 1f), new Vector3(-0.5f, 0f, 1f),
                // Inner 4..7
                new Vector3(-0.5f + bw, 0f, bd), new Vector3(0.5f - bw, 0f, bd),
                new Vector3( 0.5f - bw, 0f, 1f - bd), new Vector3(-0.5f + bw, 0f, 1f - bd),
            };
            var tris = new[]
            {
                0, 4, 5, 0, 5, 1,
                1, 5, 6, 1, 6, 2,
                2, 6, 7, 2, 7, 3,
                3, 7, 4, 3, 4, 0,
            };
            var mesh = new Mesh { name = name, vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            _ownedMeshes.Add(mesh);
            return mesh;
        }

        private Mesh CreateFanArcMesh(string name, float totalAngleDeg, float rIn, float rOut, int segs)
        {
            var verts = new Vector3[(segs + 1) * 2];
            var tris = new int[segs * 6];
            float halfRad = totalAngleDeg * 0.5f * Mathf.Deg2Rad;
            for (int i = 0; i <= segs; i++)
            {
                float u = (float)i / segs;
                float a = Mathf.Lerp(-halfRad, halfRad, u);
                float sx = Mathf.Sin(a), cz = Mathf.Cos(a);
                verts[i * 2] = new Vector3(sx * rIn, 0f, cz * rIn);
                verts[i * 2 + 1] = new Vector3(sx * rOut, 0f, cz * rOut);
                if (i < segs)
                {
                    int t = i * 6;
                    tris[t] = i * 2; tris[t + 1] = i * 2 + 1; tris[t + 2] = (i + 1) * 2 + 1;
                    tris[t + 3] = i * 2; tris[t + 4] = (i + 1) * 2 + 1; tris[t + 5] = (i + 1) * 2;
                }
            }
            var mesh = new Mesh { name = name, vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            _ownedMeshes.Add(mesh);
            return mesh;
        }

        private GameObject BuildFallbackMinotaur(Transform parent)
        {
            var root = new GameObject("MinotaurFallback");
            root.transform.SetParent(parent, false);
            var hideMat = ProceduralMeshUtil.GetMaterial("MinotaurHide_FB", new Color(0.36f, 0.21f, 0.16f), 0.25f);
            var armorMat = ProceduralMeshUtil.GetMaterial("MinotaurArmor_FB", new Color(0.68f, 0.44f, 0.16f), 0.55f, 0.5f);
            var hornMat = ProceduralMeshUtil.GetMaterial("MinotaurHorn_FB", new Color(0.92f, 0.86f, 0.72f), 0.35f);

            ProceduralMeshUtil.CreatePart(root.transform, "Torso", ProceduralMeshUtil.CreateBoxMesh("M_Torso", new Vector3(1.45f, 1.35f, 0.95f), 1.18f, 1.12f), hideMat, new Vector3(0f, 1.55f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(root.transform, "Belt", ProceduralMeshUtil.CreateBoxMesh("M_Belt", new Vector3(1.38f, 0.36f, 0.96f)), armorMat, new Vector3(0f, 0.95f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(root.transform, "Head", ProceduralMeshUtil.CreateBoxMesh("M_Head", new Vector3(0.76f, 0.68f, 0.88f)), hideMat, new Vector3(0f, 2.42f, 0.22f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(root.transform, "HornL", ProceduralMeshUtil.CreateCylinderMesh("M_HornL", 0.12f, 0.03f, 0.72f, 8), hornMat, new Vector3(-0.56f, 2.74f, 0.20f), new Vector3(15f, 0f, 48f));
            ProceduralMeshUtil.CreatePart(root.transform, "HornR", ProceduralMeshUtil.CreateCylinderMesh("M_HornR", 0.12f, 0.03f, 0.72f, 8), hornMat, new Vector3( 0.56f, 2.74f, 0.20f), new Vector3(15f, 0f, -48f));
            ProceduralMeshUtil.CreatePart(root.transform, "ArmL", ProceduralMeshUtil.CreateBoxMesh("M_ArmL", new Vector3(0.46f, 1.18f, 0.46f)), hideMat, new Vector3(-0.98f, 1.50f, 0.08f), new Vector3(0f, 0f, 12f));
            ProceduralMeshUtil.CreatePart(root.transform, "ArmR", ProceduralMeshUtil.CreateBoxMesh("M_ArmR", new Vector3(0.46f, 1.18f, 0.46f)), hideMat, new Vector3( 0.98f, 1.50f, 0.08f), new Vector3(0f, 0f, -12f));
            ProceduralMeshUtil.CreatePart(root.transform, "LegL", ProceduralMeshUtil.CreateBoxMesh("M_LegL", new Vector3(0.46f, 0.92f, 0.50f)), hideMat, new Vector3(-0.42f, 0.46f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(root.transform, "LegR", ProceduralMeshUtil.CreateBoxMesh("M_LegR", new Vector3(0.46f, 0.92f, 0.50f)), hideMat, new Vector3( 0.42f, 0.46f, 0f), Vector3.zero);
            return root;
        }

        private void OnDestroy()
        {
            if (_telegraphRoot != null) Destroy(_telegraphRoot);
            for (int i = 0; i < _ownedMeshes.Count; i++)
                if (_ownedMeshes[i] != null) Destroy(_ownedMeshes[i]);
            for (int i = 0; i < _ownedMats.Count; i++)
                if (_ownedMats[i] != null) Destroy(_ownedMats[i]);
        }
    }
}
