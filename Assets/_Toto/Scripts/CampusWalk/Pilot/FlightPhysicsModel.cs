// Toto 快跑 V2.4 - Real 3D aerodynamic flight physics model (pure C# 5, zero UnityEngine dependency).
using System;

namespace Toto.Sim
{
    public enum FlightPhase
    {
        Parked = 0,
        Taxiing = 1,
        TakeoffRoll = 2,
        AirborneClimb = 3,
        Cruising = 4,
        Descending = 5,
        LandingFlare = 6,
        LandedStopped = 7
    }

    public struct FlightControlInput
    {
        /// <summary>Throttle change rate in [-1, +1] (W = +1, S = -1).</summary>
        public float ThrottleDelta;
        /// <summary>Rudder / nosewheel yaw in [-1, +1] (A = -1 left, D = +1 right).</summary>
        public float YawInput;
        /// <summary>Elevator pitch in [-1, +1] (+1 = nose up / pull back, -1 = nose down / push forward).</summary>
        public float PitchInput;
        /// <summary>Aileron roll in [-1, +1] (-1 = bank left, +1 = bank right).</summary>
        public float RollInput;
        /// <summary>True on the frame G is pressed to toggle landing gear.</summary>
        public bool ToggleGearPressed;
        /// <summary>True while Space wheel brake is held.</summary>
        public bool BrakeHeld;
    }

    public sealed class FlightPhysicsModel
    {
        public const float Gravity = 9.81f;
        public const float AirDensity = 1.225f;
        public const float RunwayHalfWidth = 13.0f;
        public const float RunwayHalfLength = 210.0f;
        public const float IslandHalfWidth = 145.0f;
        public const float IslandHalfLength = 285.0f;
        public const float SeaSurfaceY = -2.0f;
        private const float Deg2Rad = (float)(Math.PI / 180.0);
        private const float Rad2Deg = (float)(180.0 / Math.PI);

        // Aircraft aerodynamic configuration
        public string AircraftId { get; private set; }
        public float Mass { get; private set; }
        public float WingArea { get; private set; }
        public float MaxThrust { get; private set; }
        public float BaseCl { get; private set; }
        public float ClSlope { get; private set; }
        public float BaseCd { get; private set; }
        public float InducedDragK { get; private set; }
        public float GearDragCd { get; private set; }

        // Spatial & kinematic state
        public float PosX;
        public float PosY;
        public float PosZ;
        public float VelX;
        public float VelY;
        public float VelZ;

        // Attitude in degrees (+Pitch = nose up, +Yaw = clockwise from +Z North toward +X East, +Roll = right wing down)
        public float PitchDeg;
        public float RollDeg;
        public float YawDeg;
        public float PitchRate;
        public float RollRate;
        public float YawRate;

        // Controls & gear state
        public float Throttle;
        public bool GearDown;
        public float GearDeploy;
        public bool BrakeHeld;
        public bool OnGround;
        public bool AssistMode;

        // Derived telemetry
        public float Airspeed;
        public float VerticalSpeed;
        public float Altitude;
        public float HeadingDeg;
        public float AoADeg;
        public FlightPhase Phase;

        // Flight quality & touchdown telemetry
        public bool TakeoffAchieved;
        public float TakeoffScore;
        public float MaxAltitudeReached;
        public bool HasTouchedDown;
        public float LastTouchdownVy;
        public bool LastTouchdownOnRunway;
        public bool LastTouchdownGearDown;
        public float LandingSmoothnessScore;
        public float StabilityAccum;
        public float StabilitySamples;
        public float StabilityScore;

        // Per-step one-shot event flags
        public bool GearToggledThisStep;
        public bool TouchedDownThisStep;
        public bool LiftedOffThisStep;

        private float _prevPitchRate;
        private float _prevRollRate;

        public FlightPhysicsModel(string aircraftId = "skywing_trainer", bool assistMode = true)
        {
            AssistMode = assistMode;
            ConfigureAircraft(aircraftId);
            ResetOnRunway(-165f);
        }

        public void ConfigureAircraft(string aircraftId)
        {
            if (string.IsNullOrEmpty(aircraftId)) aircraftId = "skywing_trainer";
            AircraftId = aircraftId;

            if (aircraftId == "skywing_jetliner")
            {
                // Unlocked SkyWing Jetliner: stronger thrust, higher cruise speed, crisp executive handling
                Mass = 1620f;
                WingArea = 22.0f;
                MaxThrust = 12200f;
                BaseCl = 0.56f;
                ClSlope = 0.100f;
                BaseCd = 0.125f;
                InducedDragK = 0.042f;
                GearDragCd = 0.048f;
            }
            else
            {
                // Default SkyWing Trainer: clean aerodynamic lift-off around 25-28 m/s (~95 km/h) when pitching > 4 deg
                Mass = 1150f;
                WingArea = 16.5f;
                MaxThrust = 7600f;
                BaseCl = 0.56f;
                ClSlope = 0.098f;
                BaseCd = 0.145f;
                InducedDragK = 0.046f;
                GearDragCd = 0.045f;
            }
        }

        public void ResetOnRunway(float startZ = -165f)
        {
            PosX = 0f;
            PosY = 0f;
            PosZ = startZ;
            VelX = 0f;
            VelY = 0f;
            VelZ = 0f;

            PitchDeg = 0f;
            RollDeg = 0f;
            YawDeg = 0f;
            PitchRate = 0f;
            RollRate = 0f;
            YawRate = 0f;

            Throttle = 0f;
            GearDown = true;
            GearDeploy = 1f;
            BrakeHeld = false;
            OnGround = true;

            Airspeed = 0f;
            VerticalSpeed = 0f;
            Altitude = 0f;
            HeadingDeg = 0f;
            AoADeg = 0f;
            Phase = FlightPhase.Parked;

            TakeoffAchieved = false;
            TakeoffScore = 0f;
            MaxAltitudeReached = 0f;
            HasTouchedDown = false;
            LastTouchdownVy = 0f;
            LastTouchdownOnRunway = true;
            LastTouchdownGearDown = true;
            LandingSmoothnessScore = 0f;

            StabilityAccum = 92f;
            StabilitySamples = 1f;
            StabilityScore = 92f;

            GearToggledThisStep = false;
            TouchedDownThisStep = false;
            LiftedOffThisStep = false;
            _prevPitchRate = 0f;
            _prevRollRate = 0f;
        }

        public void ResetAirborne(float posX, float posY, float posZ, float yawDeg, float speed, float throttle, bool gearDown)
        {
            PosX = posX;
            PosY = posY < 5f ? 5f : posY;
            PosZ = posZ;

            YawDeg = NormalizeAngle360(yawDeg);
            PitchDeg = 0f;
            RollDeg = 0f;
            PitchRate = 0f;
            RollRate = 0f;
            YawRate = 0f;

            float yawRad = YawDeg * Deg2Rad;
            VelX = (float)Math.Sin(yawRad) * speed;
            VelY = -0.8f;
            VelZ = (float)Math.Cos(yawRad) * speed;

            Throttle = Clamp01(throttle);
            GearDown = gearDown;
            GearDeploy = gearDown ? 1f : 0f;
            BrakeHeld = false;
            OnGround = false;

            Airspeed = (float)Math.Sqrt(VelX * VelX + VelY * VelY + VelZ * VelZ);
            VerticalSpeed = VelY;
            Altitude = PosY;
            HeadingDeg = YawDeg;
            AoADeg = 1.5f;
            Phase = FlightPhase.Descending;

            TakeoffAchieved = true;
            TakeoffScore = 90f;
            MaxAltitudeReached = PosY;
            HasTouchedDown = false;
            LastTouchdownVy = 0f;
            LastTouchdownOnRunway = false;
            LastTouchdownGearDown = gearDown;
            LandingSmoothnessScore = 0f;

            StabilityAccum = 92f;
            StabilitySamples = 1f;
            StabilityScore = 92f;

            GearToggledThisStep = false;
            TouchedDownThisStep = false;
            LiftedOffThisStep = false;
            _prevPitchRate = 0f;
            _prevRollRate = 0f;
        }

        public static bool IsOnRunway(float x, float z)
        {
            return Math.Abs(x) <= RunwayHalfWidth && Math.Abs(z) <= RunwayHalfLength;
        }

        public static bool IsOverIsland(float x, float z)
        {
            return Math.Abs(x) <= IslandHalfWidth && Math.Abs(z) <= IslandHalfLength;
        }

        public static bool IsInApproachCorridor(float x, float z)
        {
            return Math.Abs(x) <= 75f && z >= -720f && z <= RunwayHalfLength + 40f;
        }

        public void Step(float dt, FlightControlInput input)
        {
            GearToggledThisStep = false;
            TouchedDownThisStep = false;
            LiftedOffThisStep = false;

            if (dt <= 0f) return;
            if (dt > 0.05f) dt = 0.05f;

            // 1. Controls: Throttle, Gear, Brakes
            float throttleRate = 0.72f;
            Throttle = Clamp01(Throttle + Clamp(input.ThrottleDelta, -1f, 1f) * throttleRate * dt);
            BrakeHeld = input.BrakeHeld;

            if (input.ToggleGearPressed)
            {
                // Avoid retracting gear while parked/rolling on ground
                if (!OnGround || !GearDown)
                {
                    GearDown = !GearDown;
                    GearToggledThisStep = true;
                }
            }

            float gearTarget = GearDown ? 1f : 0f;
            GearDeploy = MoveTowards(GearDeploy, gearTarget, 0.90f * dt);

            float pitchIn = Clamp(input.PitchInput, -1f, 1f);
            float rollIn = Clamp(input.RollInput, -1f, 1f);
            float yawIn = Clamp(input.YawInput, -1f, 1f);

            // 2. Angular dynamics (smooth inertia + Assist vs Advanced authority)
            StepAttitude(dt, pitchIn, rollIn, yawIn);

            // 3. Basis vectors matching Unity Quaternion.Euler(-PitchDeg, YawDeg, -RollDeg)
            float fwdX, fwdY, fwdZ;
            float rightX, rightY, rightZ;
            float upX, upY, upZ;
            ComputeBasis(PitchDeg, YawDeg, RollDeg,
                out fwdX, out fwdY, out fwdZ,
                out rightX, out rightY, out rightZ,
                out upX, out upY, out upZ);

            // 4. Compute aerodynamic forces: Thrust, Lift, Drag, Gravity, Side-slip restoring
            float speedSq = VelX * VelX + VelY * VelY + VelZ * VelZ;
            float speed = (float)Math.Sqrt(speedSq);

            float vFwd = VelX * fwdX + VelY * fwdY + VelZ * fwdZ;
            float vRight = VelX * rightX + VelY * rightY + VelZ * rightZ;
            float vUp = VelX * upX + VelY * upY + VelZ * upZ;

            float effFwd = vFwd > 1.0f ? vFwd : 1.0f;
            float aoaDeg = (float)Math.Atan2(-vUp, effFwd) * Rad2Deg;
            if (OnGround && speed < 8f) aoaDeg = PitchDeg;
            AoADeg = Clamp(aoaDeg, -35f, 35f);

            // Lift coefficient with gentle post-stall taper so stalls feel physical without frustrating spin locks
            float cl;
            if (AoADeg <= 20f)
            {
                cl = BaseCl + ClSlope * AoADeg;
            }
            else
            {
                float peakCl = BaseCl + ClSlope * 20f;
                float over = AoADeg - 20f;
                cl = peakCl - over * 0.075f;
            }
            if (cl < -0.65f) cl = -0.65f;
            if (cl > 3.1f) cl = 3.1f;

            // Dynamic pressure uses airspeed along wings (strongest when flying forward)
            float wingSpeed = vFwd > 0f ? (float)Math.Sqrt(vFwd * vFwd + vUp * vUp) : speed * 0.5f;
            float q = 0.5f * AirDensity * wingSpeed * wingSpeed;

            float liftMag = q * WingArea * cl;
            // Subtle ground effect boost near runway for buttery flare landings
            if (!OnGround && PosY < 7.0f && PosY >= 0f)
            {
                float ge = 1.0f + (1.0f - PosY / 7.0f) * 0.14f;
                liftMag *= ge;
            }

            float cd = BaseCd + InducedDragK * cl * cl + GearDragCd * GearDeploy;
            // Airbrake effect if holding brake slightly in flight? Keep Space for ground wheel brake + gentle flare drag
            if (BrakeHeld && !OnGround && PosY < 22f) cd += 0.04f;
            float dragMag = 0.5f * AirDensity * speedSq * WingArea * cd;

            float thrustMag = Throttle * MaxThrust;
            // Slight high-altitude density taper above 350 m so ceiling stays natural
            if (PosY > 300f)
            {
                float altFactor = Clamp(1.0f - (PosY - 300f) / 600f, 0.25f, 1.0f);
                thrustMag *= altFactor;
            }

            float forceX = fwdX * thrustMag + upX * liftMag;
            float forceY = fwdY * thrustMag + upY * liftMag - Mass * Gravity;
            float forceZ = fwdZ * thrustMag + upZ * liftMag;

            if (speed > 0.05f)
            {
                float invSpd = 1.0f / speed;
                forceX -= VelX * invSpd * dragMag;
                forceY -= VelY * invSpd * dragMag;
                forceZ -= VelZ * invSpd * dragMag;
            }

            // Weathervane keel stability: gently cancels sideways slip so velocity aligns crisply with fuselage
            float keelCoeff = OnGround ? 5.2f : (AssistMode ? 2.6f : 1.85f);
            float sideRestoring = -vRight * Mass * keelCoeff;
            forceX += rightX * sideRestoring;
            forceY += rightY * sideRestoring;
            forceZ += rightZ * sideRestoring;

            // Gentle pitch-alignment damping in air so plane tracks where its nose points smoothly
            if (!OnGround && speed > 14f)
            {
                float vertAlign = -vUp * Mass * (AssistMode ? 0.55f : 0.25f);
                forceX += upX * vertAlign;
                forceY += upY * vertAlign;
                forceZ += upZ * vertAlign;
            }

            // Integrate velocity
            float invMass = 1.0f / Mass;
            VelX += forceX * invMass * dt;
            VelY += forceY * invMass * dt;
            VelZ += forceZ * invMass * dt;

            // Ground rolling resistance, wheel braking, nosewheel steering alignment & liftoff transition
            bool wasOnGround = OnGround;
            if (OnGround)
            {
                float horizSpeed = (float)Math.Sqrt(VelX * VelX + VelZ * VelZ);
                bool onRunwayNow = IsOnRunway(PosX, PosZ);
                float rollFriction = onRunwayNow ? 1.45f : 4.2f;
                float brakeDecel = BrakeHeld ? 14.5f : 0f;

                if (horizSpeed > 0.02f)
                {
                    float decel = (rollFriction + brakeDecel) * dt;
                    float nextHoriz = horizSpeed - decel;
                    if (nextHoriz < 0f) nextHoriz = 0f;
                    // Align ground velocity closely with nose heading for crisp runway taxi & steering
                    float yawRad = YawDeg * Deg2Rad;
                    float headX = (float)Math.Sin(yawRad);
                    float headZ = (float)Math.Cos(yawRad);
                    float fwdDot = VelX * headX + VelZ * headZ;
                    if (fwdDot >= -0.5f)
                    {
                        VelX = headX * nextHoriz;
                        VelZ = headZ * nextHoriz;
                    }
                    else
                    {
                        float ratio = nextHoriz / horizSpeed;
                        VelX *= ratio;
                        VelZ *= ratio;
                    }
                }
                else if (Throttle < 0.06f)
                {
                    VelX = 0f;
                    VelZ = 0f;
                }

                // Liftoff check: real upward net acceleration (Lift + vertical thrust > Gravity) near 25-28 m/s!
                if (VelY > 0.25f && horizSpeed >= 25.0f && PitchDeg > 4.0f)
                {
                    OnGround = false;
                    LiftedOffThisStep = true;
                }
                else
                {
                    if (VelY < 0f) VelY = 0f;
                    PosY = 0f;
                }
            }

            // Integrate position
            PosX += VelX * dt;
            PosY += VelY * dt;
            PosZ += VelZ * dt;

            // Soft world horizontal boundary (turn gently if straying > 1600 m from SkyWing Island)
            float radialSq = PosX * PosX + PosZ * PosZ;
            if (radialSq > 1600f * 1600f)
            {
                float r = (float)Math.Sqrt(radialSq);
                PosX = PosX / r * 1600f;
                PosZ = PosZ / r * 1600f;
            }
            if (PosY > 480f)
            {
                PosY = 480f;
                if (VelY > 0f) VelY = 0f;
            }

            // 5. Ground / Runway / Sea Contact
            bool overIsland = IsOverIsland(PosX, PosZ);
            if (overIsland)
            {
                if (PosY <= 0f)
                {
                    PosY = 0f;
                    if (!wasOnGround && !OnGround)
                    {
                        HandleTouchdown();
                    }
                    else
                    {
                        OnGround = true;
                        if (VelY < 0f) VelY = 0f;
                    }
                }
            }
            else
            {
                // Over ocean: friendly sea-skimming safety lift so the player never sinks out of the world
                if (PosY < SeaSurfaceY + 2.5f)
                {
                    PosY = SeaSurfaceY + 2.5f;
                    if (VelY < 0f) VelY = Math.Abs(VelY) * 0.35f + 2.0f;
                    if (PitchDeg < 6f) PitchDeg = 6f;
                    VelX *= 0.94f;
                    VelZ *= 0.94f;
                }
            }

            // 6. Update derived telemetry & flight scores
            Airspeed = (float)Math.Sqrt(VelX * VelX + VelY * VelY + VelZ * VelZ);
            VerticalSpeed = VelY;
            Altitude = PosY < 0f ? 0f : PosY;
            HeadingDeg = NormalizeAngle360(YawDeg);
            if (Altitude > MaxAltitudeReached) MaxAltitudeReached = Altitude;

            // Evaluate takeoff quality once cleanly airborne above 4 m
            if (!TakeoffAchieved && !OnGround && Altitude >= 4.0f)
            {
                TakeoffAchieved = true;
                float pitchQuality = 100f - Math.Abs(PitchDeg - 11f) * 2.2f;
                float rollQuality = 100f - Math.Abs(RollDeg) * 2.4f;
                float centerQuality = 100f - Math.Max(0f, Math.Abs(PosX) - 6f) * 2.5f;
                TakeoffScore = Clamp((pitchQuality * 0.45f + rollQuality * 0.35f + centerQuality * 0.20f), 45f, 100f);
            }

            // Accumulate flight stability metric while airborne
            if (!OnGround && Airspeed > 10f)
            {
                float pitchJerk = Math.Abs(PitchRate - _prevPitchRate) / dt;
                float rollJerk = Math.Abs(RollRate - _prevRollRate) / dt;
                float sample = 100f;
                if (pitchJerk > 140f) sample -= (pitchJerk - 140f) * 0.08f;
                if (rollJerk > 180f) sample -= (rollJerk - 180f) * 0.06f;
                if (Math.Abs(RollDeg) > 55f) sample -= (Math.Abs(RollDeg) - 55f) * 0.7f;
                if (Airspeed < 20f && Altitude > 8f) sample -= (20f - Airspeed) * 2.5f;
                sample = Clamp(sample, 30f, 100f);

                StabilityAccum += sample * dt;
                StabilitySamples += dt;
                StabilityScore = Clamp(StabilityAccum / Math.Max(0.01f, StabilitySamples), 35f, 100f);
            }
            _prevPitchRate = PitchRate;
            _prevRollRate = RollRate;

            // 7. Update FlightPhase state machine
            UpdateFlightPhase();
        }

        private void StepAttitude(float dt, float pitchIn, float rollIn, float yawIn)
        {
            float controlAuthority = Clamp(Airspeed / 22.0f, 0.22f, 1.0f);

            if (OnGround)
            {
                // Ground roll stays level; nosewheel steers smoothly; elevator rotates nose above 12 m/s
                RollRate = MoveTowards(RollRate, 0f, 120f * dt);
                RollDeg = MoveTowards(RollDeg, 0f, 90f * dt);

                float steerAuthority = Clamp(Airspeed / 6.0f, 0f, 1.0f) * (Airspeed > 26f ? 0.45f : 1.0f);
                float targetYawRate = yawIn * 44f * steerAuthority;
                YawRate = MoveTowards(YawRate, targetYawRate, 180f * dt);
                YawDeg = NormalizeAngle360(YawDeg + YawRate * dt);

                float maxGroundPitch = Airspeed > 17f ? 14f : 0f;
                float desiredPitch = (pitchIn > 0.05f && maxGroundPitch > 0f) ? (pitchIn * maxGroundPitch) : 0f;
                float prevPitch = PitchDeg;
                PitchDeg = MoveTowards(PitchDeg, desiredPitch, 32f * dt);
                PitchRate = (PitchDeg - prevPitch) / dt;
                return;
            }

            float maxPitchUp = AssistMode ? 32f : 65f;
            float maxPitchDown = AssistMode ? -28f : -60f;
            float maxRoll = AssistMode ? 48f : 85f;

            float pitchRateCmd = pitchIn * (AssistMode ? 34f : 56f) * controlAuthority;
            float rollRateCmd = rollIn * (AssistMode ? 62f : 96f) * controlAuthority;
            float rudderRateCmd = yawIn * (AssistMode ? 24f : 34f) * controlAuthority;

            // Beginner assist: gentle auto-leveling of roll & mild pitch/stall damping
            if (AssistMode)
            {
                if (Math.Abs(rollIn) < 0.05f)
                {
                    rollRateCmd = Clamp(-RollDeg * 1.9f, -40f, 40f);
                }
                if (Math.Abs(pitchIn) < 0.05f)
                {
                    // Gentle trim toward stable cruise pitch (+1.5 deg)
                    float trimTarget = Airspeed < 23f ? -4.0f : 1.2f;
                    pitchRateCmd = Clamp((trimTarget - PitchDeg) * 0.95f, -14f, 14f);
                }
                // Stall guard: if slow & pitched high, gently ease nose down
                if (Airspeed < 21f && PitchDeg > 10f)
                {
                    pitchRateCmd -= (21f - Airspeed) * 2.2f;
                }
            }

            // Coordinated bank-to-turn yaw rate (banking naturally carves clean turns!)
            float bankTurnRate = (float)Math.Sin(RollDeg * Deg2Rad) * (AssistMode ? 36f : 26f) * controlAuthority;
            float targetYaw = rudderRateCmd + bankTurnRate;

            float angularAccel = AssistMode ? 140f : 195f;
            PitchRate = MoveTowards(PitchRate, pitchRateCmd, angularAccel * dt);
            RollRate = MoveTowards(RollRate, rollRateCmd, (angularAccel * 1.4f) * dt);
            YawRate = MoveTowards(YawRate, targetYaw, (angularAccel * 1.1f) * dt);

            PitchDeg = Clamp(PitchDeg + PitchRate * dt, maxPitchDown, maxPitchUp);
            RollDeg = Clamp(RollDeg + RollRate * dt, -maxRoll, maxRoll);
            YawDeg = NormalizeAngle360(YawDeg + YawRate * dt);
        }

        private void HandleTouchdown()
        {
            float absVy = Math.Abs(VelY);
            bool onRunway = IsOnRunway(PosX, PosZ);
            bool gearSafe = GearDown && GearDeploy > 0.65f;

            LastTouchdownVy = VelY;
            LastTouchdownOnRunway = onRunway;
            LastTouchdownGearDown = gearSafe;
            HasTouchedDown = true;
            TouchedDownThisStep = true;

            // Compute LandingSmoothnessScore (0..100)
            float score;
            if (absVy <= 2.2f) score = 100f;
            else if (absVy <= 3.5f) score = 100f - (absVy - 2.2f) / 1.3f * 15f;
            else if (absVy <= 6.5f) score = 85f - (absVy - 3.5f) / 3.0f * 27f;
            else score = Math.Max(22f, 58f - (absVy - 6.5f) * 6.5f);

            score -= Math.Max(0f, Math.Abs(RollDeg) - 6f) * 1.15f;
            if (!onRunway) score -= 20f;
            if (!gearSafe) score -= 32f;

            float computed = Clamp(score, 12f, 100f);
            // Keep the best or latest meaningful runway touchdown score
            if (onRunway || LandingSmoothnessScore <= 0f)
                LandingSmoothnessScore = computed;

            // Smooth physical bounce if very hard impact or gear-up belly scrape — never frustrating instant death!
            if (!gearSafe && absVy > 2.0f)
            {
                OnGround = false;
                PosY = 0.25f;
                VelY = Clamp(absVy * 0.38f, 1.8f, 4.8f);
                VelX *= 0.82f;
                VelZ *= 0.82f;
                PitchDeg = Clamp(PitchDeg, -2f, 8f);
                RollDeg *= 0.4f;
            }
            else if (absVy > 6.5f)
            {
                OnGround = false;
                PosY = 0.20f;
                VelY = Clamp(absVy * 0.28f, 1.5f, 3.8f);
                VelX *= 0.88f;
                VelZ *= 0.88f;
                RollDeg *= 0.4f;
            }
            else
            {
                OnGround = true;
                PosY = 0f;
                VelY = 0f;
                RollDeg *= 0.25f;
                PitchDeg = Clamp(PitchDeg, -1f, 6f);
            }
        }

        private void UpdateFlightPhase()
        {
            if (OnGround)
            {
                if (TakeoffAchieved && HasTouchedDown && Airspeed < 4.0f)
                    Phase = FlightPhase.LandedStopped;
                else if (Airspeed < 1.2f && Throttle < 0.08f)
                    Phase = FlightPhase.Parked;
                else if (Throttle >= 0.55f || (Airspeed >= 14f && !HasTouchedDown))
                    Phase = FlightPhase.TakeoffRoll;
                else
                    Phase = FlightPhase.Taxiing;
            }
            else
            {
                if (Altitude < 20f && VerticalSpeed < -0.4f && IsInApproachCorridor(PosX, PosZ))
                    Phase = FlightPhase.LandingFlare;
                else if (VerticalSpeed > 2.2f)
                    Phase = FlightPhase.AirborneClimb;
                else if (VerticalSpeed < -2.2f)
                    Phase = FlightPhase.Descending;
                else
                    Phase = FlightPhase.Cruising;
            }
        }

        public static void ComputeBasis(
            float pitchDeg, float yawDeg, float rollDeg,
            out float fwdX, out float fwdY, out float fwdZ,
            out float rightX, out float rightY, out float rightZ,
            out float upX, out float upY, out float upZ)
        {
            float p = pitchDeg * Deg2Rad;
            float y = yawDeg * Deg2Rad;
            float r = rollDeg * Deg2Rad;

            float sp = (float)Math.Sin(p);
            float cp = (float)Math.Cos(p);
            float sy = (float)Math.Sin(y);
            float cy = (float)Math.Cos(y);
            float sr = (float)Math.Sin(r);
            float cr = (float)Math.Cos(r);

            // Forward = Ry(y) * Rx(-p) * Rz(-r) * (0,0,1)
            fwdX = sy * cp;
            fwdY = sp;
            fwdZ = cy * cp;

            // Right = Ry(y) * Rx(-p) * Rz(-r) * (1,0,0)
            float rx0 = cr;
            float ry0 = -sr * cp;
            float rz0 = sr * sp;
            rightX = rx0 * cy + rz0 * sy;
            rightY = ry0;
            rightZ = -rx0 * sy + rz0 * cy;

            // Up = Ry(y) * Rx(-p) * Rz(-r) * (0,1,0)
            float ux0 = sr;
            float uy0 = cr * cp;
            float uz0 = -cr * sp;
            upX = ux0 * cy + uz0 * sy;
            upY = uy0;
            upZ = -ux0 * sy + uz0 * cy;
        }

        public static string PhaseLabel(FlightPhase phase)
        {
            switch (phase)
            {
                case FlightPhase.Parked: return "停机待命";
                case FlightPhase.Taxiing: return "地面滑行";
                case FlightPhase.TakeoffRoll: return "加速起飞";
                case FlightPhase.AirborneClimb: return "爬升阶段";
                case FlightPhase.Cruising: return "平稳巡航";
                case FlightPhase.Descending: return "下降进近";
                case FlightPhase.LandingFlare: return "拉平着陆";
                case FlightPhase.LandedStopped: return "着陆停稳";
                default: return "飞行中";
            }
        }

        private static float Clamp(float v, float lo, float hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }

        private static float MoveTowards(float cur, float target, float maxDelta)
        {
            if (Math.Abs(target - cur) <= maxDelta) return target;
            return cur + Math.Sign(target - cur) * maxDelta;
        }

        public static float NormalizeAngle360(float deg)
        {
            float a = deg % 360f;
            if (a < 0f) a += 360f;
            return a;
        }
    }
}
