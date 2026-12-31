using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Ked.Samples.UI.YuzuUI;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        YuzuHudView hud;
        bool pinned;
        readonly YuzuPopupState quickPopup = new();
        static readonly string[] CommandsEn = {"Pin","Customize","Save","Load","Quick save","Quick load","Settings","Previous choice","Previous scene","Backlog","Previous line","Advance","Auto","Skip","Next scene","Next choice","Flowchart","Volume","Replay voice","Favorite voice","Hide UI","Title screen","Fullscreen","Disabled"};
        static readonly string[] CommandsKo = {"고정","버튼 편집","저장","불러오기","빠른 저장","빠른 로드","설정","이전 선택","이전 장면","대화 기록","이전 줄","다음 줄","자동 진행","건너뛰기","다음 장면","다음 선택","분기표","음량","다시 듣기","음성 보관","창 숨김","타이틀","전체 화면","사용 안 함"};
        string[] Commands => English ? CommandsEn : CommandsKo;

        void ShowHud(bool entering)
        {
            hud ??= _playScreen.GetComponentInChildren<YuzuHudView>(true);
            hud.Initialize();
            hud.Chapter(ChapterLabel(),entering);
            pinned = Flag("pinned",false);
            hud.Pressed += PressHud;
            hud.Hovered += HoverHud;
            AddCleanup(_playScreen, () =>
            {
                hud.Pressed -= PressHud;
                hud.Hovered -= HoverHud;
                if (hud) hud.hint.text="";
                HidePopup();
            });
        }

        void PressHud(YuzuCommand command)
        {
            if (_ui.InputConsumed) return;
            RunHud(command);
            _ui.ConsumeInput();
        }

        void HoverHud(YuzuCommand command, bool over)
        {
            hud.hint.text = over ? ShortcutHint(command) : "";
            quickPopup.Hover(command,over, !pinned && !_launcher.IsPreview && Flag("hover"));
        }

        void HidePopup() => quickPopup.Hide();

        void ShowPopup(YuzuCommand command,bool hover=false)
        {
            var popup=hud.popup;
            var panel=popup.Show(command,HidePopup);
            quickPopup.Open(_ui,_playScreen,hud,command,panel,hover);
            if (command == YuzuCommand.QuickLoad)
            {
                popup.heading.text=T("빠른 기록  /  수동 저장","Quick / Manual");
                var rows = _saves != null && _saves.TryReadSlots(out var slots) ? slots.ToArray() : null;
                for (int i=0;i<popup.slots.Length;i++)
                {
                    int n=i-1;
                    Action load = null;
                    if (n < 0 && Quick?.CanLoad == true) load = () => { HidePopup(); QuickLoad(); };
                    if (n >= 0 && rows != null && n<rows.Length)
                        load = () => {
                            HidePopup();
                            Ask(T("기록을 불러올까요?","Load this save?"),$"No. {n+1:00}",T("불러오기","Load"),
                                async () => {
                                    try { if (!await _saves.LoadAsync(rows[n].Id,CloseAllPanels)) QuickFeedback(T("로드 실패","Load failed")); }
                                    catch (Exception e) { Debug.LogException(e); QuickFeedback(T("로드 실패","Load failed")); }
                                });
                        };
                    popup.ActionButton(popup.slots[i],load);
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
            void RefreshSkip() => popup.skip.SetAppearance(
                OnlyRead ? T("읽은 대사만","Read only") : T("모두 건너뛰기","Skip all"),"pearl",Ink,false);
            RefreshSkip();
            popup.ActionButton(popup.skip,()=>{SetReadOnly(!OnlyRead);RefreshSkip();});
        }

        bool TickHud()
        {
            if (!hud) return false;
            if (_playScreen.ReadingPages is { } pages) pages.WheelUpOpensLog=Flag("wheel");
            bool handled = !_launcher.IsStandPreview && TryShortcut();
            if (handled) _ui.ConsumeInput();
            bool show = !_playScreen.IsHudHidden && !_playScreen.Options.IsShowing && !_launcher.IsStandPreview;
            hud.gameObject.SetActive(show);
            if (!show)
            {
                HidePopup();
                hud.hint.text="";
                return handled;
            }
            if (_ui.HasPanel || _dialog!=null) return handled;
            if (!handled && Input.GetKeyDown(KeyCode.Space)) hud.ButtonFor(YuzuCommand.Advance).Pulse();
            if (!handled && Input.GetKeyDown(KeyCode.R)) hud.ButtonFor(YuzuCommand.PreviousLine).Pulse();
            bool portraits=Flag("portrait");
            var speaker = _playScreen.Dialogue.Name;
            bool badge = portraits && speaker && speaker.isActiveAndEnabled &&
                !string.IsNullOrWhiteSpace(speaker.text) && _playScreen.Dialogue.Group.alpha > .9f &&
                !_playScreen.Dialogue.PortraitVisible;
            _playScreen.Dialogue.EnablePortrait(portraits);
            string mode = Skipping ? "SKIP" : _playbackState.IsAutoMode ? "AUTO" : Features.PlaybackRate<1 ? $"{Features.PlaybackRate:0.##}×" : _launcher.IsPreview ? "PREVIEW"
                : Library?.WasRead == true ? "READ" : "";
            hud.Present(pinned,_playbackState.IsAutoMode,Skipping,Flag("chapter"),badge,
                _audio.Voice?.IsPlaying == true || Features.IsVoiceReplaying,mode);
            if (quickPopup.Tick() is { } request) ShowPopup(request,true);
            return handled;
        }

        bool CanRunHud(YuzuCommand command)
        {
            if (_ui.InputOwner != _playScreen || _dialog != null || _launcher.IsTransitioning ||
                _loadingQuick || !IsPlayRoot || command==YuzuCommand.Disabled) return false;
            if (_playScreen.IsHudHidden) return command==YuzuCommand.HideWindow;
            return !_playScreen.Options.IsShowing || command is YuzuCommand.Settings or
                YuzuCommand.Backlog or YuzuCommand.Flowchart or YuzuCommand.HideWindow;
        }

        void RunHud(YuzuCommand command)
        {
            if (!CanRunHud(command)) return;
            bool closeVolume=command==YuzuCommand.Volume && quickPopup.Current==command && !quickPopup.Hovering;
            HidePopup();
            if (closeVolume) return;
            if (_launcher.IsPreview && command is YuzuCommand.Save or YuzuCommand.Load or YuzuCommand.QuickSave or YuzuCommand.QuickLoad or YuzuCommand.FavoriteVoice)
            {
                QuickFeedback(T("미리보기에서는 기록이 잠깁니다.","Unavailable in preview."));
                return;
            }
            hud.ButtonFor(command)?.Pulse();
            switch (command)
            {
                case YuzuCommand.Pin: pinned = !pinned; FlagSet("pinned",pinned); QuickFeedback(pinned ? "PIN ON" : "PIN OFF"); break;
                case YuzuCommand.Customize: OpenYuzuSettings(7); break;
                case YuzuCommand.Save: if(CanWriteSlot) OpenPlaySave(); else ShowSaveWait(); break;
                case YuzuCommand.Load: OpenLoad(); break;
                case YuzuCommand.QuickSave: QuickSave(); break;
                case YuzuCommand.QuickLoad: QuickLoad(); break;
                case YuzuCommand.Settings: YuzuSettings(); break;
                case YuzuCommand.PreviousChoice: case YuzuCommand.PreviousScene: PreviousNode(command==YuzuCommand.PreviousChoice); break;
                case YuzuCommand.Backlog: OpenBacklog(); break;
                case YuzuCommand.PreviousLine: _controls.Rollback(); break;
                case YuzuCommand.Advance: _controls.Advance(); break;
                case YuzuCommand.Auto: _controls.ToggleAuto(); break;
                case YuzuCommand.Skip: _controls.ToggleSkip(); break;
                case YuzuCommand.NextScene: case YuzuCommand.NextChoice: SkipToBoundary(command==YuzuCommand.NextChoice); break;
                case YuzuCommand.Flowchart: OpenSheet(Sheet.Flow); break;
                case YuzuCommand.Volume: ShowPopup(YuzuCommand.Volume); break;
                case YuzuCommand.ReplayVoice: case YuzuCommand.FavoriteVoice: VoiceAction(command==YuzuCommand.FavoriteVoice); break;
                case YuzuCommand.HideWindow: ToggleSceneOnly(); break;
                case YuzuCommand.Title: HandleTitleClicked(); break;
                case YuzuCommand.Fullscreen: TryDisplay(Screen.fullScreen?1280:Screen.currentResolution.width,
                    Screen.fullScreen?720:Screen.currentResolution.height,!Screen.fullScreen); break;
            }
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
            if (!Library.ToggleFavorite(key)) QuickFeedback(T("저장 실패","Save failed"));
            else QuickFeedback(Library.Favorite(key) ? T("음성 보관됨","Voice added") : T("음성 보관 해제","Voice removed"));
        }
    }
}
