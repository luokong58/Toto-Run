// Toto 快跑 V2.1 - Pure C# 5 Hong Quan action combat & 11-state Minotaur Boss AI simulation (zero UnityEngine dependency).
using System;
using System.Collections.Generic;

namespace Toto.Sim
{
    public enum HQBattleState
    {
        Fighting = 0,
        Paused = 1,
        Victory = 2,
        Defeat = 3,
    }

    public enum HQActionInput
    {
        None = 0,
        LightPunch = 1,   // J
        HeavyPunch = 2,   // K
        PalmStrike = 3,   // L
        Block = 4,        // I
        Dodge = 5,        // Space
    }

    public enum HQMoveKind
    {
        None = 0,
        LightPunch1 = 1,    // 工字冲拳 (J)
        LightPunch2 = 2,    // 连环冲拳 (J -> J)
        HeavyPunch = 3,     // 猛虎出林重拳 (K or J -> J -> K)
        PalmStrike = 4,     // 铁桥双推掌 (L or J -> L)
        BlockCounter = 5,   // 沉桥化劲反击 (Parry -> J/K/L)
        DodgeCounter = 6,   // 梅花步闪身冲拳 (Space -> J/K)
        ComboFinisher = 7,  // 虎鹤双形四连击 (J -> J -> L -> K)
    }

    public enum HQPlayerState
    {
        Idle = 0,
        Moving = 1,
        Attacking = 2,
        Blocking = 3,
        Dodging = 4,
        HitStun = 5,
        Knockback = 6,
        Recover = 7,
        Victory = 8,
        Defeated = 9,
    }

    public enum HQPlayerAnimHint
    {
        Idle = 0,
        Stance = 1,
        StepFwd = 2,
        StepBack = 3,
        LightPunch1 = 4,
        LightPunch2 = 5,
        HeavyPunch = 6,
        PalmStrike = 7,
        Block = 8,
        Dodge = 9,
        ComboFinisher = 10,
        Hit = 11,
        Knockback = 12,
        Recover = 13,
        Victory = 14,
    }

    public enum BossAiState
    {
        Idle = 0,
        Patrol = 1,
        Detect = 2,
        Approach = 3,
        Warning = 4,
        Attack = 5,
        Recover = 6,
        Block = 7,
        Stun = 8,
        Hit = 9,
        Defeated = 10,
    }

    public enum BossAttackKind
    {
        None = 0,
        Swipe = 1,      // 横扫挥击
        HeavySlam = 2,  // 重击砸地
        Charge = 3,     // 蛮角冲撞
        Stomp = 4,      // 震地践踏
        Combo = 5,      // 连环狂击
    }

    public enum HQSimEventKind
    {
        PlayerAttackStart = 0,
        PlayerHitBoss = 1,
        PlayerComboStep = 2,
        PlayerBlocked = 3,
        PlayerParried = 4,
        PlayerDodged = 5,
        PlayerDamaged = 6,
        BossPhaseChanged = 7,
        BossWarningStart = 8,
        BossAttackExecute = 9,
        BossStunned = 10,
        BossDefeated = 11,
        PlayerDefeated = 12,
    }

    public struct HQFrameInput
    {
        public float MoveX;
        public float MoveZ;
        public bool QuickStepHeld;
        public bool LightPressed;
        public bool HeavyPressed;
        public bool PalmPressed;
        public bool BlockPressed;
        public bool BlockHeld;
        public bool DodgePressed;
    }

    public sealed class ComboDefinition
    {
        public HQMoveKind Move;
        public string DisplayName;
        public string InputHint;
        public float StaminaCost;
        public int BaseDamage;
        public int ComboDamage;
        public float Startup;
        public float Active;
        public float Recovery;
        public float Range;
        public float Knockback;
        public float StaggerPower;
        public float ComboStaggerPower;
        public float LungeSpeed;
        public bool BreaksGuard;
        public bool InstantStun;

        public float TotalDuration
        {
            get { return Startup + Active + Recovery; }
        }
    }

    public struct HQSimEvent
    {
        public HQSimEventKind Kind;
        public HQMoveKind Move;
        public BossAttackKind BossAttack;
        public int Value;
        public float PosX;
        public float PosZ;
        public float DirX;
        public float DirZ;
        public bool Flag;
        public string Label;
    }

    public sealed class HongQuanCombatSim
    {
        // Arena & Collision Constants
        public const float ArenaRadius = 12.6f;
        public const float PlayerRadius = 0.55f;
        public const float BossRadius = 1.28f;
        public const float MinSeparation = 1.95f;

        // Player Tuning
        public const int PlayerMaxHp = 120;
        public const float PlayerMaxStamina = 100f;
        public const float StaminaRegenRate = 24f;
        public const float StaminaRegenDelay = 0.28f;
        public const float WalkSpeed = 5.4f;
        public const float QuickStepSpeed = 7.4f;
        public const float BlockMoveSpeed = 2.0f;
        public const float InputBufferWindow = 0.22f;
        public const float ComboLinkWindow = 0.42f;
        public const float ParryWindowDuration = 0.35f;
        public const float ParryCooldownDuration = 0.42f;
        public const float DodgeDuration = 0.34f;
        public const float DodgeInvulnDuration = 0.26f;
        public const float DodgeStaminaCost = 18f;
        public const float DodgeSpeed = 10.6f;
        public const float DodgeCounterDuration = 0.55f;
        public const float BlockCounterDuration = 1.25f;

        // Boss Tuning
        public const int BossMaxHp = 600;
        public const float BossMaxStagger = 100f;
        public const float BossStunDuration = 2.20f;
        public const float MinWarningDuration = 0.55f;

        private static readonly Dictionary<HQMoveKind, ComboDefinition> MoveRegistry = BuildMoveRegistry();

        public static ComboDefinition GetMoveDefinition(HQMoveKind move)
        {
            ComboDefinition def;
            if (MoveRegistry.TryGetValue(move, out def)) return def;
            return null;
        }

        public static IEnumerable<ComboDefinition> AllMoves
        {
            get { return MoveRegistry.Values; }
        }

        private static Dictionary<HQMoveKind, ComboDefinition> BuildMoveRegistry()
        {
            var dict = new Dictionary<HQMoveKind, ComboDefinition>();

            dict[HQMoveKind.LightPunch1] = new ComboDefinition
            {
                Move = HQMoveKind.LightPunch1,
                DisplayName = "工字冲拳",
                InputHint = "J",
                StaminaCost = 12f,
                BaseDamage = 18,
                ComboDamage = 18,
                Startup = 0.10f,
                Active = 0.14f,
                Recovery = 0.18f,
                Range = 3.05f,
                Knockback = 0.70f,
                StaggerPower = 11f,
                ComboStaggerPower = 11f,
                LungeSpeed = 3.6f,
                BreaksGuard = false,
                InstantStun = false,
            };

            dict[HQMoveKind.LightPunch2] = new ComboDefinition
            {
                Move = HQMoveKind.LightPunch2,
                DisplayName = "连环冲拳",
                InputHint = "J → J",
                StaminaCost = 12f,
                BaseDamage = 22,
                ComboDamage = 22,
                Startup = 0.09f,
                Active = 0.14f,
                Recovery = 0.20f,
                Range = 3.15f,
                Knockback = 0.95f,
                StaggerPower = 15f,
                ComboStaggerPower = 15f,
                LungeSpeed = 4.2f,
                BreaksGuard = false,
                InstantStun = false,
            };

            dict[HQMoveKind.HeavyPunch] = new ComboDefinition
            {
                Move = HQMoveKind.HeavyPunch,
                DisplayName = "猛虎出林重拳",
                InputHint = "K / J → J → K",
                StaminaCost = 20f,
                BaseDamage = 36,
                ComboDamage = 48,
                Startup = 0.19f,
                Active = 0.16f,
                Recovery = 0.28f,
                Range = 3.35f,
                Knockback = 2.15f,
                StaggerPower = 38f,
                ComboStaggerPower = 56f,
                LungeSpeed = 4.8f,
                BreaksGuard = false,
                InstantStun = false,
            };

            dict[HQMoveKind.PalmStrike] = new ComboDefinition
            {
                Move = HQMoveKind.PalmStrike,
                DisplayName = "铁桥双推掌",
                InputHint = "L / J → L",
                StaminaCost = 18f,
                BaseDamage = 28,
                ComboDamage = 38,
                Startup = 0.14f,
                Active = 0.16f,
                Recovery = 0.26f,
                Range = 3.45f,
                Knockback = 3.40f,
                StaggerPower = 34f,
                ComboStaggerPower = 44f,
                LungeSpeed = 4.2f,
                BreaksGuard = true,
                InstantStun = false,
            };

            dict[HQMoveKind.BlockCounter] = new ComboDefinition
            {
                Move = HQMoveKind.BlockCounter,
                DisplayName = "沉桥化劲反击",
                InputHint = "完美格挡 I → J/K/L",
                StaminaCost = 10f,
                BaseDamage = 52,
                ComboDamage = 52,
                Startup = 0.08f,
                Active = 0.16f,
                Recovery = 0.24f,
                Range = 3.65f,
                Knockback = 2.60f,
                StaggerPower = 100f,
                ComboStaggerPower = 100f,
                LungeSpeed = 6.2f,
                BreaksGuard = true,
                InstantStun = true,
            };

            dict[HQMoveKind.DodgeCounter] = new ComboDefinition
            {
                Move = HQMoveKind.DodgeCounter,
                DisplayName = "梅花步闪身冲拳",
                InputHint = "Space 闪避 → J/K",
                StaminaCost = 14f,
                BaseDamage = 40,
                ComboDamage = 40,
                Startup = 0.10f,
                Active = 0.15f,
                Recovery = 0.22f,
                Range = 3.80f,
                Knockback = 1.75f,
                StaggerPower = 30f,
                ComboStaggerPower = 30f,
                LungeSpeed = 9.2f,
                BreaksGuard = false,
                InstantStun = false,
            };

            dict[HQMoveKind.ComboFinisher] = new ComboDefinition
            {
                Move = HQMoveKind.ComboFinisher,
                DisplayName = "虎鹤双形四连击",
                InputHint = "J → J → L → K",
                StaminaCost = 24f,
                BaseDamage = 68,
                ComboDamage = 68,
                Startup = 0.18f,
                Active = 0.20f,
                Recovery = 0.34f,
                Range = 3.80f,
                Knockback = 3.85f,
                StaggerPower = 100f,
                ComboStaggerPower = 100f,
                LungeSpeed = 6.0f,
                BreaksGuard = true,
                InstantStun = true,
            };

            return dict;
        }

        // Core Battle State
        public HQBattleState BattleState { get; private set; }
        public float ElapsedTime { get; private set; }
        public float ClearTime { get; private set; }
        public int Score { get; private set; }
        public string Rank { get; private set; }
        public int CurrentComboCount { get; private set; }
        public int MaxCombo { get; private set; }
        public int Parries { get; private set; }
        public int PerfectDodges { get; private set; }
        public int GuardBreaks { get; private set; }
        public int FinisherHits { get; private set; }
        public int TotalDamageDealt { get; private set; }
        public int TotalDamageTaken { get; private set; }

        // Player State
        public float PlayerX { get; private set; }
        public float PlayerZ { get; private set; }
        public float PlayerFacingX { get; private set; }
        public float PlayerFacingZ { get; private set; }
        public float PlayerSpeed { get; private set; }
        public int PlayerHp { get; private set; }
        public float PlayerStamina { get; private set; }
        public HQPlayerState PlayerState { get; private set; }
        public HQPlayerAnimHint PlayerAnimHint { get; private set; }
        public HQMoveKind ActiveMove { get; private set; }
        public bool ActiveMoveComboBoosted { get; private set; }
        public float ActiveMoveTimer { get; private set; }
        public string LastMoveName { get; private set; }
        public float BlockCounterWindow { get; private set; }
        public float DodgeCounterWindow { get; private set; }
        public bool IsPlayerInvulnerable { get { return _playerInvulnTimer > 0f; } }
        public bool IsParryWindowActive { get { return _parryTimer > 0f; } }
        public bool IsMovementLocked { get; private set; }

        // Boss State
        public BossEncounterConfig ActiveBossConfig { get; private set; }
        public int EffectiveBossMaxHp { get; private set; }
        public float BossX { get; private set; }
        public float BossZ { get; private set; }
        public float BossFacingX { get; private set; }
        public float BossFacingZ { get; private set; }
        public int BossHp { get; private set; }
        public int BossPhase { get; private set; }
        public float BossStagger { get; private set; }
        public BossAiState BossState { get; private set; }
        public BossAttackKind BossAttack { get; private set; }
        public float BossStateTimer { get; private set; }
        public float BossWarningDuration { get; private set; }
        public float BossWarningProgress
        {
            get
            {
                if (BossState != BossAiState.Warning || BossWarningDuration <= 0.001f) return 0f;
                float p = BossStateTimer / BossWarningDuration;
                return p < 0f ? 0f : (p > 1f ? 1f : p);
            }
        }
        public float BossTelegraphDirX { get; private set; }
        public float BossTelegraphDirZ { get; private set; }
        public float BossTelegraphTargetX { get; private set; }
        public float BossTelegraphTargetZ { get; private set; }

        // Per-step Events
        private readonly List<HQSimEvent> _events = new List<HQSimEvent>(32);
        public IList<HQSimEvent> Events { get { return _events; } }

        // Internal Player Mechanics
        private DeterministicRandom _rng;
        private HQActionInput _bufferedInput;
        private float _bufferTimer;
        private HQMoveKind _lastCompletedMove;
        private int _comboChainDepth;
        private float _comboLinkTimer;
        private float _comboDisplayResetTimer;
        private bool _activeMoveHasHit;
        private float _staminaRegenDelayTimer;
        private float _parryTimer;
        private float _parryCooldownTimer;
        private float _dodgeTimer;
        private float _dodgeDirX;
        private float _dodgeDirZ;
        private bool _dodgePerfectAwarded;
        private float _playerInvulnTimer;
        private float _playerHitStunTimer;
        private float _playerKnockbackVelX;
        private float _playerKnockbackVelZ;
        private float _playerStateTimer;
        private bool _wasBlockHeld;
        private int _recentLightSpamCount;
        private float _lightSpamDecayTimer;

        // Internal Boss Mechanics
        private float _bossStateDuration;
        private float _bossAttackElapsed;
        private bool _bossSwing1Done;
        private bool _bossSwing2Done;
        private bool _bossHitAppliedSwing1;
        private bool _bossHitAppliedSwing2;
        private float _bossPatrolDir;
        private float _bossKnockbackVelX;
        private float _bossKnockbackVelZ;
        private BossAttackKind _lastBossAttack;
        private bool _bossHasDetectedOnce;

        public HongQuanCombatSim(int seed = 20260501)
        {
            _rng = new DeterministicRandom(seed);
            Reset(seed);
        }

        public void Reset(int seed = 20260501)
        {
            _rng.Reset(seed);
            _events.Clear();

            BattleState = HQBattleState.Fighting;
            ElapsedTime = 0f;
            ClearTime = 0f;
            Score = 0;
            Rank = "";
            CurrentComboCount = 0;
            MaxCombo = 0;
            Parries = 0;
            PerfectDodges = 0;
            GuardBreaks = 0;
            FinisherHits = 0;
            TotalDamageDealt = 0;
            TotalDamageTaken = 0;

            PlayerX = 0f;
            PlayerZ = -5.4f;
            PlayerFacingX = 0f;
            PlayerFacingZ = 1f;
            PlayerSpeed = 0f;
            PlayerHp = PlayerMaxHp;
            PlayerStamina = PlayerMaxStamina;
            PlayerState = HQPlayerState.Idle;
            PlayerAnimHint = HQPlayerAnimHint.Stance;
            ActiveMove = HQMoveKind.None;
            ActiveMoveComboBoosted = false;
            ActiveMoveTimer = 0f;
            LastMoveName = "";
            BlockCounterWindow = 0f;
            DodgeCounterWindow = 0f;
            IsMovementLocked = false;

            _bufferedInput = HQActionInput.None;
            _bufferTimer = 0f;
            _lastCompletedMove = HQMoveKind.None;
            _comboChainDepth = 0;
            _comboLinkTimer = 0f;
            _comboDisplayResetTimer = 0f;
            _activeMoveHasHit = false;
            _staminaRegenDelayTimer = 0f;
            _parryTimer = 0f;
            _parryCooldownTimer = 0f;
            _dodgeTimer = 0f;
            _dodgeDirX = 0f;
            _dodgeDirZ = 1f;
            _dodgePerfectAwarded = false;
            _playerInvulnTimer = 0f;
            _playerHitStunTimer = 0f;
            _playerKnockbackVelX = 0f;
            _playerKnockbackVelZ = 0f;
            _playerStateTimer = 0f;
            _wasBlockHeld = false;
            _recentLightSpamCount = 0;
            _lightSpamDecayTimer = 0f;

            BossX = 0f;
            BossZ = 5.2f;
            BossFacingX = 0f;
            BossFacingZ = -1f;
            EffectiveBossMaxHp = ActiveBossConfig != null ? Math.Max(200, ActiveBossConfig.MaxHp) : BossMaxHp;
            BossHp = EffectiveBossMaxHp;
            BossPhase = 1;
            BossStagger = 0f;
            BossState = BossAiState.Idle;
            BossAttack = BossAttackKind.None;
            BossStateTimer = 0f;
            BossWarningDuration = 0f;
            BossTelegraphDirX = 0f;
            BossTelegraphDirZ = -1f;
            BossTelegraphTargetX = 0f;
            BossTelegraphTargetZ = 3.5f;

            _bossStateDuration = 0.45f;
            _bossAttackElapsed = 0f;
            _bossSwing1Done = false;
            _bossSwing2Done = false;
            _bossHitAppliedSwing1 = false;
            _bossHitAppliedSwing2 = false;
            _bossPatrolDir = 1f;
            _bossKnockbackVelX = 0f;
            _bossKnockbackVelZ = 0f;
            _lastBossAttack = BossAttackKind.None;
            _bossHasDetectedOnce = false;
        }

        public void ApplyBossConfig(BossEncounterConfig cfg)
        {
            ActiveBossConfig = cfg;
            EffectiveBossMaxHp = cfg != null ? Math.Max(200, cfg.MaxHp) : BossMaxHp;
            BossHp = EffectiveBossMaxHp;
            BossPhase = 1;
        }

        public void Pause()
        {
            if (BattleState == HQBattleState.Fighting)
                BattleState = HQBattleState.Paused;
        }

        public void Resume()
        {
            if (BattleState == HQBattleState.Paused)
                BattleState = HQBattleState.Fighting;
        }

        public static string GetBossPhaseTitle(int phase)
        {
            if (phase <= 1) return "第一阶段 · 蛮力试探";
            if (phase == 2) return "第二阶段 · 怒角冲锋";
            return "第三阶段 · 震地狂潮";
        }

        public static string GetBossAttackName(BossAttackKind atk)
        {
            switch (atk)
            {
                case BossAttackKind.Swipe: return "横扫挥击";
                case BossAttackKind.HeavySlam: return "重击砸地";
                case BossAttackKind.Charge: return "蛮角冲撞";
                case BossAttackKind.Stomp: return "震地践踏";
                case BossAttackKind.Combo: return "连环狂击";
                default: return "";
            }
        }

        public static string GetBossWarningHint(BossAttackKind atk)
        {
            switch (atk)
            {
                case BossAttackKind.Swipe: return "⚠ 预警：横扫挥击 — 按 I 完美格挡或 Space 闪避！";
                case BossAttackKind.HeavySlam: return "⚠ 预警：重击砸地 — 按 Space 闪出警示圈！";
                case BossAttackKind.Charge: return "⚠ 预警：蛮角冲撞 — 按 Space 侧向闪避！";
                case BossAttackKind.Stomp: return "⚠ 预警：震地践踏 — 迅速远离或 Space 无敌帧闪避！";
                case BossAttackKind.Combo: return "⚠ 预警：连环狂击 — 沉桥格挡或后撤闪避！";
                default: return "";
            }
        }

        /// <summary>Maps current Boss AI state & attack to Minotaur Animator AnimState integer 0..16.</summary>
        public int GetBossAnimStateIndex()
        {
            switch (BossState)
            {
                case BossAiState.Idle: return 0;
                case BossAiState.Patrol: return 1;
                case BossAiState.Detect: return 2;
                case BossAiState.Approach: return 3;
                case BossAiState.Warning:
                    switch (BossAttack)
                    {
                        case BossAttackKind.HeavySlam: return 6;
                        case BossAttackKind.Charge: return 8;
                        case BossAttackKind.Stomp: return 10;
                        default: return 4; // WarnSwipe / Combo windup
                    }
                case BossAiState.Attack:
                    switch (BossAttack)
                    {
                        case BossAttackKind.Swipe: return 5;
                        case BossAttackKind.HeavySlam: return 7;
                        case BossAttackKind.Charge: return 9;
                        case BossAttackKind.Stomp: return 11;
                        case BossAttackKind.Combo: return 12;
                        default: return 5;
                    }
                case BossAiState.Recover: return 0;
                case BossAiState.Block: return 13;
                case BossAiState.Stun: return 14;
                case BossAiState.Hit: return 15;
                case BossAiState.Defeated: return 16;
                default: return 0;
            }
        }

        /// <summary>Allows deterministic testing of a specific Boss attack telegraph & execution.</summary>
        public void ForceBossWarning(BossAttackKind attack)
        {
            if (BattleState != HQBattleState.Fighting || BossState == BossAiState.Defeated) return;
            EnterBossWarning(attack);
        }

        /// <summary>Allows deterministic testing of Boss guard state.</summary>
        public void ForceBossBlock(float duration = 1.4f)
        {
            if (BattleState != HQBattleState.Fighting || BossState == BossAiState.Defeated) return;
            BossState = BossAiState.Block;
            BossAttack = BossAttackKind.None;
            BossStateTimer = 0f;
            _bossStateDuration = duration;
        }

        /// <summary>Directly sets positions for deterministic unit test setups.</summary>
        public void SetPositionsForTest(float px, float pz, float bx, float bz)
        {
            PlayerX = px; PlayerZ = pz;
            BossX = bx; BossZ = bz;
            ClampInsideArena(ref px, ref pz, PlayerRadius);
            ClampInsideArena(ref bx, ref bz, BossRadius);
            PlayerX = px; PlayerZ = pz;
            BossX = bx; BossZ = bz;
            FacePlayerTowardBoss();
            FaceBossTowardPlayer();
        }

        public void Step(float dt, HQFrameInput input)
        {
            _events.Clear();
            if (BattleState != HQBattleState.Fighting || dt <= 0f) return;
            if (dt > 0.05f) dt = 0.05f;

            ElapsedTime += dt;

            TickTimers(dt);
            CaptureInputBuffer(input);
            TickPlayer(dt, input);
            if (BattleState != HQBattleState.Fighting) return;

            TickBoss(dt);
            if (BattleState != HQBattleState.Fighting) return;

            ResolveSeparationAndBounds(dt);
            UpdatePlayerAnimHint(input);
        }

        private void TickTimers(float dt)
        {
            if (_bufferTimer > 0f)
            {
                _bufferTimer -= dt;
                if (_bufferTimer <= 0f) { _bufferTimer = 0f; _bufferedInput = HQActionInput.None; }
            }
            if (_comboLinkTimer > 0f)
            {
                _comboLinkTimer -= dt;
                if (_comboLinkTimer <= 0f)
                {
                    _comboLinkTimer = 0f;
                    _lastCompletedMove = HQMoveKind.None;
                    _comboChainDepth = 0;
                }
            }
            if (_comboDisplayResetTimer > 0f)
            {
                _comboDisplayResetTimer -= dt;
                if (_comboDisplayResetTimer <= 0f) CurrentComboCount = 0;
            }
            if (BlockCounterWindow > 0f) BlockCounterWindow = Math.Max(0f, BlockCounterWindow - dt);
            if (DodgeCounterWindow > 0f) DodgeCounterWindow = Math.Max(0f, DodgeCounterWindow - dt);
            if (_parryTimer > 0f) _parryTimer = Math.Max(0f, _parryTimer - dt);
            if (_parryCooldownTimer > 0f) _parryCooldownTimer = Math.Max(0f, _parryCooldownTimer - dt);
            if (_playerInvulnTimer > 0f) _playerInvulnTimer = Math.Max(0f, _playerInvulnTimer - dt);
            if (_staminaRegenDelayTimer > 0f) _staminaRegenDelayTimer = Math.Max(0f, _staminaRegenDelayTimer - dt);
            if (_lightSpamDecayTimer > 0f)
            {
                _lightSpamDecayTimer -= dt;
                if (_lightSpamDecayTimer <= 0f) _recentLightSpamCount = 0;
            }
            if (BossStagger > 0f && BossState != BossAiState.Stun)
            {
                BossStagger = Math.Max(0f, BossStagger - 6.0f * dt);
            }
        }

        private void CaptureInputBuffer(HQFrameInput input)
        {
            // Priority order: Dodge > Palm > Heavy > Light
            HQActionInput pressed = HQActionInput.None;
            if (input.DodgePressed) pressed = HQActionInput.Dodge;
            else if (input.PalmPressed) pressed = HQActionInput.PalmStrike;
            else if (input.HeavyPressed) pressed = HQActionInput.HeavyPunch;
            else if (input.LightPressed) pressed = HQActionInput.LightPunch;

            if (pressed != HQActionInput.None)
            {
                _bufferedInput = pressed;
                _bufferTimer = InputBufferWindow;
            }

            bool blockJustPressed = input.BlockPressed || (input.BlockHeld && !_wasBlockHeld);
            if (blockJustPressed && _parryCooldownTimer <= 0f &&
                PlayerState != HQPlayerState.HitStun && PlayerState != HQPlayerState.Knockback &&
                PlayerState != HQPlayerState.Defeated)
            {
                _parryTimer = ParryWindowDuration;
                _parryCooldownTimer = ParryCooldownDuration;
            }
            _wasBlockHeld = input.BlockHeld;
        }

        private void TickPlayer(float dt, HQFrameInput input)
        {
            IsMovementLocked = false;
            PlayerSpeed = 0f;

            // Apply residual knockback velocity smoothly
            if (Math.Abs(_playerKnockbackVelX) > 0.02f || Math.Abs(_playerKnockbackVelZ) > 0.02f)
            {
                PlayerX += _playerKnockbackVelX * dt;
                PlayerZ += _playerKnockbackVelZ * dt;
                float decay = Math.Max(0f, 1f - 9.5f * dt);
                _playerKnockbackVelX *= decay;
                _playerKnockbackVelZ *= decay;
            }

            // 1. Handle HitStun / Knockback / Recover
            if (PlayerState == HQPlayerState.HitStun)
            {
                IsMovementLocked = true;
                _playerHitStunTimer -= dt;
                if (_playerHitStunTimer <= 0f) PlayerState = HQPlayerState.Idle;
                return;
            }
            if (PlayerState == HQPlayerState.Knockback)
            {
                IsMovementLocked = true;
                _playerStateTimer -= dt;
                if (_playerStateTimer <= 0f)
                {
                    PlayerState = HQPlayerState.Recover;
                    _playerStateTimer = 0.22f;
                }
                return;
            }
            if (PlayerState == HQPlayerState.Recover)
            {
                IsMovementLocked = true;
                _playerStateTimer -= dt;
                if (_playerStateTimer <= 0f) PlayerState = HQPlayerState.Idle;
                return;
            }

            // 2. Handle Active Dodge
            if (PlayerState == HQPlayerState.Dodging)
            {
                IsMovementLocked = true;
                _dodgeTimer += dt;
                float speedScale = _dodgeTimer < 0.24f ? 1.0f : 0.45f;
                PlayerX += _dodgeDirX * DodgeSpeed * speedScale * dt;
                PlayerZ += _dodgeDirZ * DodgeSpeed * speedScale * dt;
                PlayerSpeed = DodgeSpeed * speedScale;

                // Allow late-dodge cancel directly into DodgeCounter when J/K is buffered!
                if (_dodgeTimer >= 0.24f && (_bufferedInput == HQActionInput.LightPunch || _bufferedInput == HQActionInput.HeavyPunch))
                {
                    DodgeCounterWindow = DodgeCounterDuration;
                    if (TryConsumeBufferedAction(input)) return;
                }

                if (_dodgeTimer >= DodgeDuration)
                {
                    PlayerState = HQPlayerState.Idle;
                    DodgeCounterWindow = DodgeCounterDuration;
                    FacePlayerTowardBoss();
                    TryConsumeBufferedAction(input);
                }
                return;
            }

            // 3. Handle Active Attack
            if (PlayerState == HQPlayerState.Attacking)
            {
                ComboDefinition def = GetMoveDefinition(ActiveMove);
                if (def == null)
                {
                    PlayerState = HQPlayerState.Idle;
                    ActiveMove = HQMoveKind.None;
                    return;
                }

                ActiveMoveTimer += dt;
                bool inStartup = ActiveMoveTimer < def.Startup;
                bool inActive = ActiveMoveTimer >= def.Startup && ActiveMoveTimer < def.Startup + def.Active;
                bool inRecovery = ActiveMoveTimer >= def.Startup + def.Active;

                // Movement strictly locked during startup & active hit frames!
                IsMovementLocked = inStartup || inActive;

                // Forward combat lunge during startup & early active window
                if (ActiveMoveTimer < def.Startup + def.Active * 0.55f)
                {
                    float distToBoss = DistancePlayerToBoss();
                    if (distToBoss > MinSeparation + 0.15f)
                    {
                        float stepDist = def.LungeSpeed * dt;
                        float maxStep = Math.Max(0f, distToBoss - MinSeparation);
                        if (stepDist > maxStep) stepDist = maxStep;
                        PlayerX += PlayerFacingX * stepDist;
                        PlayerZ += PlayerFacingZ * stepDist;
                    }
                }

                // Active hit frame check (once per move)
                if (inActive && !_activeMoveHasHit)
                {
                    EvaluatePlayerHitOnBoss(def);
                }

                // Recovery cancel rules:
                // - Dodge or Block can cancel recovery after 30% of recovery for crisp responsive action feel
                // - Valid combo link can cancel recovery after 40% of recovery
                if (inRecovery)
                {
                    float recProgress = (ActiveMoveTimer - (def.Startup + def.Active)) / Math.Max(0.01f, def.Recovery);
                    if (recProgress >= 0.30f && _bufferedInput == HQActionInput.Dodge)
                    {
                        FinishCurrentMoveToLink(def.Move);
                        if (TryStartDodge(input)) return;
                    }
                    if (recProgress >= 0.32f && input.BlockHeld)
                    {
                        FinishCurrentMoveToLink(def.Move);
                        PlayerState = HQPlayerState.Blocking;
                        FacePlayerTowardBoss();
                        return;
                    }
                    if (recProgress >= 0.40f && _bufferedInput != HQActionInput.None && _bufferedInput != HQActionInput.Dodge)
                    {
                        if (CanLinkBufferedFrom(ActiveMove, _bufferedInput))
                        {
                            FinishCurrentMoveToLink(def.Move);
                            if (TryConsumeBufferedAction(input)) return;
                        }
                    }
                }

                if (ActiveMoveTimer >= def.TotalDuration)
                {
                    FinishCurrentMoveToLink(def.Move);
                    PlayerState = HQPlayerState.Idle;
                    TryConsumeBufferedAction(input);
                }
                return;
            }

            // 4. Neutral / Moving / Blocking: check buffered actions first
            if (TryConsumeBufferedAction(input)) return;

            // 5. Block held
            if (input.BlockHeld)
            {
                PlayerState = HQPlayerState.Blocking;
                FacePlayerTowardBoss();
                ApplyPlayerLocomotion(dt, input.MoveX, input.MoveZ, BlockMoveSpeed, false);
                return;
            }

            // 6. Regenerate stamina when neither attacking, dodging, nor blocking
            if (_staminaRegenDelayTimer <= 0f && PlayerStamina < PlayerMaxStamina)
            {
                PlayerStamina = Math.Min(PlayerMaxStamina, PlayerStamina + StaminaRegenRate * dt);
            }

            // 7. Standard free movement
            float moveMagSq = input.MoveX * input.MoveX + input.MoveZ * input.MoveZ;
            if (moveMagSq > 0.01f)
            {
                PlayerState = HQPlayerState.Moving;
                float spd = input.QuickStepHeld ? QuickStepSpeed : WalkSpeed;
                ApplyPlayerLocomotion(dt, input.MoveX, input.MoveZ, spd, true);
            }
            else
            {
                PlayerState = HQPlayerState.Idle;
                FacePlayerTowardBoss();
            }
        }

        private void ApplyPlayerLocomotion(float dt, float mx, float mz, float speed, bool faceMoveOrBoss)
        {
            float mag = (float)Math.Sqrt(mx * mx + mz * mz);
            if (mag < 0.01f) { PlayerSpeed = 0f; return; }
            if (mag > 1f) { mx /= mag; mz /= mag; mag = 1f; }
            float actualSpeed = speed * mag;
            PlayerX += mx * actualSpeed * dt;
            PlayerZ += mz * actualSpeed * dt;
            PlayerSpeed = actualSpeed;

            if (faceMoveOrBoss)
            {
                // Keep facing Boss when in close engagement range (< 5.2m), else align smoothly with movement
                float dist = DistancePlayerToBoss();
                if (dist < 5.2f) FacePlayerTowardBoss();
                else { PlayerFacingX = mx / mag; PlayerFacingZ = mz / mag; }
            }
        }

        private void FinishCurrentMoveToLink(HQMoveKind completed)
        {
            ActiveMove = HQMoveKind.None;
            ActiveMoveTimer = 0f;
            ActiveMoveComboBoosted = false;
            _activeMoveHasHit = false;

            if (completed == HQMoveKind.LightPunch1 || completed == HQMoveKind.LightPunch2 ||
                (completed == HQMoveKind.PalmStrike && _comboChainDepth == 3))
            {
                _lastCompletedMove = completed;
                _comboLinkTimer = ComboLinkWindow;
            }
            else
            {
                // End-of-chain finishers / standalone heavy / counters do not infinitely chain
                _lastCompletedMove = HQMoveKind.None;
                _comboChainDepth = 0;
                _comboLinkTimer = 0f;
            }
        }

        private bool CanLinkBufferedFrom(HQMoveKind currentMove, HQActionInput next)
        {
            if (currentMove == HQMoveKind.LightPunch1)
                return next == HQActionInput.LightPunch || next == HQActionInput.PalmStrike;
            if (currentMove == HQMoveKind.LightPunch2)
                return next == HQActionInput.HeavyPunch || next == HQActionInput.PalmStrike;
            if (currentMove == HQMoveKind.PalmStrike && _comboChainDepth == 3)
                return next == HQActionInput.HeavyPunch;
            return false;
        }

        private bool TryConsumeBufferedAction(HQFrameInput input)
        {
            if (_bufferedInput == HQActionInput.None) return false;

            if (_bufferedInput == HQActionInput.Dodge)
            {
                return TryStartDodge(input);
            }

            HQMoveKind moveToRun;
            bool comboBoosted;
            int nextChainDepth;
            ResolveMoveFromInput(_bufferedInput, out moveToRun, out comboBoosted, out nextChainDepth);
            if (moveToRun == HQMoveKind.None)
            {
                _bufferedInput = HQActionInput.None;
                _bufferTimer = 0f;
                return false;
            }

            ComboDefinition def = GetMoveDefinition(moveToRun);
            if (def == null) return false;

            // Strict stamina check: NO infinite spam when out of stamina!
            if (PlayerStamina < def.StaminaCost)
            {
                _bufferedInput = HQActionInput.None;
                _bufferTimer = 0f;
                return false;
            }

            // Commit attack!
            _bufferedInput = HQActionInput.None;
            _bufferTimer = 0f;
            PlayerStamina -= def.StaminaCost;
            _staminaRegenDelayTimer = StaminaRegenDelay;

            if (moveToRun == HQMoveKind.BlockCounter) BlockCounterWindow = 0f;
            if (moveToRun == HQMoveKind.DodgeCounter) DodgeCounterWindow = 0f;

            PlayerState = HQPlayerState.Attacking;
            IsMovementLocked = true;
            ActiveMove = moveToRun;
            ActiveMoveComboBoosted = comboBoosted;
            ActiveMoveTimer = 0f;
            _activeMoveHasHit = false;
            _comboChainDepth = nextChainDepth;
            _comboLinkTimer = 0f;
            LastMoveName = def.DisplayName;
            FacePlayerTowardBoss();

            if (moveToRun == HQMoveKind.LightPunch1 || moveToRun == HQMoveKind.LightPunch2)
            {
                _recentLightSpamCount++;
                _lightSpamDecayTimer = 2.4f;
            }
            else
            {
                _recentLightSpamCount = 0;
            }

            Emit(new HQSimEvent
            {
                Kind = HQSimEventKind.PlayerAttackStart,
                Move = moveToRun,
                Value = nextChainDepth,
                PosX = PlayerX,
                PosZ = PlayerZ,
                DirX = PlayerFacingX,
                DirZ = PlayerFacingZ,
                Flag = comboBoosted,
                Label = def.DisplayName,
            });
            return true;
        }

        private void ResolveMoveFromInput(HQActionInput act, out HQMoveKind move, out bool comboBoosted, out int chainDepth)
        {
            move = HQMoveKind.None;
            comboBoosted = false;
            chainDepth = 1;

            // 1. Parry Counter priority: timed I block parry -> next J/K/L unleashes 52 dmg BlockCounter!
            if (BlockCounterWindow > 0f &&
                (act == HQActionInput.LightPunch || act == HQActionInput.HeavyPunch || act == HQActionInput.PalmStrike))
            {
                move = HQMoveKind.BlockCounter;
                comboBoosted = true;
                chainDepth = 1;
                return;
            }

            // 2. Dodge Counter priority: Space dodge -> next J/K within 0.55s unleashes 40 dmg DodgeCounter!
            if (DodgeCounterWindow > 0f &&
                (act == HQActionInput.LightPunch || act == HQActionInput.HeavyPunch))
            {
                move = HQMoveKind.DodgeCounter;
                comboBoosted = true;
                chainDepth = 1;
                return;
            }

            // 3. Explicit Combo Link Window transitions
            bool linkActive = _comboLinkTimer > 0f;
            if (linkActive)
            {
                // J -> J -> L -> K: 虎鹤双形四连击 (68 dmg!)
                if (_lastCompletedMove == HQMoveKind.PalmStrike && _comboChainDepth == 3 && act == HQActionInput.HeavyPunch)
                {
                    move = HQMoveKind.ComboFinisher;
                    comboBoosted = true;
                    chainDepth = 4;
                    return;
                }
                // J -> J -> K: 猛虎出林重拳 (48 dmg combo bonus!)
                if (_lastCompletedMove == HQMoveKind.LightPunch2 && act == HQActionInput.HeavyPunch)
                {
                    move = HQMoveKind.HeavyPunch;
                    comboBoosted = true;
                    chainDepth = 3;
                    return;
                }
                // J -> J -> L: 铁桥双推掌 (step 3, sets up 4-hit finisher!)
                if (_lastCompletedMove == HQMoveKind.LightPunch2 && act == HQActionInput.PalmStrike)
                {
                    move = HQMoveKind.PalmStrike;
                    comboBoosted = true;
                    chainDepth = 3;
                    return;
                }
                // J -> J: 连环冲拳 (22 dmg)
                if (_lastCompletedMove == HQMoveKind.LightPunch1 && act == HQActionInput.LightPunch)
                {
                    move = HQMoveKind.LightPunch2;
                    comboBoosted = false;
                    chainDepth = 2;
                    return;
                }
                // J -> L: 铁桥双推掌 (38 dmg combo bonus!)
                if (_lastCompletedMove == HQMoveKind.LightPunch1 && act == HQActionInput.PalmStrike)
                {
                    move = HQMoveKind.PalmStrike;
                    comboBoosted = true;
                    chainDepth = 2;
                    return;
                }
            }

            // 4. Standalone Neutral Attacks
            if (act == HQActionInput.LightPunch) { move = HQMoveKind.LightPunch1; chainDepth = 1; }
            else if (act == HQActionInput.HeavyPunch) { move = HQMoveKind.HeavyPunch; chainDepth = 1; }
            else if (act == HQActionInput.PalmStrike) { move = HQMoveKind.PalmStrike; chainDepth = 1; }
        }

        private bool TryStartDodge(HQFrameInput input)
        {
            if (PlayerStamina < DodgeStaminaCost)
            {
                _bufferedInput = HQActionInput.None;
                _bufferTimer = 0f;
                return false;
            }

            _bufferedInput = HQActionInput.None;
            _bufferTimer = 0f;
            PlayerStamina -= DodgeStaminaCost;
            _staminaRegenDelayTimer = StaminaRegenDelay;

            PlayerState = HQPlayerState.Dodging;
            IsMovementLocked = true;
            ActiveMove = HQMoveKind.None;
            _dodgeTimer = 0f;
            _dodgePerfectAwarded = false;
            _playerInvulnTimer = DodgeInvulnDuration;
            _lastCompletedMove = HQMoveKind.None;
            _comboChainDepth = 0;
            _comboLinkTimer = 0f;

            // Dodge direction: player WASD input if given, else nimble side-step perpendicular to Boss!
            float mag = (float)Math.Sqrt(input.MoveX * input.MoveX + input.MoveZ * input.MoveZ);
            if (mag > 0.1f)
            {
                _dodgeDirX = input.MoveX / mag;
                _dodgeDirZ = input.MoveZ / mag;
            }
            else
            {
                // Side-step to Toto's right relative to Boss (great for evading Charge!)
                float toBx = BossX - PlayerX;
                float toBz = BossZ - PlayerZ;
                float d = (float)Math.Sqrt(toBx * toBx + toBz * toBz);
                if (d > 0.01f)
                {
                    _dodgeDirX = toBz / d;
                    _dodgeDirZ = -toBx / d;
                }
                else
                {
                    _dodgeDirX = 1f;
                    _dodgeDirZ = 0f;
                }
            }
            PlayerFacingX = _dodgeDirX;
            PlayerFacingZ = _dodgeDirZ;

            Emit(new HQSimEvent
            {
                Kind = HQSimEventKind.PlayerDodged,
                PosX = PlayerX,
                PosZ = PlayerZ,
                DirX = _dodgeDirX,
                DirZ = _dodgeDirZ,
                Flag = false,
                Label = "梅花步闪避",
            });
            return true;
        }

        private void EvaluatePlayerHitOnBoss(ComboDefinition def)
        {
            if (BossState == BossAiState.Defeated) return;
            float dx = BossX - PlayerX;
            float dz = BossZ - PlayerZ;
            float dist = (float)Math.Sqrt(dx * dx + dz * dz);
            if (dist > def.Range + BossRadius * 0.45f) return;

            // Require general forward alignment (within ~105 degrees so close-range strikes feel forgiving)
            if (dist > 0.4f)
            {
                float dot = (dx * PlayerFacingX + dz * PlayerFacingZ) / dist;
                if (dot < -0.25f) return;
            }

            _activeMoveHasHit = true;

            int rawDamage = ActiveMoveComboBoosted ? def.ComboDamage : def.BaseDamage;
            float staggerAmt = ActiveMoveComboBoosted ? def.ComboStaggerPower : def.StaggerPower;
            bool breaksGuard = def.BreaksGuard || (def.Move == HQMoveKind.HeavyPunch && ActiveMoveComboBoosted);
            bool guardBroken = false;
            bool bossWasBlocking = (BossState == BossAiState.Block);

            if (bossWasBlocking)
            {
                if (breaksGuard)
                {
                    guardBroken = true;
                    GuardBreaks++;
                    rawDamage = (int)Math.Round(rawDamage * 1.15f);
                }
                else
                {
                    // Guard absorbs 75% of light punch damage and prevents stagger!
                    rawDamage = Math.Max(3, (int)Math.Round(rawDamage * 0.25f));
                    staggerAmt = 0f;
                }
            }
            else if (BossState == BossAiState.Stun)
            {
                // Vulnerable bonus while Boss is dizzy!
                rawDamage = (int)Math.Round(rawDamage * 1.25f);
            }

            if (ActiveBossConfig != null && ActiveBossConfig.DefenseFactor > 0.001f && !guardBroken && BossState != BossAiState.Stun)
            {
                float defMit = ActiveBossConfig.DefenseFactor > 0.25f ? 0.25f : ActiveBossConfig.DefenseFactor;
                rawDamage = Math.Max(4, (int)Math.Round(rawDamage * (1f - defMit)));
            }

            BossHp = Math.Max(0, BossHp - rawDamage);
            TotalDamageDealt += rawDamage;
            if (def.Move == HQMoveKind.ComboFinisher) FinisherHits++;

            // Combo count tracking
            CurrentComboCount++;
            if (CurrentComboCount > MaxCombo) MaxCombo = CurrentComboCount;
            _comboDisplayResetTimer = 3.2f;

            // Knockback Boss slightly away from Toto
            float pushDirX = dist > 0.01f ? dx / dist : PlayerFacingX;
            float pushDirZ = dist > 0.01f ? dz / dist : PlayerFacingZ;
            float kbScale = (BossState == BossAiState.Warning || BossState == BossAiState.Attack) ? 0.35f : 1.0f;
            _bossKnockbackVelX = pushDirX * def.Knockback * 2.2f * kbScale;
            _bossKnockbackVelZ = pushDirZ * def.Knockback * 2.2f * kbScale;

            Emit(new HQSimEvent
            {
                Kind = HQSimEventKind.PlayerHitBoss,
                Move = def.Move,
                Value = rawDamage,
                PosX = BossX - pushDirX * (BossRadius * 0.7f),
                PosZ = BossZ - pushDirZ * (BossRadius * 0.7f),
                DirX = pushDirX,
                DirZ = pushDirZ,
                Flag = guardBroken || ActiveMoveComboBoosted,
                Label = guardBroken ? (def.DisplayName + " · 破防!") : def.DisplayName,
            });

            Emit(new HQSimEvent
            {
                Kind = HQSimEventKind.PlayerComboStep,
                Move = def.Move,
                Value = CurrentComboCount,
                PosX = PlayerX,
                PosZ = PlayerZ,
                DirX = PlayerFacingX,
                DirZ = PlayerFacingZ,
                Flag = ActiveMoveComboBoosted,
                Label = def.DisplayName,
            });

            // Check Boss defeat first
            if (BossHp <= 0)
            {
                TriggerBossDefeated();
                return;
            }

            // Check Boss phase transitions (66% and 33%)
            CheckBossPhaseTransition();

            // Stagger & Stun logic (BlockCounter also extends brief parry stagger into full 2.2s dizzy stun!)
            if (BossState != BossAiState.Stun || def.Move == HQMoveKind.BlockCounter)
            {
                BossStagger = Math.Min(BossMaxStagger, BossStagger + staggerAmt);
                bool triggerStun = def.InstantStun || guardBroken || BossStagger >= BossMaxStagger;
                if (triggerStun)
                {
                    EnterBossStun(BossStunDuration);
                    return;
                }
            }

            // Recoil flinch on heavy hits when Boss is not mid-attack or stunned
            if (!bossWasBlocking && BossState != BossAiState.Stun &&
                BossState != BossAiState.Attack && BossState != BossAiState.Warning &&
                (def.Move == HQMoveKind.HeavyPunch || def.Move == HQMoveKind.PalmStrike || def.Move == HQMoveKind.DodgeCounter))
            {
                BossState = BossAiState.Hit;
                BossStateTimer = 0f;
                _bossStateDuration = 0.24f;
            }
        }

        private void CheckBossPhaseTransition()
        {
            float hpRatio = (float)BossHp / Math.Max(1, EffectiveBossMaxHp);
            int targetPhase = hpRatio <= 0.3334f ? 3 : (hpRatio <= 0.6667f ? 2 : 1);
            if (targetPhase > BossPhase)
            {
                BossPhase = targetPhase;
                BossState = BossAiState.Detect;
                BossAttack = BossAttackKind.None;
                BossStateTimer = 0f;
                _bossStateDuration = 0.70f;
                FaceBossTowardPlayer();

                Emit(new HQSimEvent
                {
                    Kind = HQSimEventKind.BossPhaseChanged,
                    Value = BossPhase,
                    PosX = BossX,
                    PosZ = BossZ,
                    DirX = BossFacingX,
                    DirZ = BossFacingZ,
                    Label = GetBossPhaseTitle(BossPhase),
                });
            }
        }

        private void EnterBossStun(float duration)
        {
            BossState = BossAiState.Stun;
            BossAttack = BossAttackKind.None;
            BossStateTimer = 0f;
            _bossStateDuration = duration;
            BossStagger = 0f;

            Emit(new HQSimEvent
            {
                Kind = HQSimEventKind.BossStunned,
                Value = (int)Math.Round(duration * 100f),
                PosX = BossX,
                PosZ = BossZ,
                DirX = BossFacingX,
                DirZ = BossFacingZ,
                Label = "蛮角牛头人眩晕破防！",
            });
        }

        private void TickBoss(float dt)
        {
            // Decay boss knockback velocity
            if (Math.Abs(_bossKnockbackVelX) > 0.02f || Math.Abs(_bossKnockbackVelZ) > 0.02f)
            {
                BossX += _bossKnockbackVelX * dt;
                BossZ += _bossKnockbackVelZ * dt;
                float decay = Math.Max(0f, 1f - 9.0f * dt);
                _bossKnockbackVelX *= decay;
                _bossKnockbackVelZ *= decay;
            }

            BossStateTimer += dt;
            float dist = DistancePlayerToBoss();

            switch (BossState)
            {
                case BossAiState.Idle:
                    FaceBossTowardPlayer();
                    if (BossStateTimer >= _bossStateDuration)
                    {
                        if (!_bossHasDetectedOnce)
                        {
                            BossState = BossAiState.Patrol;
                            BossStateTimer = 0f;
                            _bossStateDuration = 1.05f;
                            _bossPatrolDir = _rng.Chance(0.5) ? 1f : -1f;
                        }
                        else
                        {
                            DecideNextBossTactic(dist);
                        }
                    }
                    break;

                case BossAiState.Patrol:
                    {
                        // Strafe/circle smoothly around the arena keeping sight of Toto
                        FaceBossTowardPlayer();
                        float tangentX = -BossFacingZ * _bossPatrolDir;
                        float tangentZ = BossFacingX * _bossPatrolDir;
                        float patrolSpd = 2.6f;
                        BossX += tangentX * patrolSpd * dt;
                        BossZ += tangentZ * patrolSpd * dt;

                        if (BossStateTimer >= _bossStateDuration || dist < 4.5f)
                        {
                            if (!_bossHasDetectedOnce)
                            {
                                _bossHasDetectedOnce = true;
                                BossState = BossAiState.Detect;
                                BossStateTimer = 0f;
                                _bossStateDuration = 0.65f;
                            }
                            else
                            {
                                BossState = BossAiState.Approach;
                                BossStateTimer = 0f;
                                _bossStateDuration = 3.2f;
                            }
                        }
                    }
                    break;

                case BossAiState.Detect:
                    FaceBossTowardPlayer();
                    if (BossStateTimer >= _bossStateDuration)
                    {
                        BossState = BossAiState.Approach;
                        BossStateTimer = 0f;
                        _bossStateDuration = 3.5f;
                    }
                    break;

                case BossAiState.Approach:
                    {
                        FaceBossTowardPlayer();
                        float spdScale = ActiveBossConfig != null ? Math.Max(0.75f, ActiveBossConfig.MoveSpeedScale) : 1.0f;
                        float approachSpd = (BossPhase == 1 ? 3.7f : (BossPhase == 2 ? 4.3f : 4.8f)) * spdScale;

                        // Reactive Block if player spams consecutive light hits in close range
                        if (_recentLightSpamCount >= 3 && dist < 4.2f && _rng.Chance(0.55))
                        {
                            _recentLightSpamCount = 0;
                            BossState = BossAiState.Block;
                            BossStateTimer = 0f;
                            _bossStateDuration = 1.25f;
                            return;
                        }

                        // Mid-range Charge option in Phase 2 & 3 (framerate-independent, gated by BossEncounterConfig)
                        bool chargeAllowed = ActiveBossConfig == null || ActiveBossConfig.EnableCharge;
                        if (chargeAllowed && BossPhase >= 2 && dist >= 5.2f && dist <= 9.2f && BossStateTimer > 0.35f && _lastBossAttack != BossAttackKind.Charge && _rng.Chance(1.6 * dt))
                        {
                            EnterBossWarning(BossAttackKind.Charge);
                            return;
                        }

                        if (dist > 3.05f)
                        {
                            BossX += BossFacingX * approachSpd * dt;
                            BossZ += BossFacingZ * approachSpd * dt;
                        }
                        else
                        {
                            EnterBossWarning(PickBossAttack(dist));
                            return;
                        }

                        if (BossStateTimer >= _bossStateDuration)
                        {
                            EnterBossWarning(PickBossAttack(dist));
                        }
                    }
                    break;

                case BossAiState.Warning:
                    {
                        // Track player early in windup, then lock direction before impact so dodging is 100% fair!
                        float lockThreshold = BossAttack == BossAttackKind.Charge ? 0.72f : 0.45f;
                        if (BossWarningProgress < lockThreshold)
                        {
                            FaceBossTowardPlayer();
                            BossTelegraphDirX = BossFacingX;
                            BossTelegraphDirZ = BossFacingZ;
                            UpdateBossTelegraphTarget();
                        }

                        if (BossStateTimer >= BossWarningDuration)
                        {
                            EnterBossAttackExecute();
                        }
                    }
                    break;

                case BossAiState.Attack:
                    TickBossAttackExecute(dt);
                    break;

                case BossAiState.Recover:
                    if (BossStateTimer >= _bossStateDuration)
                    {
                        DecideNextBossTactic(dist);
                    }
                    break;

                case BossAiState.Block:
                    FaceBossTowardPlayer();
                    if (BossStateTimer >= _bossStateDuration)
                    {
                        EnterBossWarning(PickBossAttack(dist));
                    }
                    break;

                case BossAiState.Stun:
                    if (BossStateTimer >= _bossStateDuration)
                    {
                        BossState = BossAiState.Recover;
                        BossStateTimer = 0f;
                        _bossStateDuration = 0.45f;
                    }
                    break;

                case BossAiState.Hit:
                    if (BossStateTimer >= _bossStateDuration)
                    {
                        DecideNextBossTactic(dist);
                    }
                    break;

                case BossAiState.Defeated:
                    break;
            }
        }

        private void DecideNextBossTactic(float dist)
        {
            if (BossPhase == 1 && dist > 4.2f && _rng.Chance(0.28))
            {
                BossState = BossAiState.Patrol;
                BossStateTimer = 0f;
                _bossStateDuration = 1.15f;
                _bossPatrolDir = _rng.Chance(0.5) ? 1f : -1f;
                return;
            }
            if (_recentLightSpamCount >= 3 && dist < 4.5f && _rng.Chance(0.50))
            {
                _recentLightSpamCount = 0;
                BossState = BossAiState.Block;
                BossStateTimer = 0f;
                _bossStateDuration = 1.25f;
                return;
            }
            if (dist <= 3.3f)
            {
                EnterBossWarning(PickBossAttack(dist));
                return;
            }
            BossState = BossAiState.Approach;
            BossStateTimer = 0f;
            _bossStateDuration = BossPhase == 3 ? 2.4f : 3.0f;
        }

        private BossAttackKind PickBossAttack(float dist)
        {
            BossAttackKind chosen;
            if (BossPhase == 1)
            {
                chosen = _rng.Chance(0.58) ? BossAttackKind.Swipe : BossAttackKind.HeavySlam;
            }
            else if (BossPhase == 2)
            {
                if (dist >= 4.8f && _lastBossAttack != BossAttackKind.Charge && _rng.Chance(0.55))
                    chosen = BossAttackKind.Charge;
                else
                {
                    float[] w = { 0.30f, 0.25f, 0.22f, 0.23f }; // Swipe, HeavySlam, Charge, Combo
                    int idx = _rng.PickWeighted(w);
                    chosen = idx == 0 ? BossAttackKind.Swipe :
                             idx == 1 ? BossAttackKind.HeavySlam :
                             idx == 2 ? BossAttackKind.Charge : BossAttackKind.Combo;
                }
            }
            else
            {
                if (dist >= 5.0f && _lastBossAttack != BossAttackKind.Charge && _rng.Chance(0.42))
                    chosen = BossAttackKind.Charge;
                else
                {
                    float[] w = { 0.16f, 0.18f, 0.20f, 0.26f, 0.20f }; // Swipe, HeavySlam, Charge, Stomp, Combo
                    int idx = _rng.PickWeighted(w);
                    chosen = idx == 0 ? BossAttackKind.Swipe :
                             idx == 1 ? BossAttackKind.HeavySlam :
                             idx == 2 ? BossAttackKind.Charge :
                             idx == 3 ? BossAttackKind.Stomp : BossAttackKind.Combo;
                }
            }

            // Respect per-checkpoint BossEncounterConfig skill unlocks without arbitrary damage spikes
            if (ActiveBossConfig != null)
            {
                if (chosen == BossAttackKind.Charge && !ActiveBossConfig.EnableCharge) chosen = BossAttackKind.HeavySlam;
                if (chosen == BossAttackKind.Stomp && !ActiveBossConfig.EnableStomp) chosen = BossAttackKind.HeavySlam;
                if (chosen == BossAttackKind.Combo && !ActiveBossConfig.EnableCombo) chosen = BossAttackKind.Swipe;
            }

            // Avoid repeating Charge or Stomp twice in a row
            if (chosen == _lastBossAttack && (chosen == BossAttackKind.Charge || chosen == BossAttackKind.Stomp))
                chosen = BossAttackKind.Swipe;
            return chosen;
        }

        private void EnterBossWarning(BossAttackKind attack)
        {
            BossState = BossAiState.Warning;
            BossAttack = attack;
            _lastBossAttack = attack;
            BossStateTimer = 0f;

            // Fair warning durations: always >= 0.55s across ALL 3 phases and ALL Boss tiers!
            float baseWarn;
            switch (attack)
            {
                case BossAttackKind.Swipe: baseWarn = 0.62f; break;
                case BossAttackKind.HeavySlam: baseWarn = 0.85f; break;
                case BossAttackKind.Charge: baseWarn = 0.80f; break;
                case BossAttackKind.Stomp: baseWarn = 0.90f; break;
                case BossAttackKind.Combo: baseWarn = 0.68f; break;
                default: baseWarn = 0.65f; break;
            }
            float phaseScale = BossPhase == 1 ? 1.00f : (BossPhase == 2 ? 0.94f : 0.88f);
            float cadence = ActiveBossConfig != null ? Math.Max(0.75f, ActiveBossConfig.CadenceScale) : 1.0f;
            BossWarningDuration = Math.Max(MinWarningDuration, (baseWarn * phaseScale) / cadence);

            FaceBossTowardPlayer();
            BossTelegraphDirX = BossFacingX;
            BossTelegraphDirZ = BossFacingZ;
            UpdateBossTelegraphTarget();

            Emit(new HQSimEvent
            {
                Kind = HQSimEventKind.BossWarningStart,
                BossAttack = attack,
                Value = (int)Math.Round(BossWarningDuration * 1000f),
                PosX = BossTelegraphTargetX,
                PosZ = BossTelegraphTargetZ,
                DirX = BossTelegraphDirX,
                DirZ = BossTelegraphDirZ,
                Label = GetBossWarningHint(attack),
            });
        }

        private void UpdateBossTelegraphTarget()
        {
            if (BossAttack == BossAttackKind.HeavySlam)
            {
                BossTelegraphTargetX = BossX + BossTelegraphDirX * 1.5f;
                BossTelegraphTargetZ = BossZ + BossTelegraphDirZ * 1.5f;
            }
            else
            {
                BossTelegraphTargetX = BossX;
                BossTelegraphTargetZ = BossZ;
            }
        }

        private void EnterBossAttackExecute()
        {
            BossState = BossAiState.Attack;
            BossStateTimer = 0f;
            _bossAttackElapsed = 0f;
            _bossSwing1Done = false;
            _bossSwing2Done = false;
            _bossHitAppliedSwing1 = false;
            _bossHitAppliedSwing2 = false;

            switch (BossAttack)
            {
                case BossAttackKind.Swipe: _bossStateDuration = 0.28f; break;
                case BossAttackKind.HeavySlam: _bossStateDuration = 0.30f; break;
                case BossAttackKind.Charge: _bossStateDuration = 0.65f; break;
                case BossAttackKind.Stomp: _bossStateDuration = 0.32f; break;
                case BossAttackKind.Combo: _bossStateDuration = 0.74f; break;
                default: _bossStateDuration = 0.30f; break;
            }

            BossFacingX = BossTelegraphDirX;
            BossFacingZ = BossTelegraphDirZ;
            UpdateBossTelegraphTarget();

            Emit(new HQSimEvent
            {
                Kind = HQSimEventKind.BossAttackExecute,
                BossAttack = BossAttack,
                PosX = BossTelegraphTargetX,
                PosZ = BossTelegraphTargetZ,
                DirX = BossTelegraphDirX,
                DirZ = BossTelegraphDirZ,
                Flag = false,
                Label = GetBossAttackName(BossAttack),
            });
        }

        private void TickBossAttackExecute(float dt)
        {
            _bossAttackElapsed += dt;

            switch (BossAttack)
            {
                case BossAttackKind.Swipe:
                    if (!_bossHitAppliedSwing1 && _bossAttackElapsed >= 0.08f && _bossAttackElapsed <= 0.22f)
                    {
                        if (IsPlayerInBossArc(3.6f, 80f))
                        {
                            _bossHitAppliedSwing1 = true;
                            ApplyBossHitToPlayer(14, false, BossAttackKind.Swipe);
                        }
                    }
                    break;

                case BossAttackKind.HeavySlam:
                    if (!_bossHitAppliedSwing1 && _bossAttackElapsed >= 0.08f && _bossAttackElapsed <= 0.22f)
                    {
                        if (IsPlayerInCircle(BossTelegraphTargetX, BossTelegraphTargetZ, 3.4f))
                        {
                            _bossHitAppliedSwing1 = true;
                            ApplyBossHitToPlayer(22, true, BossAttackKind.HeavySlam);
                        }
                    }
                    break;

                case BossAttackKind.Charge:
                    {
                        float chargeSpeed = 12.5f;
                        float nextX = BossX + BossTelegraphDirX * chargeSpeed * dt;
                        float nextZ = BossZ + BossTelegraphDirZ * chargeSpeed * dt;
                        float nextR = (float)Math.Sqrt(nextX * nextX + nextZ * nextZ);
                        float maxR = ArenaRadius - BossRadius;
                        if (nextR >= maxR)
                        {
                            // Slams to a halt at the stone arena rim
                            BossX = (nextX / nextR) * maxR;
                            BossZ = (nextZ / nextR) * maxR;
                            EnterBossRecover(1.25f);
                            return;
                        }
                        BossX = nextX;
                        BossZ = nextZ;

                        if (!_bossHitAppliedSwing1 && DistancePlayerToBoss() <= 1.85f)
                        {
                            _bossHitAppliedSwing1 = true;
                            ApplyBossHitToPlayer(20, true, BossAttackKind.Charge);
                        }
                    }
                    break;

                case BossAttackKind.Stomp:
                    if (!_bossHitAppliedSwing1 && _bossAttackElapsed >= 0.10f && _bossAttackElapsed <= 0.24f)
                    {
                        if (IsPlayerInCircle(BossX, BossZ, 4.8f))
                        {
                            _bossHitAppliedSwing1 = true;
                            ApplyBossHitToPlayer(18, true, BossAttackKind.Stomp);
                        }
                    }
                    break;

                case BossAttackKind.Combo:
                    // Swing 1 (14 dmg)
                    if (!_bossSwing1Done && _bossAttackElapsed >= 0.12f)
                    {
                        _bossSwing1Done = true;
                        if (!_bossHitAppliedSwing1 && IsPlayerInBossArc(3.6f, 80f))
                        {
                            _bossHitAppliedSwing1 = true;
                            ApplyBossHitToPlayer(14, false, BossAttackKind.Combo);
                        }
                    }
                    // Step toward player between swings
                    if (_bossAttackElapsed >= 0.24f && _bossAttackElapsed <= 0.42f)
                    {
                        FaceBossTowardPlayer();
                        BossTelegraphDirX = BossFacingX;
                        BossTelegraphDirZ = BossFacingZ;
                        if (DistancePlayerToBoss() > MinSeparation + 0.3f)
                        {
                            BossX += BossFacingX * 4.2f * dt;
                            BossZ += BossFacingZ * 4.2f * dt;
                        }
                    }
                    // Swing 2 (18 dmg)
                    if (!_bossSwing2Done && _bossAttackElapsed >= 0.50f)
                    {
                        _bossSwing2Done = true;
                        Emit(new HQSimEvent
                        {
                            Kind = HQSimEventKind.BossAttackExecute,
                            BossAttack = BossAttackKind.Combo,
                            PosX = BossX,
                            PosZ = BossZ,
                            DirX = BossFacingX,
                            DirZ = BossFacingZ,
                            Flag = true,
                            Label = "连环狂击 · 二段",
                        });
                        if (!_bossHitAppliedSwing2 && IsPlayerInBossArc(3.85f, 88f))
                        {
                            _bossHitAppliedSwing2 = true;
                            ApplyBossHitToPlayer(18, true, BossAttackKind.Combo);
                        }
                    }
                    break;
            }

            if (BossState == BossAiState.Attack && _bossAttackElapsed >= _bossStateDuration)
            {
                float baseRec;
                switch (BossAttack)
                {
                    case BossAttackKind.Swipe: baseRec = 0.88f; break;
                    case BossAttackKind.HeavySlam: baseRec = 1.05f; break;
                    case BossAttackKind.Charge: baseRec = 1.08f; break;
                    case BossAttackKind.Stomp: baseRec = 1.12f; break;
                    case BossAttackKind.Combo: baseRec = 1.08f; break;
                    default: baseRec = 0.90f; break;
                }
                EnterBossRecover(baseRec);
            }
        }

        private void EnterBossRecover(float baseDuration)
        {
            float scale = BossPhase == 1 ? 1.00f : (BossPhase == 2 ? 0.82f : 0.70f);
            float cadence = ActiveBossConfig != null ? Math.Max(0.75f, ActiveBossConfig.CadenceScale) : 1.0f;
            BossState = BossAiState.Recover;
            BossAttack = BossAttackKind.None;
            BossStateTimer = 0f;
            _bossStateDuration = Math.Max(0.50f, (baseDuration * scale) / cadence);
        }

        private bool IsPlayerInCircle(float cx, float cz, float radius)
        {
            float dx = PlayerX - cx;
            float dz = PlayerZ - cz;
            float r = radius + PlayerRadius * 0.5f;
            return (dx * dx + dz * dz) <= r * r;
        }

        private bool IsPlayerInBossArc(float range, float halfAngleDeg)
        {
            float dx = PlayerX - BossX;
            float dz = PlayerZ - BossZ;
            float distSq = dx * dx + dz * dz;
            float maxR = range + PlayerRadius * 0.5f;
            if (distSq > maxR * maxR) return false;
            float dist = (float)Math.Sqrt(distSq);
            if (dist < 0.8f) return true;
            float dot = (dx * BossTelegraphDirX + dz * BossTelegraphDirZ) / dist;
            float cosLimit = (float)Math.Cos(halfAngleDeg * Math.PI / 180.0);
            return dot >= cosLimit;
        }

        private void ApplyBossHitToPlayer(int damage, bool heavyKnockback, BossAttackKind source)
        {
            if (BattleState != HQBattleState.Fighting) return;
            if (ActiveBossConfig != null && Math.Abs(ActiveBossConfig.AttackPowerScale - 1f) > 0.001f)
            {
                float atkScale = Math.Max(0.65f, Math.Min(1.25f, ActiveBossConfig.AttackPowerScale));
                damage = Math.Max(6, (int)Math.Round(damage * atkScale));
            }

            // 1. Dodge Invulnerability Frames -> Perfect Dodge!
            if (_playerInvulnTimer > 0f)
            {
                if (PlayerState == HQPlayerState.Dodging && !_dodgePerfectAwarded)
                {
                    _dodgePerfectAwarded = true;
                    PerfectDodges++;
                    PlayerStamina = Math.Min(PlayerMaxStamina, PlayerStamina + 15f);
                    DodgeCounterWindow = DodgeCounterDuration + 0.15f;
                    Emit(new HQSimEvent
                    {
                        Kind = HQSimEventKind.PlayerDodged,
                        BossAttack = source,
                        PosX = PlayerX,
                        PosZ = PlayerZ,
                        DirX = _dodgeDirX,
                        DirZ = _dodgeDirZ,
                        Flag = true,
                        Label = "完美梅花闪避！",
                    });
                }
                return;
            }

            // 2. Timed Block Parry (within 0.35s) -> Zero damage, stuns Boss briefly, opens BlockCounter!
            if (_parryTimer > 0f)
            {
                _parryTimer = 0f;
                Parries++;
                PlayerStamina = Math.Min(PlayerMaxStamina, PlayerStamina + 18f);
                BlockCounterWindow = BlockCounterDuration;
                PlayerState = HQPlayerState.Blocking;
                FacePlayerTowardBoss();

                // Briefly stagger Boss to guarantee clean BlockCounter opening
                BossState = BossAiState.Stun;
                BossAttack = BossAttackKind.None;
                BossStateTimer = 0f;
                _bossStateDuration = 1.15f;

                Emit(new HQSimEvent
                {
                    Kind = HQSimEventKind.PlayerParried,
                    BossAttack = source,
                    Value = damage,
                    PosX = PlayerX + PlayerFacingX * 0.65f,
                    PosZ = PlayerZ + PlayerFacingZ * 0.65f,
                    DirX = PlayerFacingX,
                    DirZ = PlayerFacingZ,
                    Flag = true,
                    Label = "完美铁桥格挡！",
                });
                return;
            }

            // 3. Held Block -> 75% damage reduction + stamina drain
            if (PlayerState == HQPlayerState.Blocking)
            {
                float blockCost = heavyKnockback ? 18f : 12f;
                if (PlayerStamina >= blockCost * 0.5f)
                {
                    PlayerStamina = Math.Max(0f, PlayerStamina - blockCost);
                    _staminaRegenDelayTimer = StaminaRegenDelay;
                    int chipDmg = Math.Max(1, (int)Math.Round(damage * 0.25f));
                    PlayerHp = Math.Max(0, PlayerHp - chipDmg);
                    TotalDamageTaken += chipDmg;
                    _playerInvulnTimer = 0.28f;

                    float awayX, awayZ;
                    DirectionBossToPlayer(out awayX, out awayZ);
                    _playerKnockbackVelX = awayX * (heavyKnockback ? 4.8f : 2.6f);
                    _playerKnockbackVelZ = awayZ * (heavyKnockback ? 4.8f : 2.6f);

                    Emit(new HQSimEvent
                    {
                        Kind = HQSimEventKind.PlayerBlocked,
                        BossAttack = source,
                        Value = chipDmg,
                        PosX = PlayerX + PlayerFacingX * 0.55f,
                        PosZ = PlayerZ + PlayerFacingZ * 0.55f,
                        DirX = PlayerFacingX,
                        DirZ = PlayerFacingZ,
                        Flag = heavyKnockback,
                        Label = "沉桥格挡 (-75%)",
                    });

                    if (PlayerHp <= 0) TriggerPlayerDefeated();
                    return;
                }
            }

            // 4. Clean Unblocked Hit
            PlayerHp = Math.Max(0, PlayerHp - damage);
            TotalDamageTaken += damage;
            CurrentComboCount = 0;
            ActiveMove = HQMoveKind.None;
            ActiveMoveTimer = 0f;
            _lastCompletedMove = HQMoveKind.None;
            _comboChainDepth = 0;
            _comboLinkTimer = 0f;
            _playerInvulnTimer = 0.42f;

            float kbX, kbZ;
            DirectionBossToPlayer(out kbX, out kbZ);

            if (heavyKnockback)
            {
                PlayerState = HQPlayerState.Knockback;
                _playerStateTimer = 0.36f;
                _playerKnockbackVelX = kbX * 8.2f;
                _playerKnockbackVelZ = kbZ * 8.2f;
            }
            else
            {
                PlayerState = HQPlayerState.HitStun;
                _playerHitStunTimer = 0.24f;
                _playerKnockbackVelX = kbX * 4.2f;
                _playerKnockbackVelZ = kbZ * 4.2f;
            }

            Emit(new HQSimEvent
            {
                Kind = HQSimEventKind.PlayerDamaged,
                BossAttack = source,
                Value = damage,
                PosX = PlayerX,
                PosZ = PlayerZ,
                DirX = kbX,
                DirZ = kbZ,
                Flag = heavyKnockback,
                Label = GetBossAttackName(source),
            });

            if (PlayerHp <= 0)
            {
                TriggerPlayerDefeated();
            }
        }

        private void TriggerBossDefeated()
        {
            BossHp = 0;
            BossState = BossAiState.Defeated;
            BossAttack = BossAttackKind.None;
            BossStateTimer = 0f;
            PlayerState = HQPlayerState.Victory;
            PlayerAnimHint = HQPlayerAnimHint.Victory;
            BattleState = HQBattleState.Victory;
            ClearTime = ElapsedTime;
            ComputeFinalScoreAndRank(true);

            Emit(new HQSimEvent
            {
                Kind = HQSimEventKind.BossDefeated,
                Value = Score,
                PosX = BossX,
                PosZ = BossZ,
                DirX = BossFacingX,
                DirZ = BossFacingZ,
                Flag = true,
                Label = Rank,
            });
        }

        private void TriggerPlayerDefeated()
        {
            PlayerHp = 0;
            PlayerState = HQPlayerState.Defeated;
            PlayerAnimHint = HQPlayerAnimHint.Knockback;
            BattleState = HQBattleState.Defeat;
            ClearTime = ElapsedTime;
            ComputeFinalScoreAndRank(false);

            Emit(new HQSimEvent
            {
                Kind = HQSimEventKind.PlayerDefeated,
                Value = Score,
                PosX = PlayerX,
                PosZ = PlayerZ,
                DirX = PlayerFacingX,
                DirZ = PlayerFacingZ,
                Flag = false,
                Label = Rank,
            });
        }

        private void ComputeFinalScoreAndRank(bool victory)
        {
            int dmgPts = TotalDamageDealt * 5;
            int victoryBonus = victory ? 2000 : 0;
            int hpBonus = victory ? PlayerHp * 15 : 0;
            int comboBonus = MaxCombo * 120;
            int techBonus = Parries * 350 + PerfectDodges * 220 + GuardBreaks * 250 + FinisherHits * 300;
            int speedBonus = victory ? Math.Max(0, (int)Math.Round((120f - ClearTime) * 18f)) : 0;

            Score = dmgPts + victoryBonus + hpBonus + comboBonus + techBonus + speedBonus;
            if (!victory)
            {
                Rank = "C";
            }
            else if (Score >= 6400)
            {
                Rank = "S";
            }
            else if (Score >= 5000)
            {
                Rank = "A";
            }
            else if (Score >= 3600)
            {
                Rank = "B";
            }
            else
            {
                Rank = "C";
            }
        }

        private void ResolveSeparationAndBounds(float dt)
        {
            // Keep Toto & Minotaur from overlapping awkwardly (allow tighter pass-by while dodging!)
            bool playerDodging = (PlayerState == HQPlayerState.Dodging);
            bool bossCharging = (BossState == BossAiState.Attack && BossAttack == BossAttackKind.Charge);
            float minSep = playerDodging ? 1.15f : MinSeparation;
            float dx = PlayerX - BossX;
            float dz = PlayerZ - BossZ;
            float distSq = dx * dx + dz * dz;
            if (distSq < minSep * minSep)
            {
                float dist = (float)Math.Sqrt(distSq);
                float nx = dist > 0.001f ? dx / dist : 0f;
                float nz = dist > 0.001f ? dz / dist : -1f;
                float overlap = minSep - dist;
                if (bossCharging)
                {
                    PlayerX += nx * overlap;
                    PlayerZ += nz * overlap;
                }
                else
                {
                    PlayerX += nx * overlap * 0.72f;
                    PlayerZ += nz * overlap * 0.72f;
                    BossX -= nx * overlap * 0.28f;
                    BossZ -= nz * overlap * 0.28f;
                }
            }

            float px = PlayerX, pz = PlayerZ;
            ClampInsideArena(ref px, ref pz, PlayerRadius);
            PlayerX = px; PlayerZ = pz;

            float bx = BossX, bz = BossZ;
            ClampInsideArena(ref bx, ref bz, BossRadius);
            BossX = bx; BossZ = bz;
        }

        private static void ClampInsideArena(ref float x, ref float z, float entityRadius)
        {
            float maxR = ArenaRadius - entityRadius;
            float rSq = x * x + z * z;
            if (rSq > maxR * maxR)
            {
                float r = (float)Math.Sqrt(rSq);
                x = (x / r) * maxR;
                z = (z / r) * maxR;
            }
        }

        private void UpdatePlayerAnimHint(HQFrameInput input)
        {
            switch (PlayerState)
            {
                case HQPlayerState.Victory:
                    PlayerAnimHint = HQPlayerAnimHint.Victory;
                    return;
                case HQPlayerState.Defeated:
                case HQPlayerState.Knockback:
                    PlayerAnimHint = HQPlayerAnimHint.Knockback;
                    return;
                case HQPlayerState.HitStun:
                    PlayerAnimHint = HQPlayerAnimHint.Hit;
                    return;
                case HQPlayerState.Recover:
                    PlayerAnimHint = HQPlayerAnimHint.Recover;
                    return;
                case HQPlayerState.Blocking:
                    PlayerAnimHint = HQPlayerAnimHint.Block;
                    return;
                case HQPlayerState.Dodging:
                    PlayerAnimHint = HQPlayerAnimHint.Dodge;
                    return;
                case HQPlayerState.Attacking:
                    switch (ActiveMove)
                    {
                        case HQMoveKind.LightPunch1: PlayerAnimHint = HQPlayerAnimHint.LightPunch1; break;
                        case HQMoveKind.LightPunch2: PlayerAnimHint = HQPlayerAnimHint.LightPunch2; break;
                        case HQMoveKind.HeavyPunch: PlayerAnimHint = HQPlayerAnimHint.HeavyPunch; break;
                        case HQMoveKind.PalmStrike: PlayerAnimHint = HQPlayerAnimHint.PalmStrike; break;
                        case HQMoveKind.BlockCounter: PlayerAnimHint = HQPlayerAnimHint.HeavyPunch; break;
                        case HQMoveKind.DodgeCounter: PlayerAnimHint = HQPlayerAnimHint.LightPunch2; break;
                        case HQMoveKind.ComboFinisher: PlayerAnimHint = HQPlayerAnimHint.ComboFinisher; break;
                        default: PlayerAnimHint = HQPlayerAnimHint.LightPunch1; break;
                    }
                    return;
                case HQPlayerState.Moving:
                    {
                        float toBx = BossX - PlayerX;
                        float toBz = BossZ - PlayerZ;
                        float dot = toBx * input.MoveX + toBz * input.MoveZ;
                        PlayerAnimHint = dot < -0.2f ? HQPlayerAnimHint.StepBack : HQPlayerAnimHint.StepFwd;
                    }
                    return;
                default:
                    PlayerAnimHint = DistancePlayerToBoss() <= 7.0f ? HQPlayerAnimHint.Stance : HQPlayerAnimHint.Idle;
                    return;
            }
        }

        private float DistancePlayerToBoss()
        {
            float dx = BossX - PlayerX;
            float dz = BossZ - PlayerZ;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        private void FacePlayerTowardBoss()
        {
            float dx = BossX - PlayerX;
            float dz = BossZ - PlayerZ;
            float d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d > 0.001f) { PlayerFacingX = dx / d; PlayerFacingZ = dz / d; }
        }

        private void FaceBossTowardPlayer()
        {
            float dx = PlayerX - BossX;
            float dz = PlayerZ - BossZ;
            float d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d > 0.001f) { BossFacingX = dx / d; BossFacingZ = dz / d; }
        }

        private void DirectionBossToPlayer(out float dirX, out float dirZ)
        {
            float dx = PlayerX - BossX;
            float dz = PlayerZ - BossZ;
            float d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d > 0.001f) { dirX = dx / d; dirZ = dz / d; }
            else { dirX = 0f; dirZ = -1f; }
        }

        private void Emit(HQSimEvent ev)
        {
            _events.Add(ev);
        }
    }
}
