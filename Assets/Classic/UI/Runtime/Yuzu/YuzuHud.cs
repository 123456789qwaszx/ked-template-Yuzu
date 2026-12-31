using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        YuzuHudView hud;
        bool pinned;
        readonly YuzuPopupState quickPopup = new();
        string[] Commands => English ? YuzuCommands.English : YuzuCommands.Korean;
        bool customizing;
        YuzuCommand? moving, hovered;

        void ShowHud(bool entering)
        {
            hud ??= _playScreen.GetComponentInChildren<YuzuHudView>(true);
            hud.Initialize();
            hud.ApplyOrder(PlayerPrefs.GetString(YuzuKey+"hudOrder",""));
            if (customizing) CustomizeHud(false);
            moving=hovered=null;
            hud.Chapter(_launcher?.CurrentChapter?.DisplayName,entering);
            pinned = Flag("pinned",false);
            hud.Pressed += PressHud;
            hud.Hovered += HoverHud;
            AddCleanup(_playScreen, () =>
            {
                hud.Pressed -= PressHud;
                hud.Hovered -= HoverHud;
                if (hud) hud.HideHint();
                if (_playScreen) _playScreen.SuppressNextMarker(false);
                HidePopup();
            });
        }

        void PressHud(YuzuCommand command)
        {
            if (_ui.InputConsumed) return;
            if (customizing && command!=YuzuCommand.Customize)
            {
                if (command==YuzuCommand.Pin) return;
                if (moving.HasValue)
                {
                    hud.ButtonFor(moving.Value).SetLatched(false);
                    PlayerPrefs.SetString(YuzuKey+"hudOrder",hud.Swap(moving.Value,command));
                    moving=null;
                }
                else { moving=command; hud.ButtonFor(command).SetLatched(true); }
            }
            else RunHud(command);
            _ui.ConsumeInput();
        }

        void HoverHud(YuzuCommand command, bool over)
        {
            if (over)
            {
                hovered=command;
                if (!customizing && !quickPopup.Current.HasValue && Flag("hints"))
                    hud.ShowHint(command,ShortcutHint(command));
            }
            else if (hovered==command)
            {
                hovered=null;
                hud.HideHint();
            }
            if (customizing) return;
            quickPopup.Hover(command,over, !pinned && !_launcher.IsPreview && Flag("hover"));
        }

        void HidePopup() => quickPopup.Hide();

        void ShowPopup(YuzuCommand command,bool hover=false)
        {
            hud.HideHint();
            var popup=hud.popup;
            var panel=popup.Show(command,HidePopup,hud.ButtonFor(command));
            quickPopup.Open(_ui,_playScreen,hud,command,panel,hover);
            if (command is YuzuCommand.Save or YuzuCommand.FavoriteVoice)
            {
                var secondary=command==YuzuCommand.Save ? YuzuCommand.DirectSave : YuzuCommand.VoiceList;
                popup.alternate.SetLabel(ShortcutHint(secondary));
                popup.ActionButton(popup.alternate,()=>RunHud(secondary));
                return;
            }
            if (command == YuzuCommand.QuickLoad)
            {
                var rows=Quick?.Entries();
                popup.heading.text=rows?.Any(e=>e != null)==true
                    ? T("빠른 기록  /  최신순","Quick saves  /  Newest first")
                    : T("빠른 기록이 없습니다.","No quick saves yet.");
                for (int i=0;i<popup.slots.Length;i++)
                {
                    int slot=i;
                    string key=rows?.ElementAtOrDefault(i)?.DataKey;
                    popup.ActionButton(popup.slots[i],key==null ? null : ()=>
                    {
                        HidePopup();
                        ConfirmQuickLoad(null,slot,key);
                    });
                }
                return;
            }
            if (command==YuzuCommand.Volume)
            {
                for(int i=0;i<4;i++)
                {
                    var channel=SoundChannel(i);
                    popup.Range(popup.volume[i],channel.name,channel.value,v=>HandleVolumeChanged(channel.channel,v));
                }
                return;
            }
            popup.Range(popup.speed,T("글자 속도","Text speed"),SettingsValues.TypeSpeed,HandleTypeSpeedChanged,"0");
            popup.Range(popup.delay,T("자동 대기","Auto delay"),SettingsValues.AutoDelay,HandleAutoDelayChanged,"0.0");
            popup.Range(popup.opacity,T("창 불투명도","Window opacity"),SettingsValues.BoxOpacity,HandleBoxOpacityChanged);
            void Policy(bool value)
            {
                SetReadOnly(value);
                RefreshSkip();
            }
            void RefreshSkip()
            {
                popup.skip.SetLabel(T("읽은 대사만","Read only"));
                popup.all.SetLabel(T("모두","All text"));
                popup.skip.SetLatched(OnlyRead);
                popup.all.SetLatched(!OnlyRead);
            }
            RefreshSkip();
            popup.ActionButton(popup.skip,()=>Policy(true));
            popup.ActionButton(popup.all,()=>Policy(false));
        }

        void SuspendHud()
        {
            if (!hud || !hud.gameObject.activeSelf) return;
            hovered=null;
            hud.HideHint();
            hud.ShowControls(false);
            hud.ShowVoice(false,0);
            hud.gameObject.SetActive(false);
            _playScreen.SuppressNextMarker(true);
        }

        bool TickHud()
        {
            if (!hud) return false;
            if (_playScreen.ReadingPages is { } pages) pages.WheelUpOpensLog=Flag("wheel");
            bool handled = !_launcher.IsStandPreview && !customizing && TryShortcut();
            if (handled) _ui.ConsumeInput();
            if (_playScreen.IsHudHidden || _playScreen.Options.IsShowing || _launcher.IsStandPreview ||
                _ui.HasPanel || _dialog != null)
            {
                HidePopup();
                SuspendHud();
                return handled;
            }
            hud.gameObject.SetActive(true);
            bool nearBottom = hud.NearBottom(Input.mousePosition);
            bool controlsVisible = nearBottom || quickPopup.Current.HasValue;
            hud.ShowControls(controlsVisible);
            if (!controlsVisible) hovered = null;
            if (!nearBottom && !quickPopup.Current.HasValue && quickPopup.Pending.HasValue) HidePopup();
            float progress=0;
            bool playing=_audio.Voice?.TryGetProgress(out progress)==true;
            hud.ShowVoice(playing,progress);
            if (customizing)
            {
                _playScreen.SuppressNextMarker(true);
                hud.ShowMode(moving==null ? T("바꿀 버튼 선택","Select a button") : T("교환할 버튼 선택","Select destination"),true);
                return handled;
            }
            hud.ButtonFor(YuzuCommand.ReverseSkip).SetLatched(repeatingReverse);
            bool writable=!_launcher.IsPreview && ReadingReady;
            hud.ButtonFor(YuzuCommand.Save).SetAvailable(writable);
            hud.ButtonFor(YuzuCommand.QuickSave).SetAvailable(writable);
            hud.ButtonFor(YuzuCommand.Load).SetAvailable(!_launcher.IsPreview);
            hud.ButtonFor(YuzuCommand.QuickLoad).SetAvailable(!_launcher.IsPreview);
            var entries=Features.Backlogs;
            bool voiced=entries.Count>0 && Features.CanReplayVoice(entries[entries.Count-1]);
            hud.ButtonFor(YuzuCommand.ReplayVoice).SetAvailable(voiced);
            hud.ButtonFor(YuzuCommand.FavoriteVoice).SetAvailable(voiced && !_launcher.IsPreview);
            hud.ButtonFor(YuzuCommand.PreviousLine).SetAvailable(_controls.CanRewind);
            hud.ButtonFor(YuzuCommand.ReverseSkip).SetAvailable(_controls.CanRewind || repeatingReverse);
            bool portraits=Flag("portrait");
            _playScreen.EnablePortraits(portraits);
            string mode = repeatingReverse ? "REW" : Skipping ? "SKIP" : _playbackState.IsAutoMode ? "AUTO" : Features.PlaybackRate<1 ? $"{Features.PlaybackRate:0.##}×" : _launcher.IsPreview ? "PREVIEW"
                : Library?.WasRead == true ? "READ" : "";
            bool running = repeatingReverse || Skipping || _playbackState.IsAutoMode;
            hud.Present(pinned,_playbackState.IsAutoMode,Skipping,Flag("chapter"));
            hud.ShowMode(pinned ? "PIN   " + mode : mode,running);
            bool wasHovering=quickPopup.Hovering;
            if (quickPopup.Tick() is { } request) ShowPopup(request,true);
            else if (wasHovering && !quickPopup.Current.HasValue && hovered is { } next && Flag("hints"))
                hud.ShowHint(next,ShortcutHint(next));
            _playScreen.SuppressNextMarker(running || quickPopup.Current.HasValue || hud.HintVisible);
            return handled;
        }

        bool CanRunHud(YuzuCommand command)
        {
            if (_ui.InputOwner != _playScreen || _dialog != null || _launcher.IsTransitioning ||
                _loadingQuick || !IsPlayRoot || command==YuzuCommand.Disabled) return false;
            if (_playScreen.IsHudHidden) return command is YuzuCommand.HideWindow or YuzuCommand.RightClick or YuzuCommand.Cancel;
            return !_playScreen.Options.IsShowing || command is YuzuCommand.Settings or
                YuzuCommand.Backlog or YuzuCommand.Flowchart or YuzuCommand.HideWindow or YuzuCommand.LogUp or
                YuzuCommand.Advance or YuzuCommand.LeftClick or YuzuCommand.Cancel;
        }

        void RunHud(YuzuCommand command,bool fromKey=false)
        {
            if (!CanRunHud(command)) return;
            if (_playScreen.Options.IsShowing && command is YuzuCommand.Advance or YuzuCommand.LeftClick)
            {
                _playScreen.ConfirmFocusedOption();
                return;
            }
            if (command!=YuzuCommand.ReverseSkip) repeatingReverse=false;
            if (command==YuzuCommand.Cancel) { HandleCancel(); return; }
            bool closeVolume=command==YuzuCommand.Volume && quickPopup.Current==command && !quickPopup.Hovering;
            HidePopup();
            if (closeVolume) return;
            if (_launcher.IsPreview && command is YuzuCommand.DirectSave or YuzuCommand.Save or YuzuCommand.Load or YuzuCommand.QuickSave or YuzuCommand.QuickLoad or YuzuCommand.FavoriteVoice)
            {
                QuickFeedback(T("미리보기에서는 기록이 잠깁니다.","Unavailable in preview."));
                return;
            }
            hud.ButtonFor(command)?.Pulse();
            switch (command)
            {
                case YuzuCommand.Pin: pinned = !pinned; FlagSet("pinned",pinned); QuickFeedback(pinned ? "PIN ON" : "PIN OFF"); break;
                case YuzuCommand.Customize: CustomizeHud(!customizing); break;
                case YuzuCommand.DirectSave: DirectSave(); break;
                case YuzuCommand.LogUp: OpenBacklog(); break;
                case YuzuCommand.LogDown: break; // Scroll only while the backlog is open.
                case YuzuCommand.ReverseSkip: StartReverse(fromKey); break;
                case YuzuCommand.VoiceList: OpenSheet(StorySection.Extra,3); break;
                case YuzuCommand.LeftClick: _controls.Advance(); break;
                case YuzuCommand.RightClick: ToggleSceneOnly(); break;
                case YuzuCommand.Minimize: MinimizeWindow(); break;
                case YuzuCommand.Save: if(CanWriteSlot) OpenPlaySave(); else ShowSaveWait(); break;
                case YuzuCommand.Load: OpenLoad(); break;
                case YuzuCommand.QuickSave: QuickSave(); break;
                case YuzuCommand.QuickLoad: QuickLoad(); break;
                case YuzuCommand.Settings: YuzuSettings(); break;
                case YuzuCommand.PreviousChoice: case YuzuCommand.PreviousScene: PreviousNode(command==YuzuCommand.PreviousChoice); break;
                case YuzuCommand.Backlog: OpenBacklog(); break;
                case YuzuCommand.PreviousLine:
                    if (_controls.CanRewind) _controls.Rollback();
                    else QuickFeedback(T("이전 위치가 없습니다.","No earlier location."));
                    break;
                case YuzuCommand.Advance: _controls.Advance(); break;
                case YuzuCommand.Auto: _controls.ToggleAuto(); break;
                case YuzuCommand.Skip: _controls.ToggleSkip(); break;
                case YuzuCommand.NextScene: case YuzuCommand.NextChoice: SkipToBoundary(command==YuzuCommand.NextChoice); break;
                case YuzuCommand.Flowchart: OpenSheet(StorySection.Flow); break;
                case YuzuCommand.Volume: ShowPopup(YuzuCommand.Volume); break;
                case YuzuCommand.ReplayVoice: case YuzuCommand.FavoriteVoice: VoiceAction(command==YuzuCommand.FavoriteVoice); break;
                case YuzuCommand.HideWindow: ToggleSceneOnly(); break;
                case YuzuCommand.Title: HandleTitleClicked(); break;
                case YuzuCommand.Resolution: OpenYuzuSettings(1); break;
                case YuzuCommand.Fullscreen: TryDisplay(Screen.fullScreen?1280:Screen.currentResolution.width,
                    Screen.fullScreen?720:Screen.currentResolution.height,!Screen.fullScreen); break;
            }
        }

        void CustomizeHud(bool on)
        {
            if (on)
            {
                _controls.StopPlaybackModes();
                foreach (var control in hud.controls) control.button.SetAvailable(true);
            }
            if (moving.HasValue) hud.ButtonFor(moving.Value).SetLatched(false);
            moving=null;
            hud.ButtonFor(YuzuCommand.Customize).SetLatched(on);
            hud.HideHint();
            customizing=on;
            if (!on) PlayerPrefs.Save();
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr GetActiveWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr window,int mode);
#endif
        void MinimizeWindow()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var window=GetActiveWindow();
            if (window!=IntPtr.Zero) ShowWindow(window,6);
#else
            QuickFeedback(T("Windows 플레이어 전용입니다.","Windows player only."));
#endif
        }

        void VoiceAction(bool favorite)
        {
            var entry = Features.Backlogs.LastOrDefault();
            if (string.IsNullOrEmpty(entry.voiceKey) || !Features.CanReplayVoice(entry))
            {
                QuickFeedback(T("이 대사에는 음성이 없습니다.","No voice for this line."));
                return;
            }
            if (!favorite) { Features.ReplayVoice(entry); return; }
            string key = "voice:"+entry.lineId;
            void Toggle()
            {
                if (!Library.ToggleFavorite(key)) QuickFeedback(T("저장 실패","Save failed"));
                else QuickFeedback(Library.Favorite(key) ? T("음성 보관됨","Voice added") : T("음성 보관 해제","Voice removed"));
            }
            if (Flag("confirmFavorite",false))
                Ask(T("음성 즐겨찾기를 변경할까요?","Toggle favorite voice?"),entry.rawText,T("변경","Change"),Toggle);
            else Toggle();
        }
    }
}
