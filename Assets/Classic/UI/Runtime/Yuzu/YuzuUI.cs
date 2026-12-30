using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Ked.Samples.UI
{
    internal sealed class YuzuHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<bool> Changed;
        public void OnPointerEnter(PointerEventData e) => Changed?.Invoke(true);
        public void OnPointerExit(PointerEventData e) => Changed?.Invoke(false);
    }

    // Reference space in physical 16:9 design pixels, separate from UIPF's text scale.
    internal sealed class YuzuUI
    {
        public readonly RectTransform Root;
        readonly TMP_FontAsset font;
        public static readonly Color Ink = Hex("202039"), Violet = Hex("37265F"), Lilac = Hex("AD99F6"),
            Paper = Hex("E9E6FA"), Pink = Hex("BF408F"), Blue = Hex("77E1F2"), Light = Hex("FAF9FF");
        public static Color Hex(string value) => ColorUtility.TryParseHtmlString("#"+value, out var c) ? c : Color.white;

        public YuzuUI(Component owner, TMP_FontAsset font, bool replace = false)
        {
            this.font = font;
            if (replace)
                foreach (Transform child in owner.transform) child.gameObject.SetActive(false);
            Root = Rect(owner.transform, "Yuzu", 0,0,1920,1080);
            Root.anchorMin = Root.anchorMax = Root.pivot = Vector2.one * .5f;
            Root.anchoredPosition = Vector2.zero;
            Fit();
        }

        public void Fit()
        {
            if (!Root) return;
            var r = ((RectTransform)Root.parent).rect;
            float k = Mathf.Min(r.width/1920, r.height/1080);
            if (k > 0) Root.localScale = Vector3.one * k;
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

        public void Clear()
        {
            foreach (Transform t in Root)
            {
                t.gameObject.SetActive(false);
                Object.Destroy(t.gameObject);
            }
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
            text.color = tint ?? Light;
            text.raycastTarget = false;
            text.text = caption;
            return text;
        }

        public Button Key(string title,float x,float y,float w,float h,Action go,
            bool selected=false,float size=23,Color? fill=null,Color? ink=null)
        {
            var p = Box(x,y,w,h,fill ?? (selected ? Pink : Violet),Mathf.Min(13,h/4));
            p.name = title;
            p.raycastTarget = true;
            var btn = p.gameObject.AddComponent<Button>();
            btn.targetGraphic = p;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.pressedColor = Hex("D3B4FF");
            colors.highlightedColor = colors.selectedColor = new Color(1.55f,1.55f,1.7f);
            colors.disabledColor = new Color(.65f,.65f,.72f,.65f);
            colors.fadeDuration = .08f;
            btn.colors = colors;
            btn.interactable = go != null;
            btn.onClick.AddListener(() => go?.Invoke());
            var t = Label(title,x+3,y+1,w-6,h-2,size,TextAlignmentOptions.Center,go==null ? Hex("87839F") : ink,true);
            t.transform.SetParent(p.transform,true);
            return btn;
        }

        public void Range(string title,float x,float y,float width,float value,float min,float max,
            Action<float> change, string format = "P0")
        {
            Label(title,x,y,width*.72f,38,25,TextAlignmentOptions.Left);
            var output = Label(value.ToString(format),x+width*.7f,y,width*.3f,38,23,TextAlignmentOptions.Right,Blue);
            var holder = Box(x,y+40,width,46,Hex("2C2946"));
            holder.raycastTarget = true;
            var bar = Box(x+20,y+60,width-40,6,Lilac);
            var handle = Box(x,y+47,26,32,Light);
            handle.raycastTarget = true;
            handle.transform.SetParent(bar.transform,true);
            var slider = holder.gameObject.AddComponent<Slider>();
            bar.transform.SetParent(holder.transform,true);
            slider.targetGraphic = handle;
            slider.handleRect = handle.rectTransform;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v => { output.text = v.ToString(format); change(v); });
        }

        public void Beam(Vector2 a,Vector2 b,Color color,float thickness=4)
        {
            var delta = b-a;
            var t = Box(a.x,a.y,delta.magnitude,thickness,color,0).rectTransform;
            t.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(-delta.y,delta.x)*Mathf.Rad2Deg);
        }
    }
}
