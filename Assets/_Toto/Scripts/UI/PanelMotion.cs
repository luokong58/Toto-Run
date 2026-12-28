using UnityEngine;
using UnityEngine.EventSystems;

namespace Toto.Runtime
{
    public class PanelMotion:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler
    {
        bool hover,press;
        void OnEnable(){hover=press=false; transform.localScale=Vector3.one*.946f;}
        void Update()
        {
            float s=press?.961f:hover?1.034f:1;
            transform.localScale=Vector3.Lerp(transform.localScale,Vector3.one*s,1-Mathf.Exp(-23*Time.unscaledDeltaTime));
        }
        public void OnPointerEnter(PointerEventData e)=>hover=true;
        public void OnPointerExit(PointerEventData e)=>hover=press=false;
        public void OnPointerDown(PointerEventData e)=>press=true;
        public void OnPointerUp(PointerEventData e)=>press=false;
    }
}
