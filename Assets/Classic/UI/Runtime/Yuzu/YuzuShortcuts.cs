using System;
using UnityEngine;
using System.Linq;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        const int DisabledCommand = (int)YuzuCommand.Disabled;
        static int[] PadSlots => YuzuCommands.PadSlots;
        static string[] PadLabels => YuzuCommands.PadLabels;
        readonly int[] physicalButtons = new int[YuzuCommands.PadSlots.Length];
        int PadIndex(int slot) => Array.IndexOf(PadSlots,slot);
        string PadLabel(int slot) => PadLabels[Array.IndexOf(YuzuCommands.PadButtons,physicalButtons[PadIndex(slot)])];
        IDisposable padCapture;
        bool repeatingReverse, reverseFromKey;
        float nextReverse;
        long lastReverseIndex;
        YuzuBindings keymap;
        IDisposable editingKey;
        YuzuCommand editingCommand;
        int editingSlot, editStartFrame;
        Vector3? gesture;
        int gestureButton;
        static bool ShiftHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        void LoadShortcuts()
        {
            keymap = new YuzuBindings(YuzuKey);
            RefreshMenuShortcuts();
            YuzuButton.MotionEnabled=Flag("motion");
            ApplySkipRate();
            for(int i=0;i<PadSlots.Length;i++)
                physicalButtons[i]=PlayerPrefs.GetInt(YuzuKey+"padKey"+PadSlots[i],YuzuCommands.PadButtons[i]);
            if (!physicalButtons.OrderBy(v=>v).SequenceEqual(YuzuCommands.PadButtons.OrderBy(v=>v)))
                YuzuCommands.PadButtons.CopyTo(physicalButtons,0);
        }

        static bool PadPressed(int number,bool held=false)
        {
#if ENABLE_INPUT_SYSTEM
            var pad=UnityEngine.InputSystem.Gamepad.current;
            if (pad!=null)
            {
                var button=number switch
                {
                    0=>pad.buttonSouth, 1=>pad.buttonEast, 2=>pad.buttonWest, 3=>pad.buttonNorth,
                    4=>pad.leftShoulder, 5=>pad.rightShoulder, 6=>pad.selectButton, 7=>pad.startButton,
                    8=>pad.leftStickButton, 9=>pad.rightStickButton, 10=>pad.leftTrigger, _=>pad.rightTrigger
                };
                return held ? button.isPressed : button.wasPressedThisFrame;
            }
#endif
            var key=(KeyCode)((int)KeyCode.JoystickButton0+number);
            return held ? Input.GetKey(key) : Input.GetKeyDown(key);
        }

        void CancelPadCapture()
        {
            if (padCapture == null) return;
            padCapture.Dispose();
            padCapture = null;
            if (settingsPage is not YuzuGamepadPage view || !view) return;
            view.Refresh();
            if (view.isActiveAndEnabled && _ui.InputOwner == view)
                KedUIUtil.Focus(view.remap);
        }

        void RemapPad(int number)
        {
            int current=PadIndex(binding), other=Array.IndexOf(physicalButtons,number);
            if (current<0 || other<0) return;
            physicalButtons[other]=physicalButtons[current];
            physicalButtons[current]=number;
            for(int i=0;i<PadSlots.Length;i++)
                PlayerPrefs.SetInt(YuzuKey+"padKey"+PadSlots[i],physicalButtons[i]);
            CancelPadCapture();
        }

        bool Held(YuzuCommand command)
        {
            if (keymap==null || !Application.isFocused) return false;
            var keys=keymap.Row(command);
            for(int i=0;i<keys.Count;i++)
            {
                var c=keys[i];
                if (c.Key==KeyCode.LeftControl)
                {
                    if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) return true;
                }
                else if (c.Key!=KeyCode.None && !UnsupportedModifier && c.Shift==ShiftHeld && Input.GetKey(c.Key)) return true;
            }
            if (Flag("pad"))
                for(int i=0;i<PadSlots.Length;i++)
                    if (PadPressed(physicalButtons[i],true) && Binding(PadSlots[i])==(int)command) return true;
            return false;
        }

        int ReadCommand(string name,int fallback)
        {
            int value=PlayerPrefs.GetInt(YuzuKey+name,fallback);
            return value is >=0 and <=(int)YuzuCommand.RightClick ? value : fallback;
        }

        string ShortcutHint(YuzuCommand id)
        {
            var keys=keymap.Row(id).Where(c=>c.Key!=KeyCode.None).Select(c=>c.Label);
            if (id==YuzuCommand.Skip)
                keys=keymap.Row(YuzuCommand.HoldSkip).Where(c=>c.Key!=KeyCode.None)
                    .Select(c=>c.Label+T(" 유지"," hold")).Concat(keys);
            string hint=string.Join(" / ",keys);
            return Commands[(int)id] + (hint.Length==0 ? "" : "\n"+hint);
        }

        string KeyboardGuide => T("칸을 선택하고 키를 누르세요.  Shift 조합 가능  ·  Backspace 해제  ·  Esc 취소",
            "Select a slot and press a key.  Shift combinations supported  ·  Backspace clears  ·  Esc cancels");

        void BindKeyboard(YuzuKeyboardPage keyboard)
        {
            AddBinding(keyboard, p=>p.Edit+=EditKey, p=>p.Edit-=EditKey);
            AddBinding(keyboard, p=>p.More+=EditExtraKey, p=>p.More-=EditExtraKey);
            keyboard.instructions.text=KeyboardGuide;
            keyboard.reserved[0].text=T("짙은 배경의 키는 고정","Dark keys are fixed");
            keyboard.reserved[1].text="Space  ·  Home  ·  End";
            keyboard.reserved[2].text="Insert  ·  Delete  ·  Shift+";
            for(int i=0;i<keyboard.legacy.Length;i++)
            {
                var id=YuzuCommands.LegacyKeyboard[i];
                var clear = keyboard.legacy[i];
                keyboard.Click(clear,()=>
                {
                    CancelKeyEdit();
                    var row=keymap.Row(id);
                    for(int slot=0;slot<row.Count;slot++)
                        if (row[slot].Key!=KeyCode.None) { keymap.TryAssign(id,slot,default);break; }
                    RefreshKeyboard(keyboard);
                    KedUIUtil.Focus(clear.gameObject.activeSelf ? clear : keyboard.rows[0].first);
                });
            }
            RefreshKeyboard(keyboard);
            inputFocus=keyboard.rows[0].first;
            AddCleanup(keyboard,CancelKeyEdit);
        }

        void RefreshKeyboard(YuzuKeyboardPage keyboard)
        {
            for(int i=0;i<keyboard.legacy.Length;i++)
            {
                var id=YuzuCommands.LegacyKeyboard[i];
                var first=keymap.Row(id).FirstOrDefault(k=>k.Key!=KeyCode.None);
                keyboard.legacy[i].gameObject.SetActive(first.Key!=KeyCode.None);
                keyboard.legacy[i].SetAppearance(Commands[(int)id]+"  "+first.Label+T(" 해제"," Clear"),"pearl",YuzuUI.Ink,false);
            }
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
            if (YuzuBindings.Fixed(keymap.Row(id)[slot].Key))
            {
                keyboard.instructions.text=T("고정 키입니다. 다른 칸을 선택하세요.","Fixed key. Select another slot.");
                return;
            }
            keyboard.ClearConflict();
            editingKey = _ui.CaptureInput(keyboard, CancelKeyEdit);
            _ui.ConsumeInput();
            editStartFrame = Time.frameCount;
            editingCommand = id;
            editingSlot = slot;
            keyboard.PresentRow(id, Commands[(int)id], keymap,slot,slot);
            var current=keymap.Row(id)[slot];
            string label=Commands[(int)id]+"   /   "+(current.Key==KeyCode.None ? "—" : current.Label);
            keyboard.instructions.text=label+T("     새 키 입력   ·   Backspace 해제   ·   Esc 취소",
                "     Press a key   ·   Backspace clears   ·   Esc cancels");
            KedUIUtil.ClearFocus();
        }

        void CancelKeyEdit()
        {
            if (editingKey==null) return;
            editingKey.Dispose();
            editingKey = null;
            if (settingsPage is not YuzuKeyboardPage keyboard || !keyboard) return;
            keyboard.ClearConflict();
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
                UIAudio.Play(UISound.Denied);
                var conflict=keymap.Resolve(chord);
                keyboard.HighlightConflict(conflict);
                keyboard.instructions.text=chord.Label+"  ·  "+(conflict==YuzuCommand.Disabled
                    ? T("고정된 키입니다.","Reserved key.")
                    : Commands[(int)conflict]+T("에 배정되어 있습니다. 먼저 해제하세요."," already uses this key. Clear it first."));
                return false;
            }
            RefreshMenuShortcuts();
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
            if (!UnsupportedModifier)
                foreach (var key in YuzuBindings.Keys)
                    if (Input.GetKeyDown(key)) { AssignKey(new YuzuBindings.Chord(key,ShiftHeld)); return true; }
            if (!Input.GetKeyDown(KeyCode.LeftShift) && !Input.GetKeyDown(KeyCode.RightShift) && !Input.GetMouseButtonDown(0))
                ((YuzuKeyboardPage)settingsPage).instructions.text=T("사용할 수 없는 키입니다. 다른 키를 누르세요.","Unavailable key. Press another key.");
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
            if (quickPopup.Dragging) return false;
            if (_playScreen.Options.IsShowing && !_playScreen.IsHudHidden) HidePopup();
            if (Input.GetMouseButtonDown(1) && hovered is { } cmd && !Flag("hover") && !_launcher.IsPreview &&
                cmd is YuzuCommand.Save or YuzuCommand.Settings or YuzuCommand.Volume or YuzuCommand.QuickLoad or YuzuCommand.FavoriteVoice)
            {
                gesture=null;
                if (quickPopup.Current==cmd) HidePopup();
                else ShowPopup(cmd);
                return true;
            }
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
            if (Flag("wheel") && Input.mouseScrollDelta.y > 0 &&
                _playScreen.Messenger?.CanScrollAt(Input.mousePosition) != true)
            {
                RunHud(YuzuCommand.Backlog);
                return true;
            }
            var command=PressedCommand();
            if (command==YuzuCommand.Disabled || command==YuzuCommand.HoldSkip) return false;
            if (_playScreen.IsHudHidden && command==YuzuCommand.Advance) _controls.RestoreHud();
            else if (command==YuzuCommand.Advance && KedUIUtil.CurrentFocus() is { } focused &&
                focused.transform.IsChildOf(hud.popup.transform)) return false;
            else RunHud(command, true);
            return true;
        }

        static bool UnsupportedModifier => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
            Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) ||
            Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);

        YuzuCommand PressedCommand()
        {
            var command = PressedKeyboardCommand();
            return command != YuzuCommand.Disabled ? command : PressedPadCommand();
        }

        YuzuCommand PressedKeyboardCommand()
        {
            // At a choice Ctrl may still be held. Only an explicit confirm passes through it.
            bool confirming=IsPlayRoot && !_ui.HasPanel && _playScreen.Options.IsShowing &&
                (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
            if (Input.anyKeyDown && (!UnsupportedModifier || confirming))
                foreach(var key in YuzuBindings.Keys)
                {
                    if (!Input.GetKeyDown(key) || key==KeyCode.LeftControl) continue;
                    var command=keymap.Resolve(new YuzuBindings.Chord(key,ShiftHeld));
                    if (command!=YuzuCommand.Disabled && (!confirming || command==YuzuCommand.Advance)) return command;
                }
            return YuzuCommand.Disabled;
        }

        YuzuCommand PressedPadCommand()
        {
            if (Flag("pad"))
                for(int i=0;i<PadSlots.Length;i++)
                    if(PadPressed(physicalButtons[i])) return (YuzuCommand)Binding(PadSlots[i]);
            return YuzuCommand.Disabled;
        }

        void StartReverse(bool fromKey)
        {
            if (repeatingReverse) { repeatingReverse=false; return; }
            if (!_controls.CanRewind) { QuickFeedback(T("이전 위치가 없습니다.","No earlier location.")); return; }
            _controls.StopPlaybackModes();
            repeatingReverse=true;
            reverseFromKey=fromKey;
            lastReverseIndex=_runtime.Unit.LastHistoryIndex;
            nextReverse=Time.unscaledTime+.32f;
            _controls.Rollback();
        }

        void TickReverse()
        {
            if (!repeatingReverse) return;
            if (_ui.HasPanel || _dialog!=null || !IsPlayRoot || _playScreen.IsHudHidden ||
                _playScreen.Options.IsShowing || !Application.isFocused || (reverseFromKey && !Held(YuzuCommand.ReverseSkip)))
            {
                repeatingReverse=false;
                return;
            }
            if (_controls.Rewinding || _launcher.IsTransitioning || _runtime.Unit.IsSeeking ||
                Time.unscaledTime<nextReverse) return;
            if (!_controls.CanRewind || _runtime.Unit.LastHistoryIndex>=lastReverseIndex)
            {
                repeatingReverse=false;
                return;
            }
            lastReverseIndex=_runtime.Unit.LastHistoryIndex;
            nextReverse=Time.unscaledTime+.14f;
            _controls.Rollback();
        }
    }
}
