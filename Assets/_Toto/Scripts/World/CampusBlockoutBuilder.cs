// Toto 快跑 - Decoupled 8-layer Haizhu Campus 3D generator driven by verified haizhu_campus.json & haizhu_route.json.
using System;
using System.Collections.Generic;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class CampusBlockoutBuilder : MonoBehaviour
    {
        [Header("模式")]
        public bool blockoutOnly = false;
        public bool buildOnStart = false;

        private Transform _root;

        private void Start()
        {
            if (buildOnStart && _root == null)
            {
                var session = GameSession.EnsureExists();
                Build(session.CampusMap, blockoutOnly);
            }
        }

        public void Build(CampusMapData map, bool isBlockoutOnly)
        {
            blockoutOnly = isBlockoutOnly;
            if (map == null) return;

            if (_root != null) DestroyImmediate(_root.gameObject);
            for (int c = transform.childCount - 1; c >= 0; c--)
                DestroyImmediate(transform.GetChild(c).gameObject);
            string prefix = string.IsNullOrEmpty(map.CampusId) ? "Campus" : map.CampusId;
            _root = new GameObject(prefix + (isBlockoutOnly ? "_Blockout" : "_World")).transform;
            _root.SetParent(transform, false);

            // 8 strictly decoupled layers matching Chapter 3.5!
            var lBoundary = MakeLayer("CampusBoundary");
            var lRoads = MakeLayer("RoadNetwork");
            var lBuildings = MakeLayer("BuildingMassing");
            var lLandmarks = MakeLayer("Landmarks");
            var lLandscape = MakeLayer("Landscape");
            var lProps = MakeLayer("CampusProps");
            var lRoute = MakeLayer("RunnerRoute");
            var lVolumes = MakeLayer("GameplayVolumes");

            BuildGroundAndOffCampus(map, lLandscape, lBoundary);
            BuildCampusBoundaryWalls(map, lBoundary);
            BuildAreas(map, lLandscape);
            BuildRoadNetwork(map, lRoads);
            if (isBlockoutOnly) BuildBuildings(map, lBuildings);
            else CampusArt.Architecture(map,lBuildings);
            BuildLandmarks(map, lLandmarks);
            if (!isBlockoutOnly)
            {
                CampusArt.Plant(map,lLandscape,lProps,IsSafePropSpot);
            }
            BuildRunnerRouteRibbon(map, lRoute);
            BuildGameplayZoneMarkers(map, lVolumes);
        }

        private Transform MakeLayer(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            return go.transform;
        }

        private void BuildGroundAndOffCampus(CampusMapData map, Transform lLandscape, Transform lBoundary)
        {
            // Wide base city ground plane
            var mCityGround = ProceduralMeshUtil.GetMaterial("Ground_City" + (blockoutOnly ? "_BO" : ""),
                blockoutOnly ? new Color(0.56f, 0.58f, 0.60f) : new Color(0.58f, 0.64f, 0.56f), 0.05f);
            ProceduralMeshUtil.CreatePart(lLandscape, "CityBaseGround",
                ProceduralMeshUtil.CreateBoxMesh("BaseGround", new Vector3(4200f, 0.4f, 4200f)),
                mCityGround, new Vector3(0f, -0.35f, 50f), Vector3.zero);

            // Campus interior lawn base
            if (map.Boundary.Count >= 3)
            {
                var pts = ToVector2List(map.Boundary);
                var mCampusBase = ProceduralMeshUtil.GetMaterial("Ground_Campus" + (blockoutOnly ? "_BO" : ""),
                    blockoutOnly ? new Color(0.46f, 0.60f, 0.44f) : new Color(0.34f, 0.60f, 0.30f), 0.05f);
                ProceduralMeshUtil.CreatePart(lLandscape, "CampusInteriorGround",
                    ProceduralMeshUtil.CreateFlatPolygonMesh("CampusGroundPoly", pts, -0.08f),
                    blockoutOnly?mCampusBase:CampusArt.Surface("Grass"), Vector3.zero, Vector3.zero);
            }

            // Off-campus features (strictly outside campus — scenery & skyline only!)
            var mOffRoad = ProceduralMeshUtil.GetMaterial("Off_Road" + (blockoutOnly ? "_BO" : ""),
                blockoutOnly ? new Color(0.32f, 0.34f, 0.38f) : new Color(0.30f, 0.32f, 0.36f), 0.08f);
            var mRiver = ProceduralMeshUtil.GetMaterial("Off_PearlRiver" + (blockoutOnly ? "_BO" : ""),
                blockoutOnly ? new Color(0.24f, 0.54f, 0.78f) : new Color(0.18f, 0.56f, 0.78f), 0.45f);

            for (int i = 0; i < map.OffCampus.Count; i++)
            {
                var oc = map.OffCampus[i];
                if (oc.Points.Count < 2) continue;
                bool isRiver = oc.Type == "river";
                BuildPolylineStrip(lBoundary, oc.Id, oc.Points, oc.Width, isRiver ? -0.10f : -0.05f, isRiver ? mRiver : mOffRoad);
            }
        }

        private void BuildCampusBoundaryWalls(CampusMapData map, Transform parent)
        {
            if (map.Boundary.Count < 3) return;
            var mWall = ProceduralMeshUtil.GetMaterial("Campus_Wall",
                blockoutOnly ? new Color(0.85f, 0.25f, 0.25f) : new Color(0.76f, 0.44f, 0.36f), 0.15f);
            float wallH = blockoutOnly ? 1.5f : 2.3f;

            // Leave clean openings at every verified gate (including mid-edge gates!)
            for (int i = 0; i < map.Boundary.Count; i++)
            {
                Vec2 a = map.Boundary[i];
                Vec2 b = map.Boundary[(i + 1) % map.Boundary.Count];
                double distance = Vec2.Distance(a, b);
                if (distance < .001) continue;
                Vec2 dir = (b - a) * (1 / distance);

                // Start with full segment [0, distance] and subtract every gate interval
                var spans = new List<Vector2> { new Vector2(0f, (float)distance) };
                foreach (var gate in map.Gates)
                {
                    double radius = gate.Id == "HZ_GATE_SW" ? 19.0
                        : (gate.Id == "JD1_GATE_SOUTH" ? 15.5 : Math.Max(gate.Width * 0.65, 9.0));
                    var delta = gate.Position - a;
                    double along = delta.X * dir.X + delta.Z * dir.Z;
                    double lateral = delta.X * dir.Z - delta.Z * dir.X;
                    if (Math.Abs(lateral) > radius) continue;
                    double gap = Math.Sqrt(radius * radius - lateral * lateral);
                    float cutA = (float)(along - gap);
                    float cutB = (float)(along + gap);
                    var next = new List<Vector2>(spans.Count + 1);
                    for (int s = 0; s < spans.Count; s++)
                    {
                        float s0 = spans[s].x, s1 = spans[s].y;
                        if (cutB <= s0 || cutA >= s1) { next.Add(spans[s]); continue; }
                        if (cutA > s0 + 0.5f) next.Add(new Vector2(s0, cutA));
                        if (cutB < s1 - 0.5f) next.Add(new Vector2(cutB, s1));
                    }
                    spans = next;
                }

                for (int s = 0; s < spans.Count; s++)
                {
                    Vec2 p0 = a + dir * spans[s].x;
                    Vec2 p1 = a + dir * spans[s].y;
                    Vec2 mid = (p0 + p1) * 0.5;
                    float len = (float)Vec2.Distance(p0, p1);
                    if (len < 0.5f) continue;
                    float yaw = Mathf.Atan2((float)(p1.X - p0.X), (float)(p1.Z - p0.Z)) * Mathf.Rad2Deg;
                    var wallGo = ProceduralMeshUtil.CreatePart(parent, "Wall_" + i + "_" + s,
                        ProceduralMeshUtil.CreateBoxMesh("WallSeg", new Vector3(0.45f, wallH, len)),
                        mWall, new Vector3((float)mid.X, wallH * 0.5f, (float)mid.Z), new Vector3(0f, yaw, 0f));
                    wallGo.layer = 26;
                    var wc = wallGo.AddComponent<BoxCollider>();
                    wc.size = new Vector3(0.55f, wallH + 1.5f, len);
                }
            }
        }

        private void BuildAreas(CampusMapData map, Transform parent)
        {
            for (int i = 0; i < map.Areas.Count; i++)
            {
                var a = map.Areas[i];
                if (a.Polygon.Count < 3) continue;
                var pts = ToVector2List(a.Polygon);
                Color col;
                float y = -0.04f;
                if (blockoutOnly)
                {
                    col = a.Type == "water" ? new Color(0.55f, 0.78f, 0.94f)
                        : (a.Id.Contains("TRACK") ? new Color(0.82f, 0.50f, 0.44f) : new Color(0.78f, 0.88f, 0.76f));
                }
                else
                {
                    switch (a.Type)
                    {
                        case "water": col = new Color(0.18f, 0.64f, 0.84f); y = -0.02f; break;
                        case "plaza": col = new Color(0.86f, 0.83f, 0.75f); y = -0.02f; break;
                        case "sportsfield":
                            if (a.Id.Contains("TRACK")) { col = new Color(0.76f, 0.29f, 0.22f); y = -0.03f; }
                            else if (a.Id.Contains("SOCCER")) { col = new Color(0.24f, 0.66f, 0.28f); y = -0.008f; }
                            else if (a.Id.Contains("COURT")) { col = (i % 2 == 0) ? new Color(0.74f, 0.34f, 0.24f) : new Color(0.20f, 0.56f, 0.36f); y = -0.014f; }
                            else { col = new Color(0.26f, 0.52f, 0.72f); y = -0.02f; }
                            break;
                        default: col = new Color(0.36f, 0.68f, 0.34f); y = -0.05f; break;
                    }
                }
                if(!blockoutOnly && a.Id=="HZ_AREA_GARDEN_POND")
                {
                    GardenPond.Build(parent,a.Id,pts,y);
                    continue;
                }
                if(!blockoutOnly && a.Id.Contains("TRACK"))CampusArt.TrackLines(parent,pts);
                if(!blockoutOnly && a.Id.Contains("SOCCER"))CampusArt.CourtLines(parent,pts,true);
                if(!blockoutOnly && a.Id.Contains("COURT"))CampusArt.CourtLines(parent,pts,false);
                var mat = ProceduralMeshUtil.GetMaterial("Area_" + a.Id, col, a.Type == "water" ? 0.7f : 0.1f);
                Material areaMat = mat;
                if (!blockoutOnly)
                {
                    if (a.Type == "plaza") areaMat = CampusArt.Surface("Pavers");
                    else if (a.Type == "garden") areaMat = CampusArt.Surface("Grass");
                    else if (a.Type == "water") areaMat = CampusArt.Surface("Pond") ?? mat;
                }
                ProceduralMeshUtil.CreatePart(parent, a.Id,
                    ProceduralMeshUtil.CreateFlatPolygonMesh("AreaMesh_" + a.Id, pts, y),
                    areaMat, Vector3.zero, Vector3.zero);
            }
        }

        private void BuildRoadNetwork(CampusMapData map, Transform parent)
        {
            var mRoad = ProceduralMeshUtil.GetMaterial("Campus_Road",
                blockoutOnly ? new Color(0.72f, 0.74f, 0.78f) : new Color(0.42f, 0.45f, 0.50f), 0.15f);
            for (int i = 0; i < map.Roads.Count; i++)
            {
                var r = map.Roads[i];
                if (r.Points.Count < 2) continue;
                BuildPolylineStrip(parent, r.Id, r.Points, r.Width, -0.01f, mRoad);
            }
        }

        private void BuildBuildings(CampusMapData map, Transform parent)
        {

            for (int i = 0; i < map.Buildings.Count; i++)
            {
                var b = map.Buildings[i];
                if (b.Footprint.Count < 3) continue;
                var pts = ToVector2List(b.Footprint);

                Color wallCol = GetBuildingColor(b);
                var mWall = ProceduralMeshUtil.GetMaterial("Bldg_" + b.Type + (b.Verified ? "_V" : "_T") + (blockoutOnly ? "_BO" : ""), wallCol, 0.15f);
                var go = ProceduralMeshUtil.CreatePart(parent, b.Id + "_" + b.Name,
                    ProceduralMeshUtil.CreateExtrudedPolygonMesh("Mesh_" + b.Id, pts, 0f, b.Height),
                    mWall, Vector3.zero, Vector3.zero);
                go.isStatic = true;

            }
        }

        private Color GetBuildingColor(CampusBuilding b)
        {
            if (blockoutOnly)
                return b.Verified ? new Color(0.84f, 0.68f, 0.48f) : new Color(0.66f, 0.64f, 0.60f);

            switch (b.Type)
            {
                case "admin":    return new Color(0.95f, 0.95f, 0.90f); // iconic white-cream 行政楼
                case "teaching": return new Color(0.93f, 0.89f, 0.81f); // warm sandstone teaching halls
                case "library":  return new Color(0.92f, 0.94f, 0.96f); // crisp white-glass library
                case "lab":      return new Color(0.88f, 0.90f, 0.92f); // Yingdong / Science lab
                case "canteen":  return new Color(0.94f, 0.78f, 0.62f);
                case "sports":   return new Color(0.86f, 0.56f, 0.40f);
                case "dorm":     return new Color(0.90f, 0.83f, 0.74f);
                default:         return new Color(0.86f, 0.79f, 0.72f);
            }
        }

        private void BuildLandmarks(CampusMapData map, Transform parent)
        {
            // 1. 海珠校区正门(西南门) — curved terracotta piers + Lingnan orange glazed roof + central guard booth!
            if(blockoutOnly)
                foreach(var gate in map.Gates)
                    ProceduralMeshUtil.CreatePart(parent,gate.Id,ProceduralMeshUtil.CreateBoxMesh("Gate",new Vector3(gate.Width,4,.75f)),
                        ProceduralMeshUtil.GetMaterial("GateBlockout",Color.red),new Vector3((float)gate.Position.X,2,(float)gate.Position.Z),Vector3.up*gate.FacingDeg);

            // 3. 廖仲恺先生铜像 (雕像广场) + 廖仲恺先生纪念碑 (纪念广场)
            var mStone = ProceduralMeshUtil.GetMaterial("LM_Stone", new Color(0.84f, 0.82f, 0.76f), 0.15f);
            var mBronze = ProceduralMeshUtil.GetMaterial("LM_Bronze", new Color(0.36f, 0.28f, 0.20f), 0.45f, 0.6f);

            for (int i = 0; i < map.Landmarks.Count; i++)
            {
                var lm = map.Landmarks[i];
                if (lm.Id == "HZ_LM_STATUE")
                {
                    var st = new GameObject("Statue_LiaoZhongkai").transform;
                    st.SetParent(parent, false);
                    st.position = new Vector3((float)lm.Position.X, 0f, (float)lm.Position.Z);
                    if(blockoutOnly)
                    {
                    ProceduralMeshUtil.CreatePart(st, "PlinthBase", ProceduralMeshUtil.CreateBoxMesh("StBase", new Vector3(4.2f, 0.6f, 4.2f)), mStone, new Vector3(0f, 0.3f, 0f), Vector3.zero);
                    ProceduralMeshUtil.CreatePart(st, "Pedestal", ProceduralMeshUtil.CreateBoxMesh("StPed", new Vector3(2.0f, 2.8f, 2.0f)), mStone, new Vector3(0f, 2.0f, 0f), Vector3.zero);
                    ProceduralMeshUtil.CreatePart(st, "StatueBody", ProceduralMeshUtil.CreateCylinderMesh("StBody", 0.55f, 0.45f, 2.4f, 8), mBronze, new Vector3(0f, 4.6f, 0f), Vector3.zero);
                    ProceduralMeshUtil.CreatePart(st, "StatueHead", ProceduralMeshUtil.CreateFacetedSphere("StHead", new Vector3(0.42f, 0.46f, 0.42f), 8, 5), mBronze, new Vector3(0f, 6.2f, 0f), Vector3.zero);
                    }
                    else
                    {
                        CampusArt.Spawn(lm.Id,st).transform.localRotation=Quaternion.Euler(0,180,0);
                        // Iconic twin pink floss-silk blossom trees flanking the statue (from news_xyfg_04.jpg!)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var tree=CampusArt.Spawn("Campus_Tree3",st);
                            tree.transform.localPosition=new Vector3(s*7.5f,0,1.5f);
                            CampusArt.Spawn("Campus_Bed",st).transform.localPosition=new Vector3(s*7.5f,0,.1f);
                        }
                    }
                }
                else if (lm.Id == "HZ_LM_MONUMENT")
                {
                    if(!blockoutOnly)
                    {
                        CampusArt.Spawn(lm.Id,parent).transform.position=new Vector3((float)lm.Position.X,0,(float)lm.Position.Z);
                        continue;
                    }
                    var mn = new GameObject("Monument_LiaoZhongkai").transform;
                    mn.SetParent(parent, false);
                    mn.position = new Vector3((float)lm.Position.X, 0f, (float)lm.Position.Z);
                    ProceduralMeshUtil.CreatePart(mn, "Base", ProceduralMeshUtil.CreateBoxMesh("MnBase", new Vector3(5.0f, 1.0f, 5.0f)), mStone, new Vector3(0f, 0.5f, 0f), Vector3.zero);
                    ProceduralMeshUtil.CreatePart(mn, "Obelisk", ProceduralMeshUtil.CreateBoxMesh("MnOb", new Vector3(1.8f, 11.0f, 1.8f), 0.55f, 0.55f), mStone, new Vector3(0f, 6.5f, 0f), Vector3.zero);
                }
                else if (lm.Id == "JD1_LM_FLAGPOLE" || lm.Id.StartsWith("JD1_LM_HOOP") || lm.Id.StartsWith("JD1_LM_SOCCER_GOAL")
                      || lm.Id.StartsWith("GPJ_LM_") || lm.Id.StartsWith("GPB_LM_") || lm.Id.StartsWith("ZL_LM_") || lm.Id.StartsWith("PNCS_LM_") || lm.Id.StartsWith("BY_LM_"))
                {
                    if (!blockoutOnly)
                    {
                        string key = lm.Id.Contains("SOCCER_GOAL") ? "JD1_LM_SOCCER_GOAL"
                            : (lm.Id.StartsWith("JD1_LM_HOOP") ? "JD1_LM_HOOP" : lm.Id);
                        var go = CampusArt.Spawn(key, parent);
                        go.name = lm.Id;
                        go.transform.SetPositionAndRotation(new Vector3((float)lm.Position.X, 0f, (float)lm.Position.Z), Quaternion.Euler(0f, lm.FacingDeg, 0f));
                    }
                    else if (lm.Id.Contains("FLAGPOLE"))
                    {
                        ProceduralMeshUtil.CreatePart(parent, lm.Id, ProceduralMeshUtil.CreateCylinderMesh("FlagPoleBO", 0.25f, 0.15f, 12f, 8), mStone, new Vector3((float)lm.Position.X, 6f, (float)lm.Position.Z), Vector3.zero);
                    }
                    else if (!lm.Id.Contains("HOOP") && !lm.Id.Contains("SOCCER_GOAL"))
                    {
                        ProceduralMeshUtil.CreatePart(parent, lm.Id, ProceduralMeshUtil.CreateBoxMesh("LmBO", new Vector3(4.5f, 3.0f, 1.2f)), mStone, new Vector3((float)lm.Position.X, 1.5f, (float)lm.Position.Z), new Vector3(0f, lm.FacingDeg, 0f));
                    }
                }
            }
        }

        private static bool IsSafePropSpot(CampusMapData map, Vec2 pt)
        {
            if (map.Boundary.Count >= 3 && !Geometry2D.PointInPolygon(pt, map.Boundary)) return false;
            foreach(var a in map.Areas)
                if((a.Type=="water"||a.Type=="sportsfield") && Geometry2D.SignedDistanceToPolygon(pt,a.Polygon)<2.35)return false;
            // Never place props inside any building footprint
            for (int i = 0; i < map.Buildings.Count; i++)
            {
                var b = map.Buildings[i];
                if (b.CampusPart == "south" || b.Footprint.Count < 3) continue;
                if (Geometry2D.SignedDistanceToPolygon(pt, b.Footprint) < 2.2) return false;
            }
            // Never place props on top of another segment of the runner track
            for (double s = 0; s < map.Path.Length; s += 4.0)
            {
                if (Vec2.Distance(pt, map.Path.PositionAt(s)) < map.TrackHalfWidth + 1.5) return false;
            }
            return true;
        }

        /// <summary>Builds the continuous 3-lane runner track ribbon + crisp white lane dividers + curbs.</summary>
        private void BuildRunnerRouteRibbon(CampusMapData map, Transform parent)
        {
            if (map.Path == null) return;
            var mDeck = ProceduralMeshUtil.GetMaterial("Route_Deck",
                blockoutOnly ? new Color(0.24f, 0.52f, 0.88f) : new Color(0.28f, 0.31f, 0.36f), 0.18f);
            var mLine = ProceduralMeshUtil.GetMaterial("Route_LaneLine", new Color(0.96f, 0.96f, 0.96f), 0.2f);
            var mCurb = ProceduralMeshUtil.GetMaterial("Route_Curb",
                blockoutOnly ? new Color(0.95f, 0.45f, 0.12f) : new Color(0.847f, 0.484f, 0.362f), 0.2f);

            if(!blockoutOnly)
            {
                mDeck=CampusArt.Surface("Asphalt");
                var paving=CampusArt.Surface("Pavers");
                BuildRouteStrip(parent,"Walk_L",map.Path,-map.TrackHalfWidth-1.93f,-map.TrackHalfWidth,.046f,paving,1.5);
                BuildRouteStrip(parent,"Walk_R",map.Path,map.TrackHalfWidth,map.TrackHalfWidth+1.93f,.046f,paving,1.5);
            }
            BuildRouteStrip(parent, "TrackDeck", map.Path, -map.TrackHalfWidth, map.TrackHalfWidth, 0.02f, mDeck, 1.5);
            if (!blockoutOnly)
            {
                // 3-lane divider lines at x = +-1.3 m (lane centers are -2.6, 0, +2.6)
                BuildRouteStrip(parent, "LaneLine_L", map.Path, -1.36f, -1.24f, 0.035f, mLine, 1.5);
                BuildRouteStrip(parent, "LaneLine_R", map.Path, 1.24f, 1.36f, 0.035f, mLine, 1.5);
                // Side curbs
                BuildRouteStrip(parent, "Curb_L", map.Path, -map.TrackHalfWidth - 0.30f, -map.TrackHalfWidth, 0.09f, mCurb, 1.5);
                BuildRouteStrip(parent, "Curb_R", map.Path, map.TrackHalfWidth, map.TrackHalfWidth + 0.30f, 0.09f, mCurb, 1.5);
            }
        }

        private static void BuildRouteStrip(Transform parent, string name, RoutePath path, float leftOffset, float rightOffset, float y, Material mat, double step)
        {
            int count = Mathf.Max(2, (int)Math.Ceiling(path.Length / step));
            var verts = new List<Vector3>((count + 1) * 2);
            var tris = new List<int>(count * 6);
            int rings = path.Closed ? count + 1 : count + 1;
            for (int i = 0; i < rings; i++)
            {
                double s = (i == rings - 1 && path.Closed) ? 0.0 : Math.Min(path.Length, i * step);
                Vec2 p, t;
                path.Sample(s, out p, out t);
                Vec2 r = t.Right;
                Vec2 vl = p + r * leftOffset;
                Vec2 vr = p + r * rightOffset;
                verts.Add(new Vector3((float)vl.X, y, (float)vl.Z));
                verts.Add(new Vector3((float)vr.X, y, (float)vr.Z));
            }
            for (int i = 0; i < rings - 1; i++)
            {
                if(name.StartsWith("LaneLine") && i%3==2)continue;
                if(name.StartsWith("Walk")||name.StartsWith("Curb"))
                {
                    Vector3 mid=(verts[i*2]+verts[i*2+3])*.5f;
                    bool crossing=false;
                    for(int j=0;j<count;j++)
                    {
                        int delta=Math.Abs(i-j);
                        if(delta<9 || (path.Closed && count-delta<9))continue;
                        Vector3 other=verts[j*2]-(verts[j*2+1]-verts[j*2])*(leftOffset/(rightOffset-leftOffset));
                        if((other-mid).sqrMagnitude<23.04f){crossing=true;break;}
                    }
                    if(crossing)continue;
                }
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
            var mesh=new Mesh{name=name};
            var uv=new Vector2[verts.Count];
            for(int i=0;i<verts.Count;i++)uv[i]=new Vector2((i%2==0?leftOffset:rightOffset)/4f,(float)(i/2*step/4));
            mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.uv=uv;mesh.RecalculateNormals();mesh.RecalculateTangents();
            ProceduralMeshUtil.CreatePart(parent,name,mesh,mat,Vector3.zero,Vector3.zero);
        }

        internal static void BuildPolylineStrip(Transform parent, string name, List<Vec2> pts, float width, float y, Material mat)
        {
            if (pts.Count < 2) return;
            float hw = width * 0.5f;
            var verts = new List<Vector3>(pts.Count * 2);
            var tris = new List<int>((pts.Count - 1) * 6);
            for (int i = 0; i < pts.Count; i++)
            {
                Vec2 d;
                if (i == 0) d = (pts[1] - pts[0]).Normalized;
                else if (i == pts.Count - 1) d = (pts[i] - pts[i - 1]).Normalized;
                else d = ((pts[i] - pts[i - 1]).Normalized + (pts[i + 1] - pts[i]).Normalized).Normalized;
                Vec2 r = d.Right;
                Vec2 vl = pts[i] - r * hw;
                Vec2 vr = pts[i] + r * hw;
                verts.Add(new Vector3((float)vl.X, y, (float)vl.Z));
                verts.Add(new Vector3((float)vr.X, y, (float)vr.Z));
            }
            for (int i = 0; i < pts.Count - 1; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
            ProceduralMeshUtil.CreatePart(parent, name, ProceduralMeshUtil.BuildFlatShadedMesh(name, verts, tris), mat, Vector3.zero, Vector3.zero);
        }

        private void BuildGameplayZoneMarkers(CampusMapData map, Transform parent)
        {
            if (map.Path == null) return;
            for (int i = 0; i < map.RouteZones.Count; i++)
            {
                var z = map.RouteZones[i];
                Vec2 p, t;
                map.Path.Sample(z.StartDistance, out p, out t);
                float yaw = Mathf.Atan2((float)t.X, (float)t.Z) * Mathf.Rad2Deg;
                var go = new GameObject("ZoneTrigger_" + z.Zone);
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3((float)p.X, 0f, (float)p.Z);
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (!blockoutOnly)
                {
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        var banner=CampusArt.Spawn("Campus_Lamp",go.transform).transform;
                        banner.localPosition=Vector3.right*sign*(map.TrackHalfWidth+.68f);
                        banner.localRotation=Quaternion.Euler(0,-90*sign,0);
                    }
                }
            }
        }

        private static List<Vector2> ToVector2List(List<Vec2> src)
        {
            var list = new List<Vector2>(src.Count);
            for (int i = 0; i < src.Count; i++) list.Add(new Vector2((float)src[i].X, (float)src[i].Z));
            return list;
        }
    }
}
