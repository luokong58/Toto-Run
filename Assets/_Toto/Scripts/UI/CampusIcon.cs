using UnityEngine;
using UnityEngine.UI;
namespace Toto.Runtime
{
    // Small vector glyphs for the menu. Coordinates are normalized to a 32 px artboard.
    public sealed class CampusIcon:MaskableGraphic
    {
        string icon;
        public static void Add(Transform parent,string name,float x,Color tint,float size=37)
        {
            var obj=new GameObject(name+"Icon",typeof(RectTransform));
            obj.transform.SetParent(parent,false);
            var g=obj.AddComponent<CampusIcon>();
            g.raycastTarget=false;g.icon=name;g.color=tint;
            g.rectTransform.anchorMin=g.rectTransform.anchorMax=new Vector2(0,.5f);
            g.rectTransform.sizeDelta=Vector2.one*size;g.rectTransform.anchoredPosition=Vector2.right*x;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float unit=rectTransform.rect.width/32;
            void Tri(Vector2 a,Vector2 b,Vector2 c)
            {
                int i=vh.currentVertCount;
                vh.AddVert(a*unit,color,Vector2.zero);vh.AddVert(b*unit,color,Vector2.zero);vh.AddVert(c*unit,color,Vector2.zero);
                vh.AddTriangle(i,i+1,i+2);
            }
            void Stroke(float ax,float ay,float bx,float by,float width=3)
            {
                var a=new Vector2(ax,ay);var b=new Vector2(bx,by);
                var n=Vector2.Perpendicular((b-a).normalized)*width*.5f;
                Tri(a+n,b+n,a-n);Tri(b+n,b-n,a-n);
            }
            Vector2 Polar(float a,float r)=>new Vector2(Mathf.Sin(a),Mathf.Cos(a))*r;
            void Ring(float r,float width,float start=0,float end=6.283185f)
            {
                for(int i=0;i<32;i++)
                {
                    float a=Mathf.Lerp(start,end,i/32f),b=Mathf.Lerp(start,end,(i+1)/32f);
                    Tri(Polar(a,r),Polar(a,r-width),Polar(b,r));Tri(Polar(a,r-width),Polar(b,r-width),Polar(b,r));
                }
            }
            switch(icon)
            {
                case "BtnStart":
                    Tri(new Vector2(-6,13),new Vector2(14,0),new Vector2(-6,-13));Stroke(-12,10,-12,-10);
                    break;
                case "BtnWalk":
                    // Compass rose / Campus Walk exploration emblem
                    Ring(13.5f,2.6f);
                    Tri(new Vector2(0,11),new Vector2(4.2f,0),new Vector2(-4.2f,0));
                    Tri(new Vector2(0,-11),new Vector2(-4.2f,0),new Vector2(4.2f,0));
                    break;
                case "BtnBadminton":
                    // Stylized badminton shuttlecock emblem
                    Ring(4.2f,4.2f);
                    Stroke(0,-2,-10,12,2.6f);Stroke(0,-2,0,14,2.6f);Stroke(0,-2,10,12,2.6f);
                    Stroke(-9,9,9,9,2.2f);
                    break;
                case "BtnHongQuan":
                    // Stylized martial fist & energy ring emblem
                    Ring(13.5f,2.2f);
                    Stroke(-7,-4,7,-4,6.5f);Stroke(-7,3,7,3,5.5f);Stroke(0,-10,0,-4,4.5f);
                    break;
                case "BtnMaps":
                    // Folded campus map + location pin
                    Stroke(-13,-10,-5,-13,2.5f);Stroke(-5,-13,5,-10,2.5f);Stroke(5,-10,13,-13,2.5f);
                    Stroke(-13,7,-5,4,2.5f);Stroke(-5,4,5,7,2.5f);Stroke(5,7,13,4,2.5f);
                    Stroke(-13,-10,-13,7,2.5f);Stroke(-5,-13,-5,4,2.5f);Stroke(5,-10,5,7,2.5f);Stroke(13,-13,13,4,2.5f);
                    Ring(4.6f,2.2f);
                    break;
                case "BtnChars":
                    Ring(7,3); // head
                    Stroke(-13,-14,-10,-8);Stroke(13,-14,10,-8);Stroke(-11,-8,11,-8);
                    break;
                case "BtnSettings":
                    Ring(11.6f,3);Ring(5,3);
                    for(int i=0;i<8;i++)
                    {
                        var a=Polar(i*Mathf.PI/4,10);var b=a*1.5f;
                        Stroke(a.x,a.y,b.x,b.y,4);
                    }
                    break;
                case "BtnQuit":
                    Ring(13,3,.52f,5.76f);Stroke(0,15,0,1);
                    break;
                default:
                    for(int i=0;i<10;i++)
                        Tri(Vector2.zero,Polar(i*Mathf.PI/5,i%2==0?16:7.8f),Polar((i+1)*Mathf.PI/5,i%2==0?7.8f:16));
                    break;
            }
        }
    }
}
