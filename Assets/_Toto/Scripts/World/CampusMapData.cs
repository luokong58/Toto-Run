// Toto 快跑 - Haizhu Campus map & route loader (engine independent).
using System;
using System.Collections.Generic;

namespace Toto.Sim
{
    public sealed class CampusBuilding
    {
        public string Id;
        public string CampusPart;
        public string Name;
        public string Type;
        public float Height;
        public bool HeightEstimated;
        public List<Vec2> Footprint = new List<Vec2>();
        public string Source;
        public bool Verified;
        public string Confidence;
        public string Notes;
    }

    public sealed class CampusRoad
    {
        public string Id;
        public string Name;
        public float Width;
        public List<Vec2> Points = new List<Vec2>();
        public string Source;
        public bool Verified;
        public string Confidence;
        public string Notes;
    }

    public sealed class CampusGate
    {
        public string Id;
        public string Name;
        public Vec2 Position;
        public float FacingDeg;
        public float Width;
        public string Source;
        public bool Verified;
        public string Confidence;
        public string Notes;
    }

    public sealed class CampusArea
    {
        public string Id;
        public string Type;
        public string Name;
        public List<Vec2> Polygon = new List<Vec2>();
        public string Source;
        public bool Verified;
        public string Confidence;
    }

    public sealed class CampusLandmark
    {
        public string Id;
        public string Name;
        public string Category;
        public string Description;
        public string BuildingId;
        public Vec2 Position;
        public float FacingDeg;
        public string Source;
        public bool Verified;
        public string Confidence;
        public string Notes;
    }

    public sealed class OffCampusFeature
    {
        public string Id;
        public string Name;
        public string Type;
        public List<Vec2> Points = new List<Vec2>();
        public float Width;
        public string Source;
        public bool Verified;
        public string Notes;
    }

    public sealed class RouteZoneSpan
    {
        public CampusZone Zone;
        public int StartIndex;
        public double StartDistance;
        public string Label;
    }

    public sealed class CampusMapData : IZoneProvider
    {
        public int SchemaVersion;
        public string CampusId;
        public string Name;
        public string Origin;
        public string ScaleMethod;
        public List<Vec2> Boundary = new List<Vec2>();
        public List<CampusRoad> Roads = new List<CampusRoad>();
        public List<CampusBuilding> Buildings = new List<CampusBuilding>();
        public List<CampusGate> Gates = new List<CampusGate>();
        public List<CampusArea> Areas = new List<CampusArea>();
        public List<CampusLandmark> Landmarks = new List<CampusLandmark>();
        public List<OffCampusFeature> OffCampus = new List<OffCampusFeature>();

        // Route
        public string RouteId;
        public bool RouteClosed = true;
        public float TrackHalfWidth = 4.5f;
        public float CornerRadius = 14.0f;
        public List<Vec2> RouteControlPoints = new List<Vec2>();
        public List<RouteZoneSpan> RouteZones = new List<RouteZoneSpan>();
        public RoutePath Path { get; private set; }

        public static CampusMapData LoadFromJson(string campusJson, string routeJson)
        {
            var data = new CampusMapData();
            if (!string.IsNullOrEmpty(campusJson))
                ParseCampus(data, campusJson);
            if (!string.IsNullOrEmpty(routeJson))
                ParseRoute(data, routeJson);
            return data;
        }

        private static void ParseCampus(CampusMapData d, string json)
        {
            var root = JsonAccess.Obj(MiniJson.Parse(json));
            if (root == null) throw new FormatException("Campus JSON root must be an object");
            d.SchemaVersion = JsonAccess.Int(root, "schemaVersion", 1);
            d.CampusId = JsonAccess.Str(root, "campusId", "ZHKU_HAIZHU");
            d.Name = JsonAccess.Str(root, "name", "仲恺农业工程学院海珠校区");
            d.Origin = JsonAccess.Str(root, "origin", "");
            d.ScaleMethod = JsonAccess.Str(root, "scaleMethod", "");

            var bnd = JsonAccess.Obj(JsonAccess.Get(root, "boundary"));
            if (bnd != null) d.Boundary = JsonAccess.Points(JsonAccess.Get(bnd, "points"));

            var roads = JsonAccess.Arr(JsonAccess.Get(root, "roads"));
            if (roads != null)
            {
                foreach (var item in roads)
                {
                    var o = JsonAccess.Obj(item);
                    if (o == null) continue;
                    d.Roads.Add(new CampusRoad
                    {
                        Id = JsonAccess.Str(o, "id"),
                        Name = JsonAccess.Str(o, "name"),
                        Width = (float)JsonAccess.Num(o, "width", 7.0),
                        Points = JsonAccess.Points(JsonAccess.Get(o, "points")),
                        Source = JsonAccess.Str(o, "source"),
                        Verified = JsonAccess.Bool(o, "verified"),
                        Confidence = JsonAccess.Str(o, "confidence"),
                        Notes = JsonAccess.Str(o, "notes"),
                    });
                }
            }

            var bldgs = JsonAccess.Arr(JsonAccess.Get(root, "buildings"));
            if (bldgs != null)
            {
                foreach (var item in bldgs)
                {
                    var o = JsonAccess.Obj(item);
                    if (o == null) continue;
                    d.Buildings.Add(new CampusBuilding
                    {
                        Id = JsonAccess.Str(o, "id"),
                        CampusPart = JsonAccess.Str(o, "campusPart", "north"),
                        Name = JsonAccess.Str(o, "name", "TBD"),
                        Type = JsonAccess.Str(o, "type", "unknown"),
                        Height = (float)JsonAccess.Num(o, "height", 18.0),
                        HeightEstimated = JsonAccess.Bool(o, "heightEstimated", true),
                        Footprint = JsonAccess.Points(JsonAccess.Get(o, "footprint")),
                        Source = JsonAccess.Str(o, "source"),
                        Verified = JsonAccess.Bool(o, "verified"),
                        Confidence = JsonAccess.Str(o, "confidence"),
                        Notes = JsonAccess.Str(o, "notes"),
                    });
                }
            }

            var gates = JsonAccess.Arr(JsonAccess.Get(root, "gates"));
            if (gates != null)
            {
                foreach (var item in gates)
                {
                    var o = JsonAccess.Obj(item);
                    if (o == null) continue;
                    d.Gates.Add(new CampusGate
                    {
                        Id = JsonAccess.Str(o, "id"),
                        Name = JsonAccess.Str(o, "name"),
                        Position = JsonAccess.Point(JsonAccess.Get(o, "position"), new Vec2(0, 0)),
                        FacingDeg = (float)JsonAccess.Num(o, "facingDeg", 0),
                        Width = (float)JsonAccess.Num(o, "width", 14.0),
                        Source = JsonAccess.Str(o, "source"),
                        Verified = JsonAccess.Bool(o, "verified"),
                        Confidence = JsonAccess.Str(o, "confidence"),
                        Notes = JsonAccess.Str(o, "notes"),
                    });
                }
            }

            var areas = JsonAccess.Arr(JsonAccess.Get(root, "areas"));
            if (areas != null)
            {
                foreach (var item in areas)
                {
                    var o = JsonAccess.Obj(item);
                    if (o == null) continue;
                    d.Areas.Add(new CampusArea
                    {
                        Id = JsonAccess.Str(o, "id"),
                        Type = JsonAccess.Str(o, "type", "lawn"),
                        Name = JsonAccess.Str(o, "name", "TBD"),
                        Polygon = JsonAccess.Points(JsonAccess.Get(o, "polygon")),
                        Source = JsonAccess.Str(o, "source"),
                        Verified = JsonAccess.Bool(o, "verified"),
                        Confidence = JsonAccess.Str(o, "confidence"),
                    });
                }
            }

            var lms = JsonAccess.Arr(JsonAccess.Get(root, "landmarks"));
            if (lms != null)
            {
                foreach (var item in lms)
                {
                    var o = JsonAccess.Obj(item);
                    if (o == null) continue;
                    d.Landmarks.Add(new CampusLandmark
                    {
                        Id = JsonAccess.Str(o, "id"),
                        Name = JsonAccess.Str(o, "name"),
                        Category = JsonAccess.Str(o, "category", "landmark"),
                        Description = JsonAccess.Str(o, "description", ""),
                        BuildingId = JsonAccess.Str(o, "buildingId"),
                        Position = JsonAccess.Point(JsonAccess.Get(o, "position"), new Vec2(0, 0)),
                        FacingDeg = (float)JsonAccess.Num(o, "facingDeg", 0),
                        Source = JsonAccess.Str(o, "source"),
                        Verified = JsonAccess.Bool(o, "verified"),
                        Confidence = JsonAccess.Str(o, "confidence"),
                        Notes = JsonAccess.Str(o, "notes"),
                    });
                }
            }

            var offs = JsonAccess.Arr(JsonAccess.Get(root, "offCampus"));
            if (offs != null)
            {
                foreach (var item in offs)
                {
                    var o = JsonAccess.Obj(item);
                    if (o == null) continue;
                    d.OffCampus.Add(new OffCampusFeature
                    {
                        Id = JsonAccess.Str(o, "id"),
                        Name = JsonAccess.Str(o, "name"),
                        Type = JsonAccess.Str(o, "type", "road"),
                        Points = JsonAccess.Points(JsonAccess.Get(o, "points")),
                        Width = (float)JsonAccess.Num(o, "width", 18.0),
                        Source = JsonAccess.Str(o, "source"),
                        Verified = JsonAccess.Bool(o, "verified"),
                        Notes = JsonAccess.Str(o, "notes"),
                    });
                }
            }
        }

        private static void ParseRoute(CampusMapData d, string json)
        {
            var root = JsonAccess.Obj(MiniJson.Parse(json));
            if (root == null) throw new FormatException("Route JSON root must be an object");
            d.RouteId = JsonAccess.Str(root, "routeId", "HZ_ROUTE_LOOP_01");
            d.RouteClosed = JsonAccess.Bool(root, "closed", true);
            d.TrackHalfWidth = (float)JsonAccess.Num(root, "trackHalfWidth", 4.5);
            d.CornerRadius = (float)JsonAccess.Num(root, "cornerRadius", 14.0);
            d.RouteControlPoints = JsonAccess.Points(JsonAccess.Get(root, "points"));

            if (d.RouteControlPoints.Count >= 2)
            {
                d.Path = new RoutePath(d.RouteControlPoints, d.RouteClosed, d.CornerRadius, 1.0);
            }

            // Compute cumulative polyline arc lengths to map control point indices -> route distance
            var cum = new double[Math.Max(1, d.RouteControlPoints.Count)];
            for (int i = 1; i < d.RouteControlPoints.Count; i++)
                cum[i] = cum[i - 1] + Vec2.Distance(d.RouteControlPoints[i - 1], d.RouteControlPoints[i]);
            double polyTotal = cum.Length > 0 ? cum[cum.Length - 1] : 1.0;
            if (d.RouteClosed && d.RouteControlPoints.Count >= 2)
                polyTotal += Vec2.Distance(d.RouteControlPoints[d.RouteControlPoints.Count - 1], d.RouteControlPoints[0]);
            double scale = (d.Path != null && polyTotal > 1e-6) ? (d.Path.Length / polyTotal) : 1.0;

            var zones = JsonAccess.Arr(JsonAccess.Get(root, "zones"));
            if (zones != null)
            {
                foreach (var item in zones)
                {
                    var o = JsonAccess.Obj(item);
                    if (o == null) continue;
                    CampusZone z;
                    ZoneInfo.TryParse(JsonAccess.Str(o, "zone", "MainRoad"), out z);
                    int idx = Math.Max(0, Math.Min(cum.Length - 1, JsonAccess.Int(o, "startIndex", -1)));
                    double startDist = idx >= 0
                        ? cum[idx] * scale
                        : JsonAccess.Num(o, "startDistance", 0.0);
                    d.RouteZones.Add(new RouteZoneSpan
                    {
                        Zone = z,
                        StartIndex = Math.Max(0, idx),
                        StartDistance = startDist,
                        Label = JsonAccess.Str(o, "label", ZoneInfo.DisplayName(z)),
                    });
                }
                d.RouteZones.Sort((a, b) => a.StartDistance.CompareTo(b.StartDistance));
            }
        }

        public CampusZone ZoneAt(double runDistance)
        {
            if (RouteZones.Count == 0 || Path == null || Path.Length <= 1e-6)
                return CampusZone.MainRoad;
            double s = Path.Wrap(runDistance);
            CampusZone current = RouteZones[0].Zone;
            for (int i = 0; i < RouteZones.Count; i++)
            {
                if (s >= RouteZones[i].StartDistance) current = RouteZones[i].Zone;
                else break;
            }
            return current;
        }

        /// <summary>Returns the map-specific Chinese zone label from route JSON (falls back to ZoneInfo).</summary>
        public string ZoneLabelAt(double runDistance)
        {
            if (RouteZones.Count == 0 || Path == null || Path.Length <= 1e-6)
                return ZoneInfo.DisplayName(CampusZone.MainRoad);
            double s = Path.Wrap(runDistance);
            RouteZoneSpan current = RouteZones[0];
            for (int i = 0; i < RouteZones.Count; i++)
            {
                if (s >= RouteZones[i].StartDistance) current = RouteZones[i];
                else break;
            }
            return string.IsNullOrEmpty(current.Label) ? ZoneInfo.DisplayName(current.Zone) : current.Label;
        }

        /// <summary>Computes minimum clearance (m) from the filleted route to all campus-interior buildings.</summary>
        public double VerifyMinBuildingClearance(out string nearestBuildingId)
        {
            nearestBuildingId = "";
            if (Path == null) return 0;
            double minD = double.MaxValue;
            for (double s = 0; s < Path.Length; s += 1.0)
            {
                Vec2 p = Path.PositionAt(s);
                for (int i = 0; i < Buildings.Count; i++)
                {
                    var b = Buildings[i];
                    if (b.CampusPart == "south" || b.Footprint.Count < 3) continue;
                    double d = Geometry2D.SignedDistanceToPolygon(p, b.Footprint);
                    if (d < minD)
                    {
                        minD = d;
                        nearestBuildingId = b.Id;
                    }
                }
            }
            return minD;
        }

        /// <summary>Returns the number of 1 m route samples falling outside the campus boundary.</summary>
        public int CountSamplesOutsideBoundary()
        {
            if (Path == null || Boundary.Count < 3) return 0;
            int outside = 0;
            for (double s = 0; s < Path.Length; s += 1.0)
            {
                if (!Geometry2D.PointInPolygon(Path.PositionAt(s), Boundary)) outside++;
            }
            return outside;
        }

        /// <summary>Fallback straight test track for 90_TestTrack or unit tests without JSON.</summary>
        public static CampusMapData CreateStraightTestTrack(double length = 1000.0)
        {
            var d = new CampusMapData
            {
                SchemaVersion = 1,
                CampusId = "TEST_TRACK",
                Name = "测试跑道",
                RouteId = "TEST_STRAIGHT",
                RouteClosed = false,
                TrackHalfWidth = 4.5f,
                CornerRadius = 0f,
                RouteControlPoints = new List<Vec2> { new Vec2(0, 0), new Vec2(0, length) },
                Path = new RoutePath(new[] { new Vec2(0, 0), new Vec2(0, length) }, false, 0.0, 1.0),
            };
            d.RouteZones.Add(new RouteZoneSpan { Zone = CampusZone.SWGate, StartIndex = 0, StartDistance = 0, Label = "测试起跑区" });
            return d;
        }
    }
}
