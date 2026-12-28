// Toto 快跑 - deterministic, feasibility-guaranteed track obstacle & pickup generator (engine independent).
using System;
using System.Collections.Generic;

namespace Toto.Sim
{
    public sealed class TrackGenerator
    {
        private readonly RunConfig _cfg;
        private readonly IZoneProvider _zones;
        private DeterministicRandom _rng;

        private int _nextRowId = 1;
        private int _nextPickupId = 1;
        private double _nextSpawnDist;
        private double _lastRowDist;
        private double _lastRowBackEdge;
        private int _tutorialStep;
        private int _rowsSincePowerUp;
        private int _rowsSinceBadge;
        private int _rowsSinceSpecial;
        private int _rowsSinceEgg;

        // Exact reachability state from the previous row:
        // _safeLanes[lane+1] is true iff a player can exit the previous row alive in that lane.
        private readonly bool[] _safeLanes = { true, true, true };
        private readonly bool[] _usedVertical = { false, false, false }; // true if exiting that lane required jump/slide

        public int Seed { get { return _rng.Seed; } }

        public TrackGenerator(RunConfig cfg, IZoneProvider zones, int seed)
        {
            _cfg = cfg ?? new RunConfig();
            _zones = zones ?? new ConstantZoneProvider(CampusZone.MainRoad);
            Reset(seed);
        }

        public void Reset(int seed)
        {
            _rng = new DeterministicRandom(seed);
            _nextRowId = 1;
            _nextPickupId = 1;
            _nextSpawnDist = _cfg.SafeStartDistance;
            _lastRowDist = 0.0;
            _lastRowBackEdge = 0.0;
            _tutorialStep = _cfg.Tutorial ? 0 : 99;
            _rowsSincePowerUp = 0;
            _rowsSinceBadge = 0;
            _rowsSinceSpecial = 0;
            _rowsSinceEgg = 0;
            for (int i = 0; i < 3; i++) { _safeLanes[i] = true; _usedVertical[i] = false; }
        }

        /// <summary>Generates rows & pickups ahead of playerDistance up to playerDistance + SpawnAhead.</summary>
        public void GenerateUpTo(double targetDistance, List<ObstacleRow> rows, List<Pickup> pickups)
        {
            // Welcome cherry trail during safe warmup zone
            if (_nextPickupId == 1 && targetDistance >= 20.0)
            {
                SpawnCherryLine(pickups, 20.0, 0, 6, 3.0, 0.9f, PickupKind.Cherry);
            }

            while (_nextSpawnDist <= targetDistance)
            {
                if (_tutorialStep < 4)
                {
                    SpawnTutorialRow(rows, pickups);
                }
                else
                {
                    SpawnProceduralRow(rows, pickups);
                }
            }
        }

        private void SpawnTutorialRow(List<ObstacleRow> rows, List<Pickup> pickups)
        {
            double dist = _nextSpawnDist;
            CampusZone zone = _zones.ZoneAt(dist);
            var row = new ObstacleRow { Id = _nextRowId++, Distance = dist, Zone = zone };

            if (_tutorialStep == 0)
            {
                // Step 0: jump over a traffic cone in center lane + jump arc of cherries
                row.Lanes[1] = ObstacleKind.Cone;
                row.Hint = TutorialHint.Jump;
                SpawnJumpCherryArc(pickups, dist, 0, PickupKind.Cherry);
            }
            else if (_tutorialStep == 1)
            {
                // Step 1: lane change around a bicycle in center lane + guiding cherries on right
                row.Lanes[1] = ObstacleKind.Bike;
                row.Hint = TutorialHint.Lane;
                SpawnCherryLine(pickups, dist - 6.0, 1, 5, 3.0, 0.9f, PickupKind.Cherry);
            }
            else if (_tutorialStep == 2)
            {
                // Step 2: slide under crossbar in center lane + low cherries
                row.Lanes[1] = ObstacleKind.Bar;
                row.Hint = TutorialHint.Slide;
                SpawnCherryLine(pickups, dist - 4.0, 0, 4, 2.6, 0.45f, PickupKind.Cherry);
            }
            else
            {
                // Step 3: gentle 2-lane barricade + clear lane with cherries + first Shield power-up
                row.Lanes[0] = ObstacleKind.Cone;
                row.Lanes[2] = ObstacleKind.Barricade;
                row.Hint = TutorialHint.Collect;
                SpawnCherryLine(pickups, dist - 4.0, 0, 4, 3.0, 0.9f, PickupKind.Cherry);
                pickups.Add(new Pickup { Id = _nextPickupId++, Kind = PickupKind.Shield, Distance = dist + 10.0, Lane = 0, Height = 1.0f });
            }

            CommitRow(row, rows, 2.2);
            _tutorialStep++;
            _nextSpawnDist = dist + 30.0;
        }

        private void SpawnProceduralRow(List<ObstacleRow> rows, List<Pickup> pickups)
        {
            double dist = _nextSpawnDist;
            DifficultyState diff = Difficulty.Evaluate(_cfg, dist);
            CampusZone zone = _zones.ZoneAt(dist);

            double gapTime = _lastRowDist > 0 ? (dist - _lastRowDist) / diff.Speed : 2.5;
            int maxShift = _cfg.MaxLaneShift(gapTime);
            // Can the player recover from a vertical jump/slide before this row?
            bool verticalRecovered = gapTime >= Math.Max(_cfg.AirTime, _cfg.SlideDuration) + 0.18;

            // Compute which lanes are reachable from the previous row's safe lanes
            bool[] reachable = new bool[3];
            bool[] reachableWithoutVerticalConflict = new bool[3];
            double vertRecoverNeed = Math.Max(_cfg.AirTime, _cfg.SlideDuration) + 0.22;
            for (int prev = 0; prev < 3; prev++)
            {
                if (!_safeLanes[prev]) continue;
                for (int next = 0; next < 3; next++)
                {
                    int shift = Math.Abs(next - prev);
                    if (shift <= maxShift)
                    {
                        reachable[next] = true;
                        // Extra margin when combining a lane shift with a vertical jump/slide
                        double needed = (_usedVertical[prev] ? vertRecoverNeed : 0.0) + shift * (_cfg.LaneChangeTime + 0.14);
                        if (gapTime >= needed + _cfg.HumanReactionTime)
                            reachableWithoutVerticalConflict[next] = true;
                    }
                }
            }

            // Pick a guaranteed survival lane first!
            var candFree = new List<int>(3);
            for (int i = 0; i < 3; i++) if (reachable[i]) candFree.Add(i);
            if (candFree.Count == 0) { candFree.Add(1); reachable[1] = true; }
            int guaranteedLane = candFree[_rng.Range(0, candFree.Count)];

            // Decide if guaranteed lane is completely Free or Jump/Slide passable (only if verticalRecovered!)
            bool allowVerticalPassOnGuaranteed = reachableWithoutVerticalConflict[guaranteedLane] && diff.Tier >= 2 && _rng.Chance(0.28);

            var row = new ObstacleRow { Id = _nextRowId++, Distance = dist, Zone = zone };
            int desiredCount = (diff.MaxObstaclesPerRow >= 2 && _rng.Chance(0.55 + 0.08 * diff.Tier)) ? 2 : 1;
            if (allowVerticalPassOnGuaranteed && diff.Tier >= 3 && _rng.Chance(0.25)) desiredCount = 3;

            // Fill non-guaranteed lanes first
            int placed = 0;
            int[] order = { 0, 1, 2 };
            Shuffle3(order);
            for (int k = 0; k < 3 && placed < desiredCount; k++)
            {
                int idx = order[k];
                if (idx == guaranteedLane) continue;
                row.Lanes[idx] = PickZoneObstacle(zone, allowBlock: true);
                placed++;
            }
            if (placed < desiredCount && allowVerticalPassOnGuaranteed)
            {
                row.Lanes[guaranteedLane] = PickZoneObstacle(zone, allowBlock: false);
                placed++;
            }

            // STRICT FEASIBILITY VALIDATION & REPAIR:
            // Ensure at least one lane is reachable AND survivable without impossible double-vertical overlap.
            bool[] nextSafe = new bool[3];
            bool[] nextVert = new bool[3];
            if (!EvaluateFeasibility(row, reachable, reachableWithoutVerticalConflict, nextSafe, nextVert))
            {
                // Guaranteed fallback repair: clear guaranteedLane completely
                row.Lanes[guaranteedLane] = ObstacleKind.None;
                EvaluateFeasibility(row, reachable, reachableWithoutVerticalConflict, nextSafe, nextVert);
            }

            // Prevent physical overlap with the previous row
            double halfLen = row.HalfLength;
            double minClearDist = _lastRowBackEdge + halfLen + 4.0;
            if (row.Distance < minClearDist)
            {
                row.Distance = minClearDist;
                dist = row.Distance;
            }

            // Commit row & update reachability state
            rows.Add(row);
            _lastRowDist = dist;
            _lastRowBackEdge = dist + halfLen;
            for (int i = 0; i < 3; i++) { _safeLanes[i] = nextSafe[i]; _usedVertical[i] = nextVert[i]; }

            // Spawn zone-appropriate pickups (stars, gold stars, badges, specials, hidden eggs, power-ups)
            SpawnPickupsForRow(row, diff, pickups, nextSafe);

            // Compute next row spacing (respecting minimum reaction floor!)
            double nextGapT = _rng.Range(diff.GapTimeMin, diff.GapTimeMax);
            if (zone == CampusZone.Garden && _rng.Chance(diff.ComboChance))
            {
                // Garden continuous challenge: tighter spacing, still strictly above reaction floor
                nextGapT = Math.Max(_cfg.MinReactionTime + 0.15, diff.GapTimeMin);
            }
            double stepDist = Math.Max(11.0, nextGapT * diff.Speed);
            _nextSpawnDist = dist + stepDist;
        }

        private void CommitRow(ObstacleRow row, List<ObstacleRow> rows, double gapTime)
        {
            rows.Add(row);
            _lastRowDist = row.Distance;
            _lastRowBackEdge = row.Distance + row.HalfLength;
            for (int i = 0; i < 3; i++)
            {
                AvoidType av = ObstacleCatalog.AvoidOf(row.Lanes[i]);
                _safeLanes[i] = (av != AvoidType.Block);
                _usedVertical[i] = (av == AvoidType.Jump || av == AvoidType.Slide);
            }
        }

        /// <summary>Verifies whether at least one lane of `row` is provably survivable from reachable lanes.</summary>
        public static bool EvaluateFeasibility(
            ObstacleRow row,
            bool[] reachable,
            bool[] reachableNoVertConflict,
            bool[] outNextSafe,
            bool[] outNextVert)
        {
            bool anySafe = false;
            for (int i = 0; i < 3; i++)
            {
                outNextSafe[i] = false;
                outNextVert[i] = false;
                if (!reachable[i]) continue;
                AvoidType av = ObstacleCatalog.AvoidOf(row.Lanes[i]);
                if (av == AvoidType.Free)
                {
                    outNextSafe[i] = true;
                    outNextVert[i] = false;
                    anySafe = true;
                }
                else if ((av == AvoidType.Jump || av == AvoidType.Slide) && reachableNoVertConflict[i])
                {
                    outNextSafe[i] = true;
                    outNextVert[i] = true;
                    anySafe = true;
                }
            }
            return anySafe;
        }

        private ObstacleKind PickZoneObstacle(CampusZone zone, bool allowBlock)
        {
            if (!allowBlock)
            {
                int r = _rng.Range(0, 4);
                if (r == 0) return ObstacleKind.Cone;
                if (r == 1) return ObstacleKind.Barricade;
                if (r == 2) return ObstacleKind.Hurdle;
                return ObstacleKind.Bar;
            }

            // Police-academy training obstacle weighting (gameplay-only, strictly non-destructive to other campuses)
            if (_cfg.PoliceTheme)
            {
                switch (zone)
                {
                    case CampusZone.SWGate:
                    case CampusZone.MainRoad:
                    {
                        ObstacleKind[] pool = { ObstacleKind.Cone, ObstacleKind.Barricade, ObstacleKind.Fence, ObstacleKind.Hurdle, ObstacleKind.Bar };
                        return pool[_rng.Range(0, pool.Length)];
                    }
                    default:
                    {
                        ObstacleKind[] pool = { ObstacleKind.Hurdle, ObstacleKind.Bar, ObstacleKind.Dummy, ObstacleKind.Barricade, ObstacleKind.Fence, ObstacleKind.Cone };
                        return pool[_rng.Range(0, pool.Length)];
                    }
                }
            }

            switch (zone)
            {
                case CampusZone.SWGate:
                {
                    ObstacleKind[] pool = { ObstacleKind.Cone, ObstacleKind.Barricade, ObstacleKind.Bike, ObstacleKind.Bar };
                    return pool[_rng.Range(0, pool.Length)];
                }
                case CampusZone.MainRoad:
                {
                    ObstacleKind[] pool = { ObstacleKind.Cone, ObstacleKind.Barricade, ObstacleKind.Bike, ObstacleKind.Fence, ObstacleKind.Bar };
                    return pool[_rng.Range(0, pool.Length)];
                }
                case CampusZone.Teaching:
                {
                    ObstacleKind[] pool = { ObstacleKind.Bike, ObstacleKind.Cart, ObstacleKind.Dummy, ObstacleKind.Hurdle, ObstacleKind.Bar };
                    return pool[_rng.Range(0, pool.Length)];
                }
                case CampusZone.Library:
                {
                    ObstacleKind[] pool = { ObstacleKind.Bar, ObstacleKind.Hurdle, ObstacleKind.Fence, ObstacleKind.Cart, ObstacleKind.Bike };
                    return pool[_rng.Range(0, pool.Length)];
                }
                case CampusZone.Garden:
                {
                    ObstacleKind[] pool = { ObstacleKind.Hurdle, ObstacleKind.Bar, ObstacleKind.Dummy, ObstacleKind.Barricade, ObstacleKind.Fence };
                    return pool[_rng.Range(0, pool.Length)];
                }
                default: // North & Connector (athletics track!)
                {
                    ObstacleKind[] pool = { ObstacleKind.Hurdle, ObstacleKind.Cone, ObstacleKind.Bar, ObstacleKind.Barricade, ObstacleKind.Dummy };
                    return pool[_rng.Range(0, pool.Length)];
                }
            }
        }

        private void SpawnPickupsForRow(ObstacleRow row, DifficultyState diff, List<Pickup> pickups, bool[] safeLanes)
        {
            _rowsSincePowerUp++;
            _rowsSinceBadge++;
            _rowsSinceSpecial++;
            _rowsSinceEgg++;

            // Collect safe lane indices (-1, 0, 1)
            var freeLanes = new List<int>(3);
            var jumpLanes = new List<int>(3);
            var slideLanes = new List<int>(3);
            for (int i = 0; i < 3; i++)
            {
                if (!safeLanes[i]) continue;
                AvoidType av = ObstacleCatalog.AvoidOf(row.Lanes[i]);
                int lane = i - 1;
                if (av == AvoidType.Free) freeLanes.Add(lane);
                else if (av == AvoidType.Jump) jumpLanes.Add(lane);
                else if (av == AvoidType.Slide) slideLanes.Add(lane);
            }

            // 1. Cherry lines / jump arcs
            if (_rng.Chance(diff.CherryLineChance))
            {
                PickupKind cherryType = (row.Zone == CampusZone.Library && _rng.Chance(0.45)) ? PickupKind.GoldCherry : PickupKind.Cherry;
                if (jumpLanes.Count > 0 && _rng.Chance(0.55))
                {
                    int jl = jumpLanes[_rng.Range(0, jumpLanes.Count)];
                    SpawnJumpCherryArc(pickups, row.Distance, jl, cherryType);
                }
                else if (slideLanes.Count > 0 && _rng.Chance(0.45))
                {
                    int sl = slideLanes[_rng.Range(0, slideLanes.Count)];
                    SpawnCherryLine(pickups, row.Distance - 3.5, sl, 4, 2.4, 0.45f, cherryType);
                }
                else if (freeLanes.Count > 0)
                {
                    int fl = freeLanes[_rng.Range(0, freeLanes.Count)];
                    SpawnCherryLine(pickups, row.Distance - 4.5, fl, 5, 2.6, 0.9f, cherryType);
                }
            }

            // 2. Power-ups every ~10-14 rows
            if (_rowsSincePowerUp >= 10 && freeLanes.Count > 0 && _rng.Chance(0.42))
            {
                _rowsSincePowerUp = 0;
                int lane = freeLanes[_rng.Range(0, freeLanes.Count)];
                int p = _rng.Range(0, 3);
                PickupKind pk = p == 0 ? PickupKind.Shield : (p == 1 ? PickupKind.Magnet : PickupKind.CherryBoost);
                pickups.Add(new Pickup { Id = _nextPickupId++, Kind = pk, Distance = row.Distance + 6.5, Lane = lane, Height = 1.05f });
            }

            // 3. Rare Police/Campus Badge (警徽) every ~16-22 rows
            if (_rowsSinceBadge >= 16 && freeLanes.Count > 0 && _rng.Chance(0.35))
            {
                _rowsSinceBadge = 0;
                int lane = freeLanes[_rng.Range(0, freeLanes.Count)];
                pickups.Add(new Pickup { Id = _nextPickupId++, Kind = PickupKind.Badge, Distance = row.Distance + 8.0, Lane = lane, Height = 1.15f });
            }

            // 4. Special Reward (Library / Teaching bonus route)
            if ((row.Zone == CampusZone.Library || row.Zone == CampusZone.Teaching) && _rowsSinceSpecial >= 12 && jumpLanes.Count > 0)
            {
                _rowsSinceSpecial = 0;
                int lane = jumpLanes[_rng.Range(0, jumpLanes.Count)];
                pickups.Add(new Pickup { Id = _nextPickupId++, Kind = PickupKind.Special, Distance = row.Distance, Lane = lane, Height = 1.95f });
            }

            // 5. Hidden Campus Easter Egg (Garden / North historic monument)
            if ((row.Zone == CampusZone.Garden || row.Zone == CampusZone.North) && _rowsSinceEgg >= 18 && freeLanes.Count > 0)
            {
                _rowsSinceEgg = 0;
                int lane = freeLanes[_rng.Range(0, freeLanes.Count)];
                pickups.Add(new Pickup { Id = _nextPickupId++, Kind = PickupKind.HiddenEgg, Distance = row.Distance + 5.5, Lane = lane, Height = 1.05f });
            }
        }

        private void SpawnCherryLine(List<Pickup> pickups, double startDist, int lane, int count, double step, float height, PickupKind kind)
        {
            for (int i = 0; i < count; i++)
            {
                pickups.Add(new Pickup
                {
                    Id = _nextPickupId++,
                    Kind = kind,
                    Distance = startDist + i * step,
                    Lane = lane,
                    Height = height,
                });
            }
        }

        private void SpawnJumpCherryArc(List<Pickup> pickups, double centerDist, int lane, PickupKind kind)
        {
            double[] offsets = { -4.2, -2.1, 0.0, 2.1, 4.2 };
            float[] heights = { 0.9f, 1.55f, 1.9f, 1.55f, 0.9f };
            for (int i = 0; i < offsets.Length; i++)
            {
                pickups.Add(new Pickup
                {
                    Id = _nextPickupId++,
                    Kind = kind,
                    Distance = centerDist + offsets[i],
                    Lane = lane,
                    Height = heights[i],
                });
            }
        }

        private void Shuffle3(int[] a)
        {
            for (int i = 2; i > 0; i--)
            {
                int j = _rng.Range(0, i + 1);
                int tmp = a[i]; a[i] = a[j]; a[j] = tmp;
            }
        }
    }
}
