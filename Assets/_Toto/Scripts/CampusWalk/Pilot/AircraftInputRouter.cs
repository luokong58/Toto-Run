// Toto 快跑 V2.4 - Dual-backend aviation input router (New Input System + Legacy Input Manager + mouse look-around).
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class AircraftInputRouter : MonoBehaviour
    {
        public FlightControlInput CurrentControl { get; private set; }
        public bool CycleCameraPressed { get; private set; }
        public bool ToggleAssistPressed { get; private set; }
        public bool PausePressed { get; private set; }
        public bool SpacePressedThisFrame { get; private set; }

        public float LookYawOffset { get; private set; }
        public float LookPitchOffset { get; private set; }
        public bool IsDraggingLook { get; private set; }

        private float _lookIdleTimer;
        private bool _hasSimulatedInput;
        private FlightControlInput _simulatedInput;

        public void SetSimulatedInput(FlightControlInput? overrideInput)
        {
            if (overrideInput.HasValue)
            {
                _hasSimulatedInput = true;
                _simulatedInput = overrideInput.Value;
            }
            else
            {
                _hasSimulatedInput = false;
            }
        }

        public void ResetLookOffset()
        {
            LookYawOffset = 0f;
            LookPitchOffset = 0f;
            IsDraggingLook = false;
            _lookIdleTimer = 0f;
        }

        public void Sample(float dt, bool inputBlocked, GameSettingsData settings)
        {
            PausePressed = ReadEscapePressed();
            CycleCameraPressed = false;
            ToggleAssistPressed = false;
            SpacePressedThisFrame = false;

            if (_hasSimulatedInput)
            {
                CurrentControl = _simulatedInput;
                return;
            }

            if (inputBlocked)
            {
                CurrentControl = new FlightControlInput();
                IsDraggingLook = false;
                return;
            }

            float throttleDelta = 0f;
            if (ReadKeyHeld(KeyId.W)) throttleDelta += 1f;
            if (ReadKeyHeld(KeyId.S)) throttleDelta -= 1f;

            float yaw = 0f;
            if (ReadKeyHeld(KeyId.A)) yaw -= 1f;
            if (ReadKeyHeld(KeyId.D)) yaw += 1f;

            // Aviation pitch: DownArrow pulls nose UP (+1), UpArrow pushes nose DOWN (-1)
            float pitch = 0f;
            if (ReadKeyHeld(KeyId.Down)) pitch += 1f;
            if (ReadKeyHeld(KeyId.Up)) pitch -= 1f;

            float roll = 0f;
            if (ReadKeyHeld(KeyId.Left)) roll -= 1f;
            if (ReadKeyHeld(KeyId.Right)) roll += 1f;

            bool gearPressed = ReadKeyDown(KeyId.G);
            bool brakeHeld = ReadKeyHeld(KeyId.Space);
            SpacePressedThisFrame = ReadKeyDown(KeyId.Space);
            CycleCameraPressed = ReadKeyDown(KeyId.V);
            ToggleAssistPressed = ReadKeyDown(KeyId.H);

            CurrentControl = new FlightControlInput
            {
                ThrottleDelta = throttleDelta,
                YawInput = yaw,
                PitchInput = pitch,
                RollInput = roll,
                ToggleGearPressed = gearPressed,
                BrakeHeld = brakeHeld,
            };

            UpdateMouseLook(dt, settings);
        }

        private void UpdateMouseLook(float dt, GameSettingsData settings)
        {
            float sens = settings != null ? settings.MouseSensitivity : 1.0f;
            bool invertY = settings != null && settings.InvertCameraY;
            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            bool dragging;
            Vector2 delta = ReadMouseLookDelta(pointerOverUi, out dragging);
            IsDraggingLook = dragging;

            if (dragging)
            {
                _lookIdleTimer = 0f;
                LookYawOffset = Mathf.Clamp(LookYawOffset + delta.x * 0.24f * sens, -115f, 115f);
                LookPitchOffset = Mathf.Clamp(LookPitchOffset + (invertY ? 1f : -1f) * delta.y * 0.20f * sens, -36f, 44f);
            }
            else if (dt > 0f)
            {
                _lookIdleTimer += dt;
                if (_lookIdleTimer > 2.0f)
                {
                    float recenter = 1f - Mathf.Exp(-3.2f * dt);
                    LookYawOffset = Mathf.Lerp(LookYawOffset, 0f, recenter);
                    LookPitchOffset = Mathf.Lerp(LookPitchOffset, 0f, recenter);
                    if (Mathf.Abs(LookYawOffset) < 0.1f) LookYawOffset = 0f;
                    if (Mathf.Abs(LookPitchOffset) < 0.1f) LookPitchOffset = 0f;
                }
            }
        }

        private enum KeyId
        {
            W, S, A, D, Up, Down, Left, Right, G, Space, V, H
        }

        private static bool ReadKeyHeld(KeyId key)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                switch (key)
                {
                    case KeyId.W: return kb.wKey.isPressed;
                    case KeyId.S: return kb.sKey.isPressed;
                    case KeyId.A: return kb.aKey.isPressed;
                    case KeyId.D: return kb.dKey.isPressed;
                    case KeyId.Up: return kb.upArrowKey.isPressed;
                    case KeyId.Down: return kb.downArrowKey.isPressed;
                    case KeyId.Left: return kb.leftArrowKey.isPressed;
                    case KeyId.Right: return kb.rightArrowKey.isPressed;
                    case KeyId.G: return kb.gKey.isPressed;
                    case KeyId.Space: return kb.spaceKey.isPressed;
                    case KeyId.V: return kb.vKey.isPressed;
                    case KeyId.H: return kb.hKey.isPressed;
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(ToKeyCode(key));
#else
            return false;
#endif
        }

        private static bool ReadKeyDown(KeyId key)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                switch (key)
                {
                    case KeyId.W: return kb.wKey.wasPressedThisFrame;
                    case KeyId.S: return kb.sKey.wasPressedThisFrame;
                    case KeyId.A: return kb.aKey.wasPressedThisFrame;
                    case KeyId.D: return kb.dKey.wasPressedThisFrame;
                    case KeyId.Up: return kb.upArrowKey.wasPressedThisFrame;
                    case KeyId.Down: return kb.downArrowKey.wasPressedThisFrame;
                    case KeyId.Left: return kb.leftArrowKey.wasPressedThisFrame;
                    case KeyId.Right: return kb.rightArrowKey.wasPressedThisFrame;
                    case KeyId.G: return kb.gKey.wasPressedThisFrame;
                    case KeyId.Space: return kb.spaceKey.wasPressedThisFrame;
                    case KeyId.V: return kb.vKey.wasPressedThisFrame;
                    case KeyId.H: return kb.hKey.wasPressedThisFrame;
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(ToKeyCode(key));
#else
            return false;
#endif
        }

        private static bool ReadEscapePressed()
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

        private static Vector2 ReadMouseLookDelta(bool pointerOverUi, out bool dragging)
        {
            dragging = false;
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m != null)
            {
                bool rightHeld = m.rightButton.isPressed;
                bool leftHeld = !pointerOverUi && m.leftButton.isPressed;
                if (rightHeld || leftHeld)
                {
                    dragging = true;
                    return m.delta.ReadValue();
                }
                return Vector2.zero;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            bool r = Input.GetMouseButton(1);
            bool l = !pointerOverUi && Input.GetMouseButton(0);
            if (r || l)
            {
                dragging = true;
                return new Vector2(Input.GetAxis("Mouse X") * 12f, Input.GetAxis("Mouse Y") * 12f);
            }
#endif
            return Vector2.zero;
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        private static KeyCode ToKeyCode(KeyId key)
        {
            switch (key)
            {
                case KeyId.W: return KeyCode.W;
                case KeyId.S: return KeyCode.S;
                case KeyId.A: return KeyCode.A;
                case KeyId.D: return KeyCode.D;
                case KeyId.Up: return KeyCode.UpArrow;
                case KeyId.Down: return KeyCode.DownArrow;
                case KeyId.Left: return KeyCode.LeftArrow;
                case KeyId.Right: return KeyCode.RightArrow;
                case KeyId.G: return KeyCode.G;
                case KeyId.Space: return KeyCode.Space;
                case KeyId.V: return KeyCode.V;
                case KeyId.H: return KeyCode.H;
                default: return KeyCode.None;
            }
        }
#endif
    }
}
