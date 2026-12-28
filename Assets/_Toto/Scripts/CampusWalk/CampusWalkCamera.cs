// Toto 快跑 V2.0 - Third-person / First-person Campus Walk camera with smooth orbit, zoom & wall collision.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class CampusWalkCamera : MonoBehaviour
    {
        public Transform target;
        public float yaw;
        public float pitch = 16f;
        public float heightOffset = 1.55f;
        public float distance = 5.5f;
        public bool isFirstPerson = false;
        public bool photoMode = false;
        public bool inputBlocked = false;
        public bool DoorInReach;

        private float _curDist = 5.5f;
        private Vector3 _smoothFocus;
        private bool _initialized;
        private CampusWalkController _walker;
        public bool CloseView { get; private set; }

        private void SetCloseView(bool close)
        {
            if (close == CloseView) return;
            CloseView = close;
            if (_walker) _walker.SetVisualVisibility(!isFirstPerson && !close);
        }

        public void Initialize(Transform followTarget, float initialYaw, GameSettingsData settings)
        {
            SetCloseView(false);
            target = followTarget;
            _walker = target ? target.GetComponent<CampusWalkController>() : null;
            yaw = initialYaw;
            pitch = 16f;
            if (settings != null) distance = Mathf.Clamp(settings.WalkCameraDistance, 2.5f, 11.0f);
            _curDist = distance;
            _smoothFocus = target != null ? target.position + Vector3.up * heightOffset : Vector3.zero;
            _initialized = true;
            ApplyCameraTransform(1f, settings);
        }

        public void TogglePerspective(CampusWalkController walkCtrl)
        {
            isFirstPerson = !isFirstPerson;
            if (walkCtrl != null) walkCtrl.SetVisualVisibility(!isFirstPerson && !CloseView);
        }

        public void SetPhotoMode(bool active, CampusWalkController walkCtrl)
        {
            photoMode = active;
            if (active) SetCloseView(false);
            if (active && isFirstPerson)
            {
                isFirstPerson = false;
                if (walkCtrl != null) walkCtrl.SetVisualVisibility(true);
            }
            if (active && target != null)
            {
                // Frame Toto cleanly from front-3/4 angle for campus photography!
                yaw = target.eulerAngles.y + 158f;
                pitch = 10f;
                distance = 3.8f;
            }
        }

        public void TickCamera(float dt, GameSettingsData settings)
        {
            if (target == null) return;
            if (!_initialized) Initialize(target, target.eulerAngles.y, settings);
            if (dt <= 0f) return;

            float sens = settings != null ? settings.MouseSensitivity : 1.0f;
            bool invertY = settings != null && settings.InvertCameraY;
            float camSpeed = settings != null ? settings.WalkCameraSpeed : 1.0f;

            if (!inputBlocked)
            {
                Vector2 look = ReadMouseLookDelta();
                float scroll = ReadMouseScroll();
                float keyYaw = DoorInReach ? 0 : ReadKeyboardYaw();

                yaw += look.x * 0.22f * sens + keyYaw * 95f * camSpeed * dt;
                pitch += (invertY ? 1f : -1f) * look.y * 0.18f * sens;
                pitch = Mathf.Clamp(pitch, isFirstPerson ? -50f : -12f, isFirstPerson ? 65f : 68f);

                if (Mathf.Abs(scroll) > 0.001f && !isFirstPerson)
                {
                    distance = Mathf.Clamp(distance - scroll * 0.85f, 2.5f, 11.0f);
                    if (settings != null && !photoMode) settings.WalkCameraDistance = distance;
                }
                else if (settings != null && !photoMode)
                {
                    distance = Mathf.Clamp(settings.WalkCameraDistance, 2.5f, 11.0f);
                }

                // In photo mode, allow Q/E or up/down height offset adjustment
                if (photoMode)
                {
                    float dh = ReadPhotoHeightDelta();
                    heightOffset = Mathf.Clamp(heightOffset + dh * 1.6f * dt, 0.6f, 2.8f);
                }
                else
                {
                    heightOffset = Mathf.Lerp(heightOffset, 1.55f, dt * 6f);
                }
            }

            ApplyCameraTransform(dt, settings);
        }

        private void ApplyCameraTransform(float dt, GameSettingsData settings)
        {
            float camSpeed = settings != null ? settings.WalkCameraSpeed : 1.0f;
            float smooth = 1f - Mathf.Exp(-14f * camSpeed * dt);
            Vector3 desiredFocus = target.position + Vector3.up * (isFirstPerson ? 1.52f : heightOffset);
            var pivot=target.position+Vector3.up*1.45f;
            var nextFocus=Vector3.Lerp(_smoothFocus, desiredFocus, smooth);
            // Clamp the pivot before orbiting to avoid sweeping through a lintel or a slab.
            var offset=nextFocus-pivot;
            if(offset.magnitude>.01f && Physics.SphereCast(pivot,.115f,offset.normalized,out var limit,offset.magnitude,1<<26,QueryTriggerInteraction.Ignore))
                nextFocus=pivot+offset.normalized*Mathf.Max(0,limit.distance-.034f);
            _smoothFocus=nextFocus;

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            if (isFirstPerson && !photoMode)
            {
                SetCloseView(false);
                transform.position = _smoothFocus;
                if(!Physics.SphereCast(_smoothFocus,.125f,rot*Vector3.forward,out _,.18f,1<<26,QueryTriggerInteraction.Ignore))
                    transform.position+=rot*Vector3.forward*.13f;
                transform.rotation = rot;
                return;
            }

            Vector3 backDir = rot * Vector3.back;
            float safeDist = distance;

            // SphereCast collision detection against walls, buildings (layer 26), and environment colliders
            int mask = (1<<26); // exclude IgnoreRaycast
            RaycastHit hit;
            if (Physics.SphereCast(_smoothFocus, 0.30f, backDir, out hit, distance, mask, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(target))
                    safeDist = Mathf.Clamp(hit.distance - 0.10f, 0.065f, distance);
            }

            _curDist = Mathf.Min(safeDist,Mathf.Lerp(_curDist, safeDist, 1f - Mathf.Exp(-12f * dt)));
            Vector3 finalPos = _smoothFocus + backDir * _curDist;
            if (finalPos.y < 0.35f) finalPos.y = 0.35f;

            transform.position = finalPos;
            // In a narrow doorway the wall can pin the camera against Toto's head.
            // Hide the rig until clear of the wall, with hysteresis to avoid flicker.
            float clearance = Vector3.Distance(finalPos, pivot);
            SetCloseView(!photoMode && clearance < (CloseView ? 2.43f : 2.17f));
            transform.LookAt(_smoothFocus);
            if (!photoMode && !CloseView)
            {
                float lift = Mathf.SmoothStep(0f, 10f, Mathf.InverseLerp(4.5f, 2.2f, clearance));
                transform.Rotate(-lift, 0f, 0f, Space.Self);
            }
        }

        private static Vector2 ReadMouseLookDelta()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m != null)
            {
                bool locked = Cursor.lockState == CursorLockMode.Locked;
                if (locked || m.rightButton.isPressed || m.leftButton.isPressed)
                    return m.delta.ReadValue();
                return Vector2.zero;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Cursor.lockState == CursorLockMode.Locked || Input.GetMouseButton(0) || Input.GetMouseButton(1))
                return new Vector2(Input.GetAxis("Mouse X") * 12f, Input.GetAxis("Mouse Y") * 12f);
#endif
            return Vector2.zero;
        }

        private static float ReadMouseScroll()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m != null) return m.scroll.ReadValue().y / 120f;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mouseScrollDelta.y;
#else
            return 0f;
#endif
        }

        private static float ReadKeyboardYaw()
        {
            float v = 0f;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.qKey.isPressed) v -= 1f;
                if (kb.eKey.isPressed) v += 1f;
            }
#endif
            return v;
        }

        private static float ReadPhotoHeightDelta()
        {
            float v = 0f;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.rKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
                if (kb.fKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
            }
#endif
            return v;
        }
    }
}
