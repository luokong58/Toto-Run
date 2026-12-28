using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using static Toto.Runtime.UiBuilderUtil;
namespace Toto.Runtime
{
    // Floor plans are drawn from the same metre coordinates as collision and door leaves.
    internal sealed class InteriorAtlas
    {
        readonly CampusInteriorStreamingSystem stream;
        readonly CampusWalkSceneController walk;
        readonly RectTransform hud,mini,sheet,board,index;
        readonly Text pageNumber;
        readonly GameObject secondFloor;
        const int PageSize=8;
        int page;
        int Pages=>Mathf.Max(1,(stream.Entries.Length+PageSize-1)/PageSize);
        readonly Canvas atlas;
        public void Dispose(){if(atlas)UnityEngine.Object.Destroy(atlas.gameObject);}
        readonly Text hint,title,position;
        readonly Color ink=new Color(.047f,.132f,.197f,.97f),teal=new Color(.052f,.377f,.425f),
            mint=new Color(.47f,.972f,.803f),peach=new Color(1,.75f,.387f),paper=Color.white;
        static Vector2 TL=>new Vector2(0,1);
        static Vector2 A(float x,float y,float h)=>new Vector2(x,-y-h);
        static Vector2 B(float x,float y,float w)=>new Vector2(x+w,-y);
        static RectTransform Panel(Transform t,float x,float y,float w,float h,Color c)
            =>CreatePanel(t,"Area",c,TL,TL,A(x,y,h),B(x,y,w));
        static Text Label(Transform t,float x,float y,float w,float h,string msg,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft)
            =>CreateText(t,"Caption",msg,size,c,align,TL,TL,A(x,y,h),B(x,y,w),FontStyle.Bold);
        void Button(Transform t,float x,float y,float w,float h,string msg,Action click,Color c,int size=22)
            =>CreateButton(t,"Action",msg,c,c==mint||c==peach?ink:paper,TL,TL,A(x,y,h),B(x,y,w),click,size);
        public bool Open=>sheet.gameObject.activeSelf;
        public PublicBay Target;
        public BayRoom Destination;
        public bool IsMarker;
        InteriorRoute route;
        readonly List<Vector2> trail=new List<Vector2>();
        readonly RectTransform[] crumbs=new RectTransform[24];
        void HideRoute()
        {
            foreach(var t in crumbs)if(t)t.gameObject.SetActive(false);
        }
        public void CancelGuide(){Target=null;Destination=null;IsMarker=false;route=null;HideRoute();}
        string Bearing(Vector3 target)
        {
            var delta=Vector3.ProjectOnPlane(target-walk.WalkPlayer.transform.position,Vector3.up);
            float angle=Vector3.SignedAngle(Vector3.ProjectOnPlane(walk.WalkCamera.transform.forward,Vector3.up),delta,Vector3.up);
            return Mathf.Abs(angle)<26?"前方":Mathf.Abs(angle)>148?"后方":angle>0?"向右":"向左";
        }
        string Directions(PublicBay site)
        {
            var here=stream.Here;
            var pos=new Vector2(here.x,here.z);
            bool stair=site.floors>1 && Mathf.Abs(here.x-site.stair)<1.28f && here.z>=site.ascentStart-.35f && here.z<site.ascentEnd+.35f;
            int goal=Destination.floor;
            string label=goal+"F  "+Destination.label;
            if(stair)
            {
                HideRoute();
                return label+"   /   "+(goal==1?"下楼至一层走廊":"上楼至二层平台");
            }
            if(route==null || route.Site!=site || route.Floor!=level || route.Room!=Destination)
                route=new InteriorRoute(site,level,Destination);
            bool sameRoom=site.SharedHall?here.z>site.corridor+.42f && Mathf.Abs(here.x-Destination.x)<6:
                site.LinearGallery?Mathf.Abs(here.z-Destination.z)<1.6f:
                here.x>-site.width*.5f+4.59f && here.z>site.corridor+.42f && (here.x<site.divider)==(Destination.x<site.divider);
            if(!IsMarker && goal==level && sameRoom){CancelGuide();return "已到达   /   "+label;}
            if(!route.Trace(pos,trail))
            {
                HideRoute();return label+"   /   请靠近过道";
            }
            int end=trail.Count-1;
            var waypoint=trail[Mathf.Min(6,end)];
            bool onLanding=goal!=level && Vector2.Distance(pos,route.Goal)<.85f;
            if(onLanding)waypoint=new Vector2(site.stair,goal==2?site.ascentEnd:site.ascentStart);
            int count=Mathf.Min(crumbs.Length,(end+2)/3);
            for(int j=0;j<crumbs.Length;j++)
            {
                var mark=crumbs[j];
                if(j>=count){if(mark)mark.gameObject.SetActive(false);continue;}
                if(!mark)
                {
                    mark=crumbs[j]=Panel(mini,0,0,6,6,new Color(1,.899f,.46f));
                    mark.GetComponent<Image>().raycastTarget=false;
                }
                var p=trail[Mathf.RoundToInt(end*(j+1)/(float)count)];
                mark.anchoredPosition=new Vector2(18+276*(.5f+p.x/site.width),-54-166*(1-p.y/site.depth));
                mark.gameObject.SetActive(true);
            }
            dot.SetAsLastSibling();
            string via=goal==level?"":onLanding?(goal==2?"上楼":"下楼"):"到楼梯";
            return label+"  /  "+Bearing(site.World(waypoint.x,waypoint.y))+via;
        }
        PublicBay chosen,last;
        RectTransform dot;
        int level;
        float next;
        public InteriorAtlas(CampusInteriorStreamingSystem s,CampusWalkSceneController w)
        {
            stream=s;walk=w;
            atlas=CreateCanvas("Public atlas",41);
            var canvas=atlas.transform;
            hud=Panel(canvas,28,201,312,55,ink);
            Button(hud,0,0,312,55,"I    室内导览     /     开放建筑",Toggle,teal,21);
            mini=Panel(hud,0,65,312,259,ink);
            var tip=CreatePanel(hud,"Guidance",ink,TL,TL,new Vector2(0,-393),new Vector2(460,-331));
            hint=Label(tip,14,0,432,62,"",21,peach);
            sheet=CreatePanel(canvas,"Directory",new Color(.017f,.054f,.096f,.79f),Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            var card=CreatePanel(sheet,"Guide",ink,Vector2.one*.5f,Vector2.one*.5f,new Vector2(-655,-409),new Vector2(655,409));
            Label(card,41,28,540,59,"开放建筑   /   楼层导览",35,paper);
            Label(card,42,83,1000,40,"公共区域为游戏化创作。导览图仅用于游戏内探索。",21,mint);
            Button(card,1132,41,135,54,"关闭   I",Toggle,teal);
            index=Panel(card,40,138,477,555,ink);
            Button(card,40,721,135,56,"上一页",()=>ShowPage(page-1),teal);
            Button(card,380,721,135,56,"下一页",()=>ShowPage(page+1),teal);
            pageNumber=Label(card,175,721,205,56,"",22,paper,TextAnchor.MiddleCenter);
            title=Label(card,578,133,520,54,"",29,paper);
            Button(card,1105,137,72,47,"1F",()=>Select(chosen,1),teal);
            Button(card,1186,137,72,47,"2F",()=>Select(chosen,2),teal);
            secondFloor=card.GetChild(card.childCount-1).gameObject;
            board=Panel(card,575,207,684,417,new Color(.11f,.235f,.298f));
            position=Label(card,577,633,687,70,"",20,mint);
            Button(card,575,721,321,56,"指引至入口",()=>{Toggle();s.Guide(chosen);},peach);
            Button(card,906,721,353,56,"取消指引",()=>{walk.Exploration.ClearNavigation();Toggle();},teal);
            sheet.gameObject.SetActive(false);
        }
        void ShowPage(int requested)
        {
            page=(requested+Pages)%Pages;
            foreach(Transform child in index){child.gameObject.SetActive(false);UnityEngine.Object.Destroy(child.gameObject);}
            pageNumber.text=(page+1)+"    /    "+Pages;
            for(int j=0;j<PageSize && page*PageSize+j<stream.Entries.Length;j++)
            {
                var site=stream.Entries[page*PageSize+j].plan;
                Button(index,0,j*69,344,56,site.title,()=>Select(site,1),teal,21);
                Button(index,352,j*69,123,56,"到门外",()=>{Toggle();stream.BeginTravel(site);},mint,20);
            }
        }
        public void Toggle()
        {
            sheet.gameObject.SetActive(!Open);
            if(Open && stream.Entries.Length>0)
            {
                var site=stream.Current?.plan??Target??stream.Entries[0].plan;
                ShowPage(Array.FindIndex(stream.Entries,e=>e.plan==site)/PageSize);
                Select(site,stream.Current==null?1:stream.Floor);
            }
            Refresh();
        }
        void Select(PublicBay site,int f)
        {
            if(site==null)return;
            chosen=site;f=Math.Min(site.floors,f);
            secondFloor.SetActive(site.floors>1);
            title.text=site.title+"    /    "+f+"F";
            var point=walk.Exploration.Points.Find(p=>p.Checkpoint.BuildingId==site.id && p.Checkpoint.Floor==f);
            position.text=(site.SharedHall?"点选餐厅或礼堂开始指引   ·   中央球场按 F 参加羽球":site.LinearGallery?"点选分区开始指引   ·   金色点线为路线":site.kind=="theatre"?"单层礼堂   ·   沿中央过道参观舞台":site.floors==1?"单层场馆   ·   场地内按 F 开始羽球":"点选房间   ·   绿线为门   ·   橙点为自己   ·   金色点线为路线")+"\n"+
                (point?.Explored==true?"本层已打卡":"本层待打卡")+"     /     "+(point?.BossDefeated==true?"擂台已通关":"擂台待挑战");
            Plan(board,site,f,684,417,true);
        }
        void Plan(RectTransform panel,PublicBay site,int f,float w,float h,bool large)
        {
            foreach(Transform child in panel){child.gameObject.SetActive(false);UnityEngine.Object.Destroy(child.gameObject);}
            float pw=w-36,ph=h-(large?57:93),left=18,top=large?17:54;
            float X(float x)=>left+pw*(.5f+x/site.width);
            float Z(float z)=>top+ph*(1-z/site.depth);
            Panel(panel,left,top,pw,ph,new Color(.18f,.35f,.41f));
            if(!large)Label(panel,15,6,w-26,40,site.title+"   "+f+"F",18,paper);
            if(site.floors>1)
            {
                float stairs=X(-site.width/2+4.59f);
                var st=Panel(panel,left,Z(site.ascentEnd),stairs-left-4,Z(site.ascentStart)-Z(site.ascentEnd),teal);
                Label(st,0,0,stairs-left-4,Z(site.ascentStart)-Z(site.ascentEnd),f==1?"↑":"↓",large?27:17,paper,TextAnchor.MiddleCenter);
            }
            foreach(var room in site.rooms)
            {
                if(room.floor!=f)continue;
                bool sport=site.floors==1;
                float a=sport?(room.x==0?left:left+.70f*pw):X(room.x<site.divider?-site.width/2+4.59f:site.divider);
                float b=sport?(room.x==0?left+.70f*pw:left+pw):X(room.x<site.divider?site.divider:site.width*.5f);
                bool wing=site.SharedHall && Mathf.Abs(room.x)>site.width*.25f;
                if(site.SharedHall)
                {
                    if(wing) { a=room.x<0?left:X(10.8f);b=room.x<0?X(-10.8f):left+pw; }
                    else { a=room.x==0?X(-10.8f):X(4.1f);b=room.x==0?X(4.1f):X(10.8f); }
                }
                float rh=Z(sport&&!site.SharedHall?4:site.corridor)-top;
                var rect=Panel(panel,a+2,top+2,b-a-4,rh-4,teal);
                bool linear=site.kind=="theatre"||site.LinearGallery;
                float r=site.LinearGallery?.5f:room.label=="舞台"?.25f:.75f;
                if(linear)
                {
                    rect.offsetMin=A(left+2,top+(room.z>site.depth*.55f?0:rh*(1-r))+2,rh*r-4);
                    rect.offsetMax=B(left+2,top+(room.z>site.depth*.55f?0:rh*(1-r))+2,pw-4);
                }
                if(large && (!sport||site.LinearGallery||wing))
                {
                    var btn=rect.gameObject.AddComponent<Button>();btn.targetGraphic=rect.GetComponent<Image>();
                    btn.onClick.AddListener(()=>{Toggle();stream.Guide(site);Destination=room;walk.WalkUI.ShowToast("前往   "+room.floor+"F  "+room.label);});
                }
                var t=Label(rect,0,0,linear?pw-4:b-a-4,linear?rh*r-4:rh-4,room.label,large?23:15,paper,TextAnchor.MiddleCenter);
                t.resizeTextForBestFit=true;t.resizeTextMinSize=10;t.resizeTextMaxSize=large?23:15;
            }
            foreach(var d in site.doors)if(1+Mathf.RoundToInt(d.y/4.05f)==f)
                Panel(panel,X(d.x)-10,Z(d.z)-3,20,6,mint);
            if(site.id=="BY_BLDG_LIBRARY" && f==2)Panel(panel,X(-2.55f),Z(5.28f),X(2.55f)-X(-2.55f),Z(2.16f)-Z(5.28f),ink);
            Label(panel,left,h-35,pw,31,f==1?"正门":"公共回廊",large?21:15,mint,TextAnchor.MiddleCenter);
            if(!large || stream.Current?.plan==site && stream.Floor==f)
            {
                var mark=Panel(panel,X(stream.Here.x)-6,Z(stream.Here.z)-6,12,12,peach);
                if(!large)dot=mark;
            }
        }
        public void Refresh()
        {
            bool show=!Open && !walk.IsPaused && !walk.PhotoMode.IsActive && !walk.WalkUI.IsAnyOverlayOpen && stream.Entries.Length>0;
            hud.gameObject.SetActive(show);
            if(!show)return;
            var site=stream.Current?.plan;
            mini.gameObject.SetActive(site!=null);
            if(site!=null)
            {
                if(last!=site || stream.Floor!=level)
                {
                    HideRoute();Array.Clear(crumbs,0,crumbs.Length);
                    level=stream.Floor;Plan(mini,site,level,312,259,false);
                    if(last==site)walk.WalkUI.ShowToast("已到达 "+level+"F   ·   "+site.title);
                }
                dot.anchoredPosition=new Vector2(18+276*(.5f+stream.Here.x/site.width),-54-166*(1-stream.Here.z/site.depth));
                if(Target==site && Destination==null)Target=null;
            }
            last=site;
            if(Time.unscaledTime<next)return;
            next=Time.unscaledTime+.09f;
            string msg="";
            if(site!=null && Target==site && Destination!=null)
            {
                msg=Directions(site);
                if(stream.Closest!=null && !stream.Closest.Open && (stream.Closest.data.z>0||site.LinearGallery && stream.Here.z<.5f))
                    msg+="   ·   E 开门";
            }
            else if(stream.Closest!=null)msg=stream.Closest.Open?"E    关门    /    离开后自动关闭":"E    开门    /    通过后可再次关闭";
            else if(site!=null && (Target!=null || walk.Exploration.IsNavigatingToPilot || walk.Exploration.IsNavigatingToPolice || walk.Exploration.ActiveNavTarget!=null))
                msg=level==2?"沿楼梯下到一层，再从正门离开":"从正门离开，继续校园导航";
            else if(site!=null)msg=site.SharedHall?(Mathf.Abs(stream.Here.x)>10.8f?"沿中央过道原路返回   /   E 开门":"左侧餐厅    /    中央球场    /    右侧礼堂"):site.kind=="foodhall"?"就餐区   /   沿主过道前往取餐区":site.LinearGallery?"沿中央走廊参观   /   I 选择分区":site.kind=="theatre"?"中央过道    /    前往舞台":site.kind=="gym"?"球网前方    /    F   羽球活动":(stream.Here.z>site.corridor?"沿原门返回走廊":"左侧楼梯    /    靠近房门按 E");
            else if(Target!=null)
            {
                var player=walk.WalkPlayer.transform.position;
                var nextTurn=InteriorRoute.Approach(Target,player);
                msg=Bearing(nextTurn)+"  "+Mathf.RoundToInt(Vector3.Distance(Target.Origin,player))+" m    "+Target.title;
            }
            hint.transform.parent.gameObject.SetActive(msg!="");
            hint.text=msg;
        }
    }
}
