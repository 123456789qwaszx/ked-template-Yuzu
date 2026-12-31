using System;
using UnityEngine;
using System.Linq;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        const int DisabledCommand = (int)YuzuCommand.Disabled;
        static readonly KeyCode[] PadKeys = { KeyCode.JoystickButton2, KeyCode.JoystickButton3, KeyCode.JoystickButton5 };
        static readonly string[] PadLabels = { "X / 3", "Y / 4", "RB / 6" };
        YuzuBindings keymap;
        IDisposable editingKey;
        YuzuCommand editingCommand;
        int editingSlot, editStartFrame;
        Vector3? gesture;
        int gestureButton;
        static bool ShiftHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        void LoadShortcuts() => keymap = new YuzuBindings(YuzuKey);

        int ReadCommand(string name,int fallback)
        {
            int value=PlayerPrefs.GetInt(YuzuKey+name,fallback);
            return value is >=0 and <=DisabledCommand ? value : fallback;
        }

        string ShortcutHint(YuzuCommand id)
        {
            var fixedKey=id switch {
                YuzuCommand.PreviousLine=>"R", YuzuCommand.Advance=>"Space",
                YuzuCommand.Auto=>"A", YuzuCommand.Skip=>T("Ctrl 유지","Hold Ctrl"),
                YuzuCommand.FavoriteVoice=>"Shift+V", _=>""
            };
            var keys = keymap.Row(id).Where(k=>k.Key!=KeyCode.None).Select(k=>k.ToString());
            string hint = string.Join(" / ",keys.Prepend(fixedKey).Where(k=>k.Length>0));
            return Commands[(int)id] + (hint.Length==0 ? "" : "\n"+hint);
        }

        string KeyboardGuide => T("칸을 선택하고 키를 누르세요.  Shift 조합 가능  ·  Backspace 해제  ·  Esc 취소",
            "Select a slot and press a key.  Shift combinations supported  ·  Backspace clears  ·  Esc cancels");

        void BindKeyboard(YuzuKeyboardPage keyboard)
        {
            AddBinding(keyboard, p=>p.Edit+=EditKey, p=>p.Edit-=EditKey);
            AddBinding(keyboard, p=>p.More+=EditExtraKey, p=>p.More-=EditExtraKey);
            keyboard.instructions.text=KeyboardGuide;
            keyboard.reserved[0].text=T("Ctrl 유지   ·   스킵      A   ·   자동","Ctrl hold  ·  Skip       A  ·  Auto");
            keyboard.reserved[1].text=T("Space   ·   진행      R   ·   한 줄 뒤로","Space  ·  Advance       R  ·  Back");
            keyboard.reserved[2].text=T("T   ·   현재 줄 재생      D   ·   저속","T  ·  Replay line       D  ·  Slow");
            keyboard.reserved[3].text=T("Shift+V   ·   음성 보관      Esc   ·   복귀","Shift+V  ·  Favorite       Esc  ·  Back");
            RefreshKeyboard(keyboard);
            inputFocus=keyboard.rows[0].first;
            AddCleanup(keyboard,CancelKeyEdit);
        }

        void RefreshKeyboard(YuzuKeyboardPage keyboard)
        {
            foreach(var row in keyboard.rows)
                keyboard.PresentRow(row.command,Commands[(int)row.command],keymap);
        }

        void EditExtraKey(YuzuCommand id)
        {
            int slot=editingKey!=null && editingCommand==id && editingSlot>=2 ? editingSlot+1 : 2;
            if (slot>=keymap.Row(id).Count) slot=2;
            EditKey(id,slot);
        }

        void EditKey(YuzuCommand id, int slot)
        {
            if (settingsPage is not YuzuKeyboardPage keyboard || _dialog != null || _ui.InputOwner != keyboard) return;
            CancelKeyEdit();
            editingKey = _ui.CaptureInput(keyboard, CancelKeyEdit);
            _ui.ConsumeInput();
            editStartFrame = Time.frameCount;
            editingCommand = id;
            editingSlot = slot;
            keyboard.PresentRow(id, Commands[(int)id], keymap,slot,slot);
            var current=keymap.Row(id)[slot];
            string label=Commands[(int)id]+"   /   "+(current.Key==KeyCode.None ? "—" : current.ToString());
            keyboard.instructions.text=label+T("     새 키 입력   ·   Backspace 해제   ·   Esc 취소",
                "     Press a key   ·   Backspace clears   ·   Esc cancels");
            KedUIUtil.ClearFocus();
        }

        void CancelKeyEdit()
        {
            if (editingKey==null) return;
            editingKey.Dispose();
            editingKey=null;
            if (settingsPage is not YuzuKeyboardPage keyboard || !keyboard) return;
            keyboard.PresentRow(editingCommand, Commands[(int)editingCommand], keymap,-1,editingSlot);
            keyboard.instructions.text=KeyboardGuide;
            var key=keyboard.KeyButton(editingCommand,editingSlot);
            if (keyboard.isActiveAndEnabled && _ui.InputOwner==keyboard)
                KedUIUtil.Focus(key.gameObject.activeSelf ? key : keyboard.KeyButton(editingCommand,0));
        }

        bool AssignKey(YuzuBindings.Chord chord)
        {
            if (editingKey==null || settingsPage is not YuzuKeyboardPage keyboard) return false;
            _ui.ConsumeInput();
            if (!keymap.TryAssign(editingCommand,editingSlot,chord))
            {
                var conflict=keymap.Resolve(chord);
                keyboard.instructions.text=chord+"  ·  "+(conflict==YuzuCommand.Disabled
                    ? T("고정된 키입니다.","Reserved key.")
                    : Commands[(int)conflict]+T("에 배정되어 있습니다. 먼저 해제하세요."," already uses this key. Clear it first."));
                return false;
            }
            CancelKeyEdit();
            return true;
        }

        bool ReadKeyEdit()
        {
            if (Time.frameCount==editStartFrame) return true;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
                return _ui.CancelCapturedInput();
            if (Input.GetKeyDown(KeyCode.Backspace)) { AssignKey(default); return true; }
            if (!Input.anyKeyDown) return true;
            foreach (var key in YuzuBindings.Keys)
                if (Input.GetKeyDown(key)) { AssignKey(new YuzuBindings.Chord(key,ShiftHeld)); return true; }
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.R) ||
                Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.Space))
                ((YuzuKeyboardPage)settingsPage).instructions.text=T("고정된 키입니다. 다른 키를 누르세요.","Reserved key. Press another key.");
            return true;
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
                else RunHud((YuzuCommand)Binding(slot<0 ? 0 : slot));
                return true;
            }
            if (Flag("wheel") && Input.mouseScrollDelta.y>0) { RunHud(YuzuCommand.Backlog); return true; }
            if (Input.GetKeyDown(KeyCode.V) && ShiftHeld)
            {
                RunHud(YuzuCommand.FavoriteVoice);
                return true;
            }
            if (Input.anyKeyDown)
                foreach(var key in YuzuBindings.Keys)
                {
                    if (!Input.GetKeyDown(key)) continue;
                    var command=keymap.Resolve(new YuzuBindings.Chord(key,ShiftHeld));
                    if (command==YuzuCommand.Disabled && ShiftHeld)
                        command=keymap.Resolve(new YuzuBindings.Chord(key));
                    if (command==YuzuCommand.Disabled) continue;
                    RunHud(command);
                    return true;
                }
            if (Flag("pad"))
                for(int i=0;i<PadKeys.Length;i++)
                    if(Input.GetKeyDown(PadKeys[i])) { RunHud((YuzuCommand)Binding(i+1)); return true; }
            return false;
        }
    }
}
