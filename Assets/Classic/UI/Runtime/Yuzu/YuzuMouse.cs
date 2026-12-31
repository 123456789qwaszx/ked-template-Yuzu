using System;
using UnityEngine;
using UnityEngine.EventSystems;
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
            if (Begin==null) return;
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
                e.pointerDrag.TryGetComponent<YuzuCommandDrag>(out var source) && source.Begin!=null) Assign?.Invoke(source.Command);
        }
    }

    public sealed partial class KedUIFlow
    {
        int mouseSlot=6;
        void MousePage(YuzuMousePage view)
        {
            var names=Commands;
            var slots=new[]{T("가운데 클릭","Middle click"),"","","",T("왼쪽","Left"),T("오른쪽","Right"),T("위","Up"),T("아래","Down")};
            var instructions=T("명령을 왼쪽 칸에 끌어 놓거나, 칸을 선택한 다음 명령을 누르세요.",
                "Drag a command to a slot, or select a slot and click a command.");
            view.heading.text=T("마우스 제스처","Mouse gestures");
            view.palette.text=T("명령 팔레트","Command palette");
            view.middle.text=slots[0];
            view.rightClick.text=T("우클릭  ·  창 숨기기 / 복원","Right click  ·  Hide / show UI");
            view.instructions.text=T("우클릭 또는 가운데 버튼을 누른 채 드래그","Drag with the right or middle button held");
            view.help.text=instructions;
            void Toggle(YuzuButton key,string pref,string caption)
            {
                view.Click(key,()=>{FlagSet(pref,!Flag(pref));view.Refresh();});
                view.Watch(()=>
                {
                    bool on=Flag(pref);
                    key.SetAppearance(caption+(on?"   ON":"   OFF"),on?"lagoon":"pearl",on?YuzuUI.Light:Ink,on);
                });
            }
            Toggle(view.gestures,"gestures",T("드래그 제스처","Drag gestures"));
            Toggle(view.wheel,"wheel",T("휠 위로 대화 기록","Wheel up for backlog"));
            view.Watch(()=>view.right.color=Flag("gestures")?Color.white:Hex("FFFFFF66"));
            var icons=new Sprite[names.Length];
            foreach(var tile in view.commands) icons[(int)tile.command]=tile.button.Icon.sprite;

            void Assign(int slot,int command)
            {
                mouseSlot=slot;
                PlayerPrefs.SetInt(YuzuKey+"button"+slot,command);
                view.Refresh();
            }
            TComponent Handler<TComponent>(YuzuButton key) where TComponent : Component =>
                key.TryGetComponent<TComponent>(out var handler) ? handler : key.gameObject.AddComponent<TComponent>();
            void Hint(YuzuButton key,Func<string> hint)
            {
                var hover=Handler<YuzuHover>(key);
                hover.Changed=over=>view.help.text=over ? hint() : instructions;
                AddCleanup(view,()=>hover.Changed=null);
            }

            foreach(var slot in view.slots)
            {
                int id=slot.id;
                var key=slot.button;
                view.Click(key,()=>{mouseSlot=id;view.Refresh();});
                view.Watch(()=>
                {
                    int value=Binding(id);
                    key.Icon.sprite=icons[value];
                    SetTile(key,names[value],id==mouseSlot);
                    if (id==mouseSlot) inputFocus=key;
                });
                var drop=Handler<YuzuCommandDrop>(key);
                drop.Assign=command=>Assign(id,command);
                AddCleanup(view,()=>drop.Assign=null);
                Hint(key,()=>slots[id]+"    /    "+names[Binding(id)]);
            }
            AddCleanup(view,()=>{ if (view) view.ghost.gameObject.SetActive(false); });
            foreach (var tile in view.commands)
            {
                int cmd=(int)tile.command;
                view.Click(tile.button,()=>Assign(mouseSlot,cmd));
                view.Watch(()=>SetTile(tile.button,names[cmd],cmd==Binding(mouseSlot)));
                var drag=Handler<YuzuCommandDrag>(tile.button);
                drag.Command=cmd;
                drag.Ghost=view.ghost.rectTransform;
                drag.Begin=id=>{view.ghostText.text=names[id];view.ghost.transform.SetAsLastSibling();};
                drag.End=()=>view.help.text=instructions;
                AddCleanup(view,()=>{drag.Begin=null;drag.End=null;});
                Hint(tile.button,()=>slots[mouseSlot]+"    /    "+names[cmd]);
            }
        }

        static void SetTile(YuzuButton button,string title,bool selected) =>
            button.SetAppearance(title,selected?"coral":"tile",selected ? YuzuUI.Light : Ink,selected);

        void GamepadPage(YuzuGamepadPage view)
        {
            var names=Commands;
            for(int i=0;i<view.slots.Length;i++)
            {
                int index=i+1;
                var key=view.slots[i];
                view.Click(key,()=>{binding=index;view.Refresh();});
                view.Watch(() =>
                {
                    bool on=binding==index;
                    key.SetAppearance(PadLabels[index-1]+"    /    "+names[Binding(index)],
                        on?"coral":"pearl",on?YuzuUI.Light:Ink,on);
                    if (on) inputFocus=key;
                });
            }
            view.instructions.text=T("패드 버튼을 직접 누르거나 위에서 선택하세요.","Press a gamepad button or select one above.");
            view.Watch(()=>view.heading.text=PadLabels[binding-1]+"    /    "+T("기능 선택","Assign a command"));
            foreach (var tile in view.commands)
            {
                int command=(int)tile.command;
                view.Click(tile.button,()=>
                {
                    PlayerPrefs.SetInt(YuzuKey+"button"+binding,command);
                    view.Refresh();
                });
                view.Watch(()=>SetTile(tile.button,names[command],Binding(binding)==command));
            }
        }
    }
}
