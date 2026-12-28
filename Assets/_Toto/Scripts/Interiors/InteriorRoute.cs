using System;
using System.Collections.Generic;
using UnityEngine;

namespace Toto.Runtime
{
    // Plan on the actual collision proxies, with doorways left passable for the E prompt.
    // Flood once from the goal. Each player movement then only reads the next-cell field.
    internal sealed class InteriorRoute
    {
        const float Cell=.2f, Padding=.46f;
        const int Wall=-2, Unknown=-1;
        readonly int columns, rows;
        readonly float half;
        readonly int[] next;
        readonly int[] dx={0,1,0,-1,1,1,-1,-1};
        readonly int[] dz={1,0,-1,0,1,-1,1,-1};
        public readonly PublicBay Site;
        public readonly int Floor;
        public readonly BayRoom Room;
        public readonly Vector2 Goal;
        public int Reachable{get;private set;}
        public InteriorRoute(PublicBay site,int floor,BayRoom room)
        {
            Site=site;Floor=floor;Room=room;
            half=site.width*.5f;
            columns=Mathf.CeilToInt(site.width/Cell)+1;rows=Mathf.CeilToInt(site.depth/Cell)+1;
            next=new int[columns*rows];
            for(int i=0;i<next.Length;i++)next[i]=Unknown;
            float baseY=(floor-1)*CampusInteriorStreamingSystem.Rise;
            Block(-half,0,-half,site.depth);
            Block(half,0,half,site.depth);
            Block(-half,0,half,0);
            Block(-half,site.depth,half,site.depth);
            foreach(var b in site.boxes)
            {
                // Thin raised finishes (e.g. the 96 mm timber deck) are walkable.
                if(b.pitch!=0 || b.y+b.h*.5f<=baseY+.12f || b.y-b.h*.5f>=baseY+1.78f)continue;
                Block(b.x-b.w*.5f,b.z-b.d*.5f,b.x+b.w*.5f,b.z+b.d*.5f);
            }
            if(site.floors>1)
                Block(-half,site.ascentStart,site.stair+1.22f,site.ascentEnd);
            if(floor==2 && site.id=="BY_BLDG_LIBRARY")Block(-2.55f,2.16f,2.55f,5.28f);
            Goal=room.floor==floor?new Vector2(room.x,room.z):
                 new Vector2(site.stair,floor==1?site.ascentStart-.75f:site.ascentEnd+.8f);
            int end=Snap(Goal);
            if(end<0)return;
            int[] queue=new int[next.Length];next[end]=end;queue[0]=end;
            int write=1;
            for(int read=0;read<write;read++)
            {
                int here=queue[read],x=here%columns,z=here/columns;
                for(int k=0;k<8;k++)
                {
                    int u=x+dx[k],v=z+dz[k];
                    if(u<0 || v<0 || u>=columns || v>=rows)continue;
                    int j=u+v*columns;
                    if(next[j]!=Unknown)continue;
                    if(k>3 && (next[u+z*columns]==Wall||next[x+v*columns]==Wall))continue;
                    next[j]=here;queue[write++]=j;
                }
            }
            Reachable=write;
        }
        void Block(float x0,float z0,float x1,float z1)
        {
            int a=Mathf.Max(0,Mathf.CeilToInt((x0+half-Padding)/Cell));
            int b=Mathf.Min(columns-1,Mathf.FloorToInt((x1+half+Padding)/Cell));
            int c=Mathf.Max(0,Mathf.CeilToInt((z0-Padding)/Cell));
            int d=Mathf.Min(rows-1,Mathf.FloorToInt((z1+Padding)/Cell));
            for(int v=c;v<=d;v++)for(int u=a;u<=b;u++)next[u+v*columns]=Wall;
        }
        Vector2 Coord(int i)=>new Vector2(i%columns*Cell-half,i/columns*Cell);
        int Snap(Vector2 p)
        {
            int x=Mathf.RoundToInt((p.x+half)/Cell),z=Mathf.RoundToInt(p.y/Cell);
            float best=1.01f;
            int result=-1;
            for(int v=Math.Max(0,z-5);v<=Math.Min(z+5,rows-1);v++)
                for(int u=Math.Max(0,x-5);u<=Math.Min(x+5,columns-1);u++)
                {
                    int j=u+v*columns;
                    if(next[j]==Wall)continue;
                    float dd=(Coord(j)-p).sqrMagnitude;
                    if(dd>=best)continue;
                    result=j;best=dd;
                }
            return result;
        }
        public bool Trace(Vector2 p,List<Vector2> result)
        {
            result.Clear();
            int j=Snap(p);
            if(j<0||next[j]<0)return false;
            result.Add(p);
            for(;j!=next[j];j=next[j])result.Add(Coord(j));
            result.Add(Coord(j));
            return true;
        }
        // Approach paths begin at the nearest connected road. Follow their geometry, including bends.
        public static Vector3 Approach(PublicBay site,Vector3 player)
        {
            float best=float.PositiveInfinity;
            int nearest=0;float at=0;
            var path=site.approach;
            player.y=0;
            for(int j=0;j<path.Length-1;j++)
            {
                var ab=path[j+1].Pos-path[j].Pos;
                float t=Mathf.Clamp01(Vector3.Dot(player-path[j].Pos,ab)/Mathf.Max(ab.sqrMagnitude,.0001f));
                float sq=(path[j].Pos+ab*t-player).sqrMagnitude;
                if(sq<best){nearest=j;best=sq;at=t;}
            }
            if(best>16 && site.Local(player).z< -5)return path[0].Pos;
            if(best>16 && Vector3.Distance(site.Origin,player)>7)return path[0].Pos;
            float ahead=3.15f;
            Vector3 from=Vector3.Lerp(path[nearest].Pos,path[nearest+1].Pos,at);
            for(int i=nearest+1;i<path.Length;i++)
            {
                float distance=Vector3.Distance(from,path[i].Pos);
                if(distance>ahead)return Vector3.MoveTowards(from,path[i].Pos,ahead);
                if(distance>1.4f && i+1<path.Length)return path[i].Pos;
                ahead-=distance;from=path[i].Pos;
            }
            return site.Origin;
        }
    }
}
