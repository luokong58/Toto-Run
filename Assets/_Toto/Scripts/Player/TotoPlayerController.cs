// Toto 快跑 - Player input adapter (Input System + legacy fallback) & 3D route placement.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class TotoPlayerController : MonoBehaviour
    {
        public TotoAnimatorDriver animDriver;
        public TotoRigRefs rig;

        private float _footstepAccum;
        private bool _footstepToggle;

        public void BuildVisual(string skinId)
        {
            if (rig != null) Destroy(rig.gameObject);
            rig = TotoCharacterBuilder.BuildToto(transform, skinId);
            if (animDriver == null) animDriver = gameObject.AddComponent<TotoAnimatorDriver>();
            animDriver.Initialize(rig);
        }

        public void PollInput(RunSimulation sim, System.Action onStartOrRetry, System.Action onTogglePause)
        {
            if (PressedEscape())
            {
                if (onTogglePause != null) onTogglePause();
                return;
            }
            if (PressedEnter())
            {
                if (sim.State == GameState.Menu || sim.State == GameState.GameOver)
                {
                    if (onStartOrRetry != null) onStartOrRetry();
                    return;
                }
            }
            if (sim.State != GameState.Playing) return;

            if (PressedLeft()) sim.HandleInput(PlayerAction.MoveLeft);
            if (PressedRight()) sim.HandleInput(PlayerAction.MoveRight);
            if (PressedJump()) sim.HandleInput(PlayerAction.Jump);
            if (PressedSlide()) sim.HandleInput(PlayerAction.Slide);
        }

        public void SyncTransform(RunSimulation sim, RoutePath path, float dt, AudioManager audio)
        {
            if (path == null) return;
            Vec2 pos2, tan2;
            path.Sample(sim.Distance, out pos2, out tan2);
            Vec2 right2 = tan2.Right;
            Vec2 worldXZ = pos2 + right2 * sim.Player.LateralPos;

            transform.position = new Vector3((float)worldXZ.X, sim.Player.Height + 0.04f, (float)worldXZ.Z);
            Vector3 fwd = new Vector3((float)tan2.X, 0f, (float)tan2.Z);
            if (fwd.sqrMagnitude > 1e-6f)
                transform.rotation = Quaternion.LookRotation(fwd.normalized, Vector3.up);

            PlayerAnimState animState = sim.State == GameState.Menu
                ? PlayerAnimState.Idle
                : (sim.State == GameState.GameOver && sim.Player.IsCelebrating
                    ? PlayerAnimState.Celebrate
                    : sim.Player.AnimState);

            float visualDt = sim.State == GameState.Paused ? 0f : dt;
            if (animDriver != null)
            {
                animDriver.UpdateVisuals(
                    animState,
                    sim.Speed,
                    sim.Player.LeanAngle,
                    sim.PowerUps.HasShield,
                    sim.PowerUps.HasMagnet,
                    sim.PowerUps.HasCherryBoost,
                    visualDt);
            }

            // Footstep cadence during Playing grounded run
            if (sim.State == GameState.Playing && sim.Player.IsGrounded && !sim.Player.IsSliding)
            {
                _footstepAccum += dt * (sim.Speed * 0.28f);
                if (_footstepAccum >= 1f)
                {
                    _footstepAccum -= 1f;
                    _footstepToggle = !_footstepToggle;
                    if (audio != null) audio.PlayFootstep(_footstepToggle);
                }
            }
        }

        // Dual input helpers (works seamlessly under Input System, Legacy, or Both!)
        private static bool PressedLeft()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
#else
            return false;
#endif
        }

        private static bool PressedRight()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
#else
            return false;
#endif
        }

        private static bool PressedJump()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Space);
#else
            return false;
#endif
        }

        private static bool PressedSlide()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
#else
            return false;
#endif
        }

        private static bool PressedEscape()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

        private static bool PressedEnter()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#else
            return false;
#endif
        }
    }
}
