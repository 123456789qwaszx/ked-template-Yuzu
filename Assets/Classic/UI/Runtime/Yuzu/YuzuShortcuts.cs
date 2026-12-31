using System;
using UnityEngine;
using TMPro;
using static Ked.Samples.UI.YuzuUI;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        // The runtime owns Space, A, D, R and T. Ctrl is a hold, not a toggle binding.
        const int DisabledCommand = 23;
        static readonly KeyCode[] PadKeys = { KeyCode.JoystickButton2, KeyCode.JoystickButton3, KeyCode.JoystickButton5 };
        static readonly string[] PadLabels = { "X / 3", "Y / 4", "RB / 6" };
        static readonly KeyCode[] Keys = {
            KeyCode.F2,KeyCode.F3,KeyCode.F5,KeyCode.F6,KeyCode.F7,KeyCode.F8,
            KeyCode.F9,KeyCode.F10,KeyCode.F11,KeyCode.F12,KeyCode.Home,KeyCode.Delete,
            KeyCode.W,KeyCode.L,KeyCode.H,KeyCode.V,KeyCode.N,KeyCode.P,KeyCode.Q,KeyCode.B,KeyCode.S
        };
        static readonly int[] KeyDefaults = {2,3,2,4,13,5,3,21,4,5,17,20,16,9,20,18,14,8,15,7,4};
        readonly int[] shortcuts = new int[Keys.Length];
        int editShortcut = -1;
        int keyboardSlot;
        YuzuButton inputFocus;
        Vector3? gesture;
        int gestureButton;

        void LoadShortcuts()
        {
            for (int i=0;i<Keys.Length;i++)
                shortcuts[i]=ReadCommand("key."+Keys[i],KeyDefaults[i]);
        }

        int ReadCommand(string name, int fallback)
        {
            int value = PlayerPrefs.GetInt(YuzuKey+name,fallback);
            return value is >= 0 and <= DisabledCommand ? value : fallback;
        }

        void EditKey(int index)
        {
            keyboardSlot=editShortcut=index;
            DrawSheet();
        }

        void AssignKey(int command)
        {
            shortcuts[editShortcut]=command;
            PlayerPrefs.SetInt(YuzuKey+"key."+Keys[editShortcut],command);
            editShortcut=-1;
            DrawSheet();
        }

        void InputHeading(string title,float x=110)
        {
            sheet.Stamp("icon-next1",x,184,28,28,Blue);
            sheet.Label(title,x+44,167,665,58,29,TextAlignmentOptions.Left,Ink,true);
        }

        void KeyboardPage()
        {
            var names=Commands;
            if (editShortcut>=0)
            {
                int key=editShortcut;
                InputHeading(Keys[key]+"    /    "+T("기능 선택","Assign a command"));
                sheet.Label(T("현재 배정   ","Current   ")+names[shortcuts[key]],110,227,866,50,23,TextAlignmentOptions.Left,Blue);
                sheet.Key(T("기본값   ","Default   ")+names[KeyDefaults[key]],1080,181,462,69,()=>AssignKey(KeyDefaults[key]));
                sheet.Key(T("취소","Cancel"),1554,181,249,69,()=>BackInYuzu());
                sheet.Stamp("inset",100,286,1720,638);
                for(int i=0;i<Palette.Length;i++)
                {
                    int command=Palette[i];
                    var tile=CommandTile(command,names[command],127+i%6*279,311+i/6*149,268,140,
                        ()=>AssignKey(command),shortcuts[key]==command);
                    if (shortcuts[key]==command) inputFocus=tile;
                }
                return;
            }
            InputHeading(T("키보드 단축키","Keyboard shortcuts"));
            sheet.Label(T("바꿀 키를 직접 누르거나 목록에서 선택하세요.","Press a key below or select it to change its action."),
                709,168,1093,56,22,TextAlignmentOptions.Right,Muted);
            for(int i=0;i<Keys.Length;i++)
            {
                int index=i;
                int command=shortcuts[i];
                float x=105+i/7*578, y=234+i%7*75;
                var row=sheet.Key(names[command],x,y,550,72,()=>EditKey(index),false,23,"tile",
                    command==DisabledCommand?Muted:Ink);
                row.name="Key "+Keys[i];
                var caption=row.GetComponentInChildren<TMP_Text>();
                caption.alignment=TextAlignmentOptions.Left;
                caption.margin=new Vector4(157,0,62,0);
                var chip=sheet.Stamp(command==KeyDefaults[i]?"lagoon":"coral",x+13,y+8,120,54);
                chip.transform.SetParent(row.transform,true);
                var key=sheet.Label(Keys[i].ToString(),x+13,y+8,120,51,22,TextAlignmentOptions.Center,Color.white,true);
                key.transform.SetParent(row.transform,true);
                var icon=sheet.Stamp("icon-"+CommandIcons[command],x+484,y+17,34,34);
                icon.transform.SetParent(row.transform,true);
                row.Decorate(icon);
                if(index==keyboardSlot) inputFocus=row;
            }
            sheet.Stamp("inset",104,778,1709,150);
            sheet.Label(T("고정 키","Fixed keys"),123,797,185,102,24,TextAlignmentOptions.Center,Blue,true);
            sheet.Box(320,801,2,96,Mist,0);
            void Fixed(int i,string key,string action)
            {
                float x=346+i%4*360, y=793+i/4*56;
                sheet.Label(key,x,y,105,53,20,TextAlignmentOptions.Left,Blue,true);
                sheet.Label(action,x+110,y,238,53,21,TextAlignmentOptions.Left);
            }
            Fixed(0,"Ctrl",T("누르는 동안 스킵","Hold to skip"));
            Fixed(1,"Space",names[11]);
            Fixed(2,"A",names[12]);
            Fixed(3,"Shift+V",names[19]);
            Fixed(4,"R",names[10]);
            Fixed(5,"T",T("현재 줄 다시 보기","Replay line"));
            Fixed(6,"D",T("저속 재생","Slow motion"));
            Fixed(7,"Esc",T("메뉴 / 복귀","Menu / back"));
        }

        bool InputSettingsKey()
        {
            if (tab==8 && editShortcut<0)
                for(int i=0;i<Keys.Length;i++)
                    if(Input.GetKeyDown(Keys[i])) { EditKey(i); return true; }
            if (tab==9)
                for(int i=0;i<PadKeys.Length;i++)
                    if(Input.GetKeyDown(PadKeys[i])) { binding=i+1; DrawSheet(); return true; }
            return false;
        }

        internal static int GestureSlot(Vector2 delta, float height)
        {
            if (delta.sqrMagnitude < Mathf.Pow(Mathf.Max(14f, height * .042f),2)) return -1;
            return Mathf.Abs(delta.x)>Mathf.Abs(delta.y) ? (delta.x>0?5:4) : (delta.y>0?6:7);
        }

        void ToggleSceneOnly()
        {
            HidePopup();
            _controls.StopPlaybackModes();
            if (_playScreen.IsHudHidden) _controls.RestoreHud();
            else _playScreen.SetHudHidden(true);
            _lastInputFrame = Time.frameCount;
        }

        static bool ShiftHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        bool TryShortcut()
        {
            if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            {
                gestureButton=Input.GetMouseButtonDown(1)?1:2;
                gesture=Input.mousePosition;
                return true;
            }
            if (gesture.HasValue && Input.GetMouseButtonUp(gestureButton))
            {
                int slot = Flag("gestures") ? GestureSlot(Input.mousePosition-gesture.Value,Screen.height) : -1;
                gesture=null;
                if (gestureButton==1 && slot<0) ToggleSceneOnly();
                else RunHud(Binding(slot<0 ? 0 : slot));
                return true;
            }
            if (Flag("wheel") && Input.mouseScrollDelta.y>0) { RunHud(9); return true; }
            if (Input.GetKeyDown(KeyCode.V) && ShiftHeld)
            {
                RunHud(19);
                return true;
            }
            for(int i=0;i<Keys.Length;i++)
                if(Input.GetKeyDown(Keys[i]))
                {
                    RunHud(shortcuts[i]);
                    return true;
                }
            if (Flag("pad"))
                for(int i=0;i<PadKeys.Length;i++)
                    if(Input.GetKeyDown(PadKeys[i])) { RunHud(Binding(i+1)); return true; }
            return false;
        }
    }
}
