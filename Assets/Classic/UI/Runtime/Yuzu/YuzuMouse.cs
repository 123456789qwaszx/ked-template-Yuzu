using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using static Ked.Samples.UI.YuzuUI;

namespace Ked.Samples.UI
{
    internal sealed class YuzuCommandDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public int Command;
        public TMP_Text Caption;
        public string Label;
        public bool Dragging { get; private set; }
        public Action End;
        public RectTransform Ghost;
        public void OnBeginDrag(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left) return;
            e.eligibleForClick=false;
            if (!Ghost || !Caption) return;
            Dragging = true;
            Caption.text = Label;
            Ghost.SetAsLastSibling();
            Ghost.gameObject.SetActive(true);
            OnDrag(e);
        }
        public void OnDrag(PointerEventData e)
        {
            if(Dragging && e.button==PointerEventData.InputButton.Left && Ghost &&
                RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)Ghost.parent,e.position,
                    e.pressEventCamera,out var p)) Ghost.position=p;
        }
        public void OnEndDrag(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left) return;
            FinishDrag();
        }

        private void OnDisable() => FinishDrag();

        public void FinishDrag()
        {
            if (!Dragging) return;
            Dragging = false;
            if (Ghost) Ghost.gameObject.SetActive(false);
            End?.Invoke();
        }
    }

    internal sealed class YuzuCommandDrop : MonoBehaviour, IDropHandler
    {
        public Action<int> Assign;
        public void OnDrop(PointerEventData e)
        {
            if(e.button==PointerEventData.InputButton.Left && e.pointerDrag &&
                e.pointerDrag.TryGetComponent<YuzuCommandDrag>(out var source) && source.Dragging) Assign?.Invoke(source.Command);
        }
    }

    public sealed partial class KedUIFlow
    {
        private int mouseSlot = 6;

        private static T CommandHandler<T>(YuzuButton button) where T : Component =>
            button.TryGetComponent<T>(out var handler) ? handler : button.gameObject.AddComponent<T>();

        private void BindCommandDrop(YuzuSettingsPage view, YuzuButton button, Action<int> assign)
        {
            var drop = CommandHandler<YuzuCommandDrop>(button);
            drop.Assign = assign;
            AddCleanup(view, () => drop.Assign = null);
        }

        private void BindCommandDrag(YuzuSettingsPage view, YuzuSettingsPage.Tile tile, string label,
            RectTransform ghost, TMP_Text text, Action end = null)
        {
            var drag = CommandHandler<YuzuCommandDrag>(tile.button);
            drag.Command = (int)tile.command;
            drag.Ghost = ghost;
            drag.Caption = text;
            drag.Label = label;
            drag.End = end;
            AddCleanup(view, () =>
            {
                drag.End = null;
                drag.FinishDrag();
                drag.Ghost = null;
                drag.Caption = null;
                drag.Label = null;
            });
        }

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
                ButtonInteraction.Of(key).ConfirmSound = UISound.Toggle;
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
            void Hint(YuzuButton key,Func<string> hint)
            {
                var interaction = ButtonInteraction.Of(key);
                void ShowHint(bool over) => view.help.text = over ? hint() : instructions;
                interaction.HoverChanged += ShowHint;
                AddCleanup(view, () => interaction.HoverChanged -= ShowHint);
            }

            foreach(var slot in view.slots)
            {
                int id=slot.id;
                var key=slot.button;
                var quick = key.Icon.transform.Find("Quick");
                view.Click(key,()=>{mouseSlot=id;view.Refresh();});
                view.Watch(()=>
                {
                    int value=Binding(id);
                    KedUIUtil.SetActive(quick, value is (int)YuzuCommand.QuickSave or (int)YuzuCommand.QuickLoad);
                    key.Icon.sprite=icons[value] ?? Asset("icon-adjust");
                    SetTile(key,names[value],id==mouseSlot);
                    if (id==mouseSlot) inputFocus=key;
                });
                BindCommandDrop(view, key, command => Assign(id, command));
                Hint(key,()=>slots[id]+"    /    "+names[Binding(id)]);
            }
            foreach (var tile in view.commands)
            {
                int cmd=(int)tile.command;
                view.Click(tile.button,()=>Assign(mouseSlot,cmd));
                view.Watch(()=>SetTile(tile.button,names[cmd],cmd==Binding(mouseSlot)));
                BindCommandDrag(view, tile, names[cmd], view.ghost.rectTransform, view.ghostText,
                    () => view.help.text = instructions);
                Hint(tile.button,()=>slots[mouseSlot]+"    /    "+names[cmd]);
            }
        }

        static void SetTile(YuzuButton button,string title,bool selected) =>
            button.SetAppearance(title,selected?"coral":"tile",selected ? YuzuUI.Light : Ink,selected);

        void GamepadPage(YuzuGamepadPage view)
        {
            var names=Commands;
            void Assign(int slot,int command)
            {
                if (padCapture!=null) return;
                binding=slot;
                PlayerPrefs.SetInt(YuzuKey+"button"+binding,command);
                view.Refresh();
            }
            view.Click(view.remap,()=>
            {
                if (padCapture!=null) { CancelPadCapture(); return; }
                padCapture=_ui.CaptureInput(view,CancelPadCapture);
                editStartFrame=Time.frameCount;
                _ui.ConsumeInput();
                KedUIUtil.ClearFocus();
                view.Refresh();
            });
            AddCleanup(view, CancelPadCapture);
            for(int i=0;i<view.slots.Length;i++)
            {
                int index=PadSlots[i];
                var key=view.slots[i];
                var label=view.buttonNames[i];
                view.Click(key,()=>{if (padCapture==null) {binding=index;view.Refresh();}});
                BindCommandDrop(view, key, command => Assign(index, command));
                view.Watch(() =>
                {
                    bool on=binding==index;
                    label.text=PadLabel(index);
                    SetTile(key,names[Binding(index)],on);
                    if (on) inputFocus=key;
                });
            }
            view.Watch(()=>
            {
                bool editing=padCapture!=null;
                ButtonInteraction.Of(view.remap).ConfirmSound = editing ? UISound.Cancel : UISound.Confirm;
                view.instructions.text=editing ? T("연결할 버튼을 누르세요. 기존 배정과 교환합니다.  Esc 취소","Press a button to swap its assignment.  Esc cancels.")
                    : T("버튼을 선택하고 명령을 누르거나 왼쪽으로 끌어 놓으세요.","Select a slot or drag a command onto it.");
                view.remap.SetAppearance(editing?T("취소","Cancel"):T("물리 버튼 재배정","Rebind button"),
                    editing?"coral":"pearl",editing?YuzuUI.Light:Ink,editing);
                view.heading.text=PadLabel(binding)+"    /    "+T("기능 선택","Assign a command");
            });
            foreach (var tile in view.commands)
            {
                int command=(int)tile.command;
                view.Click(tile.button,()=>Assign(binding,command));
                view.Watch(()=>SetTile(tile.button,names[command],Binding(binding)==command));
                BindCommandDrag(view, tile, names[command], view.ghost.rectTransform, view.ghostText);
            }
        }
    }
}
