using System.Collections.Generic;
using UnityEngine;

namespace Toto.Runtime
{
    // The garden pond on the reference map is convex. Keep its surveyed edge for both water and coping.
    static class GardenPond
    {
        sealed class Batch
        {
            readonly List<Vector3> v=new List<Vector3>();
            readonly List<int> indices=new List<int>();
            public void Face(Vector3 a,Vector3 b,Vector3 c,bool twoSided=false)
            {
                int i=v.Count; v.Add(a);v.Add(b);v.Add(c);
                indices.Add(i);indices.Add(i+1);indices.Add(i+2);
                if(twoSided){indices.Add(i);indices.Add(i+2);indices.Add(i+1);}
            }
            public void Strip(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool twoSided=false)
            {
                Face(a,b,c,twoSided);Face(a,c,d,twoSided);
            }
            public Renderer Finish(Transform root,string mat)
            {
                var mesh=ProceduralMeshUtil.BuildFlatShadedMesh("Pond_"+mat,v,indices);
                return ProceduralMeshUtil.CreatePart(root,mesh.name,mesh,CampusArt.Surface(mat),Vector3.zero,Vector3.zero).GetComponent<Renderer>();
            }
        }

        public static void Build(Transform root,string id,List<Vector2> edge,float y)
        {
            // A raised pool with a stone lip clears the adjacent walkway at 0.046 m.
            y=Mathf.Max(y,.062f);
            var water=new List<Vector3>{Vector3.zero};
            var uv=new List<Vector2>{Vector2.zero};
            var tris=new List<int>();
            var center=Vector3.zero;
            foreach(var pt in edge)
            {
                var v=new Vector3(pt.x,y,pt.y);
                center+=v; water.Add(v); uv.Add(Vector2.right);
            }
            center/=edge.Count;water[0]=center;
            var decoration=new GameObject("Poolside planting").transform;
            decoration.SetParent(root,false);
            var stone=new Batch();var cap=new Batch();
            var green=new Batch();var leaf=new Batch();var lime=new Batch();
            var pink=new Batch();var blush=new Batch();var pollen=new Batch();
            var up=Vector3.up;
            Vector3 Direction(float angle)=>new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            for(int i=0;i<edge.Count;i++)
            {
                var a=water[i+1];var b=water[1+(i+1)%edge.Count];
                bool reverse=Vector3.Cross(a-center,b-center).y<0;
                tris.Add(0);tris.Add(reverse?1+(i+1)%edge.Count:i+1);tris.Add(reverse?i+1:1+(i+1)%edge.Count);
                // Two dressed stones per segment with a recessed joint and a small top bevel.
                Vector3 At(float t,float offset,float h)
                {
                    var p=Vector3.Lerp(a,b,t);
                    return p+(p-center).normalized*offset+up*h;
                }
                for(int j=0;j<2;j++)
                {
                    var surface=(i+j)%4==0?cap:stone;
                    var section=new[]{new Vector2(-.035f,-.18f),new Vector2(-.035f,.143f),
                        new Vector2(.003f,.19f),new Vector2(.353f,.19f),new Vector2(.40f,.135f),new Vector2(.40f,-.18f)};
                    float start=j*.5f+.006f,end=start+.488f;
                    for(int s=1;s<section.Length;s++)
                    {
                        var l=section[s-1];var r=section[s];
                        surface.Strip(At(start,l.x,l.y),At(end,l.x,l.y),At(end,r.x,r.y),At(start,r.x,r.y),true);
                    }
                }
                if(i%4!=0 && i%5!=2)continue;
                for(int k=0;k<28;k++)
                {
                    float angle=i*.95f+k*2.4f;
                    var d=Direction(angle);var side=Vector3.Cross(up,d)*.038f;
                    var p=At(.5f+.37f*Mathf.Sin(k*1.36f),.68f+.21f*Mathf.Cos(k*1.9f),-.055f);
                    if(p.z<67.3f)continue; // Leave the southern footpath clear.
                    p.y=-.068f;
                    float h=.38f+.33f*(1+Mathf.Sin(k*4.82f+i));
                    var mid=p+d*.11f+up*h*.59f;
                    var blade=(k%3==0?lime:k%3==1?leaf:green);
                    blade.Strip(p-side*.49f,p+side*.49f,mid+side,mid-side,true);
                    blade.Face(mid-side,mid+side,p+up*h+d*.32f,true);
                }
                // Notched pads with cupped petals in small, uneven clumps.
                for(int k=0;k<6;k++)
                {
                    var p=At(.64f+.46f*Mathf.Sin(k*2.5f),-1.08f+.55f*Mathf.Cos(k*1.18f),.028f+k*.006f);
                    float size=k==0?.37f:.205f+.097f*Mathf.Sin(k*3.83f+i);
                    var pad=k%2==0?leaf:green;
                    for(int l=0;l<14;l++)
                    {
                        float r=i+k+l*.415f;
                        pad.Face(p,p+Direction(r+.415f)*size+up*.025f,p+Direction(r)*size+up*.025f);
                    }
                    if(k!=0)continue;
                    p+=up*.018f;
                    for(int n=0;n<15;n++)
                    {
                        var d=Direction(n*2.4f);var side=Vector3.Cross(up,d)*.065f;
                        float h=n<9?.126f:.204f,reach=n<9?.207f:.126f;
                        var mid=p+up*h*.26f+d*reach*.68f;
                        var petal=n<9?pink:blush;
                        petal.Face(p,mid-side,mid+side,true);
                        petal.Face(mid+side,mid-side,p+d*reach+up*h,true);
                        pollen.Face(p+up*.158f,p+d*.063f+up*.1f,p+Direction(n*2.4f+.86f)*.063f+up*.1f,true);
                    }
                }
            }
            var mesh=new Mesh{name=id+"_Basin"};
            mesh.SetVertices(water);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
            var go=ProceduralMeshUtil.CreatePart(root,id,mesh,CampusArt.Surface("Pond"),Vector3.zero,Vector3.zero);
            go.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            stone.Finish(root,"Stone");cap.Finish(root,"Concrete");
            var reeds=new[]{green.Finish(decoration,"Palm"),leaf.Finish(decoration,"Leaf"),lime.Finish(decoration,"Lime"),
                pink.Finish(decoration,"Bloom"),blush.Finish(decoration,"Petal"),pollen.Finish(decoration,"Star")};
            var lod=decoration.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.11f,reeds)});lod.RecalculateBounds();
        }
    }
}
