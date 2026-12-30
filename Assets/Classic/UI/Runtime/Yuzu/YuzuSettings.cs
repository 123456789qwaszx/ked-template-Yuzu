using System;
using System.Linq;
using TMPro;
using UnityEngine;
using static Ked.Samples.UI.YuzuUI;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        static readonly string[] Tabs = { "BASIC","DISPLAY","GENERAL 1","GENERAL 2","TEXT","SOUND","DIALOG","MOUSE","KEYBOARD","GAMEPAD" };
        static readonly int[] Defaults = { 6,9,12,13,10,13,12,2 };
        int Binding(int i) => Mathf.Clamp(PlayerPrefs.GetInt(YuzuKey+"button"+i,Defaults[i]),2,21);
        int binding;
        void SoundRange(YuzuUI ui,int channel,float x,float y,float w)
        {
            var row = channel switch {
                0 => (T("전체 음량","Master"),SettingsValues.MasterVolume,AudioSettingsPage.Channel.Master),
                1 => (T("배경 음악","Music"),Volume?.BgmVolume ?? .8f,AudioSettingsPage.Channel.Bgm),
                2 => (T("음성","Voice"),Volume?.VoiceVolume ?? .8f,AudioSettingsPage.Channel.Voice),
                _ => (T("효과음","Effects"),Volume?.SfxVolume ?? .8f,AudioSettingsPage.Channel.Sfx)
            };
            ui.Range(row.Item1,x,y,w,row.Item2,0,1,v => HandleVolumeChanged(row.Item3,v));
        }

        void DrawSettings()
        {
            for (int i=0;i<Tabs.Length;i++)
            {
                int t=i;
                sheet.Key(Tabs[i],439+i*143,62,139,80,()=>{ tab=t; page=0; DrawSheet(); },
                    t==tab,19,t==tab ? "tabOn" : "tab");
            }
            sheet.Label(T("Tab  다음 탭     Esc  돌아가기","Tab  Next tab     Esc  Back"),70,992,670,65,22,TextAlignmentOptions.Left,Ink);
            sheet.Key(T("기본값","Defaults"),812,996,287,60,()=>Ask(T("설정을 초기화할까요?","Restore defaults?"),
                T("이 작품의 감상 설정과 입력 배정을 초기화합니다.","Reset reading preferences and input bindings."),
                T("초기화","Reset"),ResetYuzu));
            float Y(int row) => 192+row*147;
            if (tab != 8) sheet.Box(956,197,2,704,Hex("CDE6F2"),0);
            if (tab is 0 or 5 or 6)
                for(int i=1;i<5;i++)
                {
                    sheet.Box(121,Y(i)-24,759,2,Hex("D4E7EE"),0);
                    sheet.Box(1013,Y(i)-24,753,2,Hex("D4E7EE"),0);
                }
            void Pair(int col,int row,string title,bool on,Action<bool> set,string yes=null,string no=null)
            {
                int x = 122+col*891;
                sheet.Label(title,x,Y(row),780,38,26,TextAlignmentOptions.Left,Ink,true);
                void Apply(bool v) { set(v); DrawSheet(); }
                sheet.Key(yes ?? T("켜기","On"),x+16,Y(row)+46,306,52,()=>Apply(true),on);
                sheet.Key(no ?? T("끄기","Off"),x+337,Y(row)+46,306,52,()=>Apply(false),!on);
            }
            void Pref(int col,int row,string title,string key,bool initial=true) =>
                Pair(col,row,title,Flag(key,initial),v=>FlagSet(key,v));
            var v = SettingsValues;
            void Speed(int row) => sheet.Range(T("글자 출력 속도","Text speed"),122,Y(row),766,v.TypeSpeed,10,90,HandleTypeSpeedChanged,"0");
            void Delay(int row) => sheet.Range(T("자동 진행 대기 (초)","Auto delay (s)"),122,Y(row),766,v.AutoDelay,.5f,5,HandleAutoDelayChanged,"0.0");
            void Skip(int row) => Pair(0,row,T("건너뛰기","Skip"),OnlyRead,SetReadOnly,T("읽은 대사만","Only read"),T("모든 대사","Everything"));
            void Display()
            {
                Pair(0,0,T("화면 모드","Display mode"),Screen.fullScreen,
                    full=>TryDisplay(full ? Screen.currentResolution.width : 1280,full ? Screen.currentResolution.height : 720,full),
                    T("전체 화면","Fullscreen"),T("창 모드","Windowed"));
                sheet.Label(T("창 크기","Window size"),122,Y(1),740,38,25,TextAlignmentOptions.Left);
                foreach (int n in new[]{0,1,2})
                {
                    int width = 1280+n*320;
                    sheet.Key($"{width} × {width*9/16}",122+n*258,Y(1)+46,248,52,
                        ()=>TryDisplay(width,width*9/16,false),!Screen.fullScreen && Screen.width==width);
                }
            }
            switch (tab)
            {
                case 0:
                    Display(); Speed(2); Delay(3); Skip(4);
                    for(int i=0;i<4;i++) SoundRange(sheet,i,1013,Y(i),753);
                    Pair(1,4,T("모든 소리 끄기","Mute"),v.Muted,HandleMuteChanged);
                    break;
                case 1:
                    Display();
                    Pref(0,2,T("장 제목 표시","Chapter display"),"chapter");
                    Pref(0,3,T("화자 표시","Speaker portrait"),"portrait");
                    Pref(0,4,T("포인터로 빠른 설정 열기","Hover popups"),"hover");
                    sheet.Label(T("화면 미리보기","Preview"),1013,Y(0),768,55);
                    sheet.Picture(SettingsArt(true),1013,265,765,430);
                    sheet.Label($"{Screen.width} × {Screen.height}",1013,720,765,68);
                    break;
                case 2:
                    Skip(0);
                    Pair(0,1,T("선택 후 자동 재개","Resume auto after choice"),v.ResumeAutoAfterChoice,SetResumeAuto);
                    Pair(0,2,T("음성이 끝날 때까지 대기","Wait for voice"),v.WaitForVoice,SetWaitForVoice);
                    Pref(1,0,T("분기표에서 미열람 제목 표시","Show unread titles"),"spoilers",false);
                    Pref(1,1,T("마우스 휠로 기록 열기","Wheel opens backlog"),"wheel");
                    Pref(1,2,T("포인터로 빠른 설정 열기","Hover popups"),"hover");
                    break;
                case 3:
                    Delay(0);
                    sheet.Label(T("고속 재생 배율","Fast forward rate"),122,Y(1),740,48,25,TextAlignmentOptions.Left);
                    int count = _settings.SpeedChoices.Count;
                    for (int i=0;i<count;i++)
                    {
                        var rate = _settings.SpeedChoices[i];
                        sheet.Key($"{rate:0}×",122+i*765/count,Y(1)+52,758/count,52,()=>{
                            if (_settings.SetSpeedUp(rate)) {ApplyPlaybackSettings(); SettingsValues.Store();}
                            DrawSheet();
                        },Mathf.Approximately(rate,v.SpeedUpMultiplier));
                    }
                    Pair(0,2,T("글자 즉시 표시","Instant text"),v.InstantText,SetInstant);
                    Pair(1,0,T("음소거","Mute"),v.Muted,HandleMuteChanged);
                    Pref(1,1,T("음악실 반복 재생","Loop music room"),"loop");
                    Pref(1,2,T("화자 표시","Speaker portrait"),"portrait");
                    break;
                case 4:
                    Speed(0); Delay(1); Skip(2);
                    Pair(0,3,T("글자 외곽선","Outline"),v.Outline,SetOutline);
                    Pair(0,4,T("글자 즉시 표시","Instant text"),v.InstantText,SetInstant);
                    sheet.Stamp("inset",1013,192,764,204);
                    var preview=sheet.Label(T("여기, 등대 방송실입니다.\n오늘은 두 사람이 함께합니다.","This is the lighthouse.\nTwo of us are here tonight."),1048,209,697,165,32*v.TextScale);
                    sheet.Range(T("글자 크기","Text scale"),1013,Y(2),765,v.TextScale,.8f,1.3f,a=>{HandleTextScaleChanged(a);preview.fontSize=32*a;});
                    sheet.Range(T("대화창 불투명도","Opacity"),1013,Y(3),765,v.BoxOpacity,0,1,HandleBoxOpacityChanged);
                    sheet.Range(T("서술 배경","Narration shade"),1013,Y(4),765,v.NarrationShade,0,1,SetNarrationShade);
                    break;
                case 5:
                    for(int i=0;i<4;i++) SoundRange(sheet,i,122,Y(i),765);
                    Pair(0,4,T("음소거","Mute"),v.Muted,HandleMuteChanged);
                    var people=Voices();
                    sheet.Label(T("화자별 음량","Character volumes"),1013,Y(0),730,48,30,TextAlignmentOptions.Left);
                    if (people.Count==0) sheet.Label(T("음성이 있는 대사를 읽으면 여기에 표시됩니다.","Voiced characters appear here after reading."),1013,Y(1),758,120,23);
                    int row=1;
                    foreach(var person in people.Skip(page*4).Take(4))
                    {
                        sheet.Range(person.Name,1013,Y(row++),752,VoiceGain(person.Id),0,1,a=>{
                            _settings.SetCharacterVoiceOn(person.Id,true); _settings.SetCharacterVolume(person.Id,a);
                            _audio.Voice.RefreshVolume(); SettingsValues.Store();
                        });
                    }
                    Pager(people.Count,4,1430,188);
                    break;
                case 6:
                    Pref(0,0,T("타이틀로 돌아가기","Return to title"),"confirmTitle");
                    Pref(0,1,T("다음 장면으로 이동","Next scene"),"confirmScene");
                    Pref(0,2,T("다음 선택까지 이동","Next choice"),"confirmChoice");
                    Pref(1,0,T("이전 대사로 이동","Jump into history"),"confirmJump");
                    Pref(1,1,T("후일담 닫기","Close after story"),"confirmAfter");
                    Pref(1,2,T("게임 종료","Exit game"),"confirmExit");
                    break;
                case 7: case 9:
                    bool pad = tab==9;
                    Pref(0,0,pad ? T("패드 단축키","Gamepad shortcuts") : T("휠로 기록 열기","Wheel opens backlog"),pad?"pad":"wheel");
                    var available=pad ? new[]{1,2,3} : new[]{0,4,5,6,7};
                    if (!available.Contains(binding)) binding=available[0];
                    var names = new[]{T("가운데 클릭","Middle click"),"X / 3","Y / 4","RB / 6","←","→","↑","↓"};
                    var actions = Commands;
                    if (!pad) Pref(0,1,T("가운데 버튼으로 드래그","Middle button gestures"),"gestures");
                    int rank = 0;
                    foreach (int index in available)
                    {
                        float pos = pad ? 352+rank*143 : 445+rank*92;
                        sheet.Key(names[index]+"    /    "+actions[Binding(index)],132,pos,700,pad?98:76,
                            ()=>{binding=index; DrawSheet();},binding==index,26);
                        rank++;
                    }
                    sheet.Label(T("선택한 버튼에 배정","Assign a command"),1013,Y(0),744,56);
                    for (int i=0;i<20;i++)
                    {
                        int command=i+2;
                        sheet.Key(actions[command],1013+i%4*192,293+i/4*115,182,97,()=>{
                            PlayerPrefs.SetInt(YuzuKey+"button"+binding,command); DrawSheet();
                        },Binding(binding)==command,21);
                    }
                    break;
                case 8:
                    KeyboardPage();
                    break;
            }
        }

        void ResetYuzu()
        {
            foreach(var key in new[]{"chapter","portrait","wheel","hover","spoilers","loop","pad","confirmTitle","confirmScene","confirmChoice","confirmJump","confirmAfter","confirmExit","button0","button1","button2","button3"})
                PlayerPrefs.DeleteKey(YuzuKey+key);
            foreach (var key in Keys) PlayerPrefs.DeleteKey(YuzuKey+"key."+key);
            foreach (var key in new[]{"button4","button5","button6","button7","gestures","pinned"}) PlayerPrefs.DeleteKey(YuzuKey+key);
            editShortcut=-1;
            pinned=false;
            LoadShortcuts();
            _settings.Adopt(_settings.Defaults.Clone());
            Volume?.SetBgmVolume(.8f); Volume?.SetVoiceVolume(.8f); Volume?.SetSfxVolume(.8f);
            ApplySettings();
            SettingsValues.Store();
            DrawSheet();
        }
    }
}
