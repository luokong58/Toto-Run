// Toto 快跑 - Clean campus-athletic uGUI builder with reliable Simplified Chinese OS font support.
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Toto.Runtime
{
    public static class UiBuilderUtil
    {
        private static Font _cnFont;

        public static Font ChineseFont
        {
            get
            {
                if (_cnFont != null) return _cnFont;
                string[] preferred = { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC", "Arial" };
                _cnFont = Font.CreateDynamicFontFromOSFont(preferred, 24);
                if (_cnFont == null) _cnFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _cnFont;
            }
        }

        public static Canvas CreateCanvas(string name, int sortOrder = 0)
        {
            EnsureEventSystem();
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        static Sprite edge;
        static Sprite Round()
        {
            if(edge)return edge;
            var tex=new Texture2D(80,80,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<80;y++)for(int x=0;x<80;x++)
            {
                float dx=Mathf.Max(0,Mathf.Abs(x-39.5f)-15);
                float dy=Mathf.Max(0,Mathf.Abs(y-39.5f)-15);
                tex.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(24.75f-Mathf.Sqrt(dx*dx+dy*dy))));
            }
            tex.Apply();
            return edge=Sprite.Create(tex,new Rect(0,0,80,80),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(29,29,29,29));
        }

        public static RectTransform CreatePanel(Transform parent, string name, Color bg, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = go.AddComponent<Image>();
            img.sprite=Round();img.type=Image.Type.Sliced;
            if(name.EndsWith("Panel")||name=="PauseSettings"||name=="StatsCard"||name=="TopBar")
                bg=new Color(.036f,.14f,.234f,name=="TopBar"?.89f:.947f);
            if(name.StartsWith("Card_"))bg=new Color(.076f,.239f,.336f);
            img.color=bg;
            return rt;
        }

        public static Text CreateText(Transform parent, string name, string content, int fontSize, Color color, TextAnchor align, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var txt = go.AddComponent<Text>();
            txt.raycastTarget=false;
            txt.font = ChineseFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.22f);
            sh.effectDistance = new Vector2(2f, -2f);
            return txt;
        }

        public static Button CreateButton(Transform parent, string name, string label, Color bg, Color textCol, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Action onClick, int fontSize = 28)
        {
            var rt = CreatePanel(parent, name, bg, anchorMin, anchorMax, offsetMin, offsetMax);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic=rt.GetComponent<Image>();
            bool accent=name=="BtnStart" || name=="BtnRetry" || name=="BtnResume" || name=="BtnStartSelectedMap" || name=="BtnTakePhoto" || name=="BtnLaunchMode" || name=="BtnLaunchActivity";
            bool walkAccent=name=="BtnWalk" || name=="BtnStartWalkMap";
            bool badmAccent=name=="BtnBadminton";
            bool hqAccent=name=="BtnHongQuan";
            if(name.StartsWith("Btn") && name!="BtnPause" && !name.StartsWith("BtnCat_") && !name.StartsWith("BtnMode_") && !name.StartsWith("BtnSelectMap_") && !name.StartsWith("BtnDiff_"))
            {
                btn.image.color=accent?new Color(1,.768f,.17f):
                    walkAccent?new Color(.12f,.68f,.50f):
                    badmAccent?new Color(.08f,.56f,.84f):
                    hqAccent?new Color(.82f,.22f,.20f):
                    name=="BtnQuit"||name=="BtnBack"||name=="BtnMenu"?new Color(.155f,.26f,.362f):new Color(.034f,.415f,.48f);
                if(accent)textCol=new Color(.06f,.158f,.23f);
            }
            rt.gameObject.AddComponent<PanelMotion>();
            var depth=rt.gameObject.AddComponent<Shadow>();
            depth.effectDistance=new Vector2(0,-5);depth.effectColor=new Color(.012f,.053f,.102f,.45f);
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            btn.colors = colors;
            CreateText(rt, "Label", label, fontSize, textCol, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(12, 6), new Vector2(-12, -6), FontStyle.Bold);
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        public static Slider CreateSliderRow(Transform parent, string label, float initialVal, float yPos, Action<float> onChanged)
        {
            CreateText(parent, "Lbl_" + label, label, 24, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0.45f, 1f), new Vector2(36f, yPos - 44f), new Vector2(0f, yPos));

            var sGo = new GameObject("Slider_" + label);
            sGo.transform.SetParent(parent, false);
            var srt = sGo.AddComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.46f, 1f);
            srt.anchorMax = new Vector2(0.92f, 1f);
            srt.offsetMin = new Vector2(0f, yPos - 36f);
            srt.offsetMax = new Vector2(-20f, yPos - 8f);

            var bg = CreatePanel(srt, "Bg", new Color(0.18f, 0.22f, 0.28f, 0.95f), new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), Vector2.zero, Vector2.zero);
            var fillArea = new GameObject("FillArea"); fillArea.transform.SetParent(srt, false);
            var fart = fillArea.AddComponent<RectTransform>(); fart.anchorMin = new Vector2(0f, 0.3f); fart.anchorMax = new Vector2(1f, 0.7f); fart.offsetMin = Vector2.zero; fart.offsetMax = Vector2.zero;
            var fill = CreatePanel(fart, "Fill", new Color(0.92f, 0.26f, 0.32f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var handleArea = new GameObject("HandleArea"); handleArea.transform.SetParent(srt, false);
            var hart = handleArea.AddComponent<RectTransform>(); hart.anchorMin = Vector2.zero; hart.anchorMax = Vector2.one; hart.offsetMin = Vector2.zero; hart.offsetMax = Vector2.zero;
            var handle = CreatePanel(hart, "Handle", new Color(1f, 0.94f, 0.82f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-12, -16), new Vector2(12, 16));

            var slider = sGo.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.value = initialVal;
            if (onChanged != null) slider.onValueChanged.AddListener(v => onChanged(v));
            return slider;
        }
    }
}
