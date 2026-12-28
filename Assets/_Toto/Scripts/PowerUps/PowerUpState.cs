// Toto 快跑 - power-up timer & state controller (engine independent).
using System;

namespace Toto.Sim
{
    public sealed class PowerUpState
    {
        public bool HasShield { get; private set; }
        public float ShieldInvulnTimer { get; private set; }
        public float MagnetTimer { get; private set; }
        public float CherryBoostTimer { get; private set; }

        public bool IsInvulnerable { get { return ShieldInvulnTimer > 0f; } }
        public bool HasMagnet { get { return MagnetTimer > 0f; } }
        public bool HasCherryBoost { get { return CherryBoostTimer > 0f; } }

        public int CherryMultiplier(RunConfig cfg) { return HasCherryBoost ? cfg.CherryBoostMultiplier : 1; }

        public void Reset()
        {
            HasShield = false;
            ShieldInvulnTimer = 0f;
            MagnetTimer = 0f;
            CherryBoostTimer = 0f;
        }

        public void Activate(PickupKind kind, RunConfig cfg)
        {
            switch (kind)
            {
                case PickupKind.Shield:
                    HasShield = true;
                    break;
                case PickupKind.Magnet:
                    MagnetTimer = Math.Max(MagnetTimer, cfg.MagnetDuration);
                    break;
                case PickupKind.CherryBoost:
                    CherryBoostTimer = Math.Max(CherryBoostTimer, cfg.CherryBoostDuration);
                    break;
            }
        }

        /// <summary>Consumes the shield on obstacle impact. Returns true if impact was absorbed.</summary>
        public bool TryAbsorbHit(RunConfig cfg)
        {
            if (IsInvulnerable) return true;
            if (!HasShield) return false;
            HasShield = false;
            ShieldInvulnTimer = cfg.ShieldInvulnerableTime;
            return true;
        }

        /// <summary>Advances timers during Playing state only (frozen when paused).</summary>
        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            if (ShieldInvulnTimer > 0f) ShieldInvulnTimer = Math.Max(0f, ShieldInvulnTimer - dt);
            if (MagnetTimer > 0f) MagnetTimer = Math.Max(0f, MagnetTimer - dt);
            if (CherryBoostTimer > 0f) CherryBoostTimer = Math.Max(0f, CherryBoostTimer - dt);
        }
    }
}
