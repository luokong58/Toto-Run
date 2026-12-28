using System;
using System.Collections.Generic;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public static class CampusArt
    {
        public static GameObject Spawn(string key,Transform parent)
        {
            var prefab=Resources.Load<GameObject>("Art/"+key);
            if(!prefab)throw new InvalidOperationException("Missing imported prefab "+key);
            var go=UnityEngine.Object.Instantiate(prefab,parent,false);
            go.name=key;return go;
        }
        public static Material Surface(string name)=>Resources.Load<Material>("Art/Materials/"+name);
        static Vector3 Pos(Vec2 p,float y=0)=>new Vector3((float)p.X,y,(float)p.Z);
        public static void Architecture(CampusMapData map,Transform parent)
        {
            foreach(var b in map.Buildings)
            {
                var t=Spawn(b.Id,parent).transform;
                t.SetPositionAndRotation(Pos(Geometry2D.Centroid(b.Footprint)),Quaternion.Euler(0,180,0));
                for(int j=0;j<b.Footprint.Count;j++)
                {
                    var a=Pos(b.Footprint[j]);var end=Pos(b.Footprint[(j+1)%b.Footprint.Count]);
                    var delta=end-a;
                    if(delta.magnitude<.15f)continue;
                    var edge=new GameObject("Facade"){layer=26};
                    edge.transform.SetParent(t);
                    edge.transform.SetPositionAndRotation((a+end)/2+Vector3.up*b.Height/2,Quaternion.LookRotation(delta));
                    edge.AddComponent<BoxCollider>().size=new Vector3(.36f,b.Height,delta.magnitude);
                }
            }
            foreach(var g in map.Gates)
            {
                var t=Spawn(g.Id,parent).transform;
                t.SetPositionAndRotation(Pos(g.Position),Quaternion.Euler(0,g.FacingDeg,0));
            }
        }
        public static void TrackLines(Transform layer,List<Vector2> pts)
        {
            Vector2 center=Vector2.zero;
            foreach(var pt in pts)center+=pt;
            center/=pts.Count;
            var vs=new List<Vector3>();var ix=new List<int>();
            for(int lane=0;lane<=7;lane++)
            {
                for(int i=0;i<pts.Count;i++)
                {
                    var p=pts[i];var q=pts[(i+1)%pts.Count];
                    var a=p+(center-p).normalized*(.7f+lane*1.12f);
                    var b=q+(center-q).normalized*(.7f+lane*1.12f);
                    var inward=(center-p).normalized*.116f;
                    int j=vs.Count;
                    foreach(var point in new[]{a,b,b+inward,a+inward})vs.Add(new Vector3(point.x,-.018f,point.y));
                    ix.AddRange(new[]{j,j+1,j+2,j,j+2,j+3,j,j+2,j+1,j,j+3,j+2});
                }
            }
            ProceduralMeshUtil.CreatePart(layer,"TrackLanes",ProceduralMeshUtil.BuildFlatShadedMesh("TrackLanes",vs,ix),Surface("Pearl"),Vector3.zero,Vector3.zero);
        }
        public static void CourtLines(Transform layer,List<Vector2> pts,bool isSoccer)
        {
            if(pts==null||pts.Count<4)return;
            Vector2 p0=pts[0],p1=pts[1],p2=pts[2],p3=pts[3];
            Vector2 e1=p1-p0,e2=p3-p0;
            float l1=e1.magnitude,l2=e2.magnitude;
            if(l1<4f||l2<4f)return;
            // Let u be short axis, v be long axis
            Vector2 center=(p0+p1+p2+p3)*.25f;
            Vector2 uDir=(l1<=l2?e1:e2).normalized;
            Vector2 vDir=(l1<=l2?e2:e1).normalized;
            float hu=Mathf.Min(l1,l2)*.5f;
            float hv=Mathf.Max(l1,l2)*.5f;
            float y=isSoccer?0.006f:0.002f;
            float lw=isSoccer?0.24f:0.14f;
            var vs=new List<Vector3>();var ix=new List<int>();
            void AddLine(Vector2 a,Vector2 b)
            {
                Vector2 d=b-a;float len=d.magnitude;if(len<.05f)return;
                Vector2 n=new Vector2(-d.y,d.x)/len*(lw*.5f);
                int j=vs.Count;
                vs.Add(new Vector3(a.x-n.x,y,a.y-n.y));
                vs.Add(new Vector3(a.x+n.x,y,a.y+n.y));
                vs.Add(new Vector3(b.x+n.x,y,b.y+n.y));
                vs.Add(new Vector3(b.x-n.x,y,b.y-n.y));
                ix.AddRange(new[]{j,j+1,j+2,j,j+2,j+3,j,j+2,j+1,j,j+3,j+2});
            }
            void AddRect(float u0,float u1,float v0,float v1)
            {
                Vector2 a=center+uDir*u0+vDir*v0,b=center+uDir*u1+vDir*v0,c=center+uDir*u1+vDir*v1,d=center+uDir*u0+vDir*v1;
                AddLine(a,b);AddLine(b,c);AddLine(c,d);AddLine(d,a);
            }
            void AddCircle(Vector2 c,float r,int seg=24)
            {
                for(int i=0;i<seg;i++)
                {
                    float a0=i*Mathf.PI*2f/seg,a1=(i+1)*Mathf.PI*2f/seg;
                    AddLine(c+uDir*(Mathf.Cos(a0)*r)+vDir*(Mathf.Sin(a0)*r),c+uDir*(Mathf.Cos(a1)*r)+vDir*(Mathf.Sin(a1)*r));
                }
            }
            float pad=isSoccer?2.0f:1.2f;
            float iu=Mathf.Max(2f,hu-pad),iv=Mathf.Max(3f,hv-pad);
            AddRect(-iu,iu,-iv,iv);
            AddLine(center-uDir*iu,center+uDir*iu);
            AddCircle(center,isSoccer?9.15f:1.8f,isSoccer?28:18);
            if(isSoccer)
            {
                float boxW=Mathf.Min(iu*.68f,18f),boxD=Mathf.Min(iv*.28f,15f);
                AddRect(-boxW,boxW,iv-boxD,iv);
                AddRect(-boxW,boxW,-iv,-iv+boxD);
            }
            else
            {
                float keyW=Mathf.Min(iu*.42f,2.45f),keyD=Mathf.Min(iv*.38f,5.4f);
                AddRect(-keyW,keyW,iv-keyD,iv);
                AddRect(-keyW,keyW,-iv,-iv+keyD);
            }
            ProceduralMeshUtil.CreatePart(layer,isSoccer?"SoccerLines":"CourtLines",ProceduralMeshUtil.BuildFlatShadedMesh("CourtLines",vs,ix),Surface("Pearl"),Vector3.zero,Vector3.zero);
        }
        public static void Plant(CampusMapData map,Transform garden,Transform props,Func<CampusMapData,Vec2,bool> safe)
        {
            var rng=new DeterministicRandom(213);
            var furniture=new[]{"Lamp","Bench","Lamp","Bin","Lamp","Board","Lamp","Rack","Sign","Lamp","Rail","Traffic","Pot"};
            var centers=new List<Vec2>();
            var bays=PublicBay.Load(map.CampusId);
            bool isHaizhu=map.CampusId=="ZHKU_HAIZHU";
            bool NearGateOrLandmark(Vec2 spot)
            {
                foreach(var s in bays)
                {
                    var q=s.Local(Pos(spot));
                    if(q.z>-6f&&q.z<s.depth+1.2f&&Mathf.Abs(q.x)<s.width*.5f+1.4f)return true;
                    if(s.approach!=null)for(int k=1;k<s.approach.Length;k++)
                    {
                        var a=s.approach[k-1];var b=s.approach[k];
                        if(Geometry2D.PointSegmentDistance(spot,new Vec2(a.x,a.z),new Vec2(b.x,b.z))<2.4f)return true;
                    }
                }
                if(isHaizhu&&(Vec2.Distance(spot,new Vec2(27.33,-144.81))<17||Vec2.Distance(spot,new Vec2(-125.64,318.79))<6))return true;
                for(int g=0;g<map.Gates.Count;g++)
                {
                    double gateClear = map.Gates[g].Id=="JD1_GATE_SOUTH" ? 21.0 : Math.Max(12.0, map.Gates[g].Width * 0.72);
                    if(Vec2.Distance(spot,map.Gates[g].Position)<gateClear)return true;
                }
                for(int l=0;l<map.Landmarks.Count;l++)if(Vec2.Distance(spot,map.Landmarks[l].Position)<6.2)return true;
                return false;
            }
            foreach(var patch in map.Areas)
            {
                if(patch.Type!="garden"||patch.Polygon.Count<3)continue;
                double left=double.MaxValue,right=double.MinValue,south=double.MaxValue,north=double.MinValue;
                foreach(var p in patch.Polygon)
                {
                    left=Math.Min(left,p.X);right=Math.Max(right,p.X);
                    south=Math.Min(south,p.Z);north=Math.Max(north,p.Z);
                }
                for(double x=left+3;x<right;x+=7.8)
                for(double z=south+2;z<north;z+=8.8)
                {
                    var p=new Vec2(x+rng.Range(-1.8f,1.8f),z+rng.Range(-2f,2f));
                    if(!Geometry2D.PointInPolygon(p,patch.Polygon)||!safe(map,p))continue;
                    if(NearGateOrLandmark(p)||(isHaizhu&&Math.Abs(p.X-12)<7&&p.Z<0))continue;
                    bool blocked=false;
                    foreach(var road in map.Roads)
                        for(int j=1;j<road.Points.Count;j++)
                            if(Geometry2D.PointSegmentDistance(p,road.Points[j-1],road.Points[j])<road.Width*.5+1.2)blocked=true;
                    foreach(var water in map.Areas)
                        if((water.Type=="water"||water.Type=="sportsfield")&&Geometry2D.SignedDistanceToPolygon(p,water.Polygon)<1.4)blocked=true;
                    if(blocked)continue;
                    var key=rng.Chance(.23)?"Campus_Bush":"Campus_Tree"+rng.Range(0,4);
                    var plant=Spawn(key,garden).transform;
                    plant.SetPositionAndRotation(Pos(p),Quaternion.Euler(0,rng.Range(0f,359f),0));
                    plant.localScale=Vector3.one*rng.Range(.93f,1.62f);
                }
            }
            for(int i=0; i*8<map.Path.Length;i++)
            {
                map.Path.Sample(i*8,out Vec2 p,out Vec2 tangent);
                for(int side=-1;side<=1;side+=2)
                {
                    var right=tangent.Right*side;
                    var spot=p+right*(map.TrackHalfWidth+3.5);
                    if(NearGateOrLandmark(spot))continue;
                    if(!safe(map,spot)||centers.Exists(c=>Vec2.Distance(c,spot)<4.8))continue;
                    centers.Add(spot);
                    var face=Quaternion.LookRotation(-Pos(right));
                    int index=i+(side==1?1:0);
                    if(index%2==0)
                    {
                        var tree=Spawn("Campus_Tree"+(index%12==0?3:index%8==0?2:(index/2)%2),garden).transform;
                        tree.SetPositionAndRotation(Pos(spot),Quaternion.Euler(0,rng.Range(0,359),0));
                        tree.localScale=Vector3.one*rng.Range(.81f,1.17f);
                        Spawn("Campus_Grass",garden).transform.SetPositionAndRotation(Pos(spot),face);
                    }
                    else Spawn("Campus_"+furniture[(i/2)%furniture.Length],props).transform.SetPositionAndRotation(Pos(spot-right*.81),face);
                    var bed=spot+tangent*3.51-right*.89;
                    if(safe(map,bed))Spawn(index%3==0?"Campus_Bed":"Campus_Bush",garden).transform.SetPositionAndRotation(Pos(bed),face);
                    if(i%3==0)
                        Spawn("Campus_Drain",props).transform.SetPositionAndRotation(Pos(p+right*(map.TrackHalfWidth-.264),.037f),Quaternion.LookRotation(Pos(tangent)));
                    else Spawn("Campus_Leaves",props).transform.SetPositionAndRotation(Pos(p+right*(map.TrackHalfWidth+.95),.067f),face);
                }
            }
        }
    }
}
