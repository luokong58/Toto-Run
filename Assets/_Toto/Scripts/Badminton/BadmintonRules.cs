// Toto 快跑 V2.1 - Pure C# 5 Badminton physics, BWF singles rules, timing-window shot solver & AI brain.
// Zero UnityEngine dependency so Roslyn / .NET csc.exe compiles cleanly for offline SimTests.
using System;
using System.Collections.Generic;

namespace Toto.Sim
{
    public enum BadmintonDifficulty
    {
        Practice = 0,
        Easy = 1,
        Normal = 2,
        Hard = 3,
    }

    public enum ShotKind
    {
        Normal = 0,
        Smash = 1,
        Drop = 2,
        Clear = 3,
        Lift = 4,
        NetKill = 5,
        Serve = 6,
    }

    public enum TimingQuality
    {
        Miss = 0,
        EarlyLate = 1,
        Good = 2,
        Perfect = 3,
    }

    public enum BadmintonMatchState
    {
        WaitingServe = 0,
        Rally = 1,
        PointPause = 2,
        MatchOver = 3,
    }

    public enum ShuttleEventKind
    {
        None = 0,
        NetFault = 1,
        NetCordGrazed = 2,
        GroundIn = 3,
        GroundOut = 4,
        HitByPlayer = 5,
        HitByAi = 6,
        ServeLaunched = 7,
        PointAwarded = 8,
        MatchFinished = 9,
    }

    /// <summary>BWF regulation court dimensions and boundary helpers (Player: South z &lt; 0, AI: North z &gt; 0).</summary>
    public static class BadmintonCourt
    {
        public const float HalfLength = 6.70f;
        public const float SinglesHalfWidth = 2.59f;
        public const float DoublesHalfWidth = 3.05f;
        public const float ShortServiceZ = 1.98f;
        public const float DoublesLongServiceZ = 5.94f;
        public const float NetCenterHeight = 1.524f;
        public const float NetPostHeight = 1.55f;
        public const float GroundImpactY = 0.04f;

        // Playable court apron bounds (strictly prevents crossing net at z = 0)
        public const float PlayerMinZ = -7.10f;
        public const float PlayerMaxZ = -0.55f;
        public const float AiMinZ = 0.55f;
        public const float AiMaxZ = 7.10f;
        public const float CourtApronMaxX = 3.40f;

        // Shared reach and height tolerances (strictly identical for Player and AI)
        public const float MaxReach = 2.15f;
        public const float GoodReach = 1.68f;
        public const float PerfectReach = 1.15f;
        public const float SmashMinHeight = 1.45f;
        public const float MaxHitHeight = 3.10f;
        public const float RacketCenterY = 1.35f;

        public static float NetHeightAtX(float x)
        {
            float t = Math.Abs(x) / DoublesHalfWidth;
            if (t > 1f) t = 1f;
            return NetCenterHeight + (NetPostHeight - NetCenterHeight) * t;
        }

        public static bool IsSinglesInBounds(float x, float z)
        {
            return Math.Abs(x) <= SinglesHalfWidth && Math.Abs(z) <= HalfLength;
        }

        public static bool IsInPlayerCourt(float x, float z)
        {
            return Math.Abs(x) <= SinglesHalfWidth && z >= -HalfLength && z <= 0f;
        }

        public static bool IsInAiCourt(float x, float z)
        {
            return Math.Abs(x) <= SinglesHalfWidth && z >= 0f && z <= HalfLength;
        }

        public static void ClampPlayerPosition(ref float x, ref float z)
        {
            if (x < -CourtApronMaxX) x = -CourtApronMaxX;
            if (x > CourtApronMaxX) x = CourtApronMaxX;
            if (z < PlayerMinZ) z = PlayerMinZ;
            if (z > PlayerMaxZ) z = PlayerMaxZ;
        }

        public static void ClampAiPosition(ref float x, ref float z)
        {
            if (x < -CourtApronMaxX) x = -CourtApronMaxX;
            if (x > CourtApronMaxX) x = CourtApronMaxX;
            if (z < AiMinZ) z = AiMinZ;
            if (z > AiMaxZ) z = AiMaxZ;
        }
    }

    public sealed class ShuttleState
    {
        public float X;
        public float Y;
        public float Z;
        public float Vx;
        public float Vy;
        public float Vz;

        public bool Active;
        public bool LastHitByPlayer;
        public ShotKind LastShotKind;
        public TimingQuality LastTiming;
        public bool GrazedNet;
        public bool HitNetFault;
        public bool Landed;
        public float LandX;
        public float LandZ;
        public float FlightTime;

        public float Speed
        {
            get { return (float)Math.Sqrt(Vx * Vx + Vy * Vy + Vz * Vz); }
        }

        public ShuttleState Clone()
        {
            ShuttleState c = new ShuttleState();
            c.X = X;
            c.Y = Y;
            c.Z = Z;
            c.Vx = Vx;
            c.Vy = Vy;
            c.Vz = Vz;
            c.Active = Active;
            c.LastHitByPlayer = LastHitByPlayer;
            c.LastShotKind = LastShotKind;
            c.LastTiming = LastTiming;
            c.GrazedNet = GrazedNet;
            c.HitNetFault = HitNetFault;
            c.Landed = Landed;
            c.LandX = LandX;
            c.LandZ = LandZ;
            c.FlightTime = FlightTime;
            return c;
        }
    }

    public struct LandingPrediction
    {
        public bool Valid;
        public float LandX;
        public float LandZ;
        public float TimeToLand;
        public bool WillHitNet;
        public bool CrossesNet;
        public float PeakY;
        public bool InBounds;
    }

    public struct ShotResult
    {
        public bool Success;
        public ShotKind ActualShot;
        public TimingQuality Timing;
        public float LaunchSpeed;
        public float TargetX;
        public float TargetZ;
        public string CallText;
    }

    public struct BadmintonSimEvent
    {
        public ShuttleEventKind Kind;
        public bool ByPlayer;
        public ShotKind Shot;
        public TimingQuality Timing;
        public float X;
        public float Y;
        public float Z;
        public string Message;
    }

    /// <summary>Aerodynamic shuttlecock integrator, net collision, timing evaluation &amp; drag-compensated ballistic solver.</summary>
    public static class BadmintonPhysics
    {
        public const float Gravity = 9.81f;
        public const float TerminalVelocity = 6.85f;
        public const float DragCoeff = Gravity / (TerminalVelocity * TerminalVelocity); // ~0.209068 m^-1
        public const float MaxSubStep = 0.005f;

        /// <summary>Advances aerodynamic shuttlecock flight with sub-stepping (dt &lt;= 0.005s), net collision &amp; ground detection.</summary>
        public static ShuttleEventKind Step(ShuttleState s, float dt)
        {
            if (s == null || dt <= 0f) return ShuttleEventKind.None;

            // Even after a net fault, let the shuttle fall visually until it touches the floor.
            if (!s.Active)
            {
                if (s.HitNetFault && !s.Landed)
                {
                    StepFallingAfterFault(s, dt);
                }
                return ShuttleEventKind.None;
            }

            int subSteps = (int)Math.Ceiling(dt / MaxSubStep);
            if (subSteps < 1) subSteps = 1;
            if (subSteps > 64) subSteps = 64;
            float h = dt / subSteps;

            ShuttleEventKind resultEvent = ShuttleEventKind.None;

            for (int i = 0; i < subSteps; i++)
            {
                float prevX = s.X;
                float prevY = s.Y;
                float prevZ = s.Z;

                IntegrateSubStep(s, h);
                s.FlightTime += h;

                // Net plane crossing test (z = 0)
                if ((prevZ < 0f && s.Z >= 0f) || (prevZ > 0f && s.Z <= 0f))
                {
                    float denom = Math.Abs(s.Z - prevZ);
                    float alpha = denom > 1e-6f ? Math.Abs(prevZ) / denom : 0.5f;
                    if (alpha < 0f) alpha = 0f;
                    if (alpha > 1f) alpha = 1f;

                    float crossX = prevX + (s.X - prevX) * alpha;
                    float crossY = prevY + (s.Y - prevY) * alpha;

                    if (Math.Abs(crossX) <= BadmintonCourt.DoublesHalfWidth + 0.14f)
                    {
                        float netH = BadmintonCourt.NetHeightAtX(crossX);
                        if (crossY < netH - 0.05f)
                        {
                            // Solid net impact -> bounce back weakly onto hitter's side
                            s.X = crossX;
                            s.Y = crossY > BadmintonCourt.GroundImpactY ? crossY : BadmintonCourt.GroundImpactY;
                            s.Z = prevZ < 0f ? -0.05f : 0.05f;
                            s.Vx *= 0.25f;
                            s.Vy = s.Vy < -0.6f ? s.Vy * 0.25f : -0.8f;
                            s.Vz = -s.Vz * 0.15f;
                            s.HitNetFault = true;
                            s.Active = false;
                            return ShuttleEventKind.NetFault;
                        }
                        else if (crossY <= netH + 0.06f && !s.GrazedNet)
                        {
                            // Top net-tape graze -> realistic cord drag & tumble over
                            s.GrazedNet = true;
                            float dirZ = s.Vz >= 0f ? 1f : -1f;
                            float dampedVz = Math.Abs(s.Vz) * 0.42f;
                            if (dampedVz < 2.2f) dampedVz = 2.2f;
                            s.Vz = dirZ * dampedVz;
                            s.Vx *= 0.65f;
                            s.Vy = 1.05f;
                            if (s.Y < netH + 0.05f) s.Y = netH + 0.05f;
                            resultEvent = ShuttleEventKind.NetCordGrazed;
                        }
                    }
                }

                // Ground impact detection (y <= 0.04m)
                if (s.Y <= BadmintonCourt.GroundImpactY)
                {
                    float denomY = prevY - s.Y;
                    float t = denomY > 1e-6f ? (prevY - BadmintonCourt.GroundImpactY) / denomY : 1f;
                    if (t < 0f) t = 0f;
                    if (t > 1f) t = 1f;

                    s.LandX = prevX + (s.X - prevX) * t;
                    s.LandZ = prevZ + (s.Z - prevZ) * t;
                    s.X = s.LandX;
                    s.Y = BadmintonCourt.GroundImpactY;
                    s.Z = s.LandZ;
                    s.Vx = 0f;
                    s.Vy = 0f;
                    s.Vz = 0f;
                    s.Active = false;
                    s.Landed = true;

                    bool inBounds = BadmintonCourt.IsSinglesInBounds(s.LandX, s.LandZ);
                    return inBounds ? ShuttleEventKind.GroundIn : ShuttleEventKind.GroundOut;
                }
            }

            return resultEvent;
        }

        private static void IntegrateSubStep(ShuttleState s, float h)
        {
            // Midpoint RK2 integration of quadratic aerodynamic drag + gravity
            float v1 = (float)Math.Sqrt(s.Vx * s.Vx + s.Vy * s.Vy + s.Vz * s.Vz);
            float ax1 = -DragCoeff * v1 * s.Vx;
            float ay1 = -Gravity - DragCoeff * v1 * s.Vy;
            float az1 = -DragCoeff * v1 * s.Vz;

            float halfH = 0.5f * h;
            float mvx = s.Vx + ax1 * halfH;
            float mvy = s.Vy + ay1 * halfH;
            float mvz = s.Vz + az1 * halfH;

            float v2 = (float)Math.Sqrt(mvx * mvx + mvy * mvy + mvz * mvz);
            float ax2 = -DragCoeff * v2 * mvx;
            float ay2 = -Gravity - DragCoeff * v2 * mvy;
            float az2 = -DragCoeff * v2 * mvz;

            s.X += mvx * h;
            s.Y += mvy * h;
            s.Z += mvz * h;
            s.Vx += ax2 * h;
            s.Vy += ay2 * h;
            s.Vz += az2 * h;
        }

        private static void StepFallingAfterFault(ShuttleState s, float dt)
        {
            if (dt > 0.05f) dt = 0.05f;
            IntegrateSubStep(s, dt);
            if (s.Y <= BadmintonCourt.GroundImpactY)
            {
                s.Y = BadmintonCourt.GroundImpactY;
                s.Vx = 0f;
                s.Vy = 0f;
                s.Vz = 0f;
                s.LandX = s.X;
                s.LandZ = s.Z;
                s.Landed = true;
            }
        }

        /// <summary>Forward-integrates shuttle flight without mutating input state to predict exact landing spot and time.</summary>
        public static LandingPrediction PredictLanding(ShuttleState source, float maxTime = 4.0f)
        {
            LandingPrediction pred = new LandingPrediction();
            if (source == null || !source.Active) return pred;

            ShuttleState sim = source.Clone();
            float startZ = sim.Z;
            pred.PeakY = sim.Y;
            float elapsed = 0f;
            const float stepDt = 0.01f;

            while (elapsed < maxTime && sim.Active)
            {
                ShuttleEventKind ev = Step(sim, stepDt);
                elapsed += stepDt;
                if (sim.Y > pred.PeakY) pred.PeakY = sim.Y;
                if ((startZ < 0f && sim.Z >= 0f) || (startZ > 0f && sim.Z <= 0f)) pred.CrossesNet = true;

                if (ev == ShuttleEventKind.NetFault)
                {
                    pred.Valid = true;
                    pred.WillHitNet = true;
                    pred.LandX = sim.X;
                    pred.LandZ = sim.Z;
                    pred.TimeToLand = elapsed;
                    pred.InBounds = false;
                    return pred;
                }
                if (ev == ShuttleEventKind.GroundIn || ev == ShuttleEventKind.GroundOut)
                {
                    pred.Valid = true;
                    pred.LandX = sim.LandX;
                    pred.LandZ = sim.LandZ;
                    pred.TimeToLand = elapsed;
                    pred.InBounds = (ev == ShuttleEventKind.GroundIn);
                    return pred;
                }
            }

            pred.Valid = true;
            pred.LandX = sim.X;
            pred.LandZ = sim.Z;
            pred.TimeToLand = elapsed;
            pred.InBounds = BadmintonCourt.IsSinglesInBounds(sim.X, sim.Z);
            return pred;
        }

        /// <summary>
        /// Evaluates reach &amp; vertical timing quality. Never grants an unconditional hit when out of reach!
        /// Smash requires shuttleY &gt;= 1.45m to achieve Perfect smash timing; below 1.45m callers fall back to crisp drive.
        /// </summary>
        public static TimingQuality EvaluateTiming(float dist3D, float shuttleY, ShotKind kind)
        {
            if (dist3D > BadmintonCourt.MaxReach) return TimingQuality.Miss;
            if (shuttleY < BadmintonCourt.GroundImpactY || shuttleY > BadmintonCourt.MaxHitHeight) return TimingQuality.Miss;

            if (kind == ShotKind.Smash)
            {
                if (shuttleY < BadmintonCourt.SmashMinHeight)
                {
                    // Below smash height: falls back to drive in shot solver, cannot earn Perfect smash timing
                    if (dist3D <= BadmintonCourt.GoodReach) return TimingQuality.Good;
                    return TimingQuality.EarlyLate;
                }
                if (dist3D <= BadmintonCourt.PerfectReach && shuttleY >= 1.60f) return TimingQuality.Perfect;
                if (dist3D <= BadmintonCourt.GoodReach) return TimingQuality.Good;
                return TimingQuality.EarlyLate;
            }

            if (kind == ShotKind.NetKill)
            {
                if (shuttleY < 1.25f) return dist3D <= BadmintonCourt.GoodReach ? TimingQuality.Good : TimingQuality.EarlyLate;
                if (dist3D <= BadmintonCourt.PerfectReach) return TimingQuality.Perfect;
                if (dist3D <= BadmintonCourt.GoodReach) return TimingQuality.Good;
                return TimingQuality.EarlyLate;
            }

            if (dist3D <= BadmintonCourt.PerfectReach && shuttleY >= 0.30f && shuttleY <= 2.75f)
                return TimingQuality.Perfect;
            if (dist3D <= BadmintonCourt.GoodReach)
                return TimingQuality.Good;
            return TimingQuality.EarlyLate;
        }

        /// <summary>Resolves requested shot against shuttle height &amp; court depth (e.g., low smash falls back to crisp drive).</summary>
        public static ShotKind ResolveEffectiveShot(ShotKind requested, float shuttleY, float hitterZ, bool isPlayer)
        {
            if (requested == ShotKind.Serve) return ShotKind.Serve;
            float distToNet = Math.Abs(hitterZ);

            if (requested == ShotKind.Smash)
            {
                if (shuttleY < BadmintonCourt.SmashMinHeight) return ShotKind.Normal;
                if (distToNet < 2.25f && shuttleY >= 1.55f) return ShotKind.NetKill;
                return ShotKind.Smash;
            }
            if (requested == ShotKind.NetKill)
            {
                if (shuttleY < 1.30f) return ShotKind.Lift;
                return ShotKind.NetKill;
            }
            if (requested == ShotKind.Clear && shuttleY < 1.10f)
            {
                return ShotKind.Lift;
            }
            if (requested == ShotKind.Normal)
            {
                if (distToNet < 2.35f && shuttleY >= 1.62f) return ShotKind.NetKill;
                if (shuttleY < 1.05f && distToNet < 3.40f) return ShotKind.Lift;
            }
            return requested;
        }

        /// <summary>
        /// Computes true aerodynamic drag-compensated ballistic velocity so Clears sail deep to the backline,
        /// Drops skim cleanly over the net (~1.75m apex) into the forecourt, and Smashes fire steeply downward at 26-32 m/s.
        /// </summary>
        public static void SolveShotVelocity(
            float fromX, float fromY, float fromZ,
            float targetX, float targetZ,
            ShotKind kind, TimingQuality timing, float powerCharge,
            out float vx, out float vy, out float vz)
        {
            if (powerCharge < 0f) powerCharge = 0f;
            if (powerCharge > 1f) powerCharge = 1f;

            // Ensure target is on opponent's half of the court
            float dirSign = fromZ < 0f ? 1f : -1f;
            if (dirSign > 0f && targetZ < 0.75f) targetZ = 0.75f;
            if (dirSign < 0f && targetZ > -0.75f) targetZ = -0.75f;

            float dx = targetX - fromX;
            float dz = targetZ - fromZ;
            float horizDist = (float)Math.Sqrt(dx * dx + dz * dz);
            if (horizDist < 0.8f)
            {
                dz = dirSign * 3.0f;
                dx = 0f;
                horizDist = 3.0f;
            }
            float ux = dx / horizDist;
            float uz = dz / horizDist;

            float absFromZ = Math.Abs(fromZ);
            float absTargetZ = Math.Abs(targetZ);
            float tNet = absFromZ / Math.Max(0.2f, absFromZ + absTargetZ);
            float netDist = horizDist * tNet;
            float crossX = fromX + dx * tNet;
            float netH = BadmintonCourt.NetHeightAtX(crossX);

            // Timing quality slightly scales precision & crispness
            float timingPowerMul = timing == TimingQuality.Perfect ? 1.05f : (timing == TimingQuality.Good ? 1.0f : 0.91f);

            if (kind == ShotKind.Smash || kind == ShotKind.NetKill)
            {
                SolveSmashVelocity(fromY, netDist, horizDist, netH, ux, uz, kind, timing, powerCharge, out vx, out vy, out vz);
                return;
            }

            float desiredNetY;
            float minAngleDeg;
            float maxAngleDeg;
            float maxSolveSpeed = 78f;

            switch (kind)
            {
                case ShotKind.Clear:
                    desiredNetY = netH + 1.85f + powerCharge * 0.45f;
                    minAngleDeg = 22f;
                    maxAngleDeg = 60f;
                    break;
                case ShotKind.Lift:
                    desiredNetY = netH + 2.05f + powerCharge * 0.40f;
                    minAngleDeg = 30f;
                    maxAngleDeg = 68f;
                    break;
                case ShotKind.Drop:
                    // Skims cleanly just over the net (~1.72-1.80m) and drops steeply in the forecourt
                    desiredNetY = netH + (timing == TimingQuality.Perfect ? 0.19f : (timing == TimingQuality.Good ? 0.24f : 0.30f));
                    minAngleDeg = -6f;
                    maxAngleDeg = 58f;
                    maxSolveSpeed = 48f;
                    break;
                case ShotKind.Serve:
                    // High flick serve if aiming deep, crisp short serve if aiming near short service line
                    desiredNetY = absTargetZ > 4.5f ? (netH + 1.55f) : (netH + 0.38f);
                    minAngleDeg = 12f;
                    maxAngleDeg = 58f;
                    break;
                default: // Normal crisp drive/rally shot
                    desiredNetY = netH + (fromY >= 1.55f ? 0.28f : 0.55f);
                    minAngleDeg = -4f;
                    maxAngleDeg = 52f;
                    break;
            }

            // Two-level drag-compensated bisection:
            // Outer bisection tunes launch elevation angle to match desiredNetY at z = 0;
            // Inner bisection tunes launch speed so true quadratic-drag trajectory lands at horizDist.
            float loAng = minAngleDeg;
            float hiAng = maxAngleDeg;
            float bestSpeed = 20f;
            float bestAngDeg = 25f;

            for (int outer = 0; outer < 7; outer++)
            {
                float midAng = 0.5f * (loAng + hiAng);
                float solvedSpeed;
                float netY;
                float peakY;
                SolveSpeedForDistance(fromY, netDist, horizDist, midAng, 5.5f, maxSolveSpeed, out solvedSpeed, out netY, out peakY);

                bestSpeed = solvedSpeed;
                bestAngDeg = midAng;

                if (netY < desiredNetY)
                    loAng = midAng;
                else
                    hiAng = midAng;
            }

            // Slight speed tweak for EarlyLate timing (keeps Good & Perfect pinpoint accurate)
            if (timing == TimingQuality.EarlyLate)
            {
                bestSpeed *= timingPowerMul;
            }

            float rad = bestAngDeg * (float)(Math.PI / 180.0);
            float cosA = (float)Math.Cos(rad);
            float sinA = (float)Math.Sin(rad);
            vx = ux * bestSpeed * cosA;
            vy = bestSpeed * sinA;
            vz = uz * bestSpeed * cosA;
        }

        private static void SolveSmashVelocity(
            float fromY, float netDist, float horizDist, float netH,
            float ux, float uz,
            ShotKind kind, TimingQuality timing, float powerCharge,
            out float vx, out float vy, out float vz)
        {
            // Regulation fast smash speed band: 26-32 m/s (NetKill: 21-26 m/s)
            float baseSpeed;
            if (kind == ShotKind.NetKill)
            {
                baseSpeed = 21.5f + powerCharge * 3.5f + (timing == TimingQuality.Perfect ? 1.0f : 0f);
            }
            else
            {
                baseSpeed = 26.5f + powerCharge * 4.0f;
                if (timing == TimingQuality.Perfect) baseSpeed += 1.5f;
                else if (timing == TimingQuality.EarlyLate) baseSpeed -= 0.5f;
                if (baseSpeed < 26.0f) baseSpeed = 26.0f;
                if (baseSpeed > 32.0f) baseSpeed = 32.0f;
            }

            // Clear the net tape cleanly, aiming steeply downward whenever contact height allows!
            float minNetY = netH + (timing == TimingQuality.Perfect ? 0.11f : (timing == TimingQuality.Good ? 0.15f : 0.08f));

            // Binary search steepest angle that clears minNetY at z = 0
            float loDeg = -38f;
            float hiDeg = 18f;
            float chosenDeg = -6f;

            for (int iter = 0; iter < 11; iter++)
            {
                float midDeg = 0.5f * (loDeg + hiDeg);
                float landDist;
                float netY;
                float peakY;
                Simulate2D(fromY, netDist, baseSpeed, midDeg, out landDist, out netY, out peakY);

                if (netY < minNetY)
                {
                    loDeg = midDeg;
                }
                else
                {
                    chosenDeg = midDeg;
                    // If we already clear the net AND reach past the target, try even steeper downward!
                    if (landDist >= horizDist * 0.88f)
                        hiDeg = midDeg;
                    else
                        loDeg = midDeg;
                }
            }

            // Final verification: guarantee Good/Perfect smashes never clip the net tape
            float checkLand, checkNetY, checkPeak;
            Simulate2D(fromY, netDist, baseSpeed, chosenDeg, out checkLand, out checkNetY, out checkPeak);
            if (checkNetY < minNetY && timing != TimingQuality.EarlyLate)
            {
                chosenDeg = hiDeg;
            }

            float rad = chosenDeg * (float)(Math.PI / 180.0);
            float cosA = (float)Math.Cos(rad);
            float sinA = (float)Math.Sin(rad);
            vx = ux * baseSpeed * cosA;
            vy = baseSpeed * sinA;
            vz = uz * baseSpeed * cosA;
        }

        private static void SolveSpeedForDistance(
            float fromY, float netDist, float targetDist, float angleDeg,
            float minSpeed, float maxSpeed,
            out float solvedSpeed, out float netY, out float peakY)
        {
            float lo = minSpeed;
            float hi = maxSpeed;
            solvedSpeed = 0.5f * (lo + hi);
            netY = fromY;
            peakY = fromY;

            for (int i = 0; i < 11; i++)
            {
                float mid = 0.5f * (lo + hi);
                float landDist;
                Simulate2D(fromY, netDist, mid, angleDeg, out landDist, out netY, out peakY);
                solvedSpeed = mid;
                if (landDist < targetDist)
                    lo = mid;
                else
                    hi = mid;
            }
        }

        private static void Simulate2D(
            float fromY, float netDist, float speed, float angleDeg,
            out float landDist, out float netY, out float peakY)
        {
            float rad = angleDeg * (float)(Math.PI / 180.0);
            float r = 0f;
            float y = fromY;
            float vr = speed * (float)Math.Cos(rad);
            float vy = speed * (float)Math.Sin(rad);

            peakY = y;
            netY = -1f;
            bool passedNet = false;
            const float h = 0.008f;

            for (int step = 0; step < 500; step++)
            {
                float prevR = r;
                float prevY = y;

                float v1 = (float)Math.Sqrt(vr * vr + vy * vy);
                float ar1 = -DragCoeff * v1 * vr;
                float ay1 = -Gravity - DragCoeff * v1 * vy;

                float mvr = vr + ar1 * (0.5f * h);
                float mvy = vy + ay1 * (0.5f * h);
                float v2 = (float)Math.Sqrt(mvr * mvr + mvy * mvy);
                float ar2 = -DragCoeff * v2 * mvr;
                float ay2 = -Gravity - DragCoeff * v2 * mvy;

                r += mvr * h;
                y += mvy * h;
                vr += ar2 * h;
                vy += ay2 * h;

                if (y > peakY) peakY = y;

                if (!passedNet && r >= netDist)
                {
                    float denom = r - prevR;
                    float a = denom > 1e-6f ? (netDist - prevR) / denom : 1f;
                    if (a < 0f) a = 0f;
                    if (a > 1f) a = 1f;
                    netY = prevY + (y - prevY) * a;
                    passedNet = true;
                }

                if (y <= BadmintonCourt.GroundImpactY)
                {
                    float denomY = prevY - y;
                    float t = denomY > 1e-6f ? (prevY - BadmintonCourt.GroundImpactY) / denomY : 1f;
                    if (t < 0f) t = 0f;
                    if (t > 1f) t = 1f;
                    landDist = prevR + (r - prevR) * t;
                    if (!passedNet) netY = BadmintonCourt.GroundImpactY;
                    return;
                }
            }

            landDist = r;
            if (!passedNet) netY = y;
        }
    }

    /// <summary>
    /// Physically grounded Badminton AI opponent (North court z &gt; 0).
    /// Forward-integrates aerodynamic shuttle flight, obeys identical movement bounds &amp; reach windows (zero teleporting),
    /// and scales strategy across Practice, Easy, Normal, and Hard difficulties.
    /// </summary>
    public sealed class BadmintonAiBrain
    {
        public BadmintonDifficulty Difficulty { get; private set; }
        public float X { get; private set; }
        public float Z { get; private set; }
        public float Vx { get; private set; }
        public float Vz { get; private set; }
        public float MaxSpeed { get; private set; }
        public float ReactionDelay { get; private set; }
        public float TargetMoveX { get; private set; }
        public float TargetMoveZ { get; private set; }
        public ShotKind LastSwingShot { get; private set; }
        public float SwingAnimTimer { get; private set; }
        public bool LastSwingBackhand { get; private set; }

        private float _reactionTimer;
        private bool _reactingToIncoming;
        private bool _decidedLetOut;
        private float _serveWaitTimer;
        private float _hitCooldown;
        private float _accelRate;
        private LandingPrediction _cachedPred;
        private float _predRefreshTimer;

        public void Configure(BadmintonDifficulty difficulty)
        {
            Difficulty = difficulty;
            switch (difficulty)
            {
                case BadmintonDifficulty.Practice:
                    MaxSpeed = 5.4f;
                    ReactionDelay = 0.12f;
                    _accelRate = 18.0f;
                    break;
                case BadmintonDifficulty.Easy:
                    MaxSpeed = 4.3f;
                    ReactionDelay = 0.36f;
                    _accelRate = 13.5f;
                    break;
                case BadmintonDifficulty.Normal:
                    MaxSpeed = 5.8f;
                    ReactionDelay = 0.22f;
                    _accelRate = 16.5f;
                    break;
                default: // Hard
                    MaxSpeed = 7.0f;
                    ReactionDelay = 0.10f;
                    _accelRate = 21.0f;
                    break;
            }
        }

        public void ResetForPoint(bool aiServes, bool evenScore)
        {
            Vx = 0f;
            Vz = 0f;
            _reactingToIncoming = false;
            _reactionTimer = 0f;
            _decidedLetOut = false;
            _hitCooldown = 0f;
            _predRefreshTimer = 0f;
            SwingAnimTimer = 0f;

            if (aiServes)
            {
                X = evenScore ? -0.95f : 0.95f;
                Z = 2.45f;
                _serveWaitTimer = 0.85f;
            }
            else
            {
                X = evenScore ? -0.90f : 0.90f;
                Z = 3.55f;
                _serveWaitTimer = 0f;
            }
            TargetMoveX = X;
            TargetMoveZ = Z;
        }

        public void NotifyPlayerHit(ShotKind shotKind = ShotKind.Normal)
        {
            _reactingToIncoming = true;
            float smashExtra = 0f;
            if (shotKind == ShotKind.Smash || shotKind == ShotKind.NetKill)
            {
                if (Difficulty == BadmintonDifficulty.Easy) smashExtra = 0.15f;
                else if (Difficulty == BadmintonDifficulty.Normal) smashExtra = 0.09f;
                else if (Difficulty == BadmintonDifficulty.Hard) smashExtra = 0.03f;
            }
            _reactionTimer = ReactionDelay + smashExtra;
            _decidedLetOut = false;
            _predRefreshTimer = 0f;
        }

        public void TickWaitingServe(float dt, bool aiServes, out bool wantServe, out float aimX, out float aimZ, DeterministicRandom rng)
        {
            wantServe = false;
            aimX = 0f;
            aimZ = -3.6f;
            if (SwingAnimTimer > 0f) SwingAnimTimer -= dt;

            if (!aiServes)
            {
                MoveToward(TargetMoveX, TargetMoveZ, dt, 0.7f);
                return;
            }

            MoveToward(TargetMoveX, TargetMoveZ, dt, 0.7f);
            _serveWaitTimer -= dt;
            if (_serveWaitTimer <= 0f)
            {
                wantServe = true;
                // Legal diagonal-ish service box target on player's half
                float targetSide = X < 0f ? 1f : -1f;
                if (Difficulty == BadmintonDifficulty.Practice)
                {
                    aimX = rng.Range(-0.85f, 0.85f);
                    aimZ = rng.Range(-3.9f, -2.9f);
                }
                else if (Difficulty == BadmintonDifficulty.Hard && rng.Chance(0.35))
                {
                    // Deceptive flick serve deep
                    aimX = targetSide * rng.Range(0.75f, 1.95f);
                    aimZ = rng.Range(-6.15f, -5.45f);
                }
                else
                {
                    aimX = targetSide * rng.Range(0.45f, 1.75f);
                    aimZ = rng.Range(-4.2f, -2.35f);
                }
                LastSwingShot = ShotKind.Serve;
                LastSwingBackhand = false;
                SwingAnimTimer = 0.42f;
            }
        }

        public bool TickRally(
            ShuttleState shuttle,
            float playerX, float playerZ,
            float dt,
            DeterministicRandom rng,
            out ShotKind chosenShot,
            out float aimX, out float aimZ,
            out float powerCharge,
            out TimingQuality timing)
        {
            chosenShot = ShotKind.Normal;
            aimX = 0f;
            aimZ = -4.0f;
            powerCharge = 0.55f;
            timing = TimingQuality.Miss;

            if (SwingAnimTimer > 0f) SwingAnimTimer -= dt;
            if (_hitCooldown > 0f) _hitCooldown -= dt;

            if (shuttle == null || !shuttle.Active)
            {
                MoveToward(0f, 3.45f, dt, 0.65f);
                return false;
            }

            bool incomingToAi = shuttle.LastHitByPlayer;
            if (!incomingToAi)
            {
                // Recover toward balanced defensive center
                float homeX = Difficulty == BadmintonDifficulty.Hard ? Clamp(playerX * 0.25f, -0.8f, 0.8f) : 0f;
                float homeZ = Difficulty == BadmintonDifficulty.Hard ? 3.55f : 3.40f;
                TargetMoveX = homeX;
                TargetMoveZ = homeZ;
                MoveToward(TargetMoveX, TargetMoveZ, dt, 0.82f);
                return false;
            }

            if (_reactingToIncoming && _reactionTimer > 0f)
            {
                _reactionTimer -= dt;
                MoveToward(TargetMoveX, TargetMoveZ, dt, 0.35f);
                return false;
            }

            // Refresh forward-integrated aerodynamic landing prediction periodically
            _predRefreshTimer -= dt;
            if (_predRefreshTimer <= 0f || !_cachedPred.Valid)
            {
                _cachedPred = BadmintonPhysics.PredictLanding(shuttle, 3.8f);
                _predRefreshTimer = 0.08f;

                if (_cachedPred.Valid && !_cachedPred.InBounds && _cachedPred.LandZ > 0.2f && !_cachedPred.WillHitNet)
                {
                    float outMargin = Math.Max(Math.Abs(_cachedPred.LandX) - BadmintonCourt.SinglesHalfWidth,
                                               Math.Abs(_cachedPred.LandZ) - BadmintonCourt.HalfLength);
                    if (Difficulty == BadmintonDifficulty.Hard && outMargin > 0.14f)
                        _decidedLetOut = rng.Chance(0.95);
                    else if (Difficulty == BadmintonDifficulty.Normal && outMargin > 0.28f)
                        _decidedLetOut = rng.Chance(0.68);
                    else if (Difficulty == BadmintonDifficulty.Easy && outMargin > 0.55f)
                        _decidedLetOut = rng.Chance(0.25);
                    else
                        _decidedLetOut = false;
                }
            }

            if (_decidedLetOut)
            {
                MoveToward(0f, 3.4f, dt, 0.6f);
                return false;
            }

            // Compute desired intercept position (clamped to identical legal north court bounds)
            float wantX = _cachedPred.Valid ? _cachedPred.LandX : shuttle.X;
            float wantZ = _cachedPred.Valid ? _cachedPred.LandZ : shuttle.Z;
            if (wantZ < BadmintonCourt.AiMinZ) wantZ = BadmintonCourt.AiMinZ;
            BadmintonCourt.ClampAiPosition(ref wantX, ref wantZ);
            TargetMoveX = wantX;
            TargetMoveZ = wantZ;
            MoveToward(TargetMoveX, TargetMoveZ, dt, 1.0f);

            if (_hitCooldown > 0f || shuttle.Z < 0.15f) return false;

            // Check identical physical reach & timing window as the player
            float dx = shuttle.X - X;
            float dy = shuttle.Y - BadmintonCourt.RacketCenterY;
            float dz = shuttle.Z - Z;
            float dist3D = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            float effectiveReach = BadmintonCourt.MaxReach;
            if ((shuttle.LastShotKind == ShotKind.Smash || shuttle.LastShotKind == ShotKind.NetKill) && shuttle.Speed > 13.5f)
            {
                // Fast attacking smash narrows defensive diving reach slightly on lower difficulties
                if (Difficulty == BadmintonDifficulty.Easy) effectiveReach = 1.45f;
                else if (Difficulty == BadmintonDifficulty.Normal) effectiveReach = 1.72f;
                else if (Difficulty == BadmintonDifficulty.Hard) effectiveReach = 1.98f;
            }
            if (dist3D > effectiveReach) return false;

            // Wait briefly for shuttle to drop into optimal striking zone unless it is getting low or moving past
            bool descending = shuttle.Vy < 0f;
            bool inSweetHeight = shuttle.Y <= 2.35f && shuttle.Y >= 0.45f;
            bool urgentLow = shuttle.Y < 0.92f && descending;
            bool optimalMoment = (dist3D <= BadmintonCourt.PerfectReach + 0.15f && inSweetHeight)
                                 || (dist3D <= BadmintonCourt.GoodReach && (descending || shuttle.Z > Z - 0.15f))
                                 || urgentLow;

            if (!optimalMoment) return false;

            // Select shot tactically by difficulty
            SelectStrategicShot(shuttle, playerX, playerZ, rng, out chosenShot, out aimX, out aimZ, out powerCharge);
            chosenShot = BadmintonPhysics.ResolveEffectiveShot(chosenShot, shuttle.Y, Z, false);
            timing = BadmintonPhysics.EvaluateTiming(dist3D, shuttle.Y, chosenShot);
            if (timing == TimingQuality.Miss) return false;

            // Under heavy smash pressure or full-stretch defense, return becomes a shorter defensive pop-up (setting up follow-up winner!)
            if ((shuttle.LastShotKind == ShotKind.Smash || shuttle.LastShotKind == ShotKind.NetKill)
                && timing == TimingQuality.EarlyLate && Difficulty != BadmintonDifficulty.Practice)
            {
                chosenShot = ShotKind.Lift;
                aimX = rng.Range(-1.4f, 1.4f);
                aimZ = rng.Range(-3.9f, -2.5f);
                powerCharge = 0.35f;
            }

            // Easy AI occasionally makes softer EarlyLate contacts
            if (Difficulty == BadmintonDifficulty.Easy && timing == TimingQuality.Perfect && rng.Chance(0.55))
                timing = TimingQuality.Good;

            _hitCooldown = 0.35f;
            _reactingToIncoming = false;
            LastSwingShot = chosenShot;
            // AI faces -Z, so player-right (+X) is AI's left (backhand)
            LastSwingBackhand = shuttle.X > X + 0.10f;
            SwingAnimTimer = chosenShot == ShotKind.Smash ? 0.46f : 0.38f;
            return true;
        }

        private void SelectStrategicShot(
            ShuttleState shuttle,
            float playerX, float playerZ,
            DeterministicRandom rng,
            out ShotKind shot,
            out float aimX, out float aimZ,
            out float powerCharge)
        {
            float aimErr;
            if (Difficulty == BadmintonDifficulty.Practice)
            {
                // Reliable friendly sparring partner: sends playable arcs into player's court!
                shot = shuttle.Y < 1.05f ? ShotKind.Lift : (rng.Chance(0.55) ? ShotKind.Clear : ShotKind.Normal);
                aimX = rng.Range(-1.55f, 1.55f);
                aimZ = shot == ShotKind.Clear || shot == ShotKind.Lift ? rng.Range(-5.15f, -3.90f) : rng.Range(-4.40f, -2.50f);
                powerCharge = 0.45f;
                return;
            }
            else if (Difficulty == BadmintonDifficulty.Easy)
            {
                aimErr = 0.80f;
                powerCharge = 0.42f;
                if (shuttle.Y < 1.05f)
                {
                    shot = ShotKind.Lift;
                    aimX = rng.Range(-1.6f, 1.6f);
                    aimZ = rng.Range(-5.2f, -3.8f);
                }
                else
                {
                    shot = rng.Chance(0.55) ? ShotKind.Clear : ShotKind.Normal;
                    aimX = rng.Range(-1.7f, 1.7f);
                    aimZ = shot == ShotKind.Clear ? rng.Range(-5.6f, -4.3f) : rng.Range(-4.6f, -2.6f);
                }
            }
            else if (Difficulty == BadmintonDifficulty.Normal)
            {
                aimErr = 0.38f;
                powerCharge = 0.65f;
                float awayX = playerX >= 0f ? rng.Range(-2.15f, -0.85f) : rng.Range(0.85f, 2.15f);

                if (shuttle.Y >= 1.80f && Z < 4.4f && rng.Chance(0.42))
                {
                    shot = ShotKind.Smash;
                    aimX = awayX;
                    aimZ = rng.Range(-4.6f, -2.7f);
                    powerCharge = 0.72f;
                }
                else if (playerZ < -4.2f && shuttle.Y >= 1.25f && rng.Chance(0.35))
                {
                    shot = ShotKind.Drop;
                    aimX = awayX * 0.85f;
                    aimZ = rng.Range(-2.55f, -1.65f);
                }
                else if (shuttle.Y < 1.05f)
                {
                    shot = ShotKind.Lift;
                    aimX = awayX;
                    aimZ = rng.Range(-6.0f, -4.9f);
                }
                else
                {
                    shot = rng.Chance(0.50) ? ShotKind.Clear : ShotKind.Normal;
                    aimX = awayX;
                    aimZ = shot == ShotKind.Clear ? rng.Range(-6.1f, -5.0f) : rng.Range(-5.0f, -3.1f);
                }
            }
            else // Hard: tactical placement reading player X/Z!
            {
                aimErr = 0.16f;
                powerCharge = 0.88f;
                float cornerSign = playerX >= 0f ? -1f : 1f;
                float farCornerX = cornerSign * rng.Range(1.75f, 2.38f);

                if (Z < 2.25f && shuttle.Y >= 1.55f)
                {
                    shot = ShotKind.NetKill;
                    aimX = farCornerX;
                    aimZ = rng.Range(-3.4f, -2.0f);
                    powerCharge = 0.92f;
                }
                else if (shuttle.Y >= 1.72f && Z < 4.7f && rng.Chance(0.70))
                {
                    shot = ShotKind.Smash;
                    aimX = farCornerX;
                    aimZ = rng.Range(-4.9f, -2.9f);
                    powerCharge = 0.95f;
                }
                else if (playerZ < -4.0f && rng.Chance(0.62))
                {
                    shot = ShotKind.Drop;
                    aimX = cornerSign * rng.Range(1.35f, 2.25f);
                    aimZ = rng.Range(-2.25f, -1.35f);
                }
                else if (playerZ > -2.6f)
                {
                    shot = shuttle.Y < 1.15f ? ShotKind.Lift : ShotKind.Clear;
                    aimX = farCornerX;
                    aimZ = rng.Range(-6.38f, -5.75f);
                }
                else
                {
                    shot = rng.Chance(0.45) ? ShotKind.Clear : ShotKind.Normal;
                    aimX = farCornerX;
                    aimZ = shot == ShotKind.Clear ? rng.Range(-6.35f, -5.55f) : rng.Range(-5.25f, -3.40f);
                }
            }

            // Apply difficulty-scaled aim inaccuracy (can occasionally drift close to/over sideline on Easy)
            aimX += rng.Range(-aimErr, aimErr);
            aimZ += rng.Range(-aimErr * 0.7f, aimErr * 0.7f);
            aimX = Clamp(aimX, -BadmintonCourt.SinglesHalfWidth - (Difficulty == BadmintonDifficulty.Easy ? 0.35f : 0.08f),
                                BadmintonCourt.SinglesHalfWidth + (Difficulty == BadmintonDifficulty.Easy ? 0.35f : 0.08f));
            aimZ = Clamp(aimZ, -BadmintonCourt.HalfLength - (Difficulty == BadmintonDifficulty.Easy ? 0.30f : 0.06f), -1.15f);
        }

        private void MoveToward(float tx, float tz, float dt, float speedScale)
        {
            float dx = tx - X;
            float dz = tz - Z;
            float dist = (float)Math.Sqrt(dx * dx + dz * dz);
            float capSpeed = MaxSpeed * speedScale;

            float desiredVx = 0f;
            float desiredVz = 0f;
            if (dist > 0.08f)
            {
                float spd = dist < 0.75f ? capSpeed * (dist / 0.75f) : capSpeed;
                desiredVx = (dx / dist) * spd;
                desiredVz = (dz / dist) * spd;
            }

            float accel = _accelRate > 1f ? _accelRate : 16.5f;
            Vx = MoveTowardsFloat(Vx, desiredVx, accel * dt);
            Vz = MoveTowardsFloat(Vz, desiredVz, accel * dt);

            X += Vx * dt;
            Z += Vz * dt;
            float cx = X;
            float cz = Z;
            BadmintonCourt.ClampAiPosition(ref cx, ref cz);
            X = cx;
            Z = cz;
        }

        private static float MoveTowardsFloat(float cur, float target, float maxDelta)
        {
            if (Math.Abs(target - cur) <= maxDelta) return target;
            return cur + Math.Sign(target - cur) * maxDelta;
        }

        private static float Clamp(float v, float lo, float hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }
    }

    /// <summary>Complete BWF 21-point singles badminton match simulation state machine.</summary>
    public sealed class BadmintonMatchSim
    {
        public const float PointPauseDuration = 1.60f;

        public BadmintonMatchState State { get; private set; }
        public BadmintonDifficulty Difficulty { get; private set; }
        public int TargetPoints { get; private set; }
        public int MaxCapPoints { get; private set; }

        public int PlayerScore { get; private set; }
        public int AiScore { get; private set; }
        public bool ServerIsPlayer { get; private set; }
        public bool PlayerWon { get; private set; }

        public int RallyCount { get; private set; }
        public int LongestRally { get; private set; }
        public int Smashes { get; private set; }
        public int PerfectHits { get; private set; }
        public int PlayerHits { get; private set; }

        public string LastCallText { get; private set; }
        public float PointPauseTimer { get; private set; }
        public float MatchElapsedTime { get; private set; }

        public float PlayerX { get; private set; }
        public float PlayerZ { get; private set; }

        public ShuttleState Shuttle { get; private set; }
        public BadmintonAiBrain Ai { get; private set; }

        private readonly List<BadmintonSimEvent> _events = new List<BadmintonSimEvent>(32);
        private DeterministicRandom _rng;

        public IList<BadmintonSimEvent> Events { get { return _events; } }

        public BadmintonMatchSim()
        {
            Shuttle = new ShuttleState();
            Ai = new BadmintonAiBrain();
            _rng = new DeterministicRandom(20261227);
            LastCallText = "发球准备";
            StartMatch(BadmintonDifficulty.Normal, 21, 20261227);
        }

        public void StartMatch(BadmintonDifficulty difficulty, int targetPoints = 21, int seed = 20261227)
        {
            Difficulty = difficulty;
            TargetPoints = targetPoints < 1 ? 21 : targetPoints;
            MaxCapPoints = TargetPoints == 21 ? 30 : (TargetPoints + 9);

            PlayerScore = 0;
            AiScore = 0;
            ServerIsPlayer = true;
            PlayerWon = false;
            RallyCount = 0;
            LongestRally = 0;
            Smashes = 0;
            PerfectHits = 0;
            PlayerHits = 0;
            MatchElapsedTime = 0f;
            PointPauseTimer = 0f;

            _rng = new DeterministicRandom(seed);
            Ai.Configure(difficulty);
            _events.Clear();

            ResetRally();
        }

        public void ResetRally()
        {
            RallyCount = 0;
            PointPauseTimer = 0f;
            State = BadmintonMatchState.WaitingServe;
            LastCallText = ServerIsPlayer ? "发球准备" : "对手发球准备";

            bool evenServerScore = ((ServerIsPlayer ? PlayerScore : AiScore) % 2) == 0;
            PlayerX = evenServerScore ? 0.90f : -0.90f;
            PlayerZ = ServerIsPlayer ? -2.45f : -3.45f;
            Ai.ResetForPoint(!ServerIsPlayer, evenServerScore);

            Shuttle.Active = false;
            Shuttle.Landed = false;
            Shuttle.GrazedNet = false;
            Shuttle.HitNetFault = false;
            Shuttle.FlightTime = 0f;
            Shuttle.Vx = 0f;
            Shuttle.Vy = 0f;
            Shuttle.Vz = 0f;
            Shuttle.LastHitByPlayer = ServerIsPlayer;
            Shuttle.LastShotKind = ShotKind.Serve;
            Shuttle.LastTiming = TimingQuality.Good;

            PositionShuttleForServer();
        }

        public void SetPlayerPosition(float x, float z)
        {
            BadmintonCourt.ClampPlayerPosition(ref x, ref z);
            PlayerX = x;
            PlayerZ = z;
            if (State == BadmintonMatchState.WaitingServe && ServerIsPlayer)
            {
                PositionShuttleForServer();
            }
        }

        public void ClearEvents()
        {
            _events.Clear();
        }

        public void DrainEvents(List<BadmintonSimEvent> destination)
        {
            if (destination != null)
            {
                for (int i = 0; i < _events.Count; i++) destination.Add(_events[i]);
            }
            _events.Clear();
        }

        private void PushEvent(ShuttleEventKind kind, bool byPlayer, ShotKind shot, TimingQuality timing, float x, float y, float z, string message)
        {
            if (_events.Count >= 64) _events.RemoveAt(0);
            BadmintonSimEvent ev = new BadmintonSimEvent();
            ev.Kind = kind;
            ev.ByPlayer = byPlayer;
            ev.Shot = shot;
            ev.Timing = timing;
            ev.X = x;
            ev.Y = y;
            ev.Z = z;
            ev.Message = message;
            _events.Add(ev);
        }

        private void PositionShuttleForServer()
        {
            if (ServerIsPlayer)
            {
                Shuttle.X = PlayerX + 0.24f;
                Shuttle.Y = 1.05f;
                Shuttle.Z = PlayerZ + 0.42f;
            }
            else
            {
                Shuttle.X = Ai.X - 0.24f;
                Shuttle.Y = 1.05f;
                Shuttle.Z = Ai.Z - 0.42f;
            }
        }

        /// <summary>Executes player serve if waiting to serve, or evaluates timing-window rally strike.</summary>
        public ShotResult TryPlayerHit(ShotKind requestedKind, float aimX, float aimZ, float powerCharge = 0.55f)
        {
            ShotResult res = new ShotResult();
            res.ActualShot = requestedKind;
            res.Timing = TimingQuality.Miss;
            res.Success = false;

            if (State == BadmintonMatchState.WaitingServe)
            {
                if (!ServerIsPlayer)
                {
                    res.CallText = "等待对手发球";
                    return res;
                }
                return ExecuteServe(true, aimX, aimZ, powerCharge);
            }

            if (State != BadmintonMatchState.Rally || !Shuttle.Active)
            {
                return res;
            }

            // Cannot hit your own outgoing shot twice
            if (Shuttle.LastHitByPlayer)
            {
                res.CallText = "";
                return res;
            }

            // Cannot reach across the net into AI's half-court
            if (Shuttle.Z > 0.20f)
            {
                res.CallText = "未过网";
                return res;
            }

            float dx = Shuttle.X - PlayerX;
            float dy = Shuttle.Y - BadmintonCourt.RacketCenterY;
            float dz = Shuttle.Z - PlayerZ;
            float dist3D = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);

            ShotKind effective = BadmintonPhysics.ResolveEffectiveShot(requestedKind, Shuttle.Y, PlayerZ, true);
            TimingQuality timing = BadmintonPhysics.EvaluateTiming(dist3D, Shuttle.Y, requestedKind);

            res.ActualShot = effective;
            res.Timing = timing;

            if (timing == TimingQuality.Miss)
            {
                res.CallText = "挥拍落空";
                return res;
            }

            // Clamp aim target to sensible north court zone + add slight scatter only on EarlyLate hits
            float tx = Clamp(aimX, -BadmintonCourt.SinglesHalfWidth - 0.15f, BadmintonCourt.SinglesHalfWidth + 0.15f);
            float tz = Clamp(aimZ, 0.95f, BadmintonCourt.HalfLength + 0.15f);

            // Shape default depth by shot kind if player aimed broadly at mid-court
            if (effective == ShotKind.Drop && tz > 2.75f) tz = 1.80f;
            else if (effective == ShotKind.NetKill && tz > 4.00f) tz = 2.70f;
            else if ((effective == ShotKind.Clear || effective == ShotKind.Lift) && tz < 4.80f) tz = 6.10f;

            if (timing == TimingQuality.EarlyLate)
            {
                tx += _rng.Range(-0.55f, 0.55f);
                tz += _rng.Range(-0.45f, 0.45f);
                if (tz < 0.85f) tz = 0.85f;
            }

            float vx, vy, vz;
            BadmintonPhysics.SolveShotVelocity(
                Shuttle.X, Shuttle.Y, Shuttle.Z,
                tx, tz,
                effective, timing, powerCharge,
                out vx, out vy, out vz);

            Shuttle.Vx = vx;
            Shuttle.Vy = vy;
            Shuttle.Vz = vz;
            Shuttle.LastHitByPlayer = true;
            Shuttle.LastShotKind = effective;
            Shuttle.LastTiming = timing;
            Shuttle.GrazedNet = false;
            Shuttle.FlightTime = 0f;

            RallyCount++;
            if (RallyCount > LongestRally) LongestRally = RallyCount;
            PlayerHits++;
            if (effective == ShotKind.Smash || effective == ShotKind.NetKill) Smashes++;
            if (timing == TimingQuality.Perfect) PerfectHits++;

            Ai.NotifyPlayerHit(effective);

            string call = FormatShotCall(effective, timing);
            LastCallText = call;

            res.Success = true;
            res.LaunchSpeed = Shuttle.Speed;
            res.TargetX = tx;
            res.TargetZ = tz;
            res.CallText = call;

            PushEvent(ShuttleEventKind.HitByPlayer, true, effective, timing, Shuttle.X, Shuttle.Y, Shuttle.Z, call);
            return res;
        }

        private ShotResult ExecuteServe(bool byPlayer, float aimX, float aimZ, float powerCharge)
        {
            PositionShuttleForServer();
            float tx = Clamp(aimX, -BadmintonCourt.SinglesHalfWidth + 0.25f, BadmintonCourt.SinglesHalfWidth - 0.25f);
            float tz;
            if (byPlayer)
            {
                tz = Clamp(aimZ, BadmintonCourt.ShortServiceZ + 0.35f, BadmintonCourt.HalfLength - 0.35f);
            }
            else
            {
                tz = Clamp(aimZ, -(BadmintonCourt.HalfLength - 0.35f), -(BadmintonCourt.ShortServiceZ + 0.35f));
            }

            float vx, vy, vz;
            BadmintonPhysics.SolveShotVelocity(
                Shuttle.X, Shuttle.Y, Shuttle.Z,
                tx, tz,
                ShotKind.Serve, TimingQuality.Good, powerCharge,
                out vx, out vy, out vz);

            Shuttle.Vx = vx;
            Shuttle.Vy = vy;
            Shuttle.Vz = vz;
            Shuttle.Active = true;
            Shuttle.Landed = false;
            Shuttle.GrazedNet = false;
            Shuttle.HitNetFault = false;
            Shuttle.FlightTime = 0f;
            Shuttle.LastHitByPlayer = byPlayer;
            Shuttle.LastShotKind = ShotKind.Serve;
            Shuttle.LastTiming = TimingQuality.Good;

            RallyCount = 1;
            if (RallyCount > LongestRally) LongestRally = RallyCount;
            State = BadmintonMatchState.Rally;
            LastCallText = byPlayer ? "发球开战!" : "对手发球!";

            if (byPlayer) Ai.NotifyPlayerHit();

            ShotResult res = new ShotResult();
            res.Success = true;
            res.ActualShot = ShotKind.Serve;
            res.Timing = TimingQuality.Good;
            res.LaunchSpeed = Shuttle.Speed;
            res.TargetX = tx;
            res.TargetZ = tz;
            res.CallText = LastCallText;

            PushEvent(ShuttleEventKind.ServeLaunched, byPlayer, ShotKind.Serve, TimingQuality.Good, Shuttle.X, Shuttle.Y, Shuttle.Z, LastCallText);
            return res;
        }

        public void Step(float dt)
        {
            if (dt <= 0f) return;
            if (dt > 0.05f) dt = 0.05f;

            if (State == BadmintonMatchState.MatchOver)
            {
                if (Shuttle.HitNetFault && !Shuttle.Landed) BadmintonPhysics.Step(Shuttle, dt);
                return;
            }

            MatchElapsedTime += dt;

            if (State == BadmintonMatchState.WaitingServe)
            {
                bool aiWantServe;
                float aiAimX, aiAimZ;
                Ai.TickWaitingServe(dt, !ServerIsPlayer, out aiWantServe, out aiAimX, out aiAimZ, _rng);
                PositionShuttleForServer();
                if (!ServerIsPlayer && aiWantServe)
                {
                    ExecuteServe(false, aiAimX, aiAimZ, 0.55f);
                }
                return;
            }

            if (State == BadmintonMatchState.PointPause)
            {
                if (Shuttle.HitNetFault && !Shuttle.Landed) BadmintonPhysics.Step(Shuttle, dt);
                PointPauseTimer -= dt;
                if (PointPauseTimer <= 0f)
                {
                    ResetRally();
                }
                return;
            }

            // State == Rally
            ShuttleEventKind physEv = BadmintonPhysics.Step(Shuttle, dt);
            if (physEv == ShuttleEventKind.NetCordGrazed)
            {
                LastCallText = "滚网过球!";
                PushEvent(ShuttleEventKind.NetCordGrazed, Shuttle.LastHitByPlayer, Shuttle.LastShotKind, Shuttle.LastTiming, Shuttle.X, Shuttle.Y, Shuttle.Z, LastCallText);
            }
            else if (physEv == ShuttleEventKind.NetFault)
            {
                bool playerScored = !Shuttle.LastHitByPlayer;
                string call = playerScored ? "对手触网!" : "触网失分";
                PushEvent(ShuttleEventKind.NetFault, Shuttle.LastHitByPlayer, Shuttle.LastShotKind, Shuttle.LastTiming, Shuttle.X, Shuttle.Y, Shuttle.Z, call);
                AwardPoint(playerScored, call);
                return;
            }
            else if (physEv == ShuttleEventKind.GroundIn || physEv == ShuttleEventKind.GroundOut)
            {
                ResolveGroundLanding(physEv == ShuttleEventKind.GroundIn);
                return;
            }

            // Step AI movement & return attempt
            ShotKind aiShot;
            float aiAimX2, aiAimZ2, aiPower;
            TimingQuality aiTiming;
            if (Ai.TickRally(Shuttle, PlayerX, PlayerZ, dt, _rng, out aiShot, out aiAimX2, out aiAimZ2, out aiPower, out aiTiming))
            {
                float vx, vy, vz;
                BadmintonPhysics.SolveShotVelocity(
                    Shuttle.X, Shuttle.Y, Shuttle.Z,
                    aiAimX2, aiAimZ2,
                    aiShot, aiTiming, aiPower,
                    out vx, out vy, out vz);

                Shuttle.Vx = vx;
                Shuttle.Vy = vy;
                Shuttle.Vz = vz;
                Shuttle.LastHitByPlayer = false;
                Shuttle.LastShotKind = aiShot;
                Shuttle.LastTiming = aiTiming;
                Shuttle.GrazedNet = false;
                Shuttle.FlightTime = 0f;

                RallyCount++;
                if (RallyCount > LongestRally) LongestRally = RallyCount;

                string aiCall = aiShot == ShotKind.Smash ? "对手扣杀!" : (aiShot == ShotKind.Drop ? "对手吊球!" : "");
                if (!string.IsNullOrEmpty(aiCall)) LastCallText = aiCall;
                PushEvent(ShuttleEventKind.HitByAi, false, aiShot, aiTiming, Shuttle.X, Shuttle.Y, Shuttle.Z, aiCall);
            }
        }

        private void ResolveGroundLanding(bool inBounds)
        {
            float lz = Shuttle.LandZ;
            bool playerScored;
            string call;

            if (Shuttle.LastHitByPlayer)
            {
                if (lz < 0f)
                {
                    // Failed to cross net onto AI's side
                    playerScored = false;
                    call = "触网失分";
                }
                else if (inBounds)
                {
                    playerScored = true;
                    if (Shuttle.LastShotKind == ShotKind.NetKill) call = "网前扑杀!";
                    else if (Shuttle.LastShotKind == ShotKind.Smash && Shuttle.LastTiming == TimingQuality.Perfect) call = "完美扣杀!";
                    else call = "界内得分!";
                }
                else
                {
                    playerScored = false;
                    call = "出界失分";
                }
            }
            else
            {
                if (lz > 0f)
                {
                    playerScored = true;
                    call = "对手触网!";
                }
                else if (inBounds)
                {
                    playerScored = false;
                    call = "对手界内得分";
                }
                else
                {
                    playerScored = true;
                    call = "对手出界!";
                }
            }

            PushEvent(inBounds ? ShuttleEventKind.GroundIn : ShuttleEventKind.GroundOut,
                Shuttle.LastHitByPlayer, Shuttle.LastShotKind, Shuttle.LastTiming,
                Shuttle.LandX, BadmintonCourt.GroundImpactY, Shuttle.LandZ, call);

            AwardPoint(playerScored, call);
        }

        private void AwardPoint(bool playerScored, string call)
        {
            if (playerScored) PlayerScore++;
            else AiScore++;

            ServerIsPlayer = playerScored;
            LastCallText = call;

            PushEvent(ShuttleEventKind.PointAwarded, playerScored, Shuttle.LastShotKind, Shuttle.LastTiming, Shuttle.X, Shuttle.Y, Shuttle.Z, call);

            bool playerReachedWin = PlayerScore >= TargetPoints && (PlayerScore - AiScore >= 2 || PlayerScore >= MaxCapPoints);
            bool aiReachedWin = AiScore >= TargetPoints && (AiScore - PlayerScore >= 2 || AiScore >= MaxCapPoints);

            if (playerReachedWin || aiReachedWin)
            {
                PlayerWon = playerReachedWin;
                State = BadmintonMatchState.MatchOver;
                LastCallText = PlayerWon ? "比赛胜利!" : "惜败对手";
                PushEvent(ShuttleEventKind.MatchFinished, PlayerWon, Shuttle.LastShotKind, Shuttle.LastTiming, Shuttle.X, Shuttle.Y, Shuttle.Z, LastCallText);
            }
            else
            {
                State = BadmintonMatchState.PointPause;
                PointPauseTimer = PointPauseDuration;
            }
        }

        public static string FormatShotCall(ShotKind kind, TimingQuality timing)
        {
            switch (kind)
            {
                case ShotKind.Smash:
                    return timing == TimingQuality.Perfect ? "完美扣杀!" : "大力扣杀!";
                case ShotKind.NetKill:
                    return "网前扑杀!";
                case ShotKind.Drop:
                    return timing == TimingQuality.Perfect ? "精准吊球!" : "轻巧吊球";
                case ShotKind.Clear:
                    return timing == TimingQuality.Perfect ? "完美高远球!" : "高远球";
                case ShotKind.Lift:
                    return "低手挑高球";
                case ShotKind.Serve:
                    return "发球!";
                default:
                    return timing == TimingQuality.Perfect ? "完美击球!" : (timing == TimingQuality.EarlyLate ? "勉强救球" : "漂亮回球");
            }
        }

        public static string DifficultyLabel(BadmintonDifficulty diff)
        {
            switch (diff)
            {
                case BadmintonDifficulty.Practice: return "单人练习";
                case BadmintonDifficulty.Easy: return "简单 AI";
                case BadmintonDifficulty.Normal: return "普通 AI";
                case BadmintonDifficulty.Hard: return "困难 AI";
                default: return "普通 AI";
            }
        }

        private static float Clamp(float v, float lo, float hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }
    }
}
