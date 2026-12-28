// Toto 快跑 V2.1 - Unified Toto Animator Driver supporting all 49 skeletal clips (Runner + Campus Walk + Badminton + Hong Quan).
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public enum WalkAnimState
    {
        Idle = 0,
        Walk = 10,
        Jog = 11,
        Run = 1,
        Jump = 2,
        Fall = 3,
        Land = 4,
        TurnLeft = 12,
        TurnRight = 13,
        Interact = 14,
        LookAround = 15,
        PhotoPose = 16,
    }

    public enum BadmintonAnimState
    {
        Idle = 17,
        MoveFwd = 18,
        MoveBack = 19,
        MoveLeft = 20,
        MoveRight = 21,
        StartDash = 22,
        Stop = 23,
        Lunge = 24,
        Serve = 25,
        Forehand = 26,
        Backhand = 27,
        Clear = 28,
        Lift = 29,
        Drop = 30,
        Smash = 31,
        NetKill = 32,
        Recover = 33,
    }

    public enum HongQuanAnimState
    {
        Idle = 34,
        Stance = 35,
        StepFwd = 36,
        StepBack = 37,
        LightPunch1 = 38,
        LightPunch2 = 39,
        HeavyPunch = 40,
        PalmStrike = 41,
        Block = 42,
        Dodge = 43,
        ComboFinisher = 44,
        Hit = 45,
        Knockback = 46,
        Recover = 47,
        Victory = 48,
    }

    public sealed class TotoAnimatorDriver : MonoBehaviour
    {
        public TotoRigRefs rig;
        private Animator _animator;
        private float _clock;
        private float _stateTime;
        private PlayerAnimState _currentState;
        private int _clipCount;

        public void Initialize(TotoRigRefs rigRefs)
        {
            rig = rigRefs;
            _animator = rig.GetComponentInChildren<Animator>();
            _clipCount = _animator && _animator.runtimeAnimatorController ? _animator.runtimeAnimatorController.animationClips.Length : 0;
            _stateTime = 0f;
        }

        public void UpdateVisuals(PlayerAnimState state, float runSpeed, float leanAngle, bool hasShield, bool hasMagnet, bool hasCherryBoost, float dt)
        {
            if (!rig || !_animator) return;
            if (_currentState != state) { _stateTime = 0f; _currentState = state; }
            _stateTime += dt;
            _clock += dt;
            int motion = (int)state;
            if (state == PlayerAnimState.Run && runSpeed >= 16f) motion = 8;
            if (state == PlayerAnimState.Hit && _stateTime > 0.32f) motion = 9;
            _animator.SetInteger("AnimState", motion);
            _animator.SetFloat("RunSpeed", Mathf.Clamp(runSpeed / (motion == 8 ? 16f : 11f), 0.95f, 1.4f));
            rig.transform.localRotation = Quaternion.Euler(0f, 0f, leanAngle);
            string mood = motion switch { 2 or 3 => "Surprise", 6 => "Hit", 9 => "Tired", 7 => "Celebrate", 1 or 8 => "Happy", _ => "" };
            UpdateExpression(mood, dt);
            Aura(rig.shieldAura, hasShield, dt, 60f);
            Aura(rig.magnetRing, hasMagnet, dt, -180f);
            Aura(rig.boostGlow, hasCherryBoost, dt, 155f);
        }

        public void UpdateWalkVisuals(WalkAnimState state, float speedRatio, float leanAngle, float dt)
        {
            if (!rig || !_animator) return;
            _clock += dt;
            int motion = (int)state;
            if (_clipCount < 17 && motion >= 10)
            {
                motion = state switch
                {
                    WalkAnimState.Walk or WalkAnimState.Jog => 1,
                    WalkAnimState.Interact or WalkAnimState.PhotoPose => 7,
                    _ => 0,
                };
            }
            _animator.SetInteger("AnimState", motion);
            float playback = state == WalkAnimState.Walk
                ? Mathf.Clamp(0.65f + speedRatio * 0.55f, 0.55f, 1.3f)
                : (state == WalkAnimState.Jog ? Mathf.Clamp(0.85f + speedRatio * 0.45f, 0.75f, 1.4f) : 1.0f);
            _animator.SetFloat("RunSpeed", playback);
            rig.transform.localRotation = Quaternion.Euler(0f, 0f, leanAngle);

            string mood = state switch
            {
                WalkAnimState.Jump or WalkAnimState.Fall => "Surprise",
                WalkAnimState.Interact or WalkAnimState.PhotoPose => "Celebrate",
                WalkAnimState.Walk or WalkAnimState.Jog or WalkAnimState.Run => "Happy",
                _ => "",
            };
            UpdateExpression(mood, dt);
            DisableAuras(dt);
        }

        public void UpdateBadmintonVisuals(BadmintonAnimState state, float speedRatio, float leanAngle, float dt, bool celebrating = false)
        {
            if (!rig || !_animator) return;
            _clock += dt;
            int motion = celebrating ? 7 : (int)state;
            if (!celebrating && _clipCount < 34)
                motion = speedRatio > 0.25f ? 1 : 0;
            _animator.SetInteger("AnimState", motion);
            _animator.SetFloat("RunSpeed", Mathf.Clamp(0.85f + speedRatio * 0.65f, 0.8f, 1.55f));
            rig.transform.localRotation = Quaternion.Euler(0f, 0f, leanAngle);
            string mood = celebrating ? "Celebrate" : state switch
            {
                BadmintonAnimState.Smash or BadmintonAnimState.NetKill => "Surprise",
                BadmintonAnimState.Forehand or BadmintonAnimState.Backhand or BadmintonAnimState.Serve => "Happy",
                _ => "",
            };
            UpdateExpression(mood, dt);
            DisableAuras(dt);
        }

        public void UpdateHongQuanVisuals(HongQuanAnimState state, float speedRatio, float leanAngle, float dt)
        {
            if (!rig || !_animator) return;
            _clock += dt;
            int motion = (int)state;
            if (_clipCount < 49)
            {
                motion = state switch
                {
                    HongQuanAnimState.Victory => 7,
                    HongQuanAnimState.Hit or HongQuanAnimState.Knockback => 6,
                    HongQuanAnimState.StepFwd or HongQuanAnimState.StepBack => 1,
                    _ => 0,
                };
            }
            _animator.SetInteger("AnimState", motion);
            _animator.SetFloat("RunSpeed", Mathf.Clamp(0.95f + speedRatio * 0.45f, 0.9f, 1.45f));
            rig.transform.localRotation = Quaternion.Euler(0f, 0f, leanAngle);
            string mood = state switch
            {
                HongQuanAnimState.Hit or HongQuanAnimState.Knockback => "Hit",
                HongQuanAnimState.Victory => "Celebrate",
                HongQuanAnimState.HeavyPunch or HongQuanAnimState.ComboFinisher or HongQuanAnimState.PalmStrike => "Surprise",
                HongQuanAnimState.Stance => "Happy",
                _ => "",
            };
            UpdateExpression(mood, dt);
            DisableAuras(dt);
        }

        private void DisableAuras(float dt)
        {
            Aura(rig.shieldAura, false, dt, 0f);
            Aura(rig.magnetRing, false, dt, 0f);
            Aura(rig.boostGlow, false, dt, 0f);
        }

        private void UpdateExpression(string mood, float dt)
        {
            if (!rig.face) return;
            var mesh = rig.face.sharedMesh;
            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                string key = mesh.GetBlendShapeName(i);
                float amount = key.EndsWith("Blink") ? Mathf.Clamp01(1f - Mathf.Abs(_clock % 3.76f - 3.6f) * 12f)
                    : (mood != "" && key.EndsWith(mood) ? 1f : 0f);
                rig.face.SetBlendShapeWeight(i, Mathf.MoveTowards(rig.face.GetBlendShapeWeight(i), amount * 100f, dt * 1080f));
            }
        }

        static void Aura(GameObject go, bool active, float dt, float speed)
        {
            if (!go) return;
            if (go.activeSelf != active) { go.SetActive(active); go.transform.localScale = Vector3.one * 0.32f; }
            if (!active) return;
            go.transform.localScale = Vector3.MoveTowards(go.transform.localScale, Vector3.one, dt * 6f);
            go.transform.Rotate(0f, dt * speed, 0f);
        }
    }
}
