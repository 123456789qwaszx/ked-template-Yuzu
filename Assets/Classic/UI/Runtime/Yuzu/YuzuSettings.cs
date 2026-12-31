using System;
using System.Linq;
using Choice = Ked.Samples.UI.YuzuSettingsPage.Choice;
using UnityEngine;
using static Ked.Samples.UI.YuzuUI;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        static readonly int[] Defaults = { 6,9,12,13,10,13,12,2 };
        int Binding(int i) => ReadCommand("button"+i,Defaults[i]);
        int settingsTab, voicePage;
        YuzuSettingsPanel settingsPanel;
        YuzuSettingsPage settingsPage;
        int binding=1;
        YuzuButton inputFocus;

        void YuzuSettings() => OpenYuzuSettings(0);

        void OpenYuzuSettings(int initialTab)
        {
            StopFastForward();
            HidePopup();
            if (IsPlayRoot) _controls.StopPlaybackModes();
            PushPanel<YuzuSettingsPanel>(panel =>
            {
                Unbind(panel);
                settingsPanel = panel;
                AddBinding(panel, p=>p.Tab+=SelectSettingsPage, p=>p.Tab-=SelectSettingsPage);
                AddBinding(panel, p=>p.Back+=ReturnFromSettings, p=>p.Back-=ReturnFromSettings);
                AddBinding(panel, p=>p.ResetAll+=RequestResetAll, p=>p.ResetAll-=RequestResetAll);
                AddBinding(panel, p=>p.ResetDevice+=RequestResetDevice, p=>p.ResetDevice-=RequestResetDevice);
                AddCleanup(panel, () =>
                {
                    CancelKeyEdit();
                    settingsPanel = null;
                    settingsPage = null;
                    PlayerPrefs.Save();
                });
                voicePage=0;
                SelectSettingsPage(initialTab);
            });
        }

        void ReturnFromSettings()
        {
            if (_ui.TopPanel != settingsPanel || _dialog != null) return;
            _ui.ConsumeInput();
            if (_ui.CancelCapturedInput()) return;
            _lastInputFrame=Time.frameCount;
            ClosePanel();
        }

        string SettingsHint => T("Tab / Shift+Tab  탭 이동     Esc  돌아가기","Tab / Shift+Tab  Change tab     Esc  Back");
        string DeviceName => settingsTab switch
        {
            7 => T("마우스","Mouse"), 8 => T("키보드","Keyboard"), _ => T("패드","Gamepad")
        };

        void RequestResetAll()
        {
            CancelKeyEdit();
            Ask(T("설정을 초기화할까요?","Restore defaults?"),
                T("이 작품의 감상 설정과 입력 배정을 초기화합니다.","Reset reading preferences and input bindings."),
                T("초기화","Reset"),ResetYuzu);
        }

        void RequestResetDevice()
        {
            if (settingsTab < 7) return;
            CancelKeyEdit();
            int device=settingsTab;
            Ask(DeviceName+T(" 설정을 초기화할까요?"," defaults?"),
                T("다른 장치와 감상 설정은 유지합니다.","Other devices and reading preferences are kept."),
                T("초기화","Reset"),()=> { ResetDevice(device); settingsPage.Refresh(); });
        }

        void SelectSettingsPage(int index)
        {
            if (_ui.TopPanel != settingsPanel || _dialog != null) return;
            CancelKeyEdit();
            settingsTab=index;
            settingsPanel.Present(index,SettingsHint,
                IsPlayRoot ? T("돌아가기","Return") : T("타이틀","Title screen"),
                T("전체 초기화","Reset all"), index>=7 ? DeviceName+T(" 초기화"," defaults") : null);
            void Show<TPage>() where TPage : YuzuSettingsPage
            {
                _ui.SwitchPage<TPage>(settingsPanel, Presentation<TPage>(), page =>
                {
                    settingsPage = page;
                    inputFocus = null;
                    BindView(page, BindSettingsPage);
                    page.Refresh();
                    KedUIUtil.Focus(inputFocus ? inputFocus : settingsPanel.tabs[index]);
                });
            }

            switch (index)
            {
                case 0: Show<YuzuBasicPage>(); break;
                case 1: Show<YuzuDisplayPage>(); break;
                case 2: Show<YuzuGeneralOnePage>(); break;
                case 3: Show<YuzuGeneralTwoPage>(); break;
                case 4: Show<YuzuTextPage>(); break;
                case 5: Show<YuzuSoundPage>(); break;
                case 6: Show<YuzuDialogsPage>(); break;
                case 7: Show<YuzuMousePage>(); break;
                case 8: Show<YuzuKeyboardPage>(); break;
                case 9: Show<YuzuGamepadPage>(); break;
            }
        }

        bool SettingsInput()
        {
            if (_ui.InputConsumed) return true;
            if (editingKey != null) return ReadKeyEdit();
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                _ui.ConsumeInput();
                int count=settingsPanel.tabs.Length;
                SelectSettingsPage((settingsTab+(ShiftHeld?-1:1)+count)%count);
                return true;
            }
            if (settingsTab==9)
                for(int i=0;i<PadKeys.Length;i++)
                    if(Input.GetKeyDown(PadKeys[i])) { binding=i+1; settingsPage.Refresh(); return true; }
            return false;
        }

        void BindSettingsPage(YuzuSettingsPage view)
        {
            AddCleanup(view,view.Release);
            void Pair(Choice row,string title,Func<bool> read,Action<bool> set,string yes=null,string no=null) =>
                view.Options(row,title,new[]{yes ?? T("켜기","On"),no ?? T("끄기","Off")},()=>read()?0:1,i=>set(i==0));
            void Pref(Choice row,string title,string key,bool initial=true) =>
                Pair(row,title,()=>Flag(key,initial),v=>FlagSet(key,v));
            void Speed(RangeRow row) => view.Range(row,T("글자 출력 속도","Text speed"),()=>SettingsValues.TypeSpeed,HandleTypeSpeedChanged,"0");
            void Delay(RangeRow row) => view.Range(row,T("자동 진행 대기 (초)","Auto delay (s)"),()=>SettingsValues.AutoDelay,HandleAutoDelayChanged,"0.0");
            void Skip(Choice row) => Pair(row,T("건너뛰기","Skip"),()=>OnlyRead,SetReadOnly,T("읽은 대사만","Only read"),T("모든 대사","Everything"));
            void Mute(Choice row) => Pair(row,T("음소거","Mute"),()=>SettingsValues.Muted,HandleMuteChanged);
            void Instant(Choice row) => Pair(row,T("글자 즉시 표시","Instant text"),()=>SettingsValues.InstantText,SetInstant);
            void Display(Choice mode,Choice size)
            {
                Pair(mode,T("화면 모드","Display mode"),()=>Screen.fullScreen,
                    full=>TryDisplay(full ? Screen.currentResolution.width : 1280,full ? Screen.currentResolution.height : 720,full),
                    T("전체 화면","Fullscreen"),T("창 모드","Windowed"));
                int[] widths={1280,1600,1920};
                view.Options(size,T("창 크기","Window size"),widths.Select(w=>$"{w} × {w*9/16}").ToArray(),
                    ()=>Screen.fullScreen ? -1 : Array.IndexOf(widths,Screen.width),
                    i=>TryDisplay(widths[i],widths[i]*9/16,false));
            }
            void Sound(RangeRow[] volume,Choice mute)
            {
                for(int i=0;i<volume.Length;i++)
                {
                    int index=i;
                    var channel=SoundChannel(i);
                    view.Range(volume[i],channel.name,()=>SoundChannel(index).value,v=>HandleVolumeChanged(channel.channel,v));
                }
                Mute(mute);
            }

            switch (view)
            {
                case YuzuBasicPage p:
                    Display(p.mode,p.size);
                    Speed(p.speed);
                    Delay(p.delay);
                    Skip(p.skip);
                    Sound(p.volume,p.mute);
                    break;
                case YuzuDisplayPage p:
                    Display(p.mode,p.size);
                    Pref(p.chapter,T("장 제목 표시","Chapter display"),"chapter");
                    Pref(p.portrait,T("화자 표시","Speaker portrait"),"portrait");
                    Pref(p.hover,T("포인터로 빠른 설정 열기","Hover popups"),"hover");
                    p.heading.text=T("화면 미리보기","Preview");
                    view.Watch(()=>
                    {
                        p.preview.sprite=SettingsArt(true);
                        p.preview.enabled=p.preview.sprite;
                        p.resolution.text=$"{Screen.width} × {Screen.height}";
                    });
                    break;
                case YuzuGeneralOnePage p:
                    Skip(p.skip);
                    Pair(p.resume,T("선택 후 자동 재개","Resume auto after choice"),()=>SettingsValues.ResumeAutoAfterChoice,SetResumeAuto);
                    Pair(p.voice,T("음성이 끝날 때까지 대기","Wait for voice"),()=>SettingsValues.WaitForVoice,SetWaitForVoice);
                    Pref(p.spoilers,T("분기표에서 미열람 제목 표시","Show unread titles"),"spoilers",false);
                    Pref(p.wheel,T("마우스 휠로 기록 열기","Wheel opens backlog"),"wheel");
                    Pref(p.hover,T("포인터로 빠른 설정 열기","Hover popups"),"hover");
                    break;
                case YuzuGeneralTwoPage p:
                    Delay(p.delay);
                    var rates=_settings.SpeedChoices.ToArray();
                    view.Options(p.rate,T("고속 재생 배율","Fast forward rate"),rates.Select(r=>$"{r:0}×").ToArray(),
                        ()=>Array.IndexOf(rates,SettingsValues.SpeedUpMultiplier),i=>
                        {
                            if (!_settings.SetSpeedUp(rates[i])) return;
                            ApplyPlaybackSettings();
                            SettingsValues.Store();
                        });
                    Instant(p.instant);
                    Mute(p.mute);
                    Pref(p.loop,T("음악실 반복 재생","Loop music room"),"loop");
                    Pref(p.portrait,T("화자 표시","Speaker portrait"),"portrait");
                    break;
                case YuzuTextPage p:
                    Speed(p.speed);
                    Delay(p.delay);
                    Skip(p.skip);
                    Pair(p.outline,T("글자 외곽선","Outline"),()=>SettingsValues.Outline,SetOutline);
                    Instant(p.instant);
                    p.preview.text=T("여기, 등대 방송실입니다.\n오늘은 두 사람이 함께합니다.","This is the lighthouse.\nTwo of us are here tonight.");
                    view.Watch(()=>p.preview.fontSize=32*SettingsValues.TextScale);
                    view.Range(p.scale,T("글자 크기","Text scale"),()=>SettingsValues.TextScale,a=>{HandleTextScaleChanged(a);p.preview.fontSize=32*a;});
                    view.Range(p.opacity,T("대화창 불투명도","Opacity"),()=>SettingsValues.BoxOpacity,HandleBoxOpacityChanged);
                    view.Range(p.shade,T("서술 배경","Narration shade"),()=>SettingsValues.NarrationShade,SetNarrationShade);
                    break;
                case YuzuSoundPage p:
                    Sound(p.volume,p.mute);
                    CharacterVolumes(p);
                    break;
                case YuzuDialogsPage p:
                    Pref(p.title,T("타이틀로 돌아가기","Return to title"),"confirmTitle");
                    Pref(p.scene,T("다음 장면으로 이동","Next scene"),"confirmScene");
                    Pref(p.choice,T("다음 선택까지 이동","Next choice"),"confirmChoice");
                    Pref(p.jump,T("이전 대사로 이동","Jump into history"),"confirmJump");
                    Pref(p.after,T("후일담 닫기","Close after story"),"confirmAfter");
                    Pref(p.exit,T("게임 종료","Exit game"),"confirmExit");
                    break;
                case YuzuMousePage p:
                    MousePage(p);
                    break;
                case YuzuKeyboardPage p:
                    BindKeyboard(p);
                    break;
                case YuzuGamepadPage p:
                    Pref(p.enabledPad,T("패드 단축키","Gamepad shortcuts"),"pad");
                    GamepadPage(p);
                    break;
            }
        }

        void CharacterVolumes(YuzuSoundPage view)
        {
            view.heading.text=T("화자별 음량","Character volumes");
            view.empty.text=T("음성이 있는 대사를 읽으면 여기에 표시됩니다.","Voiced characters appear here after reading.");
            view.Click(view.previous,()=>{voicePage--;view.Refresh();});
            view.Click(view.next,()=>{voicePage++;view.Refresh();});
            var people=Voices();
            int count=view.voices.Length;
            int pages=Mathf.Max(1,(people.Count+count-1)/count);
            view.Watch(() =>
            {
                voicePage=Mathf.Clamp(voicePage,0,pages-1);
                view.previous.gameObject.SetActive(pages>1);
                view.next.gameObject.SetActive(pages>1);
                view.previous.interactable=voicePage>0;
                view.next.interactable=voicePage+1<pages;
                view.pageNumber.text=pages>1 ? $"{voicePage+1} / {pages}" : "";
                view.empty.gameObject.SetActive(people.Count==0);
            });
            for(int i=0;i<count;i++)
            {
                int slot=i;
                var row=view.voices[i];
                string speaker=null;
                view.Watch(()=>
                {
                    int index=voicePage*count+slot;
                    row.slider.transform.parent.gameObject.SetActive(index<people.Count);
                    if (index>=people.Count) return;
                    speaker=people[index].Id;
                    row.title.text=people[index].Name;
                    row.Present(VoiceGain(speaker));
                });
                view.Change(row,value=>
                {
                    _settings.SetCharacterVoiceOn(speaker,true);
                    _settings.SetCharacterVolume(speaker,value);
                    row.output.text=value.ToString("P0");
                    _audio.Voice.RefreshVolume();
                    SettingsValues.Store();
                });
            }
        }

        (string name,float value,AudioSettingsPage.Channel channel) SoundChannel(int channel) => channel switch
        {
            0 => (T("전체 음량","Master"),SettingsValues.MasterVolume,AudioSettingsPage.Channel.Master),
            1 => (T("배경 음악","Music"),Volume?.BgmVolume ?? .8f,AudioSettingsPage.Channel.Bgm),
            2 => (T("음성","Voice"),Volume?.VoiceVolume ?? .8f,AudioSettingsPage.Channel.Voice),
            _ => (T("효과음","Effects"),Volume?.SfxVolume ?? .8f,AudioSettingsPage.Channel.Sfx)
        };

        void ResetDevice(int device)
        {
            if (device==8)
            {
                CancelKeyEdit();
                keymap.ClearOverrides();
                LoadShortcuts();
                if (settingsPage is YuzuKeyboardPage keyboard) RefreshKeyboard(keyboard);
                return;
            }
            for(int i=0;i<Defaults.Length;i++)
                if ((i is 1 or 2 or 3)==(device==9)) PlayerPrefs.DeleteKey(YuzuKey+"button"+i);
            if (device==9) { PlayerPrefs.DeleteKey(YuzuKey+"pad"); binding=1; }
            else
            {
                PlayerPrefs.DeleteKey(YuzuKey+"gestures");
                PlayerPrefs.DeleteKey(YuzuKey+"wheel");
                mouseSlot=6;
            }
        }

        void ResetYuzu()
        {
            foreach(var key in new[]{"chapter","portrait","hover","spoilers","loop","confirmTitle","confirmScene","confirmChoice","confirmJump","confirmAfter","confirmExit","pinned"})
                PlayerPrefs.DeleteKey(YuzuKey+key);
            for(int i=7;i<=9;i++) ResetDevice(i);
            pinned=false;
            _settings.Adopt(_settings.Defaults.Clone());
            Volume?.SetBgmVolume(.8f); Volume?.SetVoiceVolume(.8f); Volume?.SetSfxVolume(.8f);
            ApplySettings();
            SettingsValues.Store();
            settingsPage.Refresh();
        }
    }
}
