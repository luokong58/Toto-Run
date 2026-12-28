// Toto 快跑 - player movement, lane switching, jump/slide state machine & input buffering (engine independent).
using System;

namespace Toto.Sim
{
    public enum PlayerAnimState
    {
        Idle = 0,
        Run = 1,
        Jump = 2,
        Fall = 3,
        Land = 4,
        Slide = 5,
        Hit = 6,
        Celebrate = 7,
    }

    public enum PlayerAction
    {
        None = 0,
        MoveLeft = 1,
        MoveRight = 2,
        Jump = 3,
        Slide = 4,
    }

    public sealed class PlayerState
    {
        public int Lane { get; private set; }             // target lane: -1, 0, 1
        public float LateralPos { get; private set; }     // current lateral offset in meters
        public float Height { get; private set; }         // feet Y in meters (>= 0)
        public float VerticalVel { get; private set; }    // m/s
        public bool IsGrounded { get { return Height <= 1e-4f && VerticalVel <= 0f; } }
        public bool IsSliding { get { return SlideTimer > 0f; } }
        public float SlideTimer { get; private set; }
        public float LandTimer { get; private set; }
        public bool IsHit { get; private set; }
        public bool IsCelebrating { get; private set; }
        public float LeanAngle { get; private set; }      // visual bank angle in degrees

        // Lane interpolation
        private float _laneStartX;
        private float _laneTargetX;
        private float _laneElapsed;
        private bool _laneMoving;

        // Input buffer (one buffered vertical action + one buffered lane shift)
        private PlayerAction _bufferedVertical = PlayerAction.None;
        private float _bufferedVerticalTimer;
        private int _bufferedLaneDir;
        private float _bufferedLaneTimer;

        public PlayerAnimState AnimState
        {
            get
            {
                if (IsHit) return PlayerAnimState.Hit;
                if (IsCelebrating) return PlayerAnimState.Celebrate;
                if (!IsGrounded) return VerticalVel > 0.5f ? PlayerAnimState.Jump : PlayerAnimState.Fall;
                if (IsSliding) return PlayerAnimState.Slide;
                if (LandTimer > 0f) return PlayerAnimState.Land;
                return PlayerAnimState.Run;
            }
        }

        public float ColliderBottom { get { return Height; } }
        public float ColliderTop(RunConfig cfg) { return Height + (IsSliding ? cfg.SlideHeight : cfg.StandHeight); }

        public void Reset()
        {
            Lane = 0;
            LateralPos = 0f;
            Height = 0f;
            VerticalVel = 0f;
            SlideTimer = 0f;
            LandTimer = 0f;
            IsHit = false;
            IsCelebrating = false;
            LeanAngle = 0f;
            _laneStartX = 0f;
            _laneTargetX = 0f;
            _laneElapsed = 0f;
            _laneMoving = false;
            _bufferedVertical = PlayerAction.None;
            _bufferedVerticalTimer = 0f;
            _bufferedLaneDir = 0;
            _bufferedLaneTimer = 0f;
        }

        public void SetHit()
        {
            IsHit = true;
            SlideTimer = 0f;
            _bufferedVertical = PlayerAction.None;
            _bufferedLaneDir = 0;
        }

        public void SetCelebrate()
        {
            IsCelebrating = true;
            SlideTimer = 0f;
        }

        /// <summary>Queues a player command. Respects lane bounds and buffers jump/slide if busy.</summary>
        public bool QueueInput(PlayerAction action, RunConfig cfg, out PlayerAction executedNow)
        {
            executedNow = PlayerAction.None;
            if (IsHit || IsCelebrating) return false;

            switch (action)
            {
                case PlayerAction.MoveLeft:
                    return TryLaneShift(-1, cfg, out executedNow);
                case PlayerAction.MoveRight:
                    return TryLaneShift(1, cfg, out executedNow);
                case PlayerAction.Jump:
                    if (TryJumpNow(cfg))
                    {
                        executedNow = PlayerAction.Jump;
                        return true;
                    }
                    // Buffer jump when airborne near landing (prevents double-jump stacking)
                    _bufferedVertical = PlayerAction.Jump;
                    _bufferedVerticalTimer = cfg.InputBufferTime;
                    return false;
                case PlayerAction.Slide:
                    if (TrySlideNow(cfg))
                    {
                        executedNow = PlayerAction.Slide;
                        return true;
                    }
                    // Fast-fall if currently in the air, and buffer slide on landing
                    if (!IsGrounded)
                    {
                        if (VerticalVel > -cfg.FastFallSpeed) VerticalVel = -cfg.FastFallSpeed;
                        _bufferedVertical = PlayerAction.Slide;
                        _bufferedVerticalTimer = Math.Max(cfg.InputBufferTime, 0.35f);
                        return true;
                    }
                    // Already sliding: ignore to prevent infinite slide stacking
                    return false;
                default:
                    return false;
            }
        }

        private bool TryLaneShift(int dir, RunConfig cfg, out PlayerAction executedNow)
        {
            executedNow = PlayerAction.None;
            int next = Lane + dir;
            if (next < -1 || next > 1) return false; // strict 3-lane boundary clamp

            // Allow immediate lane change if idle or past 35% of current lane shift; otherwise buffer
            if (!_laneMoving || _laneElapsed >= cfg.LaneChangeTime * 0.35f)
            {
                Lane = next;
                _laneStartX = LateralPos;
                _laneTargetX = Lane * cfg.LaneWidth;
                _laneElapsed = 0f;
                _laneMoving = true;
                executedNow = dir < 0 ? PlayerAction.MoveLeft : PlayerAction.MoveRight;
                return true;
            }
            _bufferedLaneDir = dir;
            _bufferedLaneTimer = cfg.InputBufferTime;
            return false;
        }

        private bool TryJumpNow(RunConfig cfg)
        {
            if (!IsGrounded) return false; // no mid-air double jump stacking
            SlideTimer = 0f; // jump cleanly cancels slide
            LandTimer = 0f;
            VerticalVel = cfg.JumpVelocity;
            Height = 0.001f;
            return true;
        }

        private bool TrySlideNow(RunConfig cfg)
        {
            if (!IsGrounded || IsSliding) return false; // no slide stacking while already sliding
            SlideTimer = cfg.SlideDuration;
            LandTimer = 0f;
            return true;
        }

        public void Tick(float dt, RunConfig cfg, out bool justLanded, out PlayerAction bufferedExecuted)
        {
            justLanded = false;
            bufferedExecuted = PlayerAction.None;
            if (dt <= 0f || IsHit) return;

            // 1. Decay input buffers
            if (_bufferedVerticalTimer > 0f)
            {
                _bufferedVerticalTimer -= dt;
                if (_bufferedVerticalTimer <= 0f) _bufferedVertical = PlayerAction.None;
            }
            if (_bufferedLaneTimer > 0f)
            {
                _bufferedLaneTimer -= dt;
                if (_bufferedLaneTimer <= 0f) _bufferedLaneDir = 0;
            }

            // 2. Smooth lane interpolation (cubic ease-out)
            float targetLean = 0f;
            if (_laneMoving)
            {
                _laneElapsed += dt;
                float t = cfg.LaneChangeTime > 1e-4f ? Math.Min(1f, _laneElapsed / cfg.LaneChangeTime) : 1f;
                float ease = 1f - (1f - t) * (1f - t);
                LateralPos = _laneStartX + (_laneTargetX - _laneStartX) * ease;
                float sign = Math.Sign(_laneTargetX - _laneStartX);
                targetLean = -sign * 18f * (1f - t);
                if (t >= 1f)
                {
                    LateralPos = _laneTargetX;
                    _laneMoving = false;
                }
            }
            else
            {
                LateralPos = Lane * cfg.LaneWidth;
            }
            LeanAngle += (targetLean - LeanAngle) * Math.Min(1f, dt * 16f);

            // Clamp absolute lateral position strictly within [-LaneWidth, +LaneWidth]
            if (LateralPos < -cfg.LaneWidth) LateralPos = -cfg.LaneWidth;
            if (LateralPos > cfg.LaneWidth) LateralPos = cfg.LaneWidth;

            // Consume buffered lane change once transition is ready
            if (_bufferedLaneDir != 0 && (!_laneMoving || _laneElapsed >= cfg.LaneChangeTime * 0.35f))
            {
                int dir = _bufferedLaneDir;
                _bufferedLaneDir = 0;
                _bufferedLaneTimer = 0f;
                PlayerAction act;
                if (TryLaneShift(dir, cfg, out act)) bufferedExecuted = act;
            }

            // 3. Vertical motion (jump / fall / land)
            bool wasAirborne = !IsGrounded;
            if (wasAirborne || VerticalVel > 0f)
            {
                Height += VerticalVel * dt;
                VerticalVel -= cfg.Gravity * dt;
                if (Height <= 0f)
                {
                    Height = 0f;
                    VerticalVel = 0f;
                    justLanded = true;
                    LandTimer = cfg.LandStateTime;
                }
            }
            else if (LandTimer > 0f)
            {
                LandTimer = Math.Max(0f, LandTimer - dt);
            }

            // 4. Slide timer
            if (SlideTimer > 0f)
            {
                SlideTimer = Math.Max(0f, SlideTimer - dt);
            }

            // 5. Consume buffered vertical action on ground
            if (IsGrounded && _bufferedVertical != PlayerAction.None)
            {
                if (_bufferedVertical == PlayerAction.Jump && TryJumpNow(cfg))
                {
                    bufferedExecuted = PlayerAction.Jump;
                    _bufferedVertical = PlayerAction.None;
                    _bufferedVerticalTimer = 0f;
                }
                else if (_bufferedVertical == PlayerAction.Slide && TrySlideNow(cfg))
                {
                    bufferedExecuted = PlayerAction.Slide;
                    _bufferedVertical = PlayerAction.None;
                    _bufferedVerticalTimer = 0f;
                }
            }
        }
    }
}
