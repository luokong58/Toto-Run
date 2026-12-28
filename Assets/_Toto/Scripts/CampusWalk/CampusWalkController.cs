// Toto 快跑 V2.0 - Dedicated Campus Walk 3D free-exploration player controller (decoupled from RunnerController).
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class CampusWalkController : MonoBehaviour
    {
        public CampusInteriorStreamingSystem Interiors {get;set;}
        public float walkSpeed = 3.6f;
        public float jogSpeed = 7.0f;
        public float accel = 18.0f;
        public float decel = 22.0f;
        public float turnRateDeg = 540.0f;
        public float jumpVelocity = 6.2f;
        public float gravity = -19.5f;

        public CharacterController Controller { get; private set; }
        public TotoRigRefs Rig { get; private set; }
        public TotoAnimatorDriver AnimDriver { get; private set; }
        public WalkAnimState CurrentAnimState { get; private set; }
        public float CurrentSpeed { get { return _horizVel.magnitude; } }
        public bool IsGrounded { get { return _grounded; } }
        public bool IsJogging { get; private set; }
        public bool MovementLocked { get; set; }
        public bool PhotoPoseActive { get; set; }

        private CampusMapData _map;
        private AudioManager _audio;
        private Vector3 _horizVel;
        private float _velY;
        private bool _grounded = true;
        private bool _wasGrounded = true;
        private float _landTimer;
        private float _interactTimer;
        private float _idleTimer;
        private float _footstepAccum;
        private bool _footstepToggle;
        private float _turnDelta;
        private float _leanAngle;
        private Vector3 _lastSafeInsidePos;

        public void Initialize(CampusMapData map, string skinId, Vector3 spawnPos, float spawnYaw, AudioManager audio)
        {
            _map = map;
            _audio = audio;

            Controller = gameObject.GetComponent<CharacterController>();
            if (Controller == null) Controller = gameObject.AddComponent<CharacterController>();
            Controller.radius = 0.42f;
            Controller.height = 1.72f;
            Controller.center = new Vector3(0f, 0.88f, 0f);
            Controller.stepOffset = 0.42f;
            Controller.slopeLimit = 45f;
            Controller.skinWidth = 0.05f;

            if (Rig != null) Destroy(Rig.gameObject);
            Rig = TotoCharacterBuilder.BuildToto(transform, skinId);
            AnimDriver = gameObject.GetComponent<TotoAnimatorDriver>();
            if (AnimDriver == null) AnimDriver = gameObject.AddComponent<TotoAnimatorDriver>();
            AnimDriver.Initialize(Rig);

            Teleport(spawnPos, spawnYaw);
        }

        public void Teleport(Vector3 pos, float yaw)
        {
            if (Controller != null) Controller.enabled = false;
            transform.position = new Vector3(pos.x, Mathf.Max(0.05f, pos.y), pos.z);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            _horizVel = Vector3.zero;
            _velY = 0f;
            _grounded = true;
            _wasGrounded = true;
            _lastSafeInsidePos = transform.position;
            if (Controller != null) Controller.enabled = true;
        }

        public void TriggerInteract()
        {
            _interactTimer = 1.15f;
            _idleTimer = 0f;
            if (_audio != null) _audio.PlaySfx("sfx_special", 0.7f);
        }

        public void SetVisualVisibility(bool visible)
        {
            if (Rig == null) return;
            foreach (var r in Rig.GetComponentsInChildren<Renderer>(true))
                r.enabled = visible;
        }

        public void TickMovement(Transform cameraTransform, float dt, Vector2? syntheticInput = null, bool? syntheticJog = null, bool syntheticJump = false)
        {
            if (dt <= 0f || Controller == null) return;
            if (dt > 0.05f) dt = 0.05f;

            if (_landTimer > 0f) _landTimer -= dt;
            if (_interactTimer > 0f) _interactTimer -= dt;

            Vector2 moveIn = MovementLocked ? Vector2.zero : (syntheticInput ?? ReadMoveAxis());
            bool wantJog = !MovementLocked && (syntheticJog ?? ReadJogHeld());
            bool wantJump = !MovementLocked && (syntheticJump || ReadJumpPressed());
            if (moveIn.sqrMagnitude > 1f) moveIn.Normalize();

            // Convert WASD input into camera-relative horizontal 8-direction vector
            Vector3 camFwd = cameraTransform != null ? cameraTransform.forward : transform.forward;
            camFwd.y = 0f;
            if (camFwd.sqrMagnitude < 1e-5f) camFwd = Vector3.forward;
            camFwd.Normalize();
            Vector3 camRight = new Vector3(camFwd.z, 0f, -camFwd.x);
            Vector3 desiredDir = camFwd * moveIn.y + camRight * moveIn.x;
            float inputMag = Mathf.Clamp01(desiredDir.magnitude);
            if (inputMag > 0.01f) desiredDir /= inputMag;

            IsJogging = wantJog && inputMag > 0.1f;
            float targetSpeed = (IsJogging ? jogSpeed : walkSpeed) * inputMag;
            Vector3 targetVel = desiredDir * targetSpeed;
            float rate = inputMag > 0.05f ? accel : decel;
            _horizVel = Vector3.MoveTowards(_horizVel, targetVel, rate * dt);

            // Smooth character facing aligned with movement direction
            _turnDelta = 0f;
            if (inputMag > 0.08f && _interactTimer <= 0f)
            {
                Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
                float signedAngle = Vector3.SignedAngle(transform.forward, desiredDir, Vector3.up);
                _turnDelta = signedAngle;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnRateDeg * dt);
            }
            _leanAngle = Mathf.Lerp(_leanAngle, Mathf.Clamp(-_turnDelta * 0.14f, -10f, 10f), dt * 8f);

            // Single-jump & gravity (strictly no double/infinite jump!)
            if (_grounded && _velY < 0f) _velY = -2.0f;
            if (wantJump && _grounded)
            {
                _velY = jumpVelocity;
                _grounded = false;
                _idleTimer = 0f;
                if (_audio != null) _audio.PlaySfx("sfx_jump", 0.7f);
            }
            _velY += gravity * dt;

            Vector3 prevPos = transform.position;
            Vector3 motion = (_horizVel + Vector3.up * _velY) * dt;
            CollisionFlags flags = Controller.Move(motion);
            bool hitFloor = (flags & CollisionFlags.Below) != 0 || transform.position.y <= 0.06f;

            // Keep grounded smoothly on flat campus terrain even when ground mesh has subtle offsets
            if (transform.position.y < 0.04f && _velY <= 0f)
            {
                Controller.enabled = false;
                transform.position = new Vector3(transform.position.x, 0.04f, transform.position.z);
                Controller.enabled = true;
                hitFloor = true;
                _velY = 0f;
            }

            _wasGrounded = _grounded;
            _grounded = hitFloor;
            if (!_wasGrounded && _grounded)
            {
                _landTimer = 0.16f;
                if (_audio != null) _audio.PlaySfx("sfx_land", 0.55f);
            }

            // Strict campus boundary & building interior safety guard
            EnforceCampusBoundary(prevPos);

            // Compute animation state & drive unified Toto rig
            float spd = _horizVel.magnitude;
            if (spd < 0.15f && _grounded && !PhotoPoseActive && _interactTimer <= 0f)
                _idleTimer += dt;
            else
                _idleTimer = 0f;

            if (PhotoPoseActive)
                CurrentAnimState = WalkAnimState.PhotoPose;
            else if (_interactTimer > 0f)
                CurrentAnimState = WalkAnimState.Interact;
            else if (!_grounded)
                CurrentAnimState = _velY > 0.5f ? WalkAnimState.Jump : WalkAnimState.Fall;
            else if (_landTimer > 0f && spd < 0.5f)
                CurrentAnimState = WalkAnimState.Land;
            else if (spd > walkSpeed * 1.28f)
                CurrentAnimState = WalkAnimState.Jog;
            else if (spd > 0.25f)
                CurrentAnimState = WalkAnimState.Walk;
            else if (Mathf.Abs(_turnDelta) > 25f)
                CurrentAnimState = _turnDelta < 0f ? WalkAnimState.TurnLeft : WalkAnimState.TurnRight;
            else if (_idleTimer > 4.5f)
                CurrentAnimState = WalkAnimState.LookAround;
            else
                CurrentAnimState = WalkAnimState.Idle;

            if (AnimDriver != null)
            {
                float ratio = Mathf.Clamp01(spd / Mathf.Max(0.1f, IsJogging ? jogSpeed : walkSpeed));
                AnimDriver.UpdateWalkVisuals(CurrentAnimState, ratio, _leanAngle, dt);
            }

            // Footstep cadence during grounded Walk / Jog
            if (_grounded && spd > 0.45f && !MovementLocked)
            {
                _footstepAccum += dt * (spd * 0.44f);
                if (_footstepAccum >= 1f)
                {
                    _footstepAccum -= 1f;
                    _footstepToggle = !_footstepToggle;
                    if (_audio != null) _audio.PlayFootstep(_footstepToggle);
                }
            }
        }

        private void EnforceCampusBoundary(Vector3 prevPos)
        {
            if (_map == null || _map.Boundary == null || _map.Boundary.Count < 3) return;
            Vec2 p = new Vec2(transform.position.x, transform.position.z);
            bool inside = Geometry2D.PointInPolygon(p, _map.Boundary);
            bool insideBldg = false;
            for (int i = 0; i < _map.Buildings.Count; i++)
            {
                var b = _map.Buildings[i];
                if (b.CampusPart == "south" || b.Footprint.Count < 3) continue;
                if (Geometry2D.SignedDistanceToPolygon(p, b.Footprint) < 0.45 && !(Interiors && Interiors.Admits(b.Id,transform.position)))
                {
                    insideBldg = true;
                    break;
                }
            }

            if (inside && !insideBldg)
            {
                _lastSafeInsidePos = transform.position;
            }
            else
            {
                // Revert cleanly without penetrating wall or building footprint
                Controller.enabled = false;
                Vector3 fallback = Geometry2D.PointInPolygon(new Vec2(prevPos.x, prevPos.z), _map.Boundary)
                    ? new Vector3(prevPos.x, transform.position.y, prevPos.z)
                    : _lastSafeInsidePos;
                transform.position = fallback;
                Controller.enabled = true;
                _horizVel = Vector3.zero;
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

        private static bool ReadJogHeld()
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

        private static bool ReadJumpPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Space);
#else
            return false;
#endif
        }
    }
}
