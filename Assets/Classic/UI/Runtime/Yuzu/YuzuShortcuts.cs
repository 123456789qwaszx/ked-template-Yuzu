using System;
using UnityEngine;
using TMPro;
using static Ked.Samples.UI.YuzuUI;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        // The runtime owns Space, Ctrl, A, D, R and T. Reassign only template-owned keys.
        static readonly KeyCode[] Keys = {
            KeyCode.F2,KeyCode.F3,KeyCode.F5,KeyCode.F6,KeyCode.F7,KeyCode.F8,
            KeyCode.F9,KeyCode.F10,KeyCode.F11,KeyCode.F12,KeyCode.Home,KeyCode.Delete,
            KeyCode.W,KeyCode.L,KeyCode.H,KeyCode.V,KeyCode.N,KeyCode.P,KeyCode.Q,KeyCode.B,KeyCode.S
        };
        static readonly int[] KeyDefaults = {2,3,2,4,13,5,3,21,4,5,17,20,16,9,20,18,14,8,15,7,4};
        readonly int[] shortcuts = new int[Keys.Length];
        int editShortcut = -1;
        Vector3? gesture;
        int gestureButton;

        void LoadShortcuts()
        {
            for (int i=0;i<Keys.Length;i++)
                shortcuts[i]=Mathf.Clamp(PlayerPrefs.GetInt(YuzuKey+"key."+Keys[i],KeyDefaults[i]),2,21);
        }

        void KeyboardPage()
        {
            if (editShortcut>=0)
            {
                int key=editShortcut;
                sheet.Label(Keys[key]+"   /   "+T("기능 선택","Assign a command"),110,190,1124,63,30,TextAlignmentOptions.Left);
                sheet.Key(T("취소","Cancel"),1513,183,260,63,()=>{editShortcut=-1;DrawSheet();});
                for(int i=0;i<20;i++)
                {
                    int command=i+2;
                    sheet.Key(Commands[command],125+(i%5)*337,300+i/5*153,313,127,()=>{
                        shortcuts[key]=command;
                        PlayerPrefs.SetInt(YuzuKey+"key."+Keys[key],command);
                        editShortcut=-1;
                        DrawSheet();
                    },shortcuts[key]==command,26);
                }
                return;
            }
            var commands=Commands;
            for(int i=0;i<Keys.Length;i++)
            {
                int index=i;
                float x=105+(i/7)*582, y=191+(i%7)*103;
                sheet.Label(commands[shortcuts[i]],x,y,325,73,24,TextAlignmentOptions.Left);
                sheet.Key(Keys[i].ToString(),x+328,y,202,70,()=>{editShortcut=index;DrawSheet();});
            }

            sheet.Label(T("키를 선택해 동작을 바꿉니다.   Shift + V   음성 보관","Select a key to reassign it.   Shift + V   Favorite voice"),
                111,892,1688,52,21,TextAlignmentOptions.Left,Blue);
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

        bool TryShortcut(bool limited)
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
                else if (!_playScreen.IsHudHidden)
                {
                    int action=Binding(slot<0 ? 0 : slot);
                    if (!limited || action is 6 or 9 or 16 or 20) RunHud(action);
                }
                return true;
            }
            if (_playScreen.IsHudHidden) return false;
            if (Flag("wheel") && Input.mouseScrollDelta.y>0) { RunHud(9); return true; }
            if (!limited && Input.GetKeyDown(KeyCode.V) && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
            {
                RunHud(19);
                return true;
            }
            for(int i=0;i<Keys.Length;i++)
                if(Input.GetKeyDown(Keys[i]) && (!limited || shortcuts[i] is 6 or 9 or 16 or 20))
                {
                    RunHud(shortcuts[i]);
                    return true;
                }
            return false;
        }
    }
}
