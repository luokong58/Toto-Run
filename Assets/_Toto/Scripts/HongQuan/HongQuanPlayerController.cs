// Toto 快跑 V2.1 - Hong Quan player controller: spawns Toto, polls combat keys, drives 15 HongQuanAnimState clips & hand VFX sockets.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class HongQuanPlayerController : MonoBehaviour
    {
        public TotoRigRefs Rig { get; private set; }
        public TotoAnimatorDriver AnimDriver { get; private set; }
        public HongQuanAnimState CurrentAnimState { get; private set; }

        public Vector3 RightHandWorldPos
        {
            get
            {
                if (Rig != null && Rig.rightHand != null) return Rig.rightHand.position;
                return transform.position + Vector3.up * 1.12f + transform.forward * 0.58f + transform.right * 0.25f;
            }
        }

        public Vector3 LeftHandWorldPos
        {
            get
            {
                if (Rig != null && Rig.leftHand != null) return Rig.leftHand.position;
                return transform.position + Vector3.up * 1.12f + transform.forward * 0.58f - transform.right * 0.25f;
            }
        }

        public Vector3 ChestWorldPos
        {
            get { return transform.position + Vector3.up * 1.05f; }
        }

        private float _leanAngle;
        private float _hitShakeTimer;
        private GameObject _blockAuraGo;
        private Material _blockAuraMat;
        private Mesh _blockAuraMesh;

        public void Initialize(string skinId, Vector3 startPos, float startYaw)
        {
            transform.position = new Vector3(startPos.x, 0f, startPos.z);
            transform.rotation = Quaternion.Euler(0f, startYaw, 0f);

            if (Rig != null) Destroy(Rig.gameObject);
            if (Resources.Load<TotoRigRefs>("Art/Toto") != null)
            {
                Rig = TotoCharacterBuilder.BuildToto(transform, skinId);
                AnimDriver = gameObject.GetComponent<TotoAnimatorDriver>();
                if (AnimDriver == null) AnimDriver = gameObject.AddComponent<TotoAnimatorDriver>();
                AnimDriver.Initialize(Rig);
            }
            else
            {
                Debug.LogWarning("[HongQuan] Resources/Art/Toto not found; using minimal fallback visual.");
                var mat = ProceduralMeshUtil.GetMaterial("TotoHQFallback", new Color(0.84f, 0.18f, 0.16f));
                ProceduralMeshUtil.CreatePart(transform, "TotoBody", ProceduralMeshUtil.CreateBoxMesh("TotoBody", new Vector3(0.55f, 1.45f, 0.40f)), mat, new Vector3(0f, 0.75f, 0f), Vector3.zero);
            }

            BuildBlockAura();
            CurrentAnimState = HongQuanAnimState.Stance;
        }

        public void ResetVisuals(Vector3 startPos, float startYaw)
        {
            transform.position = new Vector3(startPos.x, 0f, startPos.z);
            transform.rotation = Quaternion.Euler(0f, startYaw, 0f);
            _leanAngle = 0f;
            _hitShakeTimer = 0f;
            CurrentAnimState = HongQuanAnimState.Stance;
            if (_blockAuraGo != null) _blockAuraGo.SetActive(false);
        }

        public void TriggerHitFlash()
        {
            _hitShakeTimer = 0.20f;
        }

        public HQFrameInput PollInput(Camera activeCamera, out bool pausePressed, out bool retryPressed)
        {
            pausePressed = ReadKeyDown(KeyCode.Escape);
            retryPressed = ReadKeyDown(KeyCode.Return) || ReadKeyDown(KeyCode.KeypadEnter);

            Vector2 rawMove = ReadMoveAxes();
            Vector3 worldMove = Vector3.zero;
            if (rawMove.sqrMagnitude > 0.001f)
            {
                Vector3 camFwd = activeCamera != null ? activeCamera.transform.forward : Vector3.forward;
                camFwd.y = 0f;
                if (camFwd.sqrMagnitude < 0.0001f) camFwd = Vector3.forward;
                camFwd.Normalize();
                Vector3 camRight = new Vector3(camFwd.z, 0f, -camFwd.x);
                worldMove = camFwd * rawMove.y + camRight * rawMove.x;
                if (worldMove.sqrMagnitude > 1f) worldMove.Normalize();
            }

            return new HQFrameInput
            {
                MoveX = worldMove.x,
                MoveZ = worldMove.z,
                QuickStepHeld = ReadKeyHeld(KeyCode.LeftShift) || ReadKeyHeld(KeyCode.RightShift),
                LightPressed = ReadKeyDown(KeyCode.J),
                HeavyPressed = ReadKeyDown(KeyCode.K),
                PalmPressed = ReadKeyDown(KeyCode.L),
                BlockPressed = ReadKeyDown(KeyCode.I),
                BlockHeld = ReadKeyHeld(KeyCode.I),
                DodgePressed = ReadKeyDown(KeyCode.Space),
            };
        }

        public void SyncFromSim(HongQuanCombatSim sim, float dt)
        {
            if (sim == null) return;

            // 1. Sync world position (+ micro recoil shake on hit)
            Vector3 pos = new Vector3(sim.PlayerX, 0f, sim.PlayerZ);
            if (_hitShakeTimer > 0f)
            {
                _hitShakeTimer = Mathf.Max(0f, _hitShakeTimer - dt);
                float amp = (_hitShakeTimer / 0.20f) * 0.09f;
                pos.x += Mathf.Sin(Time.unscaledTime * 75f) * amp;
            }
            transform.position = pos;

            // 2. Smooth facing toward movement or Boss during attacks/block
            Vector3 face = new Vector3(sim.PlayerFacingX, 0f, sim.PlayerFacingZ);
            if (face.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(face.normalized, Vector3.up);
                float rotSpeed = (sim.PlayerState == HQPlayerState.Attacking || sim.PlayerState == HQPlayerState.Dodging) ? 26f : 16f;
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-rotSpeed * Mathf.Max(0.001f, dt)));
            }

            // 3. Map simulation animation hint to all 15 HongQuanAnimState clips
            CurrentAnimState = MapAnimState(sim.PlayerAnimHint);

            float targetLean = 0f;
            if (sim.PlayerState == HQPlayerState.Dodging) targetLean = -12f;
            else if (sim.PlayerState == HQPlayerState.Knockback) targetLean = 14f;
            _leanAngle = Mathf.Lerp(_leanAngle, targetLean, 1f - Mathf.Exp(-14f * Mathf.Max(0.001f, dt)));

            float speedRatio = Mathf.Clamp01(sim.PlayerSpeed / HongQuanCombatSim.QuickStepSpeed);
            if (AnimDriver != null)
            {
                AnimDriver.UpdateHongQuanVisuals(CurrentAnimState, speedRatio, _leanAngle, dt);
            }

            // 4. Jade-gold bridging guard visual while holding I (Block)
            bool showBlock = (sim.PlayerState == HQPlayerState.Blocking || sim.IsParryWindowActive);
            if (_blockAuraGo != null)
            {
                if (_blockAuraGo.activeSelf != showBlock) _blockAuraGo.SetActive(showBlock);
                if (showBlock && _blockAuraMat != null)
                {
                    Color col = sim.IsParryWindowActive
                        ? new Color(1.25f, 1.05f, 0.28f, 0.68f) // bright golden parry timing flash!
                        : new Color(0.20f, 0.92f, 0.78f, 0.36f); // steady jade-iron guard
                    if (_blockAuraMat.HasProperty("_BaseColor")) _blockAuraMat.SetColor("_BaseColor", col);
                    _blockAuraMat.color = col;
                }
            }
        }

        private void BuildBlockAura()
        {
            _blockAuraGo = new GameObject("HongQuanBlockShield");
            _blockAuraGo.transform.SetParent(transform, false);
            _blockAuraGo.transform.localPosition = new Vector3(0f, 1.02f, 0.58f);
            _blockAuraGo.transform.localScale = new Vector3(0.95f, 1.05f, 0.24f);

            _blockAuraMesh = ProceduralMeshUtil.CreateFacetedSphere("HQBlockDome", Vector3.one * 0.52f, 12, 8);
            Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            _blockAuraMat = new Material(s);
            Color jade = new Color(0.20f, 0.92f, 0.78f, 0.36f);
            if (_blockAuraMat.HasProperty("_BaseColor")) _blockAuraMat.SetColor("_BaseColor", jade);
            _blockAuraMat.color = jade;
            if (_blockAuraMat.HasProperty("_Surface")) _blockAuraMat.SetFloat("_Surface", 1f);
            _blockAuraMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _blockAuraMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            _blockAuraMat.SetFloat("_ZWrite", 0f);
            _blockAuraMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _blockAuraMat.SetOverrideTag("RenderType", "Transparent");
            _blockAuraMat.renderQueue = 3080;

            _blockAuraGo.AddComponent<MeshFilter>().sharedMesh = _blockAuraMesh;
            var mr = _blockAuraGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _blockAuraMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _blockAuraGo.SetActive(false);
        }

        private static HongQuanAnimState MapAnimState(HQPlayerAnimHint hint)
        {
            switch (hint)
            {
                case HQPlayerAnimHint.Idle: return HongQuanAnimState.Idle;
                case HQPlayerAnimHint.Stance: return HongQuanAnimState.Stance;
                case HQPlayerAnimHint.StepFwd: return HongQuanAnimState.StepFwd;
                case HQPlayerAnimHint.StepBack: return HongQuanAnimState.StepBack;
                case HQPlayerAnimHint.LightPunch1: return HongQuanAnimState.LightPunch1;
                case HQPlayerAnimHint.LightPunch2: return HongQuanAnimState.LightPunch2;
                case HQPlayerAnimHint.HeavyPunch: return HongQuanAnimState.HeavyPunch;
                case HQPlayerAnimHint.PalmStrike: return HongQuanAnimState.PalmStrike;
                case HQPlayerAnimHint.Block: return HongQuanAnimState.Block;
                case HQPlayerAnimHint.Dodge: return HongQuanAnimState.Dodge;
                case HQPlayerAnimHint.ComboFinisher: return HongQuanAnimState.ComboFinisher;
                case HQPlayerAnimHint.Hit: return HongQuanAnimState.Hit;
                case HQPlayerAnimHint.Knockback: return HongQuanAnimState.Knockback;
                case HQPlayerAnimHint.Recover: return HongQuanAnimState.Recover;
                case HQPlayerAnimHint.Victory: return HongQuanAnimState.Victory;
                default: return HongQuanAnimState.Stance;
            }
        }

        private static Vector2 ReadMoveAxes()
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

        private static bool ReadKeyDown(KeyCode kc)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                switch (kc)
                {
                    case KeyCode.J: return kb.jKey.wasPressedThisFrame;
                    case KeyCode.K: return kb.kKey.wasPressedThisFrame;
                    case KeyCode.L: return kb.lKey.wasPressedThisFrame;
                    case KeyCode.I: return kb.iKey.wasPressedThisFrame;
                    case KeyCode.Space: return kb.spaceKey.wasPressedThisFrame;
                    case KeyCode.Escape: return kb.escapeKey.wasPressedThisFrame;
                    case KeyCode.Return: return kb.enterKey.wasPressedThisFrame;
                    case KeyCode.KeypadEnter: return kb.numpadEnterKey.wasPressedThisFrame;
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(kc);
#else
            return false;
#endif
        }

        private static bool ReadKeyHeld(KeyCode kc)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                switch (kc)
                {
                    case KeyCode.I: return kb.iKey.isPressed;
                    case KeyCode.LeftShift: return kb.leftShiftKey.isPressed;
                    case KeyCode.RightShift: return kb.rightShiftKey.isPressed;
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(kc);
#else
            return false;
#endif
        }

        private void OnDestroy()
        {
            if (_blockAuraMesh != null) Destroy(_blockAuraMesh);
            if (_blockAuraMat != null) Destroy(_blockAuraMat);
        }
    }
}
