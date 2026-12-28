using UnityEngine;
using UnityEngine.UI;
using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Diagnostics;
using Debug=UnityEngine.Debug;

namespace Toto.Runtime
{
    // Opt in with -insideReview. Movement uses the normal CharacterController and boundary guard.
    public sealed class InteriorReview:MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if(!CampusInteriorStreamingSystem.Review)return;
            var go=new GameObject("Public space QA");
            DontDestroyOnLoad(go);go.AddComponent<InteriorReview>();
        }
        const float dt=1f/60;
        string folder;
        CampusWalkSceneController walk;
        CampusInteriorStreamingSystem stream=>walk.Interiors;
        PublicBay bay;
        Vector3 local=>bay.Local(walk.WalkPlayer.transform.position);
        Camera cam;
        RenderTexture target;
        Texture2D fence;
        int failures,checks;
        Transform heading;
        float limit;
        bool quick;
        void Update(){if(limit>0 && Time.realtimeSinceStartup>limit)Application.Quit(4);}
        void LateUpdate()
        {
            if(!target)return;
            if(!cam)
            {
                cam=Camera.main;if(!cam)return;
                cam.enabled=false;cam.targetTexture=target;
                foreach(var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                    if(c.renderMode==RenderMode.ScreenSpaceOverlay)
                    {c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=cam;c.planeDistance=.4f;}
            }
            Canvas.ForceUpdateCanvases();cam.Render();
            RenderTexture.active=target;
            fence.ReadPixels(new Rect(960,540,1,1),0,0,false);
            RenderTexture.active=null;
        }
        void Note(string msg)
        {
            Debug.Log("[Inside] "+msg);File.AppendAllText(folder+"/checks.txt",msg+"\n");
        }
        void Check(bool ok,string msg)
        {
            checks++;if(!ok)failures++;
            Note((ok?"PASS ":"FAIL ")+msg);
        }
        IEnumerator Shot(string name)
        {
            yield return null;yield return null;
            var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            RenderTexture.active=target;tex.ReadPixels(new Rect(0,0,1920,1080),0,0);
            tex.Apply();RenderTexture.active=null;
            File.WriteAllBytes(folder+"/"+name+".png",tex.EncodeToPNG());Destroy(tex);
        }
        void Step(Vector2 input)
        {
            walk.WalkPlayer.TickMovement(heading,dt,input,false);
            stream.Stream(walk.WalkPlayer.transform.position,dt);
            Physics.SyncTransforms();
            walk.WalkCamera.TickCamera(dt,GameSession.Instance.Save.Data.Settings);
        }
        bool To(float x,float z)
        {
            int budget=320+Mathf.RoundToInt(new Vector2(x-local.x,z-local.z).magnitude*18);
            for(int i=0;i<budget;i++)
            {
                var p=local;
                var v=new Vector2(x-p.x,z-p.z);
                if(v.magnitude<.045f)break;
                Step(Vector2.ClampMagnitude(v*2.1f,1));
            }
            for(int i=0;i<14;i++)Step(Vector2.zero);
            var end=local;
            bool reached=Math.Abs(end.x-x)<.16f&&Math.Abs(end.z-z)<.16f;
            if(!reached)Note(bay.id+" blocked toward "+x+","+z+" at "+end);
            return reached;
        }
        bool Door()
        {
            var d=stream.Closest;
            if(d==null)return false;
            if(!d.Open)stream.HandleKey(KeyCode.E);
            for(int i=0;i<34;i++)Step(Vector2.zero);
            return d.fraction>.98f;
        }
        void Ui()
        {
            walk.Exploration.TickExploration(walk.WalkPlayer.transform.position,dt);
            walk.WalkUI.UpdateUi(walk.WalkPlayer,walk.WalkCamera,dt);stream.ShowHud();
        }
        bool AtlasButton(string label)
        {
            var atlas=GameObject.Find("Public atlas");
            if(!atlas)return false;
            foreach(var b in atlas.GetComponentsInChildren<Button>())
            {
                var text=b.GetComponentInChildren<Text>();
                if(!text || text.text!=label || !b.interactable)continue;
                b.onClick.Invoke();return true;
            }
            return false;
        }
        bool Press(string name)
        {
            var button=GameObject.Find(name)?.GetComponent<Button>();
            if(!button || !button.interactable)return false;
            button.onClick.Invoke();
            return true;
        }
        IEnumerator CheckMap(string id)
        {
            var exp=walk.Exploration;
            walk.ToggleFullMap();
            int pages=(exp.TotalCount+8)/9;
            bool ok=true;
            for(int i=1;i<pages;i++)ok&=Press("MapNext");
            int row=(exp.TotalCount-1)%9;
            var target=exp.Points.Last();
            var final=GameObject.Find("NavItem_"+row)?.GetComponentInChildren<Text>();
            Check(ok && final && final.text.Contains(target.Name) && !Press("MapNext"),id+" last map page");
            if(id=="ZhongkaiBaiyunCampus")yield return Shot("MapLastPage");
            Check(Press("NavItem_"+row) && !walk.WalkUI.IsFullMapOpen && exp.ActiveNavTarget==target &&
                  stream.GuidedSite?.id==target.Checkpoint.BuildingId,id+" indoor map link");
            if(!walk.WalkUI.IsFullMapOpen)walk.ToggleFullMap();
            for(int i=1;i<pages;i++)ok&=Press("MapPrevious");
            Check(ok && Press("NavItem_Badminton") && exp.IsNavigatingToBadminton &&
                  stream.GuidedSite?.kind=="gym" && exp.ActiveNavTarget==null,id+" map to indoor court");
            if(!walk.WalkUI.IsFullMapOpen)walk.ToggleFullMap();
            Check(Press("NavItem_Pilot") && !exp.IsNavigatingToBadminton && exp.IsNavigatingToPilot &&
                  stream.GuidedSite==null,id+" switch guide to pilot");
            if(!walk.WalkUI.IsFullMapOpen)walk.ToggleFullMap();
            Check(Press("NavItem_Police") && !exp.IsNavigatingToPilot && exp.IsNavigatingToPolice && stream.GuidedSite==null,id+" switch guide to police");
            if(walk.WalkUI.IsFullMapOpen)walk.ToggleFullMap();
            stream.Guide(bay);
            Check(!exp.IsNavigatingToPolice && stream.GuidedSite==bay,id+" return to indoor guide");
            exp.ClearNavigation();
            // Let the regular Walk.Update tick release the map's input lock before manual stepping.
            yield return null;
            Check(!walk.WalkUI.IsAnyOverlayOpen && !walk.WalkPlayer.MovementLocked,id+" movement after map");
        }
        IEnumerator CheckCareer(string id,bool pilot)
        {
            var exp=walk.Exploration;
            string mode=pilot?"pilot":"police";
            Vector3 start=pilot?exp.PilotWorldPos:exp.PoliceWorldPos;
            walk.WalkPlayer.Teleport(start+Vector3.up*.12f,0);
            stream.Stream(walk.WalkPlayer.transform.position,dt);Ui();
            var saved=walk.WalkPlayer.transform.position;
            walk.TriggerInteract();
            bool ready=stream.Current==null && (pilot?walk.WalkUI.IsPilotModalOpen:walk.WalkUI.IsPoliceModalOpen);
            Check(ready,id+" "+mode+" outdoor interaction");
            if(!ready){walk.WalkUI.CloseActiveModals();yield break;}
            bool launch=Press(pilot?"BtnPilotStart":"BtnPoliceStart");
            yield return null;yield return null;yield return null;
            var flight=FindFirstObjectByType<PilotActivityController>();
            var patrol=FindFirstObjectByType<PoliceActivityController>();
            Check(launch && (pilot?flight!=null:patrol!=null) &&
                  TotoCareerSystem.ActiveCareer==(pilot?CareerRole.Pilot:CareerRole.PoliceOfficer),id+" "+mode+" career scene");
            if(flight)flight.ReturnToCampusWalk();
            else if(patrol)patrol.ReturnToCampusWalk();
            else yield break;
            yield return null;yield return null;yield return null;
            walk=FindFirstObjectByType<CampusWalkSceneController>();
            Check(walk && walk.ActiveMap.CampusId==id && TotoCareerSystem.ActiveCareer==CareerRole.Default &&
                  Vector3.Distance(walk.WalkPlayer.transform.position,saved)<.75f &&
                  walk.Exploration.Points.Any(p=>p.Checkpoint.Floor>0 && p.Explored),id+" "+mode+" return with stamp");
        }
        bool TraceRooms(int floor)
        {
            var start=new Vector2(local.x,local.z);
            var trail=new List<Vector2>();
            foreach(var room in bay.rooms)
            {
                if(bay.SharedHall && Mathf.Abs(room.x)<10.8f)continue;
                var plan=new InteriorRoute(bay,floor,room);
                if(!plan.Trace(start,trail) || Vector2.Distance(trail.Last(),plan.Goal)>.55f)return false;
                for(int j=1;j<trail.Count;j++)if(Vector2.Distance(trail[j-1],trail[j])>.5f)return false;
                if(room.floor==floor && !bay.LinearGallery && !trail.Any(p=>Mathf.Abs(p.y-bay.corridor)<.16f && Mathf.Abs(p.x-room.x)<.46f))return false;
            }
            return true;
        }
        bool CameraTest()
        {
            var wc=walk.WalkCamera;
            for(int a=0;a<360;a+=30)
            {
                wc.yaw=bay.yaw+a;wc.TickCamera(.4f,GameSession.Instance.Save.Data.Settings);
                if(Physics.Linecast(walk.WalkPlayer.transform.position+Vector3.up*1.45f,wc.transform.position,1<<26))return false;
            }
            wc.yaw=bay.yaw;wc.TickCamera(.45f,GameSession.Instance.Save.Data.Settings);return true;
        }
        IEnumerator Measure(string key,int frames,bool entering=false)
        {
            for(int i=0;i<25;i++)yield return null;
            bool opened=false;
            var watch=Stopwatch.StartNew();var times=new List<double>();
            for(int i=0;i<frames;i++)
            {
                if(entering)
                {
                    if(!opened && local.z>=-2.12f && stream.Closest!=null)
                        opened=stream.Closest.Open || stream.HandleKey(KeyCode.E);
                    Step(Vector2.up*Mathf.Clamp((2.32f-local.z)*2.1f,0,.65f));Ui();
                }
                else walk.WalkCamera.yaw=bay.yaw+Mathf.Sin(i*.042f)*77;
                yield return null;
                times.Add(watch.Elapsed.TotalMilliseconds);watch.Restart();
            }
            File.WriteAllLines(folder+"/"+key+".csv",new[]{"frame,ms"}.Concat(times.Select((t,i)=>i+","+t.ToString("F4",CultureInfo.InvariantCulture))));
            times.Sort();
            Note(key+" n="+frames+" avgFPS="+(1000/times.Average()).ToString("F1")+" p95ms="+times[(int)(frames*.95)].ToString("F2")+" maxms="+times.Last().ToString("F2")+" loaded="+stream.Loaded);
        }
        IEnumerator Start()
        {
            quick=Environment.GetCommandLineArgs().Contains("-pilot");
            Application.runInBackground=true;
            limit=Time.realtimeSinceStartup+470;
            folder=Path.GetFullPath(Path.Combine(Application.dataPath,quick?"../Pilot":"../InsideQA"));
            Directory.CreateDirectory(folder);
            File.WriteAllText(folder+"/checks.txt","");
            yield return new WaitUntil(()=>GameObject.Find("BtnStart")!=null);
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            target=new RenderTexture(1920,1080,24){antiAliasing=2};target.Create();
            fence=new Texture2D(1,1,TextureFormat.RGBA32,false);
            heading=new GameObject("Heading").transform;heading.SetParent(transform);
            Note(SystemInfo.operatingSystem+" | "+SystemInfo.processorType+" | "+SystemInfo.graphicsDeviceName+" | "+SystemInfo.graphicsDeviceType+" | "+QualitySettings.names[QualitySettings.GetQualityLevel()]+" | 1920x1080 manual render and GPU readback");
            Check(!GameObject.Find("BtnBadminton")&&!GameObject.Find("BtnHongQuan")&&!GameObject.Find("BtnPilot")&&!GameObject.Find("BtnPolice"),"activities nested");
            var session=GameSession.Instance;
            foreach(var id in new[]{"ZhongkaiBaiyunCampus","ZHKU_HAIZHU","JiedongNo1HighSchool","GuangdongPoliceCollege_Jiahe","GuangdongPoliceCollege_Binjiang","JieyangZhenliMiddleSchool","PuningChaosShiHighSchool"})
            {
                if(quick && id!="ZhongkaiBaiyunCampus")break;
                session.Save.TryUnlockMap(id,0);
                session.StartCampusWalk(id);
                yield return null;yield return null;
                walk=FindFirstObjectByType<CampusWalkSceneController>();
                Check(walk && walk.ActiveMap.CampusId==id && stream.Entries.Length>0,id+" walk");
                if(!walk || stream.Entries.Length==0)continue;
                yield return null;
                var sites=stream.Entries.Select(r=>r.plan).ToArray();
                bay=sites[0];
                Check(walk.ActiveMapDef.TotalWalkPoints==walk.Exploration.TotalCount,id+" menu and game totals "+walk.ActiveMapDef.TotalWalkPoints+"/"+walk.Exploration.TotalCount);
                Check(sites.Sum(s=>s.floors)==walk.Exploration.Points.Count(p=>p.Checkpoint.Floor>0) &&
                    sites.Count(s=>s.kind=="gym")==1 && sites.All(s=>s.fictional && s.campus==id && (!id.StartsWith("GuangdongPolice")||s.edge<0)),id+" public scope and stamps");
                if(!quick)yield return Measure(id+"_outdoor",160);
                yield return CheckMap(id);
                foreach(var site in sites)
                {
                    bay=site;heading.rotation=bay.Rotation;
                    walk.enabled=false;
                    var first=bay.approach[0];
                    walk.WalkPlayer.Teleport(new Vector3(first.x,.095f,first.z),bay.yaw);
                    walk.WalkCamera.Initialize(walk.WalkPlayer.transform,bay.yaw,session.Save.Data.Settings);
                    var entry=stream.Entries.First(r=>r.plan==bay);
                    bool approach=true;
                    bool warm=entry.Ready;
                    stream.Stream(walk.WalkPlayer.transform.position,dt);
                    foreach(var waypoint in bay.approach.Skip(1).Take(bay.approach.Length-2))
                    {
                        var p=bay.Local(waypoint.Pos);approach&=To(p.x,p.z);
                    }
                    approach&=To(0,-4.91f);
                    var timer=Stopwatch.StartNew();
                    do
                    {
                        stream.Stream(walk.WalkPlayer.transform.position,dt);
                        yield return null;
                    }while(!entry.Ready && timer.Elapsed.TotalSeconds<6);
                    Note(bay.id+" approach ready ms="+timer.Elapsed.TotalMilliseconds.ToString("F1")+" active="+stream.Loaded+" warm="+warm);
                    Check(approach && entry.Ready,bay.id+" road to door");
                    if(entry.Ready)
                    {
                        var colliders=entry.root.transform.Find("Collision").GetComponentsInChildren<BoxCollider>();
                        Check(colliders.Length==bay.boxes.Length && colliders.All(c=>c.gameObject.layer==26 && Mathf.Min(c.size.x,c.size.y,c.size.z)>0)
                            && entry.sliding.Count==bay.doors.Length && entry.lower && (bay.floors==1||entry.upper),bay.id+" collision and detail layers");
                        if(bay.floors==2)
                            Check(bay.boxes.Where(b=>b.pitch!=0).All(b=>Mathf.Abs(b.pitch)<45 && (b.h<1 ||
                                 Mathf.Cos(b.pitch*Mathf.Deg2Rad)*b.d+Mathf.Abs(Mathf.Sin(b.pitch*Mathf.Deg2Rad))*b.h <= bay.ascentEnd-bay.ascentStart+.004f)),bay.id+" stair clearance");
                    }
                    walk.WalkPlayer.Teleport(walk.WalkPlayer.transform.position,bay.yaw);
                    walk.WalkCamera.Initialize(walk.WalkPlayer.transform,bay.yaw,session.Save.Data.Settings);
                    walk.WalkCamera.inputBlocked=true;walk.WalkCamera.pitch=6;
                    Ui();yield return null;
                    if(bay==sites[0])yield return Shot(bay.id+"_door");
                    for(int j=0;j<120;j++)Step(Vector2.up);
                    Check(local.z<0 && local.z> -1.1f,bay.id+" closed "+local);
                    bool enter=Door() && To(0,2.34f) && stream.Current?.plan==bay;
                    Check(enter,bay.id+" enter "+local);
                    if(!enter)continue;
                    Ui();
                    Check(walk.Exploration.NearbyPoint?.Checkpoint.BuildingId==bay.id,bay.id+" lobby checkpoint");
                    Check(CameraTest(),bay.id+" camera 12 angles");
                    var front=entry.sliding[0];
                    To(0,1.54f);stream.HandleKey(KeyCode.E);
                    for(int j=0;j<36;j++)Step(Vector2.zero);
                    Check(!front.Open && front.fraction<.01f,bay.id+" E close");
                    for(int j=0;j<65;j++)Step(Vector2.down);
                    Check(local.z>.2f,bay.id+" closed inside");
                    Check(walk.WalkCamera.CloseView && !walk.WalkCamera.isFirstPerson &&
                        walk.WalkPlayer.Rig.GetComponentsInChildren<Renderer>(true).All(r=>!r.enabled),
                        bay.id+" door clear view");
                    To(0,2.32f);Ui();
                    if(bay.floors==2 || bay.LinearGallery || bay.SharedHall)Check(TraceRooms(1),bay.id+" 1F room routes");
                    if(bay!=sites[0])
                        Check(walk.Exploration.TryCheckInNearby(out var stamp,out _) && stamp.Checkpoint.BuildingId==bay.id && stamp.Checkpoint.Floor==1,bay.id+" hall stamp");
                    if(bay.id=="BY_BLDG_LIBRARY")
                    {
                        walk.WalkCamera.TogglePerspective(walk.WalkPlayer);
                        walk.WalkCamera.yaw=bay.yaw+27;walk.WalkCamera.pitch=-28;Step(Vector2.zero);Ui();yield return Shot("BaiyunAtrium");walk.WalkCamera.yaw=bay.yaw;
                        walk.WalkCamera.TogglePerspective(walk.WalkPlayer);walk.WalkCamera.pitch=6;Step(Vector2.zero);
                    }
                    if(bay==sites[0])
                    {
                        stream.HandleKey(KeyCode.I);yield return Shot(bay.id+"_map");
                        Check(stream.DirectoryOpen && AtlasButton("下一页") && AtlasButton("上一页"),id+" directory pages");
                        if(bay.floors==2)
                        {
                            Check(AtlasButton("2F") && AtlasButton(bay.rooms.First(r=>r.floor==2).label) && !stream.DirectoryOpen,id+" room guide");
                            if(!stream.DirectoryOpen)stream.HandleKey(KeyCode.I);
                        }
                        Check(AtlasButton("取消指引") && !stream.DirectoryOpen,id+" stop guide");
                        if(stream.DirectoryOpen)stream.HandleKey(KeyCode.I);
                        Ui();yield return Shot(bay.id+"_lobby");
                    }
                    if(bay.floors==2)
                    {
                        bool up=To(bay.stair,Mathf.Min(2.32f,bay.ascentStart-.64f))&&To(bay.stair,bay.ascentEnd+.8f)&&local.y>3.92f;
                        Check(up,bay.id+" ascend "+local);
                        if(up)
                        {
                            bool hall=To(bay.stair+2.1f,bay.ascentEnd+.8f)&&To(bay.stair+2.1f,bay.corridor-1.32f);
                            Check(hall,bay.id+" landing "+local);
                            Check(TraceRooms(2),bay.id+" 2F room routes");
                            if(hall)
                            {
                                Ui();
                                if(bay==sites[0])
                                {
                                    yield return Shot(bay.id+"_upper");
                                    walk.ToggleFullMap();Ui();Check(walk.WalkUI.IsFullMapOpen,id+" indoor M map");
                                    walk.ToggleFullMap();walk.TogglePhotoMode();Step(Vector2.zero);Ui();
                                    Check(walk.PhotoMode.IsActive && !walk.Exploration.gameObject.activeSelf && !walk.WalkUI.IsFullMapOpen && stream.Floor==2,id+" indoor P photo");
                                    yield return Shot(bay.id+"_photo");walk.TogglePhotoMode();
                                    walk.WalkCamera.yaw=bay.yaw;walk.WalkCamera.pitch=6;Ui();
                                }
                                float cross=bay.id=="BY_BLDG_LIBRARY"?1.26f:bay.corridor-1.43f;
                                float u=bay.id=="BY_BLDG_LIBRARY"?4.05f:0;
                                To(bay.stair+2.1f,cross);To(u,cross);
                                To(u,bay.id=="BY_BLDG_LIBRARY"?3.34f:2.48f);Ui();
                                Check(walk.Exploration.TryCheckInNearby(out var upperStamp,out _) && upperStamp.Checkpoint.BuildingId==bay.id && upperStamp.Checkpoint.Floor==2,bay.id+" upstairs stamp");
                                Check(CameraTest(),bay.id+" upper camera");
                                To(u,cross);To(bay.stair+2.1f,cross);
                                foreach(var upper in bay.doors.Skip(3))
                                {
                                    float aisle=bay.id=="BY_BLDG_LIBRARY"?1.26f:bay.corridor-1.43f;
                                    bool reached=To(bay.stair+2.1f,aisle)&&To(upper.x,aisle)&&To(upper.x,bay.corridor-1.48f)&&Door()&&To(upper.x,bay.corridor+1.46f)&&local.y>3.91f;
                                    Check(reached,bay.id+" upper room "+local);
                                    if(reached)To(upper.x,bay.corridor-1.48f);
                                    To(upper.x,aisle);To(bay.stair+2.1f,aisle);
                                }
                                To(bay.stair+2.1f,bay.ascentEnd+.8f);
                            }
                            To(bay.stair,bay.ascentEnd+.8f);
                            Check(To(bay.stair,Mathf.Min(2.32f,bay.ascentStart-.64f))&&local.y<.31f,bay.id+" descend "+local);
                        }
                        Check(To(0,2.32f),bay.id+" bottom turn "+local);
                        foreach(var d in bay.doors.Skip(1).Take(2))
                        {
                            bool room=To(d.x,bay.corridor-1.48f)&&Door()&&To(d.x,bay.corridor+1.47f);
                            Check(room,bay.id+" room "+local);
                            if(room)
                            {
                                Ui();
                                if(d==bay.doors[1] || bay.kind=="library")
                                {
                                    walk.WalkCamera.TogglePerspective(walk.WalkPlayer);
                                    Step(Vector2.zero);
                                    yield return new WaitForSecondsRealtime(.115f);Ui();yield return Shot(bay.id+(d==bay.doors[1]?"_room":"_reading"));
                                    walk.WalkCamera.TogglePerspective(walk.WalkPlayer);
                                }
                                To(d.x,bay.corridor-1.48f);
                            }
                        }
                    }
                    else if(bay.LinearGallery)
                    {
                        stream.HandleKey(KeyCode.I);
                        Check(AtlasButton(bay.rooms[1].label)&&!stream.DirectoryOpen,bay.id+" gallery guide");
                        if(stream.DirectoryOpen)stream.HandleKey(KeyCode.I);
                        walk.WalkCamera.TogglePerspective(walk.WalkPlayer);
                        yield return new WaitForSecondsRealtime(.12f);
                        foreach(var zone in bay.rooms)
                        {
                            Check(To(zone.x,zone.z) && stream.Current?.plan==bay,bay.id+" zone "+zone.label);
                            yield return new WaitForSecondsRealtime(.12f);Ui();yield return Shot(bay.id+"_"+(zone==bay.rooms[0]?"gallery":"rear"));
                        }
                        walk.WalkCamera.TogglePerspective(walk.WalkPlayer);
                    }
                    else if(bay.kind=="theatre")
                    {
                        bool stage=To(0,bay.depth-3.46f);
                        Check(stage && local.y>.51f,bay.id+" stage");
                        To(0,5.66f);Ui();yield return Shot(bay.id+"_stage");
                    }
                    else
                    {
                        if(bay.SharedHall)
                        {
                            stream.HandleKey(KeyCode.I);yield return Shot("PuningZones");
                            Check(AtlasButton(bay.rooms[2].label)&&!stream.DirectoryOpen,bay.id+" canteen guide");
                            if(stream.DirectoryOpen)stream.HandleKey(KeyCode.I);
                            yield return new WaitForSecondsRealtime(.12f);Ui();yield return Shot("PuningRoute");
                            foreach(var door in bay.doors.Skip(1))
                            {
                                bool enterWing=To(0,3.49f)&&To(door.x,3.49f)&&Door()&&To(door.x,8.21f);
                                Check(enterWing,bay.id+" wing in "+local);
                                if(!enterWing)continue;
                                walk.WalkCamera.TogglePerspective(walk.WalkPlayer);Step(Vector2.zero);Ui();
                                yield return Shot(door.x<0?"PuningDining":"PuningAuditorium");
                                walk.WalkCamera.TogglePerspective(walk.WalkPlayer);
                                bool end=To(door.x,door.x<0?25.61f:25.132f);
                                Check(end && (door.x<0||local.y>.63f),bay.id+" counter or stage "+local);
                                Check(To(door.x,6.66f)&&Door()&&To(door.x,3.49f)&&To(0,3.49f),bay.id+" return from wing "+local);
                            }
                        }
                        To(0,bay.depth*.5f-2.45f);Ui();
                        Check(walk.Exploration.NearbyBadmintonZone!=null,bay.id+" activity");
                        yield return Shot(bay.id+"_court");
                    }
                    bool exit=To(0,1.7f)&&Door()&&To(0,-4.87f)&&stream.Current==null;
                    Check(exit,bay.id+" exit "+local);
                    walk.WalkCamera.yaw=bay.yaw+180;
                    walk.WalkCamera.TickCamera(.45f,session.Save.Data.Settings);
                    Check(!walk.WalkCamera.CloseView && walk.WalkPlayer.Rig.GetComponentsInChildren<Renderer>(true).Any(r=>r.enabled),
                        bay.id+" view restored");
                    bool back=exit;
                    foreach(var waypoint in bay.approach.Reverse().Skip(1))
                    {
                        var p=bay.Local(waypoint.Pos);back&=To(p.x,p.z);
                    }
                    Check(back,bay.id+" back to road");
                    yield return null;
                }
                bay=sites[0];heading.rotation=bay.Rotation;stream.Travel(bay);
                walk.WalkCamera.inputBlocked=true;
                yield return Measure(id+"_entry",220,true);
                Check(stream.Current?.plan==bay && Mathf.Abs(local.z-2.32f)<.11f,id+" continuous entry "+local);
                walk.enabled=true;
                yield return Measure(id+"_indoor",quick?80:240);
                if(!quick || id=="ZhongkaiBaiyunCampus")
                {
                    var pt=walk.Exploration.NearbyPoint;
                    var saved=walk.WalkPlayer.transform.position;
                    walk.TriggerInteract();
                    Check(pt!=null && pt.Explored && walk.WalkUI.IsInfoModalOpen,id+" F check-in");
                    if(pt!=null)
                    {
                        yield return Shot(id+"_CheckIn");walk.EnterCheckpointBoss(pt.Checkpoint);
                        yield return null;yield return null;
                        var fight=FindFirstObjectByType<HongQuanSceneController>();
                        Check(fight,id+" fantasy arena");
                        yield return Shot(id+"_Arena");fight.ReturnToCampusWalk();
                        yield return null;yield return null;
                        walk=FindFirstObjectByType<CampusWalkSceneController>();
                        Check(stream.Current?.plan.id==bay.id && Vector3.Distance(saved,walk.WalkPlayer.transform.position)<.16f && walk.Exploration.Points.Any(p=>p.Id==pt.Id&&p.Explored),id+" arena return and saved stamp");
                    }
                    bay=stream.Entries.First(r=>r.plan.kind=="gym").plan;heading.rotation=bay.Rotation;
                    stream.Travel(bay);To(0,-1.68f);Door();To(0,bay.depth*.5f-2.45f);Ui();
                    saved=walk.WalkPlayer.transform.position;
                    walk.TriggerInteract();Check(walk.WalkUI.IsBadmintonModalOpen,id+" F sports modal");
                    walk.EnterBadmintonActivity(2);yield return null;yield return null;
                    var game=FindFirstObjectByType<BadmintonSceneController>();Check(game,id+" badminton");
                    yield return Shot(id+"_Match");game.ReturnToCampusWalk();yield return null;yield return null;
                    walk=FindFirstObjectByType<CampusWalkSceneController>();
                    Check(stream.Current?.plan.id==bay.id && Vector3.Distance(saved,walk.WalkPlayer.transform.position)<.16f,id+" match return");
                    yield return CheckCareer(id,true);
                    yield return CheckCareer(id,false);
                }
            }
            Note("DONE checks="+checks+" failures="+failures);
            Application.Quit(failures==0?0:3);
        }
    }
}
