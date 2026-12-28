// Toto 快跑 V2.4 - SuspectNPCController: rigged/fallback fictional drill Suspect & Innocent Civilian NPC with 6-state AI, MaskHat, hit-flash, surrender stars & Prop_Handcuffs.
using System;
using System.Collections.Generic;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class SuspectNPCController : MonoBehaviour
    {
        private struct FlashMatEntry
        {
            public Material Mat;
            public Color BaseColor;
            public Color EmissionColor;
            public bool HasBaseColor;
            public bool HasEmissionColor;
        }

        public const float AlertTriggerDistance = 16.0f;
        public const float CivilianWaveDistance = 4.6f;
        public const float CivilianResumeDistance = 6.2f;
        public const float StaggerDuration = 0.55f;
        public const float CornerSurrenderDuration = 1.5f;

        public NpcProfile Profile { get; private set; }
        public SuspectAiState State { get; private set; }
        public float Resolve { get; private set; }
        public float MaxResolve { get; private set; }
        public float ResolveRatio { get { return MaxResolve > 0.01f ? Mathf.Clamp01(Resolve / MaxResolve) : 0f; } }
        public float StaggerTimer { get; private set; }
        public int CurrentAnimState { get; private set; }
        public Animator Animator { get; private set; }
        public GameObject MaskHatObject { get; private set; }
        public GameObject HandcuffsInstance { get; private set; }

        public bool IsTargetSuspect { get { return Profile != null && Profile.IsTargetSuspect; } }
        public bool IsArmed { get { return Profile != null && Profile.IsArmed; } }
        public bool IsArrested { get { return State == SuspectAiState.Arrested; } }
        public bool IsSurrendering { get { return State == SuspectAiState.Surrender; } }

        public Vector3 WorldPos { get { return transform.position; } }
        public Vector3 ChestPos { get { return transform.position + Vector3.up * (_visualHeight * 0.58f); } }
        public Vector3 HeadPos { get { return transform.position + Vector3.up * (_visualHeight * 0.92f); } }

        private Action<SuspectNPCController, Vector3, Vector3> _onFireBolt;
        private Action<SuspectNPCController> _onAlerted;
        private Action<SuspectNPCController> _onSurrendered;

        private GameObject _modelRoot;
        private Transform _headBone;
        private Transform _rightHandBone;
        private Transform _leftHandBone;
        private Transform _fallbackArmL;
        private Transform _fallbackArmR;
        private Transform _fallbackLegL;
        private Transform _fallbackLegR;
        private Transform _fallbackBody;
        private float _visualHeight = 1.78f;

        private readonly List<FlashMatEntry> _flashMats = new List<FlashMatEntry>(12);
        private readonly List<Mesh> _ownedMeshes = new List<Mesh>(10);
        private readonly List<Material> _ownedMats = new List<Material>(20);

        // Overhead cartoon status props
        private GameObject _alertMarker;
        private GameObject _dizzyStarsRoot;
        private readonly List<Transform> _dizzyStars = new List<Transform>(4);
        private GameObject _surrenderBeaconRing;
        private GameObject _arrestedHalo;
        private Material _beaconMat;

        // AI timers & navigation
        private int _routeIndex;
        private int _routeDir = 1;
        private float _alertTimer;
        private float _fireCooldown = 1.6f;
        private float _cornerTimer;
        private float _hitFlashTimer;
        private float _animClock;
        private float _currentMoveSpeed;

        public void Initialize(
            NpcProfile profile,
            Action<SuspectNPCController, Vector3, Vector3> onFireBolt = null,
            Action<SuspectNPCController> onAlerted = null,
            Action<SuspectNPCController> onSurrendered = null)
        {
            Profile = profile ?? new NpcProfile();
            _onFireBolt = onFireBolt;
            _onAlerted = onAlerted;
            _onSurrendered = onSurrendered;

            MaxResolve = Mathf.Max(20f, Profile.MaxResolve);
            Resolve = MaxResolve;
            StaggerTimer = 0f;
            _alertTimer = 0f;
            _cornerTimer = 0f;
            _fireCooldown = 1.4f;
            _routeIndex = 0;
            _routeDir = 1;

            transform.position = new Vector3(Profile.SpawnX, 0f, Profile.SpawnZ);
            transform.rotation = Quaternion.identity;

            State = (Profile.RoutePoints != null && Profile.RoutePoints.Count > 0)
                ? SuspectAiState.Patrol
                : SuspectAiState.Idle;

            SpawnVisualModel();
            ConfigureAppearance();
            BuildOverheadIndicators();
            SyncIndicators(0f);
            UpdateAnimatorState(0f);
        }

        public void TickNpc(float dt, Vector3 playerPos, bool suspectIdentified, bool missionActive)
        {
            if (Profile == null || dt <= 0f) return;
            if (dt > 0.05f) dt = 0.05f;
            _animClock += dt;

            // Hit flash decay
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - dt);
                ApplyHitFlash(_hitFlashTimer / 0.16f);
            }

            if (StaggerTimer > 0f)
                StaggerTimer = Mathf.Max(0f, StaggerTimer - dt);

            _currentMoveSpeed = 0f;

            if (!IsTargetSuspect)
            {
                TickInnocentCivilian(dt, playerPos);
            }
            else
            {
                TickSuspectAi(dt, playerPos, suspectIdentified, missionActive);
            }

            SyncIndicators(dt);
            UpdateAnimatorState(dt);
        }

        /// <summary>Applies stylized cartoon stun-blaster resolve damage & stagger. Never harms innocent civilians.</summary>
        public bool ApplyBlasterHit(float resolveDamage, Vector3 hitDir)
        {
            if (!IsTargetSuspect) return false;
            if (State == SuspectAiState.Arrested || State == SuspectAiState.Surrender) return false;

            Resolve = Mathf.Max(0f, Resolve - Mathf.Max(1f, resolveDamage));
            StaggerTimer = StaggerDuration;
            _hitFlashTimer = 0.16f;
            ApplyHitFlash(1f);

            // Light knockback nudge keeping strictly walkable
            Vector3 flatDir = new Vector3(hitDir.x, 0f, hitDir.z);
            if (flatDir.sqrMagnitude > 0.001f)
            {
                Vector3 nudged = transform.position + flatDir.normalized * 0.42f;
                if (PatrolRouteData.IsPointWalkable(nudged.x, nudged.z, 0.7f))
                    transform.position = nudged;
            }

            if (Resolve <= 0.01f)
            {
                EnterSurrender();
            }
            else if (State == SuspectAiState.Idle || State == SuspectAiState.Patrol || State == SuspectAiState.Alert)
            {
                State = SuspectAiState.Escape;
                PickEscapeDirection(transform.position - hitDir * 10f);
            }
            return true;
        }

        /// <summary>Finalizes arrest, equips Prop_Handcuffs, and locks into SuspectAiState.Arrested.</summary>
        public void ApplyArrested()
        {
            State = SuspectAiState.Arrested;
            StaggerTimer = 0f;
            _cornerTimer = 0f;
            _currentMoveSpeed = 0f;
            EquipHandcuffs();
            SyncIndicators(0f);
            UpdateAnimatorState(0f);
        }

        /// <summary>Deterministic state override for PlayMode automated tests & visual ArtReview captures.</summary>
        public void ForceStateForTest(SuspectAiState nextState, float resolveOverride = -1f)
        {
            if (resolveOverride >= 0f) Resolve = Mathf.Clamp(resolveOverride, 0f, MaxResolve);
            if (nextState == SuspectAiState.Arrested)
            {
                ApplyArrested();
                return;
            }
            State = nextState;
            if (nextState == SuspectAiState.Surrender)
                Resolve = 0f;
            SyncIndicators(0f);
            UpdateAnimatorState(0f);
        }

        private void TickInnocentCivilian(float dt, Vector3 playerPos)
        {
            float distToPlayer = FlatDistance(transform.position, playerPos);
            if (State == SuspectAiState.Idle)
            {
                FaceTowards(playerPos, dt, 8f);
                if (distToPlayer > CivilianResumeDistance && Profile.RoutePoints != null && Profile.RoutePoints.Count > 0)
                    State = SuspectAiState.Patrol;
                return;
            }

            if (distToPlayer <= CivilianWaveDistance)
            {
                State = SuspectAiState.Idle;
                FaceTowards(playerPos, dt, 10f);
                return;
            }

            MoveAlongRoute(dt, Profile.PatrolSpeed, false, playerPos);
        }

        private void TickSuspectAi(float dt, Vector3 playerPos, bool suspectIdentified, bool missionActive)
        {
            float distToPlayer = FlatDistance(transform.position, playerPos);

            switch (State)
            {
                case SuspectAiState.Idle:
                case SuspectAiState.Patrol:
                    if (State == SuspectAiState.Patrol)
                        MoveAlongRoute(dt, Profile.PatrolSpeed, false, playerPos);

                    if (missionActive && suspectIdentified && distToPlayer <= AlertTriggerDistance)
                    {
                        State = SuspectAiState.Alert;
                        _alertTimer = 0.65f;
                        if (_onAlerted != null) _onAlerted(this);
                    }
                    break;

                case SuspectAiState.Alert:
                    FaceTowards(playerPos, dt, 14f);
                    _alertTimer -= dt;
                    if (_alertTimer <= 0f)
                    {
                        State = SuspectAiState.Escape;
                        PickEscapeDirection(playerPos);
                    }
                    break;

                case SuspectAiState.Escape:
                    {
                        float spdMult = StaggerTimer > 0f ? 0.35f : 1.0f;
                        MoveAlongRoute(dt, Profile.EscapeSpeed * spdMult, true, playerPos);

                        // Close-range cornering pressure wears down fleeing suspect
                        float cornerDist = Profile.IsArmed ? 2.4f : 2.9f;
                        if (distToPlayer <= cornerDist)
                        {
                            _cornerTimer += dt;
                            Resolve = Mathf.Max(0f, Resolve - dt * 28f);
                            if (_cornerTimer >= CornerSurrenderDuration || Resolve <= 0.01f)
                            {
                                EnterSurrender();
                                return;
                            }
                        }
                        else
                        {
                            _cornerTimer = Mathf.Max(0f, _cornerTimer - dt * 0.6f);
                        }

                        // High-alert armed fictional drill suspect returns slow, dodgeable cartoon bolts!
                        if (missionActive && Profile.IsArmed && StaggerTimer <= 0f && distToPlayer >= 4.2f && distToPlayer <= 28f)
                        {
                            _fireCooldown -= dt;
                            if (_fireCooldown <= 0f)
                            {
                                _fireCooldown = 2.15f;
                                Vector3 muzzle = ChestPos + transform.forward * 0.52f;
                                Vector3 targetAim = new Vector3(playerPos.x, 1.08f, playerPos.z);
                                Vector3 boltDir = (targetAim - muzzle).normalized;
                                if (_onFireBolt != null) _onFireBolt(this, muzzle, boltDir);
                            }
                        }
                    }
                    break;

                case SuspectAiState.Surrender:
                    FaceTowards(playerPos, dt, 10f);
                    break;

                case SuspectAiState.Arrested:
                    // Remains peacefully detained in handcuffs
                    break;
            }
        }

        private void EnterSurrender()
        {
            if (State == SuspectAiState.Surrender || State == SuspectAiState.Arrested) return;
            Resolve = 0f;
            State = SuspectAiState.Surrender;
            StaggerTimer = 0f;
            _currentMoveSpeed = 0f;
            if (_onSurrendered != null) _onSurrendered(this);
        }

        private void PickEscapeDirection(Vector3 playerPos)
        {
            if (Profile.RoutePoints == null || Profile.RoutePoints.Count < 2) return;
            int count = Profile.RoutePoints.Count;

            // Find closest route node first, then pick forward/backward branch heading farthest from player
            int nearest = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                float d = PatrolRouteData.Distance2D(transform.position.x, transform.position.z, Profile.RoutePoints[i].X, Profile.RoutePoints[i].Z);
                if (d < bestD) { bestD = d; nearest = i; }
            }

            int fwdIdx = (nearest + 1) % count;
            int bwdIdx = (nearest - 1 + count) % count;
            float fwdDistFromPlayer = PatrolRouteData.Distance2D(playerPos.x, playerPos.z, Profile.RoutePoints[fwdIdx].X, Profile.RoutePoints[fwdIdx].Z);
            float bwdDistFromPlayer = PatrolRouteData.Distance2D(playerPos.x, playerPos.z, Profile.RoutePoints[bwdIdx].X, Profile.RoutePoints[bwdIdx].Z);

            if (fwdDistFromPlayer >= bwdDistFromPlayer)
            {
                _routeDir = 1;
                _routeIndex = fwdIdx;
            }
            else
            {
                _routeDir = -1;
                _routeIndex = bwdIdx;
            }
        }

        private void MoveAlongRoute(float dt, float speed, bool evadePlayer, Vector3 playerPos)
        {
            if (Profile.RoutePoints == null || Profile.RoutePoints.Count == 0 || speed <= 0.01f) return;
            int count = Profile.RoutePoints.Count;
            if (_routeIndex < 0 || _routeIndex >= count) _routeIndex = 0;

            PatrolPoint2D targetPt = Profile.RoutePoints[_routeIndex];
            Vector3 target = new Vector3(targetPt.X, 0f, targetPt.Z);
            Vector3 delta = target - transform.position;
            delta.y = 0f;
            float dist = delta.magnitude;

            if (dist < 2.0f)
            {
                if (evadePlayer && count >= 3)
                {
                    int fwd = (_routeIndex + 1) % count;
                    int bwd = (_routeIndex - 1 + count) % count;
                    float df = PatrolRouteData.Distance2D(playerPos.x, playerPos.z, Profile.RoutePoints[fwd].X, Profile.RoutePoints[fwd].Z);
                    float db = PatrolRouteData.Distance2D(playerPos.x, playerPos.z, Profile.RoutePoints[bwd].X, Profile.RoutePoints[bwd].Z);
                    _routeDir = df >= db ? 1 : -1;
                    _routeIndex = (_routeIndex + _routeDir + count) % count;
                }
                else
                {
                    _routeIndex = (_routeIndex + 1) % count;
                }
                targetPt = Profile.RoutePoints[_routeIndex];
                target = new Vector3(targetPt.X, 0f, targetPt.Z);
                delta = target - transform.position;
                delta.y = 0f;
                dist = delta.magnitude;
            }

            if (dist < 0.05f) return;
            Vector3 dir = delta / dist;
            Vector3 nextPos = transform.position + dir * (speed * dt);

            if (PatrolRouteData.IsPointWalkable(nextPos.x, nextPos.z, 0.75f))
            {
                transform.position = nextPos;
            }
            else
            {
                // Try sliding along X or Z independently so NPC smoothly skirts around quadrant corners
                Vector3 tryX = new Vector3(nextPos.x, 0f, transform.position.z);
                Vector3 tryZ = new Vector3(transform.position.x, 0f, nextPos.z);
                if (PatrolRouteData.IsPointWalkable(tryX.x, tryX.z, 0.75f)) transform.position = tryX;
                else if (PatrolRouteData.IsPointWalkable(tryZ.x, tryZ.z, 0.75f)) transform.position = tryZ;
            }

            _currentMoveSpeed = speed;
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-10f * dt));
        }

        private void FaceTowards(Vector3 targetPos, float dt, float rate)
        {
            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            Quaternion q = Quaternion.LookRotation(dir.normalized, Vector3.up);
            if (dt <= 0f) transform.rotation = q;
            else transform.rotation = Quaternion.Slerp(transform.rotation, q, 1f - Mathf.Exp(-rate * dt));
        }

        private void UpdateAnimatorState(float dt)
        {
            int animIdx;
            if (!IsTargetSuspect)
            {
                animIdx = (State == SuspectAiState.Idle) ? 7 : 1; // CivilianWave (7) when greeting, Patrol (1) when walking
            }
            else if (State == SuspectAiState.Arrested)
            {
                animIdx = 6; // NPC_Arrested
            }
            else if (State == SuspectAiState.Surrender)
            {
                animIdx = 5; // NPC_Surrender
            }
            else if (StaggerTimer > 0f)
            {
                animIdx = 4; // NPC_Stagger
            }
            else
            {
                switch (State)
                {
                    case SuspectAiState.Patrol: animIdx = 1; break;
                    case SuspectAiState.Alert: animIdx = 2; break;
                    case SuspectAiState.Escape: animIdx = 3; break;
                    default: animIdx = 0; break;
                }
            }

            CurrentAnimState = animIdx;
            if (Animator != null && Animator.runtimeAnimatorController != null)
            {
                Animator.SetInteger("AnimState", animIdx);
            }

            // Expressive fallback procedural motion when fallback low-poly rig is active
            if (_fallbackBody != null)
            {
                AnimateFallbackLimbs(animIdx, dt);
            }
        }

        private void AnimateFallbackLimbs(int animIdx, float dt)
        {
            float strideFreq = animIdx == 3 ? 11.5f : (animIdx == 1 ? 6.5f : 2.0f);
            float strideAmp = animIdx == 3 ? 42f : (animIdx == 1 ? 22f : 0f);
            float swing = Mathf.Sin(_animClock * strideFreq) * strideAmp;
            float bob = (animIdx == 3 || animIdx == 1) ? Mathf.Abs(Mathf.Sin(_animClock * strideFreq)) * 0.06f : 0f;

            _fallbackBody.localPosition = new Vector3(0f, bob, 0f);
            if (_fallbackLegL != null) _fallbackLegL.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (_fallbackLegR != null) _fallbackLegR.localRotation = Quaternion.Euler(-swing, 0f, 0f);

            if (animIdx == 5) // Surrender: both hands raised high!
            {
                float wave = Mathf.Sin(_animClock * 5f) * 6f;
                if (_fallbackArmL != null) _fallbackArmL.localRotation = Quaternion.Euler(-162f, 0f, -14f + wave);
                if (_fallbackArmR != null) _fallbackArmR.localRotation = Quaternion.Euler(-162f, 0f, 14f - wave);
            }
            else if (animIdx == 6) // Arrested: wrists bound together in front
            {
                if (_fallbackArmL != null) _fallbackArmL.localRotation = Quaternion.Euler(-48f, 24f, 18f);
                if (_fallbackArmR != null) _fallbackArmR.localRotation = Quaternion.Euler(-48f, -24f, -18f);
            }
            else if (animIdx == 7) // CivilianWave: friendly right hand wave!
            {
                float greet = Mathf.Sin(_animClock * 9f) * 24f;
                if (_fallbackArmL != null) _fallbackArmL.localRotation = Quaternion.Euler(0f, 0f, 6f);
                if (_fallbackArmR != null) _fallbackArmR.localRotation = Quaternion.Euler(-145f, 0f, -18f + greet);
            }
            else if (animIdx == 4) // Stagger recoil
            {
                if (_fallbackArmL != null) _fallbackArmL.localRotation = Quaternion.Euler(-35f, 0f, -35f);
                if (_fallbackArmR != null) _fallbackArmR.localRotation = Quaternion.Euler(-35f, 0f, 35f);
            }
            else
            {
                if (_fallbackArmL != null) _fallbackArmL.localRotation = Quaternion.Euler(-swing * 0.85f, 0f, 4f);
                if (_fallbackArmR != null) _fallbackArmR.localRotation = Quaternion.Euler(Profile.IsArmed && animIdx == 3 ? -78f : (swing * 0.85f), 0f, -4f);
            }
        }

        private void SpawnVisualModel()
        {
            var prefab = Resources.Load<GameObject>("Art/SuspectNPC");
            if (prefab != null)
            {
                _modelRoot = Instantiate(prefab, transform, false);
                _modelRoot.name = "SuspectNPCModel";
                _modelRoot.transform.localPosition = Vector3.zero;
                _modelRoot.transform.localRotation = Quaternion.identity;
                Animator = _modelRoot.GetComponentInChildren<Animator>();
                if (Animator != null) Animator.applyRootMotion = false;
            }
            else
            {
                _modelRoot = BuildFallbackNpc(transform);
            }

            // Locate key sockets & NPC_MaskHat
            foreach (var t in _modelRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "NPC_MaskHat" || t.name.IndexOf("MaskHat", StringComparison.OrdinalIgnoreCase) >= 0)
                    MaskHatObject = t.gameObject;
                if (_headBone == null && t.name.Equals("Head", StringComparison.OrdinalIgnoreCase))
                    _headBone = t;
                if (_rightHandBone == null && t.name.Equals("RightHand", StringComparison.OrdinalIgnoreCase))
                    _rightHandBone = t;
                if (_leftHandBone == null && t.name.Equals("LeftHand", StringComparison.OrdinalIgnoreCase))
                    _leftHandBone = t;
            }

            // Measure height & clone materials for independent tint + hit-flash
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

            _visualHeight = Mathf.Clamp(maxY > 1.1f ? maxY : 1.78f, 1.45f, 2.35f);
        }

        private void ConfigureAppearance()
        {
            Color shirtCol;
            Color pantsCol;
            Color accentCol;

            if (IsTargetSuspect)
            {
                switch (Profile.CostumeVariant)
                {
                    case 1: // Purple-Gold Trickster
                        shirtCol = new Color(0.50f, 0.16f, 0.72f);
                        pantsCol = new Color(0.18f, 0.14f, 0.24f);
                        accentCol = new Color(0.98f, 0.78f, 0.18f);
                        break;
                    case 2: // Cobalt-Amber Dasher
                        shirtCol = new Color(0.14f, 0.36f, 0.78f);
                        pantsCol = new Color(0.14f, 0.17f, 0.22f);
                        accentCol = new Color(1.00f, 0.62f, 0.14f);
                        break;
                    case 3: // Obsidian-Scarlet Boss
                        shirtCol = new Color(0.18f, 0.14f, 0.22f);
                        pantsCol = new Color(0.68f, 0.12f, 0.15f);
                        accentCol = new Color(1.00f, 0.32f, 0.18f);
                        if (_modelRoot != null) _modelRoot.transform.localScale = Vector3.one * 1.10f;
                        break;
                    default: // 0: Crimson-Black Phantom
                        shirtCol = new Color(0.78f, 0.14f, 0.18f);
                        pantsCol = new Color(0.14f, 0.14f, 0.18f);
                        accentCol = new Color(1.00f, 0.80f, 0.22f);
                        break;
                }

                // Show bandit MaskHat for Suspects
                if (MaskHatObject != null)
                {
                    MaskHatObject.SetActive(true);
                }
                else
                {
                    Transform headAnchor = _headBone != null ? _headBone : _modelRoot.transform;
                    MaskHatObject = BuildFallbackMaskHat(headAnchor, headAnchor == _headBone ? Vector3.zero : new Vector3(0f, 1.48f, 0f));
                }

                // Attach stylized cartoon suspect dart-blaster if armed
                if (Profile.IsArmed)
                {
                    Transform handParent = _rightHandBone != null ? _rightHandBone : (_fallbackArmR != null ? _fallbackArmR : _modelRoot.transform);
                    var prop = new GameObject("SuspectBlasterProp");
                    prop.transform.SetParent(handParent, false);
                    prop.transform.localPosition = _rightHandBone != null
                        ? new Vector3(0.01f, 0.02f, 0.06f)
                        : (_fallbackArmR != null ? new Vector3(0f, -0.44f, 0.14f) : new Vector3(0.32f, 1.05f, 0.25f));
                    var bodyMat = MakeOwnedToonMat(new Color(0.20f, 0.20f, 0.24f), 0.45f);
                    var glowMat = MakeOwnedUnlitMat(new Color(1.6f, 0.52f, 0.14f, 1f));
                    Mesh bMesh = ProceduralMeshUtil.CreateBoxMesh("SusBlasterBody", new Vector3(0.08f, 0.10f, 0.32f));
                    Mesh tipMesh = ProceduralMeshUtil.CreateBoxMesh("SusBlasterTip", new Vector3(0.09f, 0.09f, 0.07f));
                    _ownedMeshes.Add(bMesh);
                    _ownedMeshes.Add(tipMesh);
                    ProceduralMeshUtil.CreatePart(prop.transform, "Body", bMesh, bodyMat, Vector3.zero, Vector3.zero);
                    ProceduralMeshUtil.CreatePart(prop.transform, "Tip", tipMesh, glowMat, new Vector3(0f, 0f, 0.17f), Vector3.zero);
                }
            }
            else
            {
                // Innocent Civilians: strictly hide MaskHat & wear friendly pastel campus sweaters!
                if (MaskHatObject != null) MaskHatObject.SetActive(false);
                switch (Profile.CostumeVariant % 4)
                {
                    case 1:
                        shirtCol = new Color(0.42f, 0.72f, 0.94f); // Sky blue pastel
                        pantsCol = new Color(0.26f, 0.34f, 0.48f);
                        accentCol = new Color(0.96f, 0.94f, 0.86f);
                        break;
                    case 2:
                        shirtCol = new Color(0.95f, 0.58f, 0.50f); // Warm coral pastel
                        pantsCol = new Color(0.34f, 0.30f, 0.26f);
                        accentCol = new Color(1.00f, 0.92f, 0.78f);
                        break;
                    case 3:
                        shirtCol = new Color(0.94f, 0.82f, 0.42f); // Warm butter yellow
                        pantsCol = new Color(0.28f, 0.36f, 0.44f);
                        accentCol = new Color(0.98f, 0.96f, 0.92f);
                        break;
                    default:
                        shirtCol = new Color(0.40f, 0.80f, 0.64f); // Mint green campus sweater
                        pantsCol = new Color(0.32f, 0.36f, 0.42f);
                        accentCol = new Color(0.96f, 0.96f, 0.92f);
                        break;
                }
            }

            // Apply outfit tint to cloned shirt/torso/jacket/pants/trousers materials
            for (int i = 0; i < _flashMats.Count; i++)
            {
                var entry = _flashMats[i];
                if (entry.Mat == null || !entry.HasBaseColor) continue;
                string mName = entry.Mat.name;
                bool changed = false;
                Color next = entry.BaseColor;

                if (mName.IndexOf("Shirt", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    mName.IndexOf("Jacket", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    mName.IndexOf("Hoodie", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    mName.IndexOf("Torso", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    mName.IndexOf("Top", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    next = shirtCol;
                    changed = true;
                }
                else if (mName.IndexOf("Pants", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         mName.IndexOf("Shorts", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         mName.IndexOf("Trouser", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         mName.IndexOf("Legs", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    next = pantsCol;
                    changed = true;
                }
                else if (mName.IndexOf("Stripe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         mName.IndexOf("Trim", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         mName.IndexOf("Accent", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    next = accentCol;
                    changed = true;
                }

                if (changed)
                {
                    entry.BaseColor = next;
                    entry.Mat.SetColor("_BaseColor", next);
                    if (entry.Mat.HasProperty("_Color")) entry.Mat.SetColor("_Color", next);
                    _flashMats[i] = entry;
                }
            }
        }

        private void ApplyHitFlash(float t)
        {
            Color flashEmit = new Color(1.45f, 0.32f, 0.24f, 1f) * t;
            Color flashTint = new Color(1.0f, 0.92f, 0.88f, 1f);
            for (int i = 0; i < _flashMats.Count; i++)
            {
                var entry = _flashMats[i];
                if (entry.Mat == null) continue;
                if (entry.HasEmissionColor)
                    entry.Mat.SetColor("_EmissionColor", entry.EmissionColor + flashEmit);
                if (entry.HasBaseColor)
                    entry.Mat.SetColor("_BaseColor", Color.Lerp(entry.BaseColor, flashTint, t * 0.72f));
            }
        }

        private void EquipHandcuffs()
        {
            if (HandcuffsInstance != null)
            {
                HandcuffsInstance.SetActive(true);
                return;
            }

            Transform anchor = _rightHandBone != null ? _rightHandBone : (_modelRoot != null ? _modelRoot.transform : transform);
            var prefab = Resources.Load<GameObject>("Art/Prop_Handcuffs");
            if (prefab != null)
            {
                HandcuffsInstance = Instantiate(prefab, anchor, false);
                HandcuffsInstance.name = "Prop_Handcuffs";
                HandcuffsInstance.transform.localPosition = _rightHandBone != null ? new Vector3(-0.08f, 0f, 0.05f) : new Vector3(0f, 0.96f, 0.34f);
                HandcuffsInstance.transform.localRotation = Quaternion.identity;
            }
            else
            {
                HandcuffsInstance = new GameObject("Prop_Handcuffs");
                HandcuffsInstance.transform.SetParent(anchor, false);
                HandcuffsInstance.transform.localPosition = _rightHandBone != null ? new Vector3(-0.08f, 0f, 0.05f) : new Vector3(0f, 0.96f, 0.34f);
                Material chrome = MakeOwnedToonMat(new Color(0.84f, 0.88f, 0.94f), 0.78f, 0.82f);
                Mesh ringL = ProceduralMeshUtil.CreateCylinderMesh("CuffL", 0.085f, 0.085f, 0.045f, 12);
                Mesh ringR = ProceduralMeshUtil.CreateCylinderMesh("CuffR", 0.085f, 0.085f, 0.045f, 12);
                Mesh chain = ProceduralMeshUtil.CreateBoxMesh("CuffChain", new Vector3(0.14f, 0.025f, 0.025f));
                _ownedMeshes.Add(ringL); _ownedMeshes.Add(ringR); _ownedMeshes.Add(chain);
                ProceduralMeshUtil.CreatePart(HandcuffsInstance.transform, "CuffRingL", ringL, chrome, new Vector3(-0.10f, 0f, 0f), new Vector3(90f, 0f, 0f));
                ProceduralMeshUtil.CreatePart(HandcuffsInstance.transform, "CuffRingR", ringR, chrome, new Vector3(0.10f, 0f, 0f), new Vector3(90f, 0f, 0f));
                ProceduralMeshUtil.CreatePart(HandcuffsInstance.transform, "CuffChain", chain, chrome, Vector3.zero, Vector3.zero);
            }
        }

        private void BuildOverheadIndicators()
        {
            // 1. Exclamation Marker (!) during Alert & Escape
            _alertMarker = new GameObject("AlertMarker");
            _alertMarker.transform.SetParent(transform, false);
            _alertMarker.transform.localPosition = new Vector3(0f, _visualHeight + 0.45f, 0f);
            Material alertMat = MakeOwnedUnlitMat(new Color(1.65f, 0.26f, 0.16f, 1f));
            Mesh barMesh = ProceduralMeshUtil.CreateBoxMesh("ExclBar", new Vector3(0.12f, 0.42f, 0.12f));
            Mesh dotMesh = ProceduralMeshUtil.CreateBoxMesh("ExclDot", new Vector3(0.12f, 0.12f, 0.12f));
            _ownedMeshes.Add(barMesh); _ownedMeshes.Add(dotMesh);
            ProceduralMeshUtil.CreatePart(_alertMarker.transform, "Bar", barMesh, alertMat, new Vector3(0f, 0.24f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(_alertMarker.transform, "Dot", dotMesh, alertMat, new Vector3(0f, -0.08f, 0f), Vector3.zero);
            _alertMarker.SetActive(false);

            // 2. Orbiting Golden Dizzy Stars during Surrender
            _dizzyStarsRoot = new GameObject("SurrenderDizzyStars");
            _dizzyStarsRoot.transform.SetParent(transform, false);
            _dizzyStarsRoot.transform.localPosition = new Vector3(0f, _visualHeight + 0.34f, 0f);
            Mesh starMesh = ProceduralMeshUtil.CreateStarMesh("NpcDizzyStar", 0.16f, 0.07f, 0.04f);
            _ownedMeshes.Add(starMesh);
            Material starMat = MakeOwnedUnlitMat(new Color(1.55f, 1.24f, 0.18f, 1f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                var sg = new GameObject("Star_" + i);
                sg.transform.SetParent(_dizzyStarsRoot.transform, false);
                sg.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.46f, 0f, Mathf.Sin(a) * 0.46f);
                sg.AddComponent<MeshFilter>().sharedMesh = starMesh;
                var mr = sg.AddComponent<MeshRenderer>();
                mr.sharedMaterial = starMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _dizzyStars.Add(sg.transform);
            }
            _dizzyStarsRoot.SetActive(false);

            // 3. Glowing Surrender Ground Arrest Beacon Ring ([F] 逮捕)
            _surrenderBeaconRing = new GameObject("SurrenderArrestBeacon");
            _surrenderBeaconRing.transform.SetParent(transform, false);
            _surrenderBeaconRing.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            Mesh ringMesh = CreateFlatRingMesh("ArrestBeaconRing", 0.92f, 1.28f, 28);
            _beaconMat = MakeOwnedUnlitMat(new Color(0.22f, 1.48f, 0.78f, 0.90f), true);
            _surrenderBeaconRing.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            var rmr = _surrenderBeaconRing.AddComponent<MeshRenderer>();
            rmr.sharedMaterial = _beaconMat;
            rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rmr.receiveShadows = false;
            _surrenderBeaconRing.SetActive(false);

            // 4. Calm Green-Gold Halo after Arrested
            _arrestedHalo = new GameObject("ArrestedHalo");
            _arrestedHalo.transform.SetParent(transform, false);
            _arrestedHalo.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            Material doneMat = MakeOwnedUnlitMat(new Color(0.20f, 0.92f, 0.56f, 0.65f), true);
            _arrestedHalo.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            var dmr = _arrestedHalo.AddComponent<MeshRenderer>();
            dmr.sharedMaterial = doneMat;
            dmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dmr.receiveShadows = false;
            _arrestedHalo.SetActive(false);
        }

        private void SyncIndicators(float dt)
        {
            bool showAlert = IsTargetSuspect && (State == SuspectAiState.Alert || State == SuspectAiState.Escape);
            if (_alertMarker != null)
            {
                if (_alertMarker.activeSelf != showAlert) _alertMarker.SetActive(showAlert);
                if (showAlert)
                {
                    float bob = Mathf.Sin(_animClock * 9f) * 0.10f;
                    _alertMarker.transform.localPosition = new Vector3(0f, _visualHeight + 0.48f + bob, 0f);
                    _alertMarker.transform.Rotate(0f, 160f * dt, 0f, Space.Self);
                }
            }

            bool showSurrender = IsTargetSuspect && State == SuspectAiState.Surrender;
            if (_dizzyStarsRoot != null)
            {
                if (_dizzyStarsRoot.activeSelf != showSurrender) _dizzyStarsRoot.SetActive(showSurrender);
                if (showSurrender)
                {
                    _dizzyStarsRoot.transform.localRotation = Quaternion.Euler(8f, _animClock * 220f, 0f);
                    for (int i = 0; i < _dizzyStars.Count; i++)
                        _dizzyStars[i].Rotate(0f, 240f * dt, 0f, Space.Self);
                }
            }

            if (_surrenderBeaconRing != null)
            {
                if (_surrenderBeaconRing.activeSelf != showSurrender) _surrenderBeaconRing.SetActive(showSurrender);
                if (showSurrender)
                {
                    float s = 1.0f + Mathf.Sin(_animClock * 7f) * 0.12f;
                    _surrenderBeaconRing.transform.localScale = new Vector3(s, 1f, s);
                    _surrenderBeaconRing.transform.Rotate(0f, 95f * dt, 0f, Space.Self);
                }
            }

            bool showArrested = IsTargetSuspect && State == SuspectAiState.Arrested;
            if (_arrestedHalo != null && _arrestedHalo.activeSelf != showArrested)
                _arrestedHalo.SetActive(showArrested);
        }

        private GameObject BuildFallbackNpc(Transform parent)
        {
            var root = new GameObject("SuspectFallbackModel");
            root.transform.SetParent(parent, false);

            var body = new GameObject("BodyRoot");
            body.transform.SetParent(root.transform, false);
            _fallbackBody = body.transform;

            var skinMat = MakeOwnedToonMat(new Color(0.88f, 0.72f, 0.62f), 0.25f);
            skinMat.name = "Skin";
            var shirtMat = MakeOwnedToonMat(new Color(0.75f, 0.20f, 0.22f), 0.30f);
            shirtMat.name = "Shirt";
            var pantsMat = MakeOwnedToonMat(new Color(0.18f, 0.20f, 0.26f), 0.28f);
            pantsMat.name = "Pants";
            var shoeMat = MakeOwnedToonMat(new Color(0.12f, 0.12f, 0.15f), 0.35f);
            shoeMat.name = "Shoes";
            var eyeMat = MakeOwnedToonMat(new Color(0.08f, 0.08f, 0.10f), 0.6f);
            eyeMat.name = "Eyes";

            Mesh torsoM = ProceduralMeshUtil.CreateBoxMesh("NpcTorso", new Vector3(0.56f, 0.64f, 0.34f), 0.95f, 0.92f);
            Mesh headM = ProceduralMeshUtil.CreateFacetedSphere("NpcHead", new Vector3(0.28f, 0.29f, 0.27f), 10, 6);
            Mesh eyeM = ProceduralMeshUtil.CreateBoxMesh("NpcEye", new Vector3(0.055f, 0.055f, 0.03f));
            Mesh limbM = ProceduralMeshUtil.CreateBoxMesh("NpcLimb", new Vector3(0.16f, 0.56f, 0.17f));
            Mesh legM = ProceduralMeshUtil.CreateBoxMesh("NpcLeg", new Vector3(0.18f, 0.60f, 0.20f));
            Mesh shoeM = ProceduralMeshUtil.CreateBoxMesh("NpcShoe", new Vector3(0.20f, 0.13f, 0.30f));
            _ownedMeshes.Add(torsoM); _ownedMeshes.Add(headM); _ownedMeshes.Add(eyeM);
            _ownedMeshes.Add(limbM); _ownedMeshes.Add(legM); _ownedMeshes.Add(shoeM);

            ProceduralMeshUtil.CreatePart(body.transform, "Torso", torsoM, shirtMat, new Vector3(0f, 0.96f, 0f), Vector3.zero);

            var headPivot = new GameObject("Head");
            headPivot.transform.SetParent(body.transform, false);
            headPivot.transform.localPosition = new Vector3(0f, 1.52f, 0f);
            _headBone = headPivot.transform;
            ProceduralMeshUtil.CreatePart(headPivot.transform, "HeadMesh", headM, skinMat, Vector3.zero, Vector3.zero);
            ProceduralMeshUtil.CreatePart(headPivot.transform, "EyeL", eyeM, eyeMat, new Vector3(-0.09f, 0.03f, 0.25f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(headPivot.transform, "EyeR", eyeM, eyeMat, new Vector3(0.09f, 0.03f, 0.25f), Vector3.zero);

            // Built-in NPC_MaskHat (hidden on Civilians, visible on Suspects!)
            BuildFallbackMaskHat(headPivot.transform, Vector3.zero);

            // Pivoted Arms
            var armLPivot = new GameObject("ArmL");
            armLPivot.transform.SetParent(body.transform, false);
            armLPivot.transform.localPosition = new Vector3(-0.37f, 1.24f, 0f);
            _fallbackArmL = armLPivot.transform;
            ProceduralMeshUtil.CreatePart(armLPivot.transform, "ArmLMesh", limbM, shirtMat, new Vector3(0f, -0.25f, 0f), Vector3.zero);

            var armRPivot = new GameObject("ArmR");
            armRPivot.transform.SetParent(body.transform, false);
            armRPivot.transform.localPosition = new Vector3(0.37f, 1.24f, 0f);
            _fallbackArmR = armRPivot.transform;
            ProceduralMeshUtil.CreatePart(armRPivot.transform, "ArmRMesh", limbM, shirtMat, new Vector3(0f, -0.25f, 0f), Vector3.zero);

            // Pivoted Legs
            var legLPivot = new GameObject("LegL");
            legLPivot.transform.SetParent(body.transform, false);
            legLPivot.transform.localPosition = new Vector3(-0.15f, 0.64f, 0f);
            _fallbackLegL = legLPivot.transform;
            ProceduralMeshUtil.CreatePart(legLPivot.transform, "LegLMesh", legM, pantsMat, new Vector3(0f, -0.28f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(legLPivot.transform, "ShoeL", shoeM, shoeMat, new Vector3(0f, -0.58f, 0.05f), Vector3.zero);

            var legRPivot = new GameObject("LegR");
            legRPivot.transform.SetParent(body.transform, false);
            legRPivot.transform.localPosition = new Vector3(0.15f, 0.64f, 0f);
            _fallbackLegR = legRPivot.transform;
            ProceduralMeshUtil.CreatePart(legRPivot.transform, "LegRMesh", legM, pantsMat, new Vector3(0f, -0.28f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(legRPivot.transform, "ShoeR", shoeM, shoeMat, new Vector3(0f, -0.58f, 0.05f), Vector3.zero);

            return root;
        }

        private GameObject BuildFallbackMaskHat(Transform parent, Vector3 localOffset)
        {
            var maskHat = new GameObject("NPC_MaskHat");
            maskHat.transform.SetParent(parent, false);
            maskHat.transform.localPosition = localOffset;

            Material beanieMat = MakeOwnedToonMat(new Color(0.12f, 0.12f, 0.16f), 0.22f);
            Material maskMat = MakeOwnedToonMat(new Color(0.08f, 0.08f, 0.12f), 0.30f);
            Material stripeMat = MakeOwnedToonMat(new Color(0.95f, 0.72f, 0.16f), 0.35f);

            Mesh capMesh = ProceduralMeshUtil.CreateCylinderMesh("BanditBeanie", 0.30f, 0.22f, 0.22f, 12);
            Mesh cuffMesh = ProceduralMeshUtil.CreateCylinderMesh("BeanieCuff", 0.31f, 0.31f, 0.07f, 12);
            Mesh dominoMesh = ProceduralMeshUtil.CreateBoxMesh("DominoMask", new Vector3(0.42f, 0.11f, 0.08f));
            _ownedMeshes.Add(capMesh); _ownedMeshes.Add(cuffMesh); _ownedMeshes.Add(dominoMesh);

            ProceduralMeshUtil.CreatePart(maskHat.transform, "BeanieCrown", capMesh, beanieMat, new Vector3(0f, 0.26f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(maskHat.transform, "BeanieTrim", cuffMesh, stripeMat, new Vector3(0f, 0.16f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(maskHat.transform, "DominoMask", dominoMesh, maskMat, new Vector3(0f, 0.04f, 0.24f), Vector3.zero);
            return maskHat;
        }

        private Material MakeOwnedToonMat(Color color, float smoothness = 0.28f, float metallic = 0f)
        {
            Shader s = Shader.Find("Toto/ToonLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            m.EnableKeyword("_EMISSION");
            _ownedMats.Add(m);
            return m;
        }

        private Material MakeOwnedUnlitMat(Color color, bool transparent = false)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            var m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            m.color = color;
            if (transparent)
            {
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = 3060;
            }
            _ownedMats.Add(m);
            return m;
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

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _ownedMeshes.Count; i++)
                if (_ownedMeshes[i] != null) Destroy(_ownedMeshes[i]);
            for (int i = 0; i < _ownedMats.Count; i++)
                if (_ownedMats[i] != null) Destroy(_ownedMats[i]);
        }
    }
}
