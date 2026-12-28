// Toto 快跑 V2.1 - Badminton South-Court Player Controller (WASD, Shift sprint, Space lunge, mouse court aim, custom keybinds & 17-clip animator).
using System;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif
using Toto.Sim;

namespace Toto.Runtime
{
    /// <summary>Unified keyboard/mouse input helper supporting both Unity New Input System and Legacy Input Manager with customizable key strings.</summary>
    public static class BadmintonKeyUtil
    {
        public static readonly string[] RebindPresets =
        {
            "J", "K", "L", "U", "I", "O", "H", "Q", "E", "F", "R", "Space", "C", "V", "N", "M"
        };

        public static string NormalizeKeyName(string raw, string fallback)
        {
            if (string.IsNullOrEmpty(raw)) return fallback;
            string s = raw.Trim();
            if (s.Length == 1) return s.ToUpperInvariant();
            if (string.Equals(s, "space", StringComparison.OrdinalIgnoreCase)) return "Space";
            if (string.Equals(s, "leftshift", StringComparison.OrdinalIgnoreCase)) return "LeftShift";
            if (string.Equals(s, "rightshift", StringComparison.OrdinalIgnoreCase)) return "RightShift";
            if (string.Equals(s, "leftctrl", StringComparison.OrdinalIgnoreCase)) return "LeftCtrl";
            if (string.Equals(s, "tab", StringComparison.OrdinalIgnoreCase)) return "Tab";
            if (string.Equals(s, "enter", StringComparison.OrdinalIgnoreCase) || string.Equals(s, "return", StringComparison.OrdinalIgnoreCase)) return "Enter";
            return s;
        }

        public static string DisplayLabel(string keyName)
        {
            string k = NormalizeKeyName(keyName, "J");
            if (k == "Space") return "Space";
            if (k == "LeftCtrl") return "Ctrl";
            if (k == "LeftShift") return "Shift";
            return k;
        }

        public static string CyclePresetKey(string currentKey)
        {
            string norm = NormalizeKeyName(currentKey, "J");
            for (int i = 0; i < RebindPresets.Length; i++)
            {
                if (string.Equals(RebindPresets[i], norm, StringComparison.OrdinalIgnoreCase))
                    return RebindPresets[(i + 1) % RebindPresets.Length];
            }
            return RebindPresets[0];
        }

        public static bool IsPressedThisFrame(string keyName)
        {
            if (string.IsNullOrEmpty(keyName)) return false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                KeyControl ctrl = FindKeyControl(kb, keyName);
                if (ctrl != null) return ctrl.wasPressedThisFrame;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            KeyCode kc;
            if (TryToKeyCode(keyName, out kc)) return Input.GetKeyDown(kc);
#endif
            return false;
        }

        public static bool IsHeld(string keyName)
        {
            if (string.IsNullOrEmpty(keyName)) return false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                KeyControl ctrl = FindKeyControl(kb, keyName);
                if (ctrl != null) return ctrl.isPressed;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            KeyCode kc;
            if (TryToKeyCode(keyName, out kc)) return Input.GetKey(kc);
#endif
            return false;
        }

        public static bool WasReleasedThisFrame(string keyName)
        {
            if (string.IsNullOrEmpty(keyName)) return false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                KeyControl ctrl = FindKeyControl(kb, keyName);
                if (ctrl != null) return ctrl.wasReleasedThisFrame;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            KeyCode kc;
            if (TryToKeyCode(keyName, out kc)) return Input.GetKeyUp(kc);
#endif
            return false;
        }

        public static bool IsEscapePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null) return kb.escapeKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

        public static bool TryCaptureAnyRebindKey(out string capturedKey)
        {
            capturedKey = null;
            for (int i = 0; i < RebindPresets.Length; i++)
            {
                if (IsPressedThisFrame(RebindPresets[i]))
                {
                    capturedKey = RebindPresets[i];
                    return true;
                }
            }
            string[] extras = { "G", "T", "Y", "B", "P", "Z", "X", "1", "2", "3", "4", "LeftCtrl" };
            for (int i = 0; i < extras.Length; i++)
            {
                if (IsPressedThisFrame(extras[i]))
                {
                    capturedKey = extras[i];
                    return true;
                }
            }
            return false;
        }

#if ENABLE_INPUT_SYSTEM
        private static KeyControl FindKeyControl(Keyboard kb, string keyName)
        {
            string k = NormalizeKeyName(keyName, "");
            switch (k)
            {
                case "A": return kb.aKey;
                case "B": return kb.bKey;
                case "C": return kb.cKey;
                case "D": return kb.dKey;
                case "E": return kb.eKey;
                case "F": return kb.fKey;
                case "G": return kb.gKey;
                case "H": return kb.hKey;
                case "I": return kb.iKey;
                case "J": return kb.jKey;
                case "K": return kb.kKey;
                case "L": return kb.lKey;
                case "M": return kb.mKey;
                case "N": return kb.nKey;
                case "O": return kb.oKey;
                case "P": return kb.pKey;
                case "Q": return kb.qKey;
                case "R": return kb.rKey;
                case "S": return kb.sKey;
                case "T": return kb.tKey;
                case "U": return kb.uKey;
                case "V": return kb.vKey;
                case "W": return kb.wKey;
                case "X": return kb.xKey;
                case "Y": return kb.yKey;
                case "Z": return kb.zKey;
                case "Space": return kb.spaceKey;
                case "LeftShift": return kb.leftShiftKey;
                case "RightShift": return kb.rightShiftKey;
                case "LeftCtrl": return kb.leftCtrlKey;
                case "Tab": return kb.tabKey;
                case "Enter": return kb.enterKey;
                case "1": return kb.digit1Key;
                case "2": return kb.digit2Key;
                case "3": return kb.digit3Key;
                case "4": return kb.digit4Key;
                case "5": return kb.digit5Key;
                default: return null;
            }
        }
#endif

        private static bool TryToKeyCode(string keyName, out KeyCode kc)
        {
            string k = NormalizeKeyName(keyName, "");
            switch (k)
            {
                case "Space": kc = KeyCode.Space; return true;
                case "LeftShift": kc = KeyCode.LeftShift; return true;
                case "RightShift": kc = KeyCode.RightShift; return true;
                case "LeftCtrl": kc = KeyCode.LeftControl; return true;
                case "Tab": kc = KeyCode.Tab; return true;
                case "Enter": kc = KeyCode.Return; return true;
                case "1": kc = KeyCode.Alpha1; return true;
                case "2": kc = KeyCode.Alpha2; return true;
                case "3": kc = KeyCode.Alpha3; return true;
                case "4": kc = KeyCode.Alpha4; return true;
                case "5": kc = KeyCode.Alpha5; return true;
                default:
                    return Enum.TryParse(k, true, out kc);
            }
        }
    }

    public sealed class BadmintonPlayerController : MonoBehaviour
    {
        public float moveSpeed = 5.2f;
        public float sprintSpeed = 7.4f;
        public float lungeSpeed = 11.5f;
        public float lungeDuration = 0.22f;
        public float lungeCooldown = 0.85f;
        public float accelRate = 28.0f;
        public float decelRate = 32.0f;

        public TotoRigRefs Rig { get; private set; }
        public TotoAnimatorDriver AnimDriver { get; private set; }
        public Transform RacketTransform { get; private set; }
        public Transform AimRingTransform { get; private set; }
        public BadmintonAnimState CurrentAnimState { get; private set; }

        public Vector3 Velocity { get { return _vel; } }
        public float AimX { get; private set; }
        public float AimZ { get; private set; }
        public bool IsCharging { get; private set; }
        public float PowerCharge { get; private set; }
        public ShotKind ChargingShot { get; private set; }
        public bool IsLunging { get { return _lungeTimer > 0f; } }
        public float LungeCooldownRatio { get { return lungeCooldown > 0.01f ? Mathf.Clamp01(1f - _lungeCdTimer / lungeCooldown) : 1f; } }
        public bool InputLocked { get; set; }

        private GameSession _session;
        private BadmintonMatchSim _sim;
        private TotoVfxSystem _vfx;
        private Camera _cam;
        private Action<ShotResult> _onShotExecuted;

        private Vector3 _vel;
        private Vector3 _lungeDir;
        private float _lungeTimer;
        private float _lungeCdTimer;
        private float _startDashTimer;
        private float _stopBrakeTimer;
        private bool _wasMovingFast;

        private BadmintonAnimState _activeSwingAnim = BadmintonAnimState.Forehand;
        private float _swingAnimTimer;
        private float _recoverAnimTimer;
        private float _footstepAccum;
        private bool _footstepAlt;
        private float _leanAngle;
        private float _currentYaw;

        private string _chargingKey = "";
        private bool _chargingMouse;
        private Vector2 _lastMouseScreen;
        private bool _hasMouseAim;

        private Material _aimOuterMat;
        private Material _aimInnerMat;
        private Transform _aimInnerTr;

        public void Initialize(
            GameSession session,
            BadmintonMatchSim sim,
            TotoVfxSystem vfx,
            Camera cam,
            string skinId,
            Action<ShotResult> onShotExecuted)
        {
            _session = session;
            _sim = sim;
            _vfx = vfx;
            _cam = cam;
            _onShotExecuted = onShotExecuted;

            if (Rig != null) Destroy(Rig.gameObject);
            Rig = TotoCharacterBuilder.BuildToto(transform, string.IsNullOrEmpty(skinId) ? "toto_classic" : skinId);

            AnimDriver = gameObject.GetComponent<TotoAnimatorDriver>();
            if (AnimDriver == null) AnimDriver = gameObject.AddComponent<TotoAnimatorDriver>();
            AnimDriver.Initialize(Rig);

            GameObject racketGo = AttachBadmintonRacket(Rig);
            RacketTransform = racketGo != null ? racketGo.transform : null;

            AimX = 0f;
            AimZ = 4.6f;
            BuildAimTargetRing();
            SyncFromSim();
        }

        /// <summary>Spawns and attaches Badm_Racket neatly to a Toto rig's rightHand (shared by Player and Rival AI).</summary>
        public static GameObject AttachBadmintonRacket(TotoRigRefs rig)
        {
            if (rig == null) return null;
            Transform hand = rig.rightHand;
            if (hand == null)
            {
                foreach (Transform t in rig.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "RightHand") { hand = t; break; }
                }
            }
            if (hand == null) hand = rig.armR != null ? rig.armR : rig.transform;

            GameObject racket;
            if (Resources.Load<GameObject>("Art/Badm_Racket") != null)
            {
                racket = CampusArt.Spawn("Badm_Racket", hand);
            }
            else
            {
                racket = BuildFallbackRacket(hand);
            }
            racket.transform.localPosition = new Vector3(0f, 0.06f, 0.02f);
            racket.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
            racket.transform.localScale = Vector3.one;
            return racket;
        }

        private static GameObject BuildFallbackRacket(Transform parent)
        {
            var root = new GameObject("Badm_Racket");
            root.transform.SetParent(parent, false);
            Material gripMat = ProceduralMeshUtil.GetMaterial("BadmGrip", new Color(0.14f, 0.16f, 0.22f), 0.3f);
            Material shaftMat = ProceduralMeshUtil.GetMaterial("BadmShaft", new Color(0.10f, 0.72f, 0.92f), 0.6f, 0.25f);
            Material stringMat = ProceduralMeshUtil.GetMaterial("BadmStrings", new Color(0.95f, 0.97f, 1.0f, 0.72f), 0.2f, 0f, true);

            ProceduralMeshUtil.CreatePart(root.transform, "Grip",
                ProceduralMeshUtil.CreateCylinderMesh("RacketGrip", 0.017f, 0.016f, 0.17f, 8),
                gripMat, new Vector3(0f, 0.085f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(root.transform, "Shaft",
                ProceduralMeshUtil.CreateCylinderMesh("RacketShaft", 0.007f, 0.006f, 0.24f, 8),
                shaftMat, new Vector3(0f, 0.28f, 0f), Vector3.zero);
            ProceduralMeshUtil.CreatePart(root.transform, "Frame",
                ProceduralMeshUtil.CreateCylinderMesh("RacketFrame", 0.115f, 0.115f, 0.018f, 14),
                shaftMat, new Vector3(0f, 0.51f, 0f), new Vector3(90f, 0f, 0f));
            ProceduralMeshUtil.CreatePart(root.transform, "Strings",
                ProceduralMeshUtil.CreateCylinderMesh("RacketStrings", 0.098f, 0.098f, 0.008f, 14),
                stringMat, new Vector3(0f, 0.51f, 0f), new Vector3(90f, 0f, 0f));
            return root;
        }

        private void BuildAimTargetRing()
        {
            if (AimRingTransform != null) Destroy(AimRingTransform.gameObject);
            var root = new GameObject("Badm_AimTargetRing");
            AimRingTransform = root.transform;
            AimRingTransform.position = new Vector3(AimX, 0.035f, AimZ);

            Shader fxShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            _aimOuterMat = CreateRingMat(fxShader, new Color(0.25f, 1.25f, 1.45f, 0.85f));
            _aimInnerMat = CreateRingMat(fxShader, new Color(1.0f, 0.90f, 0.30f, 0.85f));

            var outer = new GameObject("OuterRing");
            outer.transform.SetParent(AimRingTransform, false);
            outer.AddComponent<MeshFilter>().sharedMesh = BuildRingMesh("AimOuter", 0.42f, 0.54f, 28);
            var or = outer.AddComponent<MeshRenderer>();
            or.sharedMaterial = _aimOuterMat;
            or.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            or.receiveShadows = false;

            var inner = new GameObject("InnerRing");
            inner.transform.SetParent(AimRingTransform, false);
            inner.AddComponent<MeshFilter>().sharedMesh = BuildRingMesh("AimInner", 0.10f, 0.19f, 20);
            var ir = inner.AddComponent<MeshRenderer>();
            ir.sharedMaterial = _aimInnerMat;
            ir.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ir.receiveShadows = false;
            _aimInnerTr = inner.transform;
        }

        private static Material CreateRingMat(Shader shader, Color col)
        {
            var m = new Material(shader);
            m.SetColor("_BaseColor", col);
            m.color = col;
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 1f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3080;
            return m;
        }

        private static Mesh BuildRingMesh(string name, float rInner, float rOuter, int segs)
        {
            var verts = new Vector3[segs * 2];
            var tris = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * rInner, 0f, s * rInner);
                verts[i * 2 + 1] = new Vector3(c * rOuter, 0f, s * rOuter);
                int ni = (i + 1) % segs;
                int t = i * 6;
                tris[t] = i * 2; tris[t + 1] = i * 2 + 1; tris[t + 2] = ni * 2 + 1;
                tris[t + 3] = i * 2; tris[t + 4] = ni * 2 + 1; tris[t + 5] = ni * 2;
            }
            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            return mesh;
        }

        public void SyncFromSim()
        {
            if (_sim == null) return;
            transform.position = new Vector3(_sim.PlayerX, 0f, _sim.PlayerZ);
            transform.rotation = Quaternion.identity;
            _currentYaw = 0f;
            _vel = Vector3.zero;
            _lungeTimer = 0f;
            IsCharging = false;
            PowerCharge = 0f;
            _chargingKey = "";
            _chargingMouse = false;
        }

        public void TickPlayer(float dt)
        {
            if (_sim == null || dt <= 0f) return;
            if (dt > 0.05f) dt = 0.05f;

            if (_lungeCdTimer > 0f) _lungeCdTimer = Mathf.Max(0f, _lungeCdTimer - dt);
            if (_startDashTimer > 0f) _startDashTimer = Mathf.Max(0f, _startDashTimer - dt);
            if (_stopBrakeTimer > 0f) _stopBrakeTimer = Mathf.Max(0f, _stopBrakeTimer - dt);
            if (_swingAnimTimer > 0f)
            {
                _swingAnimTimer -= dt;
                if (_swingAnimTimer <= 0f)
                {
                    _swingAnimTimer = 0f;
                    _recoverAnimTimer = 0.22f;
                }
            }
            else if (_recoverAnimTimer > 0f)
            {
                _recoverAnimTimer = Mathf.Max(0f, _recoverAnimTimer - dt);
            }

            var settings = (_session != null && _session.Save != null) ? _session.Save.Data.Settings : null;
            string keyNormal = settings != null ? settings.BadmKeyNormal : "J";
            string keySmash = settings != null ? settings.BadmKeySmash : "K";
            string keyDrop = settings != null ? settings.BadmKeyDrop : "L";
            string keyClear = settings != null ? settings.BadmKeyClear : "U";
            string keyDash = settings != null ? settings.BadmKeyDash : "Space";

            // 1. Movement & Lunge Dash
            Vector2 moveIn = InputLocked ? Vector2.zero : ReadMoveAxis();
            if (moveIn.sqrMagnitude > 1f) moveIn.Normalize();
            bool sprintHeld = !InputLocked && ReadSprintHeld();
            bool dashPressed = !InputLocked && BadmintonKeyUtil.IsPressedThisFrame(keyDash);

            if (dashPressed && _lungeCdTimer <= 0f && _lungeTimer <= 0f)
            {
                Vector3 dir = new Vector3(moveIn.x, 0f, moveIn.y);
                if (dir.sqrMagnitude < 0.05f && _sim.Shuttle != null && _sim.Shuttle.Active)
                {
                    // Auto-lunge toward incoming shuttle when Space pressed neutral
                    Vector3 toShuttle = new Vector3(_sim.Shuttle.X - transform.position.x, 0f, Mathf.Min(-0.6f, _sim.Shuttle.Z) - transform.position.z);
                    dir = toShuttle.sqrMagnitude > 0.04f ? toShuttle.normalized : Vector3.forward;
                }
                else if (dir.sqrMagnitude < 0.05f)
                {
                    dir = Vector3.forward;
                }
                _lungeDir = dir.normalized;
                _lungeTimer = lungeDuration;
                _lungeCdTimer = lungeCooldown;
                if (_vfx != null) _vfx.SpawnDustBurst(transform.position, 1.35f);
                if (_session != null && _session.Audio != null) _session.Audio.PlayFootstep(true);
            }

            if (_lungeTimer > 0f)
            {
                _lungeTimer -= dt;
                float burst = Mathf.Lerp(lungeSpeed * 0.55f, lungeSpeed, Mathf.Clamp01(_lungeTimer / Mathf.Max(0.01f, lungeDuration)));
                _vel = _lungeDir * burst;
            }
            else
            {
                float maxSpd = sprintHeld ? sprintSpeed : moveSpeed;
                Vector3 targetVel = new Vector3(moveIn.x, 0f, moveIn.y) * maxSpd;
                float prevSpd = _vel.magnitude;
                if (sprintHeld && prevSpd < 1.2f && moveIn.sqrMagnitude > 0.4f)
                    _startDashTimer = 0.16f;
                if (_wasMovingFast && moveIn.sqrMagnitude < 0.05f && prevSpd > 3.6f)
                    _stopBrakeTimer = 0.14f;

                float rate = moveIn.sqrMagnitude > 0.05f ? accelRate : decelRate;
                _vel = Vector3.MoveTowards(_vel, targetVel, rate * dt);
                _wasMovingFast = _vel.magnitude > 4.4f;
            }

            // Apply movement & strictly clamp to south court (NEVER cross net at z = 0!)
            Vector3 pos = transform.position + _vel * dt;
            float cx = pos.x;
            float cz = pos.z;
            BadmintonCourt.ClampPlayerPosition(ref cx, ref cz);
            transform.position = new Vector3(cx, 0f, cz);
            _sim.SetPlayerPosition(cx, cz);

            // Subtle court-facing rotation toward net (+Z) with athletic turn toward shuttle/movement
            float desiredYaw = Mathf.Clamp(_vel.x * 3.8f, -24f, 24f);
            if (_sim.Shuttle != null && _sim.Shuttle.Active)
            {
                float sdx = _sim.Shuttle.X - cx;
                float sdz = Mathf.Max(1.0f, _sim.Shuttle.Z - cz);
                desiredYaw = Mathf.Clamp(Mathf.Atan2(sdx, sdz) * Mathf.Rad2Deg * 0.45f, -26f, 26f);
            }
            _currentYaw = Mathf.MoveTowardsAngle(_currentYaw, desiredYaw, 360f * dt);
            transform.rotation = Quaternion.Euler(0f, _currentYaw, 0f);
            _leanAngle = Mathf.Lerp(_leanAngle, Mathf.Clamp(-_vel.x * 1.4f, -9f, 9f), dt * 10f);

            // 2. Mouse Raycast onto North Court (y = 0) + Glowing Aim Ring
            UpdateMouseAim(moveIn, dt);

            // 3. Shot Key Handling (Crisp Tap OR Hold-to-Charge Power!)
            if (!InputLocked && _sim.State != BadmintonMatchState.MatchOver)
            {
                PollShotControls(keyNormal, keySmash, keyDrop, keyClear, dt);
            }
            else
            {
                IsCharging = false;
                PowerCharge = 0f;
            }

            // 4. Footsteps & 17-Clip Badminton Animator
            UpdateFootsteps(dt);
            UpdateAnimation(dt);
        }

        private void UpdateMouseAim(Vector2 moveIn, float dt)
        {
            if (_cam == null) _cam = Camera.main;
            Vector2 screenPos;
            bool mouseAvailable = TryReadMousePosition(out screenPos);

            if (mouseAvailable && (screenPos - _lastMouseScreen).sqrMagnitude > 1.5f)
            {
                _hasMouseAim = true;
                _lastMouseScreen = screenPos;
            }

            if (_hasMouseAim && _cam != null)
            {
                Ray ray = _cam.ScreenPointToRay(screenPos);
                if (Mathf.Abs(ray.direction.y) > 0.001f)
                {
                    float t = -ray.origin.y / ray.direction.y;
                    if (t > 0.5f && t < 60f)
                    {
                        Vector3 hit = ray.origin + ray.direction * t;
                        if (hit.z > 0.2f)
                        {
                            AimX = Mathf.Clamp(hit.x, -2.70f, 2.70f);
                            AimZ = Mathf.Clamp(hit.z, 0.95f, 6.65f);
                        }
                    }
                }
            }
            else if (Mathf.Abs(moveIn.x) > 0.1f)
            {
                // Keyboard-only fallback aim smoothly tracks lateral directional intent
                AimX = Mathf.MoveTowards(AimX, Mathf.Clamp(moveIn.x * 2.15f, -2.45f, 2.45f), 4.5f * dt);
                AimZ = Mathf.MoveTowards(AimZ, 4.6f, 2.5f * dt);
            }

            if (AimRingTransform != null)
            {
                bool showRing = _sim.State == BadmintonMatchState.WaitingServe || _sim.State == BadmintonMatchState.Rally;
                AimRingTransform.gameObject.SetActive(showRing);
                if (showRing)
                {
                    Vector3 targetPos = new Vector3(AimX, 0.035f, AimZ);
                    AimRingTransform.position = Vector3.Lerp(AimRingTransform.position, targetPos, Mathf.Clamp01(dt * 24f));
                    float pulse = 1.0f + Mathf.Sin(Time.time * 5.2f) * 0.08f + PowerCharge * 0.25f;
                    AimRingTransform.localScale = Vector3.one * pulse;
                    if (_aimInnerTr != null)
                    {
                        _aimInnerTr.localRotation = Quaternion.Euler(0f, Time.time * (95f + PowerCharge * 220f), 0f);
                        _aimInnerTr.localScale = Vector3.one * (1f + PowerCharge * 0.65f);
                    }
                    if (_aimOuterMat != null)
                    {
                        Color col = IsCharging
                            ? (ChargingShot == ShotKind.Smash ? new Color(1.75f, 0.65f, 0.12f, 0.95f)
                               : ChargingShot == ShotKind.Drop ? new Color(0.25f, 1.55f, 0.85f, 0.95f)
                               : new Color(0.30f, 1.35f, 1.75f, 0.95f))
                            : new Color(0.25f, 1.15f, 1.40f, 0.72f);
                        _aimOuterMat.SetColor("_BaseColor", col);
                        _aimOuterMat.color = col;
                    }
                }
            }
        }

        private void PollShotControls(string keyNormal, string keySmash, string keyDrop, string keyClear, float dt)
        {
            if (IsCharging)
            {
                PowerCharge = Mathf.Clamp01(PowerCharge + dt * 2.25f);
                bool stillHeld = _chargingMouse ? ReadLeftMouseHeld() : BadmintonKeyUtil.IsHeld(_chargingKey);

                // Auto-fire if shuttle drops low inside reach while holding charge so player never misses due to over-holding
                bool urgentAutoRelease = false;
                if (_sim.State == BadmintonMatchState.Rally && _sim.Shuttle.Active && !_sim.Shuttle.LastHitByPlayer)
                {
                    float d3 = ComputeShuttleDist3D();
                    if (d3 <= BadmintonCourt.GoodReach && _sim.Shuttle.Y < 0.72f && _sim.Shuttle.Vy < -1.0f)
                        urgentAutoRelease = true;
                }

                if (!stillHeld || urgentAutoRelease)
                {
                    ShotKind shot = ChargingShot;
                    float power = Mathf.Max(0.45f, PowerCharge);
                    IsCharging = false;
                    PowerCharge = 0f;
                    _chargingKey = "";
                    _chargingMouse = false;
                    ExecuteShot(shot, null, null, power);
                }
                return;
            }

            // Check new shot key presses
            if (BadmintonKeyUtil.IsPressedThisFrame(keySmash))
            {
                BeginOrInstantShot(ShotKind.Smash, keySmash, false);
            }
            else if (BadmintonKeyUtil.IsPressedThisFrame(keyDrop))
            {
                BeginOrInstantShot(ShotKind.Drop, keyDrop, false);
            }
            else if (BadmintonKeyUtil.IsPressedThisFrame(keyClear))
            {
                BeginOrInstantShot(ShotKind.Clear, keyClear, false);
            }
            else if (BadmintonKeyUtil.IsPressedThisFrame(keyNormal))
            {
                BeginOrInstantShot(ShotKind.Normal, keyNormal, false);
            }
            else if (ReadLeftMousePressedNotOverUi())
            {
                BeginOrInstantShot(ShotKind.Normal, "", true);
            }
        }

        private void BeginOrInstantShot(ShotKind kind, string keyName, bool fromMouse)
        {
            if (_sim.State == BadmintonMatchState.WaitingServe)
            {
                if (_sim.ServerIsPlayer)
                {
                    IsCharging = true;
                    ChargingShot = ShotKind.Serve;
                    PowerCharge = 0.25f;
                    _chargingKey = keyName;
                    _chargingMouse = fromMouse;
                }
                return;
            }

            if (_sim.State == BadmintonMatchState.Rally && _sim.Shuttle.Active && !_sim.Shuttle.LastHitByPlayer)
            {
                float d3 = ComputeShuttleDist3D();
                // Zero-lag crisp strike when shuttle is already in close/fast striking window!
                if (d3 <= BadmintonCourt.MaxReach && (_sim.Shuttle.Vz < -4.5f || _sim.Shuttle.Y < 1.30f || d3 <= BadmintonCourt.PerfectReach + 0.15f))
                {
                    ExecuteShot(kind, null, null, 0.62f);
                    return;
                }
            }

            // Otherwise begin power charge as shuttle approaches
            IsCharging = true;
            ChargingShot = kind;
            PowerCharge = 0.18f;
            _chargingKey = keyName;
            _chargingMouse = fromMouse;
        }

        /// <summary>Executes a serve or rally shot using current (or overridden) north-court aim coordinates.</summary>
        public ShotResult ExecuteShot(ShotKind requested, float? overrideAimX = null, float? overrideAimZ = null, float powerCharge = 0.65f)
        {
            if (_sim == null) return new ShotResult();

            float tx = overrideAimX.HasValue ? overrideAimX.Value : AimX;
            float tz = overrideAimZ.HasValue ? overrideAimZ.Value : ResolveAimZForShot(requested);

            // Capture shuttle side & height before velocity changes for crisp animation choice
            float shuttleX = _sim.Shuttle != null ? _sim.Shuttle.X : transform.position.x + 0.2f;
            float shuttleY = _sim.Shuttle != null ? _sim.Shuttle.Y : 1.35f;

            ShotResult res = _sim.TryPlayerHit(requested, tx, tz, powerCharge);

            // Select exact BadmintonAnimState even on a whiff so player sees authentic racket feedback!
            _activeSwingAnim = PickSwingAnimation(res.Success ? res.ActualShot : requested, shuttleX, shuttleY, transform.position.x, transform.position.z);
            _swingAnimTimer = (_activeSwingAnim == BadmintonAnimState.Smash || _activeSwingAnim == BadmintonAnimState.NetKill) ? 0.34f : 0.28f;
            _recoverAnimTimer = 0f;

            if (!res.Success && _session != null && _session.Audio != null && _sim.State == BadmintonMatchState.Rally)
            {
                _session.Audio.PlaySfx("sfx_racket_drop", 0.35f);
            }

            if (_onShotExecuted != null) _onShotExecuted(res);
            return res;
        }

        private float ResolveAimZForShot(ShotKind kind)
        {
            if (_hasMouseAim) return AimZ;
            switch (kind)
            {
                case ShotKind.Drop: return 1.75f;
                case ShotKind.NetKill: return 2.65f;
                case ShotKind.Smash: return 4.10f;
                case ShotKind.Clear:
                case ShotKind.Lift: return 6.15f;
                case ShotKind.Serve: return 3.80f;
                default: return 4.65f;
            }
        }

        private static BadmintonAnimState PickSwingAnimation(ShotKind shot, float shuttleX, float shuttleY, float playerX, float playerZ)
        {
            if (shot == ShotKind.Serve) return BadmintonAnimState.Serve;
            if (shot == ShotKind.NetKill || (playerZ > -2.40f && shuttleY >= 1.35f && (shot == ShotKind.Normal || shot == ShotKind.Smash)))
                return BadmintonAnimState.NetKill;
            if (shot == ShotKind.Smash && shuttleY >= BadmintonCourt.SmashMinHeight)
                return BadmintonAnimState.Smash;
            if (shot == ShotKind.Drop) return BadmintonAnimState.Drop;
            if (shot == ShotKind.Lift || (shuttleY < 1.10f && (shot == ShotKind.Clear || shot == ShotKind.Normal)))
                return BadmintonAnimState.Lift;
            if (shot == ShotKind.Clear) return BadmintonAnimState.Clear;

            // Auto-select Forehand (right side) vs Backhand (left side) relative to player facing +Z
            return shuttleX >= playerX - 0.12f ? BadmintonAnimState.Forehand : BadmintonAnimState.Backhand;
        }

        public float ComputeShuttleDist3D()
        {
            if (_sim == null || _sim.Shuttle == null) return 99f;
            float dx = _sim.Shuttle.X - transform.position.x;
            float dy = _sim.Shuttle.Y - BadmintonCourt.RacketCenterY;
            float dz = _sim.Shuttle.Z - transform.position.z;
            return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        private void UpdateFootsteps(float dt)
        {
            float spd = _vel.magnitude;
            if (spd > 0.7f && _lungeTimer <= 0f)
            {
                _footstepAccum += dt * (spd * 0.45f);
                if (_footstepAccum >= 1f)
                {
                    _footstepAccum -= 1f;
                    _footstepAlt = !_footstepAlt;
                    if (_session != null && _session.Audio != null) _session.Audio.PlayFootstep(_footstepAlt);
                }
            }
        }

        private void UpdateAnimation(float dt)
        {
            bool celebrate = _sim != null && _sim.State == BadmintonMatchState.MatchOver && _sim.PlayerWon;
            float spd = _vel.magnitude;

            if (_swingAnimTimer > 0f)
            {
                CurrentAnimState = _activeSwingAnim;
            }
            else if (_lungeTimer > 0f)
            {
                CurrentAnimState = BadmintonAnimState.Lunge;
            }
            else if (_recoverAnimTimer > 0f && spd < 3.5f)
            {
                CurrentAnimState = BadmintonAnimState.Recover;
            }
            else if (_startDashTimer > 0f && spd > 2.2f)
            {
                CurrentAnimState = BadmintonAnimState.StartDash;
            }
            else if (_stopBrakeTimer > 0f && spd < 2.2f)
            {
                CurrentAnimState = BadmintonAnimState.Stop;
            }
            else if (spd > 0.45f)
            {
                if (Mathf.Abs(_vel.z) >= Mathf.Abs(_vel.x))
                    CurrentAnimState = _vel.z >= 0f ? BadmintonAnimState.MoveFwd : BadmintonAnimState.MoveBack;
                else
                    CurrentAnimState = _vel.x < 0f ? BadmintonAnimState.MoveLeft : BadmintonAnimState.MoveRight;
            }
            else
            {
                CurrentAnimState = BadmintonAnimState.Idle;
            }

            if (AnimDriver != null)
            {
                float ratio = Mathf.Clamp01(spd / Mathf.Max(0.1f, sprintSpeed));
                AnimDriver.UpdateBadmintonVisuals(CurrentAnimState, ratio, _leanAngle, dt, celebrate);
            }
        }

        private static Vector2 ReadMoveAxis()
        {
            float x = 0f, y = 0f;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                return new Vector2(x, y);
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
#endif
            return new Vector2(x, y);
        }

        private static bool ReadSprintHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null) return kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#else
            return false;
#endif
        }

        private static bool TryReadMousePosition(out Vector2 pos)
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m != null)
            {
                pos = m.position.ReadValue();
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            pos = Input.mousePosition;
            return true;
#else
            pos = Vector2.zero;
            return false;
#endif
        }

        private static bool ReadLeftMouseHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m != null) return m.leftButton.isPressed;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButton(0);
#else
            return false;
#endif
        }

        private static bool ReadLeftMousePressedNotOverUi()
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return false;
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m != null) return m.leftButton.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }

        private void OnDestroy()
        {
            if (AimRingTransform != null) Destroy(AimRingTransform.gameObject);
            if (_aimOuterMat != null) Destroy(_aimOuterMat);
            if (_aimInnerMat != null) Destroy(_aimInnerMat);
        }
    }
}
