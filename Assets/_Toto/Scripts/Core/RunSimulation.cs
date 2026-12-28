// Toto 快跑 - full run state machine, collision, scoring, and event bus (engine independent).
using System;
using System.Collections.Generic;

namespace Toto.Sim
{
    public enum GameState
    {
        Menu = 0,
        Playing = 1,
        Paused = 2,
        GameOver = 3,
    }

    public enum SimEventKind
    {
        RunStarted,
        Paused,
        Resumed,
        GameOver,
        LaneChanged,
        Jumped,
        Landed,
        Slid,
        CollectedCherry,
        CollectedBadge,
        CollectedSpecial,
        CollectedHiddenEgg,
        PowerUpActivated,
        ShieldBlockedHit,
        ZoneChanged,
        NewRecordBeat,
    }

    public struct SimEvent
    {
        public SimEventKind Kind;
        public int IntParam;
        public string Text;
    }

    public sealed class RunSimulation
    {
        public RunConfig Config { get; private set; }
        public IZoneProvider ZoneProvider { get; private set; }
        public GameState State { get; private set; }
        public PlayerState Player { get; private set; }
        public PowerUpState PowerUps { get; private set; }
        public TrackGenerator Generator { get; private set; }

        public double Distance { get; private set; }
        public double ElapsedTime { get; private set; }
        public float Speed { get; private set; }
        public long Score { get; private set; }
        public int Cherries { get; private set; }
        public int Badges { get; private set; }
        public int Specials { get; private set; }
        public int HiddenEggs { get; private set; }
        public int ObstaclesSmashed { get; private set; }
        public CampusZone CurrentZone { get; private set; }
        public bool IsNewRecord { get; private set; }
        public ObstacleKind LastHitObstacle { get; private set; }

        private long _previousHighScore;
        private bool _newRecordAnnounced;
        private long _bonusPoints;

        public readonly List<ObstacleRow> ActiveRows = new List<ObstacleRow>();
        public readonly List<Pickup> ActivePickups = new List<Pickup>();
        public readonly List<SimEvent> Events = new List<SimEvent>();

        public RunSimulation(RunConfig config, IZoneProvider zones, int seed = 20261226)
        {
            Config = config ?? new RunConfig();
            ZoneProvider = zones ?? new ConstantZoneProvider(CampusZone.MainRoad);
            Player = new PlayerState();
            PowerUps = new PowerUpState();
            Generator = new TrackGenerator(Config, ZoneProvider, seed);
            State = GameState.Menu;
        }

        public void EnterMenu()
        {
            State = GameState.Menu;
            Player.Reset();
            PowerUps.Reset();
            ActiveRows.Clear();
            ActivePickups.Clear();
            Events.Clear();
        }

        public void StartRun(int seed, long previousHighScore = 0)
        {
            _previousHighScore = previousHighScore;
            _newRecordAnnounced = false;
            IsNewRecord = false;
            Distance = 0.0;
            ElapsedTime = 0.0;
            Score = 0;
            _bonusPoints = 0;
            Cherries = 0;
            Badges = 0;
            Specials = 0;
            HiddenEggs = 0;
            ObstaclesSmashed = 0;
            LastHitObstacle = ObstacleKind.None;

            Player.Reset();
            PowerUps.Reset();
            ActiveRows.Clear();
            ActivePickups.Clear();
            Events.Clear();

            Generator.Reset(seed);
            Speed = Config.StartSpeed;
            CurrentZone = ZoneProvider.ZoneAt(0.0);
            Generator.GenerateUpTo(Config.SpawnAhead, ActiveRows, ActivePickups);

            State = GameState.Playing;
            Emit(SimEventKind.RunStarted, seed, ZoneInfo.DisplayName(CurrentZone));
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            Emit(SimEventKind.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            State = GameState.Playing;
            Emit(SimEventKind.Resumed);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        public void HandleInput(PlayerAction action)
        {
            if (State != GameState.Playing) return;
            PlayerAction executed;
            Player.QueueInput(action, Config, out executed);
            EmitActionEvent(executed);
        }

        private void EmitActionEvent(PlayerAction act)
        {
            switch (act)
            {
                case PlayerAction.MoveLeft: Emit(SimEventKind.LaneChanged, -1); break;
                case PlayerAction.MoveRight: Emit(SimEventKind.LaneChanged, 1); break;
                case PlayerAction.Jump: Emit(SimEventKind.Jumped); break;
                case PlayerAction.Slide: Emit(SimEventKind.Slid); break;
            }
        }

        /// <summary>Advances the simulation by dt seconds. Completely frozen unless State == Playing.</summary>
        public void Step(float dt)
        {
            Events.Clear();
            if (State != GameState.Playing || dt <= 0f) return;

            // Clamp huge frame hitches so collisions cannot tunnel
            if (dt > 0.05f) dt = 0.05f;

            ElapsedTime += dt;
            DifficultyState diff = Difficulty.Evaluate(Config, Distance);
            Speed = diff.Speed;
            Distance += Speed * dt;

            // Update zone transitions
            CampusZone z = ZoneProvider.ZoneAt(Distance);
            if (z != CurrentZone)
            {
                CurrentZone = z;
                Emit(SimEventKind.ZoneChanged, (int)z, ZoneInfo.DisplayName(z));
            }

            // Update player & power-ups
            bool justLanded;
            PlayerAction bufferedAct;
            Player.Tick(dt, Config, out justLanded, out bufferedAct);
            if (justLanded) Emit(SimEventKind.Landed);
            EmitActionEvent(bufferedAct);
            PowerUps.Tick(dt);

            // Generate ahead & prune behind
            Generator.GenerateUpTo(Distance + Config.SpawnAhead, ActiveRows, ActivePickups);
            PruneBehind();

            // Check pickups first (so grabbing a shield right before a cone protects you!)
            CheckPickups();

            // Check obstacle collisions
            CheckObstacles();

            // Update score (10 pts/meter + collectible bonuses)
            Score = (long)Math.Floor(Distance * 10.0) + _bonusPoints;
            if (_previousHighScore > 0 && Score > _previousHighScore && !_newRecordAnnounced)
            {
                _newRecordAnnounced = true;
                IsNewRecord = true;
                Emit(SimEventKind.NewRecordBeat);
            }
            else if (_previousHighScore == 0 && Score > 0)
            {
                IsNewRecord = true;
            }
        }

        private void PruneBehind()
        {
            double cutoff = Distance - Config.DespawnBehind;
            int r = 0;
            while (r < ActiveRows.Count && ActiveRows[r].Distance < cutoff) r++;
            if (r > 0) ActiveRows.RemoveRange(0, r);

            for (int i = ActivePickups.Count - 1; i >= 0; i--)
            {
                if (ActivePickups[i].Collected || ActivePickups[i].Distance < cutoff)
                    ActivePickups.RemoveAt(i);
            }
        }

        private void CheckPickups()
        {
            float px = Player.LateralPos;
            float py = Player.Height + (Player.IsSliding ? 0.45f : 0.85f);
            bool magnet = PowerUps.HasMagnet;
            float magR2 = Config.MagnetRadius * Config.MagnetRadius;
            float pickR2 = Config.PickupRadius * Config.PickupRadius;

            for (int i = 0; i < ActivePickups.Count; i++)
            {
                var p = ActivePickups[i];
                if (p.Collected) continue;

                double dz = p.Distance - Distance;
                if (dz > Config.MagnetRadius + 2.0) continue; // sorted roughly, quick reject
                if (dz < -3.0) continue;

                float dx = p.Lane * Config.LaneWidth - px;
                float dy = p.Height - py;
                double d2 = dz * dz + dx * dx + dy * dy;

                bool isCherryLike = (p.Kind == PickupKind.Cherry || p.Kind == PickupKind.GoldCherry);
                if (magnet && isCherryLike && d2 <= magR2)
                {
                    p.Magnetized = true;
                    CollectPickup(p);
                }
                else if (d2 <= pickR2)
                {
                    CollectPickup(p);
                }
            }
        }

        private void CollectPickup(Pickup p)
        {
            p.Collected = true;
            int mult = PowerUps.CherryMultiplier(Config);
            switch (p.Kind)
            {
                case PickupKind.Cherry:
                case PickupKind.GoldCherry:
                {
                    int val = PickupInfo.CherryValue(p.Kind) * mult;
                    Cherries += val;
                    _bonusPoints += val * Config.PointsPerCherry;
                    Emit(SimEventKind.CollectedCherry, val, PickupInfo.DisplayName(p.Kind));
                    break;
                }
                case PickupKind.Badge:
                    Badges += 1;
                    _bonusPoints += Config.PointsPerBadge;
                    Emit(SimEventKind.CollectedBadge, 1, PickupInfo.DisplayName(p.Kind));
                    break;
                case PickupKind.Special:
                {
                    int sv = PickupInfo.CherryValue(p.Kind) * mult;
                    Specials += 1;
                    Cherries += sv;
                    _bonusPoints += Config.PointsPerSpecial;
                    Emit(SimEventKind.CollectedSpecial, sv, PickupInfo.DisplayName(p.Kind));
                    break;
                }
                case PickupKind.HiddenEgg:
                {
                    int ev = PickupInfo.CherryValue(p.Kind) * mult;
                    HiddenEggs += 1;
                    Cherries += ev;
                    _bonusPoints += Config.PointsPerSpecial * 2;
                    Emit(SimEventKind.CollectedHiddenEgg, ev, PickupInfo.DisplayName(p.Kind));
                    break;
                }
                case PickupKind.Shield:
                case PickupKind.Magnet:
                case PickupKind.CherryBoost:
                    PowerUps.Activate(p.Kind, Config);
                    Emit(SimEventKind.PowerUpActivated, (int)p.Kind, PickupInfo.DisplayName(p.Kind));
                    break;
            }
        }

        private void CheckObstacles()
        {
            float pLeft = Player.LateralPos - Config.PlayerHalfWidth;
            float pRight = Player.LateralPos + Config.PlayerHalfWidth;
            float pBot = Player.ColliderBottom;
            float pTop = Player.ColliderTop(Config);

            for (int r = 0; r < ActiveRows.Count; r++)
            {
                var row = ActiveRows[r];
                double dz = Math.Abs(row.Distance - Distance);
                if (dz > row.HalfLength + Config.PlayerHalfDepth + 0.5) continue;

                for (int i = 0; i < 3; i++)
                {
                    if (row.Smashed[i]) continue;
                    ObstacleKind kind = row.Lanes[i];
                    if (kind == ObstacleKind.None) continue;

                    ObstacleSpec spec = ObstacleCatalog.Get(kind);
                    if (dz > spec.Length * 0.5 + Config.PlayerHalfDepth) continue;

                    float laneCenter = (i - 1) * Config.LaneWidth;
                    if (pRight < laneCenter - spec.HalfWidth || pLeft > laneCenter + spec.HalfWidth) continue;

                    // Vertical overlap test with slight forgiving tolerance (0.08m)
                    if (pTop <= spec.Bottom + 0.08f || pBot >= spec.Top - 0.08f) continue;

                    // Collision!
                    if (PowerUps.TryAbsorbHit(Config))
                    {
                        row.Smashed[i] = true;
                        ObstaclesSmashed++;
                        Emit(SimEventKind.ShieldBlockedHit, row.Id, spec.DisplayName);
                        continue;
                    }

                    LastHitObstacle = kind;
                    Player.SetHit();
                    State = GameState.GameOver;
                    Emit(SimEventKind.GameOver, (int)kind, spec.DisplayName);
                    return;
                }
            }
        }

        private void Emit(SimEventKind kind, int param = 0, string text = "")
        {
            Events.Add(new SimEvent { Kind = kind, IntParam = param, Text = text });
        }
    }
}
