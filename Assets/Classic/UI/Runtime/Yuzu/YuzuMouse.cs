using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Ked.Samples.UI.YuzuUI;

namespace Ked.Samples.UI
{
    internal sealed class YuzuCommandDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public int Command;
        public Action<int> Begin;
        public Action End;
        public RectTransform Ghost;
        public void OnBeginDrag(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left) return;
            e.eligibleForClick=false;
            Begin(Command);
            Ghost.gameObject.SetActive(true);
            OnDrag(e);
        }
        public void OnDrag(PointerEventData e)
        {
            if(e.button==PointerEventData.InputButton.Left && Ghost &&
                RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)Ghost.parent,e.position,
                    e.pressEventCamera,out var p)) Ghost.position=p;
        }
        public void OnEndDrag(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left) return;
            if(Ghost) Ghost.gameObject.SetActive(false);
            End?.Invoke();
        }
    }

    internal sealed class YuzuCommandDrop : MonoBehaviour, IDropHandler
    {
        public Action<int> Assign;
        public void OnDrop(PointerEventData e)
        {
            if(e.button==PointerEventData.InputButton.Left && e.pointerDrag &&
                e.pointerDrag.TryGetComponent<YuzuCommandDrag>(out var source)) Assign(source.Command);
        }
    }

    public sealed partial class KedUIFlow
    {
        int mouseSlot=6;
        static readonly int[] Palette={2,4,3,5,6,17,7,8,10,9,11,12,13,14,15,16,18,19,21,20,0,1,22,23};
        static readonly string[] MouseIcons={"pin","adjust","save","load","save","load","settings","prev3","prev2",
            "book","prev1","next1","play","next2","next2","next3","flow","volume","voice","star","eye","home","art","unbind"};

        void MousePage()
        {
            var names=Commands;
            string Caption(int id)=>id==23 ? T("사용 안 함","Disabled") : id==22 ? T("전체 화면","Fullscreen") : names[id];
            var slots=new[]{T("가운데 클릭","Middle click"),"","","",T("왼쪽","Left"),T("오른쪽","Right"),T("위","Up"),T("아래","Down")};
            var instructions=T("명령을 왼쪽 칸에 끌어 놓거나, 칸을 선택한 다음 명령을 누르세요.",
                "Drag a command to a slot, or select a slot and click a command.");
            void Title(string text,float x)
            {
                sheet.Stamp("icon-next1",x,184,28,28,Blue);
                sheet.Label(text,x+44,167,665,58,29,TextAlignmentOptions.Left,Ink,true);
            }
            Title(T("마우스 제스처","Mouse gestures"),112);
            Title(T("명령 팔레트","Command palette"),994);
            sheet.Box(948,185,2,727,Mist,0);
            void Toggle(string pref,string caption,float x,float w)
            {
                bool on=Flag(pref);
                sheet.Key(caption+(on?"   ON":"   OFF"),x,242,w,56,()=>{FlagSet(pref,!on);DrawSheet();},on,21,on?"lagoon":"pearl");
            }
            Toggle("gestures",T("드래그 제스처","Drag gestures"),111,341);
            Toggle("wheel",T("휠 위로 대화 기록","Wheel up for backlog"),462,432);
            sheet.Stamp("inset",169,385,460,425);
            sheet.Stamp("mouse-right",332,492,134,191,Flag("gestures")?Color.white:Hex("FFFFFF66"));
            sheet.Stamp("inset",682,469,225,342);
            sheet.Stamp("mouse-middle",732,619,124,176);
            sheet.Label(slots[0],683,546,222,61,23);
            sheet.Label(T("우클릭  ·  창 숨기기 / 복원","Right click  ·  Hide / show UI"),106,885,794,43,22,TextAlignmentOptions.Left,Blue);
            sheet.Label(T("우클릭 또는 가운데 버튼을 누른 채 드래그","Drag with the right or middle button held"),
                109,303,793,48,21,TextAlignmentOptions.Left,Muted);
            for(int i=0;i<4;i++)
            {
                var a=sheet.Stamp("icon-next1",382,570,34,34,Blue).rectTransform;
                a.anchoredPosition+=new Vector2[]{new(116,0),new(0,110),new(-126,0),new(0,-120)}[i];
                a.pivot=Vector2.one*.5f;
                a.anchoredPosition+=new Vector2(17,-17);
                a.localRotation=Quaternion.Euler(0,0,90*i);
            }
            sheet.Stamp("inset",975,287,852,630);
            var help=sheet.Label(instructions,989,221,821,68,21,TextAlignmentOptions.Left,Muted);
            void Assign(int slot,int command)
            {
                mouseSlot=slot;
                PlayerPrefs.SetInt(YuzuKey+"button"+slot,command);
                DrawSheet();
            }
            YuzuButton Tile(int cmd,float x,float y,float w,float h,Action onPress,bool selected,bool slot)
            {
                var key=sheet.Key(Caption(cmd),x,y,w,h,onPress,selected,20,selected?"coral":"tile");
                var label=key.GetComponentInChildren<TMP_Text>();
                label.margin=new Vector4(6,51,6,0);
                label.enableAutoSizing=true;
                label.fontSizeMin=15;
                label.fontSizeMax=20;
                var glyph=sheet.Stamp("icon-"+MouseIcons[cmd],x+w*.5f-24,y+10,48,48,selected?Color.white:Blue);
                glyph.transform.SetParent(key.transform,true);
                key.name=(slot?"Slot ":"Command ")+cmd;
                return key;
            }
            void Slot(int id,float x,float y)
            {
                var key=Tile(Binding(id),x,y,156,103,()=>{mouseSlot=id;DrawSheet();},id==mouseSlot,true);
                key.name="Mouse Slot "+id;
                key.gameObject.AddComponent<YuzuCommandDrop>().Assign=command=>Assign(id,command);
                key.gameObject.AddComponent<YuzuHover>().Changed=over=>{
                    if(help) help.text=over?slots[id]+"    /    "+Caption(Binding(id)):instructions;
                };
            }
            Slot(6,321,357); Slot(7,321,735); Slot(4,89,535); Slot(5,539,535); Slot(0,716,436);
            var ghost=sheet.Stamp("navy",0,0,192,65);
            ghost.rectTransform.pivot=Vector2.one*.5f;
            var text=sheet.Label("",0,0,192,64,20,TextAlignmentOptions.Center,Color.white,true);
            text.transform.SetParent(ghost.transform,false);
            ghost.gameObject.SetActive(false);
            for(int i=0;i<Palette.Length;i++)
            {
                int cmd=Palette[i];
                var tile=Tile(cmd,1000+(i%6)*134,322+i/6*145,128,126,()=>Assign(mouseSlot,cmd),cmd==Binding(mouseSlot),false);
                var drag=tile.gameObject.AddComponent<YuzuCommandDrag>();
                drag.Command=cmd;
                drag.Ghost=ghost.rectTransform;
                drag.Begin=id=>{text.text=Caption(id);ghost.transform.SetAsLastSibling();};
                drag.End=()=>{if(help)help.text=instructions;};
                tile.gameObject.AddComponent<YuzuHover>().Changed=over=>{
                    if(help) help.text=over?slots[mouseSlot]+"    /    "+Caption(cmd):instructions;
                };
            }
        }
    }
}
