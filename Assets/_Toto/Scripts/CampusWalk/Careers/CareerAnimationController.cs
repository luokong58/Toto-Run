// Toto 快跑 V2.4 - CareerAnimationController: drives Pilot (49..55) & Police (56..61) clips on Toto's existing Animator with clean fallback.
using UnityEngine;

namespace Toto.Runtime
{
    public enum PilotAnimState
    {
        WalkToPlane = 49,
        Board = 50,
        SeatedIdle = 51,
        OperateInstruments = 52,
        ControlYoke = 53,
        Celebrate = 54,
        Disembark = 55,
    }

    public enum PoliceAnimState
    {
        PatrolIdle = 56,
        Salute = 57,
        Investigate = 58,
        AimFire = 59,
        TackleArrest = 60,
        Victory = 61,
    }

    public sealed class CareerAnimationController : MonoBehaviour
    {
        public TotoRigRefs Rig { get; private set; }
        public int CurrentAnimState { get; private set; }

        private Animator _animator;
        private int _clipCount;
        private float _clock;

        public void Bind(TotoRigRefs rig)
        {
            Rig = rig;
            _animator = rig != null ? rig.GetComponentInChildren<Animator>() : null;
            _clipCount = _animator != null && _animator.runtimeAnimatorController != null
                ? _animator.runtimeAnimatorController.animationClips.Length
                : 0;
        }

        public void UpdatePilot(PilotAnimState state, float speedRatio, float bankAngle, float dt)
        {
            if (Rig == null || _animator == null) return;
            _clock += dt;
            int motion = (int)state;
            if (_clipCount < 56)
            {
                motion = state switch
                {
                    PilotAnimState.WalkToPlane => 10,
                    PilotAnimState.Celebrate => 7,
                    PilotAnimState.OperateInstruments => 14,
                    _ => 0,
                };
            }
            CurrentAnimState = motion;
            _animator.SetInteger("AnimState", motion);
            _animator.SetFloat("RunSpeed", Mathf.Clamp(0.85f + speedRatio * 0.45f, 0.8f, 1.35f));
            Rig.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(bankAngle * 0.25f, -12f, 12f));

            string mood = state switch
            {
                PilotAnimState.Celebrate => "Celebrate",
                PilotAnimState.ControlYoke or PilotAnimState.WalkToPlane => "Happy",
                _ => "",
            };
            UpdateExpression(mood, dt);
        }

        public void UpdatePolice(PoliceAnimState state, float speedRatio, float leanAngle, float dt, bool moving = false, bool sprinting = false)
        {
            if (Rig == null || _animator == null) return;
            _clock += dt;

            int motion;
            if (moving && state == PoliceAnimState.PatrolIdle)
            {
                motion = sprinting ? 1 : 10; // Reuse crisp Run (1) / Walk (10) while patrolling or sprinting!
            }
            else
            {
                motion = (int)state;
                if (_clipCount < 62)
                {
                    motion = state switch
                    {
                        PoliceAnimState.Victory or PoliceAnimState.Salute => 7,
                        PoliceAnimState.Investigate or PoliceAnimState.TackleArrest => 14,
                        PoliceAnimState.AimFire => 41,
                        _ => 0,
                    };
                }
            }

            CurrentAnimState = motion;
            _animator.SetInteger("AnimState", motion);
            _animator.SetFloat("RunSpeed", Mathf.Clamp(0.85f + speedRatio * 0.60f, 0.8f, 1.50f));
            Rig.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(leanAngle, -12f, 12f));

            string mood = state switch
            {
                PoliceAnimState.Victory or PoliceAnimState.Salute => "Celebrate",
                PoliceAnimState.AimFire or PoliceAnimState.TackleArrest => "Surprise",
                PoliceAnimState.PatrolIdle => "Happy",
                _ => "",
            };
            UpdateExpression(mood, dt);
        }

        private void UpdateExpression(string mood, float dt)
        {
            if (Rig == null || Rig.face == null) return;
            var mesh = Rig.face.sharedMesh;
            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                string key = mesh.GetBlendShapeName(i);
                float amount = key.EndsWith("Blink") ? Mathf.Clamp01(1f - Mathf.Abs(_clock % 3.76f - 3.6f) * 12f)
                    : (mood != "" && key.EndsWith(mood) ? 1f : 0f);
                Rig.face.SetBlendShapeWeight(i, Mathf.MoveTowards(Rig.face.GetBlendShapeWeight(i), amount * 100f, dt * 1080f));
            }
        }
    }
}
