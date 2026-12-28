using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Toto.Sim;
using Object=UnityEngine.Object;

namespace Toto.Runtime
{
    [Serializable] public class PublicBayList { public PublicBay[] sites; }
    [Serializable] public class BayBox {public float x,y,z,w,h,d,pitch;}
    [Serializable] public class BayPoint {public float x,y,z;public Vector3 Pos=>new Vector3(x,y,z);}
    [Serializable] public class BayDoor:BayPoint {public float width;}
    [Serializable] public class BayRoom:BayPoint {public string label;public int floor;}
    [Serializable] public class BaySign:BayPoint {public string text;public float size,yaw;}
    [Serializable] public class PublicBay
    {
        public string id,title,kind,campus;
        public float x,z,width,depth,yaw,stair,divider,ascentStart,ascentEnd,corridor;
        public int edge,floors,school,variant;
        public bool fictional;
        public BayRoom[] rooms;
        public BayBox[] boxes;
        public BayDoor[] doors;
        public BayPoint[] lights,approach;
        public BaySign[] signs;
        public Quaternion Rotation=>Quaternion.Euler(0,yaw,0);
        public Vector3 Origin=>new Vector3(x,.122f,z);
        public Vector3 Local(Vector3 world)=>Quaternion.Inverse(Rotation)*(world-Origin);
        public Vector3 World(float u,float v,float y=0)=>Origin+Rotation*new Vector3(u,y,v);
        public bool Contains(Vector3 p)=>p.z>0 && p.z<depth && Mathf.Abs(p.x)<width*.5f && p.y>-.56f && p.y<8.25f;
        public bool LinearGallery=>kind=="promenade" || kind=="foodhall";
        public bool SharedHall=>kind=="gym" && doors.Length>1;
        public string Resource=>"Interiors/Bays/"+id;
        public static PublicBay[] Load(string campus)
        {
            var file=Resources.Load<TextAsset>("Interiors/"+campus);
            return file?JsonUtility.FromJson<PublicBayList>(file.text).sites:Array.Empty<PublicBay>();
        }
    }

    public sealed class CampusInteriorStreamingSystem : MonoBehaviour
    {
        public sealed class Sliding
        {
            public BayDoor data;
            public Transform left,right;
            public bool Open;
            public float fraction;
            public bool Clear(Vector3 local)
            {
                var delta=local-data.Pos;
                return Mathf.Abs(delta.z)>.76f || Mathf.Abs(delta.x)>data.width+.61f || Mathf.Abs(delta.y)>2.84f;
            }
            public void Step(float dt,Vector3 local)
            {
                if(!Open && fraction>.34f && !Clear(local))Open=true;
                float next=Mathf.MoveTowards(fraction,Open?1:0,dt*2.38f);
                if(fraction==next)return;
                fraction=next;
                float gap=data.width*(.25f+.515f*Mathf.SmoothStep(0,1,next));
                left.localPosition=data.Pos-Vector3.right*gap;
                right.localPosition=data.Pos+Vector3.right*gap;
            }
        }
        public sealed class RoomInstance
        {
            public PublicBay plan;
            public GameObject root;
            public ResourceRequest request;
            public List<Sliding> sliding=new List<Sliding>();
            public Transform lower,upper;
            public Transform building;
            public BoxCollider closedFacade;
            public Material cut;
            public GameObject split;
            public Light fill;
            public bool Ready=>root;
        }
        public RoomInstance[] Entries{get;private set;}
        public RoomInstance Current{get;private set;}
        public Sliding Closest{get;private set;}
        public int Floor{get;private set;}
        public Vector3 Here{get;private set;}
        public int Loaded{get;private set;}
        public bool DirectoryOpen=>ui!=null && ui.Open;
        public const float Rise=4.05f;
        CampusWalkSceneController walk;
        InteriorAtlas ui;
        Material template;
        ColorAdjustments exposure;
        float baseEv,blend;
        float nextStream;
        int pending;
        float cleanupAfter;
        public static bool Review=>Array.IndexOf(Environment.GetCommandLineArgs(),"-insideReview")>=0;

        public void Bind(CampusWalkSceneController ctrl,Transform world,Vector3 initial)
        {
            walk=ctrl;
            var list=PublicBay.Load(ctrl.ActiveMap.CampusId);
            Entries=new RoomInstance[list.Length];
            template=Resources.Load<Material>("Interiors/Portal");
            for(int i=0;i<list.Length;i++)
            {
                var s=list[i];
                var room=Entries[i]=new RoomInstance{plan=s};
                if(s.approach!=null)
                {
                    var lane=Array.ConvertAll(s.approach,p=>new Vec2(p.x,p.z));
                    var pts=new List<Vec2>(lane);
                    CampusBlockoutBuilder.BuildPolylineStrip(world,s.id+"_approach",pts,2.38f,.008f+i*.0003f,CampusArt.Surface("Slate"));
                    CampusBlockoutBuilder.BuildPolylineStrip(world,s.id+"_paving",pts,2.12f,.012f+i*.0003f,CampusArt.Surface("Pavers"));
                }
                if(s.edge>=0)
                {
                    var b=GameObject.Find(s.id);
                    if(!b)throw new InvalidOperationException("Missing building "+s.id);
                    room.building=b.transform;
                }
                // Loading on an activity return must occur before the first physics tick.
                if(s.Contains(s.Local(initial)))Mount(room,Resources.Load<GameObject>(s.Resource));
            }
            var volume=ctrl.WalkCamera.GetComponent<Volume>();
            if(volume && volume.profile.TryGet(out exposure))baseEv=exposure.postExposure.value;
            ctrl.WalkPlayer.Interiors=this;
            ctrl.Exploration.ConnectPublicBays(list,this);
            ui=new InteriorAtlas(this,ctrl);
            Stream(initial,0);
        }
        public bool Admits(string id,Vector3 p)
        {
            foreach(var r in Entries)
            {
                if(!r.Ready||r.plan.id!=id)continue;
                Vector3 local=r.plan.Local(p);
                return r.plan.Contains(local)||(Mathf.Abs(local.x)<1.12f && local.z>=-.72f && local.z<=.2f && local.y<2.6f);
            }
            return false;
        }
        public void Stream(Vector3 player,float dt)
        {
            Closest=null;Current=null;Loaded=0;float best=2.52f;
            bool scan=Time.unscaledTime>=nextStream;
            bool mounted=false;
            if(scan)nextStream=Time.unscaledTime+.22f;
            foreach(var r in Entries)
            {
                var s=r.plan;
                var p=s.Local(player);
                float dist=p.magnitude;
                if(r.request!=null && r.request.isDone && (!mounted || dist<12))
                {
                    var prefab=r.request.asset as GameObject;r.request=null;pending--;
                    if(dist<116){Mount(r,prefab);mounted=true;}
                }
                if(!r.Ready)
                {
                    if(r.request==null && (scan||dist<14) && dist<(s.edge<0?96f:58f) && (pending<2||dist<14))
                    {
                        r.request=Resources.LoadAsync<GameObject>(s.Resource);pending++;
                    }
                    continue;
                }
                if(dist>(s.edge<0?116f:78f)){Dormant(r);continue;}
                Loaded++;
                var inside=s.Contains(p);
                if(inside){Current=r;Here=p;Floor=1+(s.floors>1&&p.y>Rise*.58f?1:0);}
                if(r.fill)
                {
                    r.fill.enabled=inside;
                    if(inside)r.fill.transform.localPosition=new Vector3(p.x,Mathf.Min(p.y+2.85f,s.floors*Rise-.45f),p.z);
                }
                // Cull decor behind solid slabs. Keep the stairwell and atrium visible from either landing.
                bool link=s.id=="BY_BLDG_LIBRARY" || p.x<s.stair+3.55f || s.floors==1;
                Visible(r.lower,dist<52f && (link||p.y<3.55f));
                Visible(r.upper,dist<52f && (link||p.y>1.1f));
                foreach(var door in r.sliding)
                {
                    float distTo=Vector3.Distance(door.data.Pos,p);
                    if(distTo<best){best=distTo;Closest=door;}
                    if(distTo>5.5f)door.Open=false;
                    door.Step(dt,p);
                }
            }
            walk.WalkCamera.DoorInReach=Closest!=null;
            blend=Mathf.MoveTowards(blend,Current!=null?1:0,dt*1.53f);
            if(exposure!=null)exposure.postExposure.Override(baseEv+blend*.31f);
            if(cleanupAfter>0 && Time.unscaledTime>=cleanupAfter && pending==0 && Current==null)
            {
                cleanupAfter=0;Resources.UnloadUnusedAssets();
            }
        }
        static void Visible(Transform t,bool on){if(t && t.gameObject.activeSelf!=on)t.gameObject.SetActive(on);}
        public void ShowHud(){ui?.Refresh();}
        public bool HandleKey(KeyCode key)
        {
            if(key==KeyCode.I || (DirectoryOpen && key==KeyCode.Escape)){ui.Toggle();return true;}
            if(DirectoryOpen)return true;
            if(key==KeyCode.E && Closest!=null)
            {
                var p=Closest.left.parent.InverseTransformPoint(walk.WalkPlayer.transform.position);
                if(Closest.Open && !Closest.Clear(p)){walk.WalkUI.ShowToast("请先离开门扇范围");return true;}
                Closest.Open=!Closest.Open;
                return true;
            }
            return false;
        }
        public void Guide(PublicBay s)
        {
            walk.Exploration.ClearNavigation();ui.Target=s;
            walk.WalkUI.ShowToast("入口导航  ·  "+s.title);
        }
        internal PublicBay GuidedSite=>ui?.Target;
        internal void ClearGuide()=>ui?.CancelGuide();
        internal void GuidePoint(string id,int floor,Vector3 world,string label)
        {
            var entry=Array.Find(Entries,r=>r.plan.id==id);
            if(entry==null || floor<1 || floor>entry.plan.floors)return;
            var p=entry.plan.Local(world);
            ui.Target=entry.plan;
            ui.Destination=new BayRoom{floor=floor,x=p.x,z=p.z,label=label};
            ui.IsMarker=true;
        }
        int trip;
        public void BeginTravel(PublicBay site)=>StartCoroutine(Prepare(site,++trip));
        System.Collections.IEnumerator Prepare(PublicBay site,int ticket)
        {
            var room=Array.Find(Entries,r=>r.plan==site);
            if(!room.Ready)
            {
                walk.WalkUI.ShowToast("准备入口   ·   "+site.title);
                var req=room.request??Resources.LoadAsync<GameObject>(site.Resource);
                yield return req;
                if(ticket!=trip || walk.IsPaused || DirectoryOpen || walk.PhotoMode.IsActive || walk.WalkUI.IsAnyOverlayOpen)yield break;
                Mount(room,(GameObject)req.asset);
            }
            Travel(site);
        }
        public void Travel(PublicBay s)
        {
            var r=Array.Find(Entries,x=>x.plan==s);
            if(!r.Ready)Mount(r,Resources.Load<GameObject>(s.Resource));
            var p=s.World(0,-4.94f,.08f);
            walk.WalkPlayer.Teleport(p,s.yaw);
            walk.WalkCamera.Initialize(walk.WalkPlayer.transform,s.yaw,GameSession.Instance.Save.Data.Settings);
            Stream(p,0);Physics.SyncTransforms();Guide(s);
        }
        void Mount(RoomInstance r,GameObject prefab)
        {
            if(r.Ready)return;
            var s=r.plan;
            if(!prefab)throw new InvalidOperationException("Missing bay "+s.id);
            r.root=Instantiate(prefab,s.Origin,s.Rotation,transform);
            var t=r.root.transform;
            r.lower=t.Find("Detail0");r.upper=t.Find("Detail1");
            if(r.building)OpenFacade(r);
            foreach(var door in s.doors)
            {
                var slide=new Sliding{data=door};
                slide.left=t.Find("Left"+r.sliding.Count);
                slide.right=t.Find("Right"+r.sliding.Count);
                r.sliding.Add(slide);
            }
            foreach(var sign in s.signs)Sign(t,sign);
            var holder=new GameObject("Reading light");holder.transform.SetParent(t,false);
            r.fill=holder.AddComponent<Light>();r.fill.type=LightType.Point;r.fill.color=new Color(1,.849f,.66f);
            r.fill.range=6.7f;r.fill.intensity=2.8f;r.fill.shadows=LightShadows.None;
            r.fill.enabled=false;
            Physics.SyncTransforms();
        }
        static void Sign(Transform t,BaySign sign)
        {
            var go=new GameObject("Wayfinding",typeof(RectTransform),typeof(Canvas));
            var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
            var rt=(RectTransform)go.transform;rt.SetParent(t,false);
            rt.localPosition=sign.Pos;rt.localRotation=Quaternion.Euler(0,sign.yaw,0);
            rt.sizeDelta=new Vector2(1130,98);rt.localScale=Vector3.one*sign.size/56;
            var label=UiBuilderUtil.CreateText(rt,"Label",sign.text,56,new Color(1,.966f,.791f),TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,FontStyle.Bold);
            label.horizontalOverflow=HorizontalWrapMode.Overflow;
        }
        void OpenFacade(RoomInstance r)
        {
            var s=r.plan;
            var b=walk.ActiveMap.Buildings.Find(a=>a.Id==s.id);
            var va=b.Footprint[s.edge];var vb=b.Footprint[(s.edge+1)%b.Footprint.Count];
            var a=new Vector3((float)va.X,0,(float)va.Z);var end=new Vector3((float)vb.X,0,(float)vb.Z);
            var axis=(end-a).normalized;
            var mid=(a+end)/2;
            foreach(var wall in r.building.GetComponentsInChildren<BoxCollider>())
            {
                var off=wall.transform.position-mid;off.y=0;
                if(wall.name=="Facade" && off.sqrMagnitude<.08f){r.closedFacade=wall;break;}
            }
            if(!r.closedFacade)throw new InvalidOperationException("Entry edge not matched "+s.id);
            r.closedFacade.enabled=false;
            r.split=new GameObject("Open frontage");r.split.transform.SetParent(r.root.transform);
            var centre=s.Origin;centre.y=0;
            foreach(var corner in new[]{a,end})
            {
                var delta=corner-centre;
                var go=new GameObject("Door jamb wall"){layer=26};go.transform.SetParent(r.split.transform);
                var lip=centre+delta.normalized*1.12f;
                go.transform.SetPositionAndRotation((lip+corner)*.5f+Vector3.up*(b.Height/2),Quaternion.LookRotation(axis));
                go.AddComponent<BoxCollider>().size=new Vector3(.36f,b.Height,Vector3.Distance(lip,corner));
            }
            r.cut=new Material(template);
            Vector3 side=s.Rotation*Vector3.right,inward=s.Rotation*Vector3.forward;
            r.cut.SetFloat("_Vestibule",s.kind=="theatre"?4.33f:0);
            r.cut.SetVector("_PortalOrigin",new Vector4(s.x,s.z,s.width/2+.025f,s.depth+.02f));
            r.cut.SetVector("_PortalAxis",new Vector4(side.x,side.z,inward.x,inward.z));
            foreach(var m in r.building.GetComponentsInChildren<MeshRenderer>(true))m.sharedMaterial=r.cut;
        }
        void Dormant(RoomInstance r)
        {
            if(r.closedFacade)r.closedFacade.enabled=true;
            if(r.building)foreach(var m in r.building.GetComponentsInChildren<MeshRenderer>(true))m.sharedMaterial=CampusArt.Surface("Campus");
            if(r.cut)Destroy(r.cut);
            r.root.SetActive(false);Destroy(r.root);r.root=null;r.sliding.Clear();
            cleanupAfter=Time.unscaledTime+2;
        }
        void OnDestroy()
        {
            ui?.Dispose();
            if(Entries!=null)foreach(var r in Entries)if(r?.cut)Destroy(r.cut);
        }
    }
}
