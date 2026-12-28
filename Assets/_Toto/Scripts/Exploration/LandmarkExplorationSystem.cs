// Toto 快跑 V2.2 - Campus Walk Checkpoint, Landmark Exploration & Campus Badminton Activity Zone System.
using System;
using System.Collections.Generic;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class ExplorationPoint
    {
        public CheckpointDefinition Checkpoint;
        public string Id { get { return Checkpoint != null ? Checkpoint.CheckpointId : ""; } }
        public string Name { get { return Checkpoint != null ? Checkpoint.DisplayName : ""; } }
        public string Category { get { return Checkpoint != null ? Checkpoint.Category : ""; } }
        public string Description { get { return Checkpoint != null ? Checkpoint.Description : ""; } }
        public bool Verified { get { return Checkpoint != null && Checkpoint.Verified; } }
        public Vector3 WorldPos;
        public bool Explored;
        public bool BossDefeated;
        public GameObject MarkerObj;
        public Renderer RingRenderer;
    }

    public sealed class LandmarkExplorationSystem : MonoBehaviour
    {
        public const float InteractRadius = 9.5f;

        public readonly List<ExplorationPoint> Points = new List<ExplorationPoint>();
        public ExplorationPoint NearbyPoint { get; private set; }
        public ExplorationPoint ActiveNavTarget { get; private set; }

        public CampusActivityPoint BadmintonZone { get; private set; }
        public Vector3 BadmintonWorldPos { get; private set; }
        public CampusActivityPoint NearbyBadmintonZone { get; private set; }
        public bool IsNavigatingToBadminton { get; private set; }

        public CampusActivityPoint PilotZone { get; private set; }
        public Vector3 PilotWorldPos { get; private set; }
        public CampusActivityPoint NearbyPilotZone { get; private set; }
        public bool IsNavigatingToPilot { get; private set; }

        public CampusActivityPoint PoliceZone { get; private set; }
        public Vector3 PoliceWorldPos { get; private set; }
        public CampusActivityPoint NearbyPoliceZone { get; private set; }
        public bool IsNavigatingToPolice { get; private set; }

        public int ExploredCount { get; private set; }
        public int DefeatedBossCount { get; private set; }
        public int TotalCount { get { return Points.Count; } }
        public bool IsAllCompleted { get { return Points.Count > 0 && DefeatedBossCount >= Points.Count; } }

        private string _mapId;
        private SaveManager _save;
        private GameObject _navBeacon;
        private GameObject _badmintonMarker;
        private Transform _badmintonFloatIcon;
        private GameObject _pilotMarker;
        private Transform _pilotFloatIcon;
        private GameObject _policeMarker;
        private Transform _policeFloatIcon;
        private Material _matUnexplored;
        private Material _matBossPending;
        private Material _matExplored;
        private Material _matBadminton;
        private Material _matPilot;
        private Material _matPolice;

        public void Initialize(CampusMapData map, SaveManager save)
        {
            _mapId = map != null ? map.CampusId : "ZHKU_HAIZHU";
            _save = save;
            Points.Clear();
            BadmintonZone = null;
            PilotZone = null;
            PoliceZone = null;
            NearbyPoint = null;
            NearbyBadmintonZone = null;
            NearbyPilotZone = null;
            NearbyPoliceZone = null;
            ActiveNavTarget = null;
            IsNavigatingToBadminton = false;
            IsNavigatingToPilot = false;
            IsNavigatingToPolice = false;

            _matUnexplored = ProceduralMeshUtil.GetMaterial("POI_Gold", new Color(1.0f, 0.80f, 0.16f), 0.7f, 0.3f);
            _matBossPending = ProceduralMeshUtil.GetMaterial("POI_BossPending", new Color(0.96f, 0.32f, 0.16f), 0.75f, 0.3f);
            _matExplored = ProceduralMeshUtil.GetMaterial("POI_Done", new Color(0.18f, 0.86f, 0.56f), 0.7f, 0.2f);
            _matBadminton = ProceduralMeshUtil.GetMaterial("POI_Badminton", new Color(0.14f, 0.84f, 1.0f), 0.8f, 0.3f);
            _matPilot = ProceduralMeshUtil.GetMaterial("POI_PilotSky", new Color(0.22f, 0.68f, 1.0f), 0.82f, 0.35f);
            _matPolice = ProceduralMeshUtil.GetMaterial("POI_PoliceRoyal", new Color(0.18f, 0.38f, 0.96f), 0.82f, 0.35f);

            if (map == null) return;

            // 1. Build unified data-driven Checkpoints + per-checkpoint Minotaur Boss configs
            var checkpoints = CampusCheckpointCatalog.BuildForMap(map);
            for (int i = 0; i < checkpoints.Count; i++)
            {
                AddCheckpoint(checkpoints[i]);
            }

            // 2. Build Campus Fictionalized Badminton, Pilot Flight & Police Patrol Activity Zones
            BadmintonZone = CampusActivityCatalog.BuildBadmintonZoneForMap(map);
            if (BadmintonZone != null)
            {
                BadmintonWorldPos = new Vector3(BadmintonZone.PosX, 0.05f, BadmintonZone.PosZ);
                BuildBadmintonZoneMarker(BadmintonWorldPos);
            }

            PilotZone = CampusActivityCatalog.BuildPilotZoneForMap(map);
            if (PilotZone != null)
            {
                PilotWorldPos = new Vector3(PilotZone.PosX, 0.05f, PilotZone.PosZ);
                BuildPilotZoneMarker(PilotWorldPos);
            }

            PoliceZone = CampusActivityCatalog.BuildPoliceZoneForMap(map);
            if (PoliceZone != null)
            {
                PoliceWorldPos = new Vector3(PoliceZone.PosX, 0.05f, PoliceZone.PosZ);
                BuildPoliceZoneMarker(PoliceWorldPos);
            }

            // 3. Build reusable navigation sky-beacon
            _navBeacon = new GameObject("NavTargetBeacon");
            _navBeacon.transform.SetParent(transform, false);
            var matBeacon = ProceduralMeshUtil.GetMaterial("NavBeaconMat", new Color(0.18f, 0.88f, 1.0f), 0.8f, 0.2f);
            ProceduralMeshUtil.CreatePart(_navBeacon.transform, "Pillar",
                ProceduralMeshUtil.CreateCylinderMesh("BeaconCyl", 0.16f, 0.36f, 24f, 10),
                matBeacon, new Vector3(0f, 12f, 0f), Vector3.zero);
            _navBeacon.SetActive(false);

            RecountProgress();
        }

        public static int CountExpectedPoints(CampusMapData map)
        {
            if (map == null) return 1;
            return Math.Max(1, CampusCheckpointCatalog.BuildForMap(map).Count);
        }

        CampusInteriorStreamingSystem interiors;
        PublicBay sportsHall;
        public void ConnectPublicBays(PublicBay[] sites,CampusInteriorStreamingSystem system)
        {
            interiors=system;
            foreach(var s in sites)
            {
                for(int i=0;i<s.floors;i++)
                {
                    var pos=s.World(0,i==0?2.32f:2.48f,i*CampusInteriorStreamingSystem.Rise+.06f);
                    if(i>0 && s.id=="BY_BLDG_LIBRARY")pos=s.World(4.05f,3.34f,CampusInteriorStreamingSystem.Rise+.06f);
                    string id=s.id+"_PUBLIC_"+(i+1);
                    AddCheckpoint(new CheckpointDefinition{CheckpointId=id,BuildingId=s.id,Floor=i+1,MapId=_mapId,
                        DisplayName=s.title+"  "+(i+1)+"F",Category="公共空间",Verified=false,
                        PosX=pos.x,PosY=pos.y,PosZ=pos.z,InteractionRadius=1.94f,
                        Description="游戏化公共空间 · "+(i==0?"门厅":"楼上回廊")+"。在此打卡可前往独立幻想擂台，结束后返回本层。",
                        Boss=new BossEncounterConfig{BossId=id+"_BOSS",BossTitle="云台守卫",VisualVariant=(i+s.school)%3}});
                }
                if(s.kind=="gym" && BadmintonZone!=null)
                {
                    sportsHall=s;
                    BadmintonWorldPos=s.World(0,s.depth*.5f-2.45f,.064f);
                    BadmintonZone.PosX=BadmintonWorldPos.x;BadmintonZone.PosZ=BadmintonWorldPos.z;
                    BadmintonZone.TriggerRadius=2.55f;BadmintonZone.ActivityName="羽球馆 · 球场入口";
                    BadmintonZone.Description="原创活动场馆。可自由练习或与电脑对战，结束后回到场内。";
                    if(_badmintonMarker)
                    {
                        _badmintonMarker.transform.position=BadmintonWorldPos;
                        var beam=_badmintonMarker.transform.Find("PortalBeam");
                        if(beam)beam.gameObject.SetActive(false);
                    }
                }
            }
            RecountProgress();
        }

        // Shared floor inlay. Leave the centre clear so the player stands on the floor.
        private static Mesh _inlay;
        private static Mesh Inlay()
        {
            if (_inlay) return _inlay;
            const int count=64;
            var v=new Vector3[count*2];
            var t=new int[count*6];
            for(int i=0;i<count;i++)
            {
                int a=i*2,b=(a+2)%(2*count),j=i*6;
                float angle=i*(2f*Mathf.PI/count);
                v[a+1]=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                v[a]=v[a+1]*.92f;
                t[j]=a;t[j+1]=a+1;t[j+2]=b+1;
                t[j+3]=a;t[j+4]=b+1;t[j+5]=b;
            }
            _inlay=new Mesh{name="Campus inlay",vertices=v,triangles=t};
            _inlay.RecalculateNormals();
            return _inlay;
        }

        private void AddCheckpoint(CheckpointDefinition cp)
        {
            if (cp == null) return;
            bool explored = _save != null && _save.IsLandmarkExplored(_mapId, cp.CheckpointId);
            bool bossDefeated = _save != null && _save.IsCheckpointBossDefeated(_mapId, cp.CheckpointId);
            Vector3 worldPos = new Vector3(cp.PosX, cp.PosY, cp.PosZ);

            var marker = new GameObject("POI_" + cp.CheckpointId);
            marker.transform.SetParent(transform, false);
            marker.transform.position = worldPos;

            Material mat = ResolveMarkerMaterial(explored, bossDefeated);
            var ringGo = ProceduralMeshUtil.CreatePart(marker.transform, "Ring",
                Inlay(), mat, new Vector3(0f, 0.023f, 0f), Vector3.zero);
            ringGo.transform.localScale = Vector3.one * 1.17f;
            ProceduralMeshUtil.CreatePart(marker.transform, "Gem",
                ProceduralMeshUtil.CreateFacetedSphere("PoiGem", new Vector3(0.36f, 0.52f, 0.36f), 8, 5),
                mat, new Vector3(0f, 2.30f, 0f), Vector3.zero);

            Points.Add(new ExplorationPoint
            {
                Checkpoint = cp,
                WorldPos = worldPos,
                Explored = explored,
                BossDefeated = bossDefeated,
                MarkerObj = marker,
                RingRenderer = ringGo.GetComponent<Renderer>(),
            });
        }

        private void BuildBadmintonZoneMarker(Vector3 pos)
        {
            _badmintonMarker = new GameObject("Activity_BadmintonZone");
            _badmintonMarker.transform.SetParent(transform, false);
            _badmintonMarker.transform.position = pos;

            // Glowing cyan court pad ring
            ProceduralMeshUtil.CreatePart(_badmintonMarker.transform, "OuterRing",
                Inlay(), _matBadminton, new Vector3(0f, 0.055f, 0f), Vector3.zero).transform.localScale=Vector3.one*2.05f;

            var innerMat = ProceduralMeshUtil.GetMaterial("POI_BadmintonInner", new Color(0.98f, 0.86f, 0.22f), 0.8f, 0.25f);
            ProceduralMeshUtil.CreatePart(_badmintonMarker.transform, "InnerRing",
                Inlay(), innerMat, new Vector3(0f, 0.055f, 0f), Vector3.zero).transform.localScale=Vector3.one*1.45f;

            // Soft cyan sky guide pillar so players can spot the campus sports activity zone from afar
            ProceduralMeshUtil.CreatePart(_badmintonMarker.transform, "PortalBeam",
                ProceduralMeshUtil.CreateCylinderMesh("BadmBeam", 0.14f, 0.28f, 14f, 10),
                _matBadminton, new Vector3(0f, 7.0f, 0f), Vector3.zero);

            // Floating spinning shuttlecock centerpiece!
            var iconHolder = new GameObject("FloatingShuttlecock");
            iconHolder.transform.SetParent(_badmintonMarker.transform, false);
            iconHolder.transform.localPosition = new Vector3(0f, 2.65f, 0f);
            if (Resources.Load<GameObject>("Art/Badm_Shuttlecock") != null)
            {
                var sc = CampusArt.Spawn("Badm_Shuttlecock", iconHolder.transform);
                sc.transform.localPosition = Vector3.zero;
                sc.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
                sc.transform.localScale = Vector3.one * 8.5f;
            }
            else
            {
                ProceduralMeshUtil.CreatePart(iconHolder.transform, "ShuttleCone",
                    ProceduralMeshUtil.CreateCylinderMesh("BadmIconCone", 0.16f, 0.42f, 0.65f, 12),
                    innerMat, Vector3.zero, new Vector3(22f, 0f, 0f));
            }
            _badmintonFloatIcon = iconHolder.transform;
        }

        private void BuildPilotZoneMarker(Vector3 pos)
        {
            _pilotMarker = new GameObject("Activity_PilotZone");
            _pilotMarker.transform.SetParent(transform, false);
            _pilotMarker.transform.position = pos;

            var accentGold = ProceduralMeshUtil.GetMaterial("POI_PilotGold", new Color(1.0f, 0.84f, 0.22f), 0.8f, 0.35f);
            ProceduralMeshUtil.CreatePart(_pilotMarker.transform, "OuterRing",
                Inlay(), _matPilot, new Vector3(0f, 0.055f, 0f), Vector3.zero).transform.localScale = Vector3.one * 2.25f;
            ProceduralMeshUtil.CreatePart(_pilotMarker.transform, "InnerRing",
                Inlay(), accentGold, new Vector3(0f, 0.056f, 0f), Vector3.zero).transform.localScale = Vector3.one * 1.55f;
            ProceduralMeshUtil.CreatePart(_pilotMarker.transform, "PortalBeam",
                ProceduralMeshUtil.CreateCylinderMesh("PilotBeam", 0.14f, 0.28f, 15f, 10),
                _matPilot, new Vector3(0f, 7.5f, 0f), Vector3.zero);

            var iconHolder = new GameObject("FloatingPilotPlane");
            iconHolder.transform.SetParent(_pilotMarker.transform, false);
            iconHolder.transform.localPosition = new Vector3(0f, 2.75f, 0f);
            if (Resources.Load<GameObject>("Art/Prop_FlightPortalPlane") != null)
            {
                var pl = CampusArt.Spawn("Prop_FlightPortalPlane", iconHolder.transform);
                pl.transform.localPosition = Vector3.zero;
                pl.transform.localRotation = Quaternion.Euler(-14f, 0f, 8f);
                pl.transform.localScale = Vector3.one * 1.35f;
            }
            else
            {
                ProceduralMeshUtil.CreatePart(iconHolder.transform, "Fuse",
                    ProceduralMeshUtil.CreateBoxMesh("PilotIconF", new Vector3(0.28f, 0.22f, 1.35f)),
                    _matPilot, Vector3.zero, Vector3.zero);
                ProceduralMeshUtil.CreatePart(iconHolder.transform, "Wing",
                    ProceduralMeshUtil.CreateBoxMesh("PilotIconW", new Vector3(1.55f, 0.06f, 0.36f)),
                    accentGold, new Vector3(0f, 0.02f, 0.10f), Vector3.zero);
            }
            _pilotFloatIcon = iconHolder.transform;
        }

        private void BuildPoliceZoneMarker(Vector3 pos)
        {
            _policeMarker = new GameObject("Activity_PoliceZone");
            _policeMarker.transform.SetParent(transform, false);
            _policeMarker.transform.position = pos;

            var badgeGold = ProceduralMeshUtil.GetMaterial("POI_PoliceGold", new Color(1.0f, 0.82f, 0.18f), 0.85f, 0.45f);
            ProceduralMeshUtil.CreatePart(_policeMarker.transform, "OuterRing",
                Inlay(), _matPolice, new Vector3(0f, 0.055f, 0f), Vector3.zero).transform.localScale = Vector3.one * 2.25f;
            ProceduralMeshUtil.CreatePart(_policeMarker.transform, "InnerRing",
                Inlay(), badgeGold, new Vector3(0f, 0.056f, 0f), Vector3.zero).transform.localScale = Vector3.one * 1.55f;
            ProceduralMeshUtil.CreatePart(_policeMarker.transform, "PortalBeam",
                ProceduralMeshUtil.CreateCylinderMesh("PoliceBeam", 0.14f, 0.28f, 15f, 10),
                _matPolice, new Vector3(0f, 7.5f, 0f), Vector3.zero);

            var iconHolder = new GameObject("FloatingPoliceBadge");
            iconHolder.transform.SetParent(_policeMarker.transform, false);
            iconHolder.transform.localPosition = new Vector3(0f, 2.75f, 0f);
            if (Resources.Load<GameObject>("Art/Prop_PolicePortalBadge") != null)
            {
                var bg = CampusArt.Spawn("Prop_PolicePortalBadge", iconHolder.transform);
                bg.transform.localPosition = Vector3.zero;
                bg.transform.localRotation = Quaternion.identity;
                bg.transform.localScale = Vector3.one * 1.45f;
            }
            else
            {
                ProceduralMeshUtil.CreatePart(iconHolder.transform, "BadgeStar",
                    ProceduralMeshUtil.CreateStarMesh("PolIconStar", 0.62f, 0.28f, 0.14f),
                    badgeGold, Vector3.zero, Vector3.zero);
            }
            _policeFloatIcon = iconHolder.transform;
        }

        private Material ResolveMarkerMaterial(bool explored, bool bossDefeated)
        {
            if (bossDefeated) return _matExplored;
            if (explored) return _matBossPending;
            return _matUnexplored;
        }

        public void RefreshSavedStates()
        {
            for (int i = 0; i < Points.Count; i++)
            {
                var p = Points[i];
                p.Explored = _save != null && _save.IsLandmarkExplored(_mapId, p.Id);
                p.BossDefeated = _save != null && _save.IsCheckpointBossDefeated(_mapId, p.Id);
                ApplyMarkerMaterial(p);
            }
            RecountProgress();
        }

        private void ApplyMarkerMaterial(ExplorationPoint p)
        {
            if (p == null || p.MarkerObj == null) return;
            Material mat = ResolveMarkerMaterial(p.Explored, p.BossDefeated);
            var rends = p.MarkerObj.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < rends.Length; i++) rends[i].sharedMaterial = mat;
        }

        public void TickExploration(Vector3 playerPos, float dt)
        {
            ExplorationPoint best = null;
            float bestD2 = InteractRadius * InteractRadius;
            float bob = Mathf.Sin(Time.time * 2.6f) * 0.22f;

            for (int i = 0; i < Points.Count; i++)
            {
                var p = Points[i];
                bool visible = p.Checkpoint.Floor==0
                    ? !interiors || interiors.Current==null
                    : Mathf.Abs(playerPos.y-p.WorldPos.y)<1.48f && interiors?.Current?.plan.id==p.Checkpoint.BuildingId;
                if(p.MarkerObj && p.MarkerObj.activeSelf!=visible)p.MarkerObj.SetActive(visible);
                if(!visible)continue;
                if (p.MarkerObj != null && p.MarkerObj.transform.childCount > 1)
                {
                    var gem = p.MarkerObj.transform.GetChild(1);
                    float range=Vector3.Distance(playerPos,p.WorldPos);
                    gem.localScale=Vector3.one*Mathf.SmoothStep(0,.78f,Mathf.InverseLerp(1.96f,3.85f,range));
                    gem.localPosition = new Vector3(0f, 2.30f + bob, 0f);
                    gem.Rotate(0f, dt * 75f, 0f);
                }

                float radius = p.Checkpoint != null ? p.Checkpoint.InteractionRadius : InteractRadius;
                float dx = p.WorldPos.x - playerPos.x;
                float dz = p.WorldPos.z - playerPos.z;
                float d2 = dx * dx + dz * dz;
                if (Mathf.Abs(playerPos.y-p.WorldPos.y)<2.2f && d2 <= radius * radius && d2 < bestD2)
                {
                    bestD2 = d2;
                    best = p;
                }
            }
            NearbyPoint = best;

            // Animate & check campus Badminton Activity Zone proximity
            if (BadmintonZone != null)
            {
                if (_badmintonFloatIcon != null)
                {
                    _badmintonFloatIcon.localScale=Vector3.one*Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.5f,4.1f,Vector3.Distance(playerPos,BadmintonWorldPos)));
                    _badmintonFloatIcon.localPosition = new Vector3(0f, 2.65f + bob * 1.25f, 0f);
                    _badmintonFloatIcon.Rotate(0f, dt * 95f, 0f);
                }
                float bdx = BadmintonWorldPos.x - playerPos.x;
                float bdz = BadmintonWorldPos.z - playerPos.z;
                float br = BadmintonZone.TriggerRadius;
                NearbyBadmintonZone = ((sportsHall==null || sportsHall.Contains(sportsHall.Local(playerPos))) && bdx * bdx + bdz * bdz <= br * br) ? BadmintonZone : null;
            }
            else
            {
                NearbyBadmintonZone = null;
            }

            // Animate & check campus Pilot Flight Activity Zone proximity
            bool outdoors = !interiors || interiors.Current == null;
            if (PilotZone != null)
            {
                if (_pilotMarker != null && _pilotMarker.activeSelf != outdoors) _pilotMarker.SetActive(outdoors);
                if (outdoors && _pilotFloatIcon != null)
                {
                    _pilotFloatIcon.localScale = Vector3.one * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.4f, 4.2f, Vector3.Distance(playerPos, PilotWorldPos)));
                    _pilotFloatIcon.localPosition = new Vector3(0f, 2.75f + bob * 1.3f, 0f);
                    _pilotFloatIcon.Rotate(0f, dt * 68f, 0f);
                }
                float pdx = PilotWorldPos.x - playerPos.x;
                float pdz = PilotWorldPos.z - playerPos.z;
                float pr = PilotZone.TriggerRadius;
                NearbyPilotZone = (outdoors && pdx * pdx + pdz * pdz <= pr * pr) ? PilotZone : null;
            }
            else
            {
                NearbyPilotZone = null;
            }

            // Animate & check campus Police Patrol Activity Zone proximity
            if (PoliceZone != null)
            {
                if (_policeMarker != null && _policeMarker.activeSelf != outdoors) _policeMarker.SetActive(outdoors);
                if (outdoors && _policeFloatIcon != null)
                {
                    _policeFloatIcon.localScale = Vector3.one * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.4f, 4.2f, Vector3.Distance(playerPos, PoliceWorldPos)));
                    _policeFloatIcon.localPosition = new Vector3(0f, 2.75f + bob * 1.3f, 0f);
                    _policeFloatIcon.Rotate(0f, dt * 78f, 0f);
                }
                float qdx = PoliceWorldPos.x - playerPos.x;
                float qdz = PoliceWorldPos.z - playerPos.z;
                float qr = PoliceZone.TriggerRadius;
                NearbyPoliceZone = (outdoors && qdx * qdx + qdz * qdz <= qr * qr) ? PoliceZone : null;
            }
            else
            {
                NearbyPoliceZone = null;
            }

            // Indoor markers sharing X/Z must be reached on the right floor, after entering.
            if (IsNavigatingToBadminton && NearbyBadmintonZone!=null ||
                ActiveNavTarget!=null && ActiveNavTarget.Checkpoint.Floor>0 && NearbyPoint==ActiveNavTarget)
                ClearNavigation();
            if (_navBeacon && _navBeacon.activeSelf && outdoors)
            {
                var delta=_navBeacon.transform.position-playerPos;
                if(delta.x*delta.x+delta.z*delta.z<9f && Mathf.Abs(delta.y)<1.65f)ClearNavigation();
            }
        }

        public bool TryCheckInNearby(out ExplorationPoint point, out bool newlyDiscovered)
        {
            point = NearbyPoint;
            newlyDiscovered = false;
            if (point == null) return false;

            if (!point.Explored)
            {
                point.Explored = true;
                newlyDiscovered = true;
                if (_save != null) _save.MarkLandmarkExplored(_mapId, point.Id);
                ApplyMarkerMaterial(point);
                RecountProgress();
            }
            return true;
        }

        public void SetNavigationTarget(ExplorationPoint pt)
        {
            ClearNavigation();
            if(pt==null)return;
            ActiveNavTarget=pt;
            if (pt.Checkpoint.Floor>0 && interiors)
                interiors.GuidePoint(pt.Checkpoint.BuildingId,pt.Checkpoint.Floor,pt.WorldPos,"打卡点");
            else ShowBeacon(pt.WorldPos);
        }

        private void ShowBeacon(Vector3 point)
        {
            if (!_navBeacon) return;
            _navBeacon.transform.position=point;
            _navBeacon.SetActive(true);
        }

        public void SetNavigationToBadminton()
        {
            if (BadmintonZone == null) return;
            ClearNavigation();
            IsNavigatingToBadminton = true;
            if (interiors && sportsHall!=null) interiors.GuidePoint(sportsHall.id,1,BadmintonWorldPos,"羽球入口");
            else ShowBeacon(BadmintonWorldPos);
        }

        public void SetNavigationToPilot()
        {
            if (PilotZone == null) return;
            ClearNavigation();
            IsNavigatingToPilot = true;
            ShowBeacon(PilotWorldPos);
        }

        public void SetNavigationToPolice()
        {
            if (PoliceZone == null) return;
            ClearNavigation();
            IsNavigatingToPolice = true;
            ShowBeacon(PoliceWorldPos);
        }

        public void ClearNavigation()
        {
            if(interiors)interiors.ClearGuide();
            ActiveNavTarget = null;
            IsNavigatingToBadminton = false;
            IsNavigatingToPilot = false;
            IsNavigatingToPolice = false;
            if (_navBeacon != null) _navBeacon.SetActive(false);
        }

        private void RecountProgress()
        {
            int explored = 0;
            int bosses = 0;
            for (int i = 0; i < Points.Count; i++)
            {
                if (Points[i].Explored) explored++;
                if (Points[i].BossDefeated) bosses++;
            }
            ExploredCount = explored;
            DefeatedBossCount = bosses;
        }
    }
}
