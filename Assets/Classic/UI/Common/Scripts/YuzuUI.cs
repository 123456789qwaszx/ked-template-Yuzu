using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    // Reference space in physical 16:9 design pixels, separate from UIPF's text scale.
    public sealed class YuzuUI
    {
        public readonly RectTransform Root;
        readonly TMP_FontAsset font;
        public static readonly Color Ink = YuzuSkin.Ink, Blue = Hex("404040"), Mist = Hex("C0C0C0"),
            Muted = Hex("606060"), Paper = Hex("EEEEEE"), Pink = Hex("444444"), Light = Color.white;
        public static Sprite Asset(string key) => YuzuSkin.Asset(key);

        public Image Stamp(string key,float x,float y,float w,float h,Color? tint=null)
        {
            var img = Picture(Asset(key),x,y,w,h);
            img.name = key;
            img.color = tint ?? Color.white;
            if (img.sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            return img;
        }

        public static Color Hex(string value) => ColorUtility.TryParseHtmlString("#"+value, out var c) ? c : Color.white;

        public static YuzuUI In(RectTransform root, TMP_FontAsset font) => new YuzuUI(root, font);

        private YuzuUI(RectTransform root, TMP_FontAsset font)
        {
            Root = root;
            this.font = font;
        }

        // 설정과 감상실은 프리팹의 작업 크기를 유지한 채 사용 가능한 영역에 맞춘다.
        public static void Fit(RectTransform frame)
        {
            Vector2 size = frame.rect.size;
            if (size.x <= 0 || size.y <= 0) return;
            var area = ((RectTransform)frame.parent).rect;
            float scale = Mathf.Min(area.width / size.x, area.height / size.y);
            if (scale > 0 && !Mathf.Approximately(frame.localScale.x, scale))
                frame.localScale = Vector3.one * scale;
        }

        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var t = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            t.SetParent(parent,false);
            t.anchorMin = t.anchorMax = t.pivot = Vector2.up;
            t.sizeDelta = new Vector2(w,h);
            t.anchoredPosition = new Vector2(x,-y);
            return t;
        }

        public YuzuPlate Box(float x,float y,float w,float h,Color c,float cut=10,Color? bottom=null)
        {
            var p = Rect(Root,"Plate",x,y,w,h).gameObject.AddComponent<YuzuPlate>();
            p.raycastTarget = false;
            p.top = c;
            p.bottom = bottom ?? c;
            p.cut = cut;
            return p;
        }

        public Image Picture(Sprite sprite,float x,float y,float w,float h,bool fit=false)
        {
            var p = Rect(Root,"Art",x,y,w,h).gameObject.AddComponent<Image>();
            p.raycastTarget = false;
            p.sprite = sprite;
            p.preserveAspect = fit;
            p.enabled = sprite;
            return p;
        }

        public TMP_Text Label(string caption,float x,float y,float w,float h,float size=26,
            TextAlignmentOptions align=TextAlignmentOptions.Center,Color? tint=null,bool bold=false)
        {
            var text = Rect(Root,"Label",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.richText = false;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.alignment = align;
            text.color = tint ?? Ink;
            text.raycastTarget = false;
            text.text = caption;
            return text;
        }

        public YuzuButton Key(string title,float x,float y,float w,float h,Action go,
            bool selected=false,float size=23,string face=null,Color? ink=null)
        {
            face ??= selected ? "coral" : "pearl";
            var p = Picture(null,x,y,w,h);
            p.name = title;
            p.enabled = true;
            p.raycastTarget = true;
            var btn = p.gameObject.AddComponent<YuzuButton>();
            btn.targetGraphic = p;
            btn.interactable = go != null;
            KedUIUtil.OnClick(btn, go);
            var t = Label(title,x+3,y,w-6,h-4,size,TextAlignmentOptions.Center,ink,true);
            t.transform.SetParent(p.transform,true);
            btn.Style(t,face,ink ?? (selected || face is "navy" or "lagoon" or "dock" ? Light : Ink),selected);
            return btn;
        }

        [Serializable]
        public sealed class RangeRow
        {
            public TMP_Text title, output;
            public Slider slider;
            public void Present(float value, string format = "P0")
            {
                slider.SetValueWithoutNotify(value);
                output.text = slider.value.ToString(format);
            }
        }

        public RangeRow Range(string title,float x,float y,float width,float value,float min,float max,
            string format = "P0")
        {
            float fontSize = width < 500 ? 22 : 26;
            var heading = Label(title,x,y,width-122,38,fontSize,TextAlignmentOptions.Left,Ink,true);
            Stamp("lagoon",x+width-115,y-2,115,46);
            var output = Label(value.ToString(format),x+width-115,y-2,115,41,22,TextAlignmentOptions.Center,Light,true);
            var holder = Box(x,y+39,width,44,Color.clear,0);
            holder.raycastTarget = true;
            var track = Stamp("rail",x+19,y+56,width-38,12);
            track.transform.SetParent(holder.transform,true);
            var fill = Stamp("progress",x+19,y+56,width-38,12);
            fill.transform.SetParent(track.transform,false);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            var handle = Stamp("handle",0,0,38,40);
            handle.transform.SetParent(track.transform,false);
            handle.rectTransform.anchorMin = handle.rectTransform.anchorMax = handle.rectTransform.pivot = Vector2.one*.5f;
            handle.rectTransform.anchoredPosition = Vector2.zero;
            handle.rectTransform.sizeDelta = new Vector2(38,28);
            handle.raycastTarget = true;
            var slider = holder.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(value);
            return new RangeRow { title = heading, output = output, slider = slider };
        }

        public void Beam(Vector2 a,Vector2 b,Color color,float thickness=4)
        {
            var delta = b-a;
            var t = Box(a.x,a.y,delta.magnitude,thickness,color,0).rectTransform;
            t.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(-delta.y,delta.x)*Mathf.Rad2Deg);
        }
    }
}
