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
        TMP_Text hint, chapterText, modeText;
        Image chapterPlate, voiceMeter, seal;
        float chapterUntil;
        bool pinned;
        int popupId = -1, pendingPopup = -1;
        float openPopupAt, closePopupAt;
        RectTransform popupPanel;
        bool hoverPopup;
        readonly YuzuButton[] dockKeys = new YuzuButton[22];
        static readonly string[] CommandsEn = {"Pin","Customize","Save","Load","Quick save","Quick load","Settings","Previous choice","Previous scene","Backlog","Previous line","Advance","Auto","Skip","Next scene","Next choice","Flowchart","Volume","Replay voice","Favorite voice","Hide UI","Title screen","Fullscreen","Disabled"};
        static readonly string[] CommandsKo = {"고정","버튼 편집","저장","불러오기","빠른 저장","빠른 로드","설정","이전 선택","이전 장면","대화 기록","이전 줄","다음 줄","자동 진행","건너뛰기","다음 장면","다음 선택","분기표","음량","다시 듣기","음성 보관","창 숨김","타이틀","전체 화면","사용 안 함"};
        string[] Commands => English ? CommandsEn : CommandsKo;

        string ShortcutHint(int id)
        {
            string keys=id switch {10=>"R",11=>"Space",12=>"A",13=>T("Ctrl 유지","Hold Ctrl"),19=>"Shift+V",_=>""};
            for (int i=0;i<Keys.Length;i++)
                if (shortcuts[i]==id) keys+=(keys.Length==0?"":"  /  ")+Keys[i];
            return keys.Length==0?Commands[id]:Commands[id]+"\n"+keys;
        }

        void ShowHud(bool entering)
        {
            if (!entering && hud != null)
            {
                string chapterName=ChapterLabel();
                if (chapterText.text!=chapterName) { chapterText.text=chapterName; chapterUntil=Time.unscaledTime+4; }
                return;
            }
            hud ??= new YuzuUI(_playScreen,Typeface);
            hud.Clear();
            HidePopup();
            pinned = Flag("pinned",false);
            chapterUntil = Time.unscaledTime+4;
            chapterPlate = hud.Stamp("navy",35,46,391,77);
            chapterText = hud.Label(ChapterLabel(),55,48,349,69,28,TextAlignmentOptions.Center,Color.white,true);
            seal = hud.Stamp("citrus",74,831,176,176);
            hud.Stamp("dock",0,1020,1920,60);
            hint = hud.Label("",119,1020,247,59,20,TextAlignmentOptions.Center,Color.white);
            hint.enableAutoSizing=true;
            hint.fontSizeMin=14;
            hint.fontSizeMax=20;
            modeText = hud.Label("",12,1020,114,59,16,TextAlignmentOptions.Center,Hex("FFF5AB"),true);
            voiceMeter = hud.Stamp("pulse",1573,792,201,51);
            var actions = Commands;
            string[] labels = { "", "", "SAVE","LOAD","Q.SAVE","Q.LOAD","SYSTEM","","","LOG","","","AUTO","SKIP","","","","","","","","" };
            string[] icons = { "pin","adjust",null,null,null,null,null,"prev3","prev2",null,"prev1","next1",null,null,
                "next2","next3","flow","volume","voice","star","eye","home" };
            int[] widths = {57,57,84,86,104,107,116,56,56,78,56,56,86,79,56,56,59,59,57,57,57,57};
            float x = 1910-widths.Sum();
            for (int i=0;i<labels.Length;i++)
            {
                int id=i;
                float w = widths[i];
                var key = hud.Key(labels[i],x,1025,w-3,52,()=>RunHud(id),false,20,"dock");
                dockKeys[i]=key;
                key.name = actions[i];
                if (icons[i]!=null)
                {
                    var glyph = hud.Stamp("icon-"+icons[i],x+w/2-16,1035,29,29);
                    glyph.transform.SetParent(key.transform,true);
                    key.Decorate(glyph);
                }
                if (i is 2 or 7 or 16 or 20) hud.Box(x-2,1036,2,28,Hex("7AD3E0"),0);
                key.navigation = new Navigation { mode = Navigation.Mode.None };
                key.gameObject.AddComponent<YuzuHover>().Changed = over => {
                    hint.text = over ? ShortcutHint(id) : "";
                    if (id is not (5 or 6 or 17)) return;
                    if (over && !pinned && !_launcher.IsPreview && Flag("hover"))
                    {
                        pendingPopup=id;
                        openPopupAt=Time.unscaledTime+.16f;
                    }
                    else if (pendingPopup==id) pendingPopup=-1;
                };
                x += widths[i];
            }
        }

        void HidePopup()
        {
            popupId = pendingPopup = -1;
            if (popup != null && popup.Root) popup.Root.gameObject.SetActive(false);
        }

        void TickPopup()
        {
            // Crossing a button shouldn't open a sheet. Allow time to cross the gap to its panel.
            float now=Time.unscaledTime;
            if (pendingPopup>=0 && now>=openPopupAt && (popupId<0 || hoverPopup))
            {
                if (pendingPopup!=popupId) ShowPopup(pendingPopup,true);
                pendingPopup=-1;
            }
            if (popupId<0 || !hoverPopup) return;
            var pointer=Input.mousePosition;
            if (Input.GetMouseButton(0) ||
                RectTransformUtility.RectangleContainsScreenPoint(popupPanel,pointer) ||
                RectTransformUtility.RectangleContainsScreenPoint((RectTransform)dockKeys[popupId].transform,pointer))
                closePopupAt=now+.14f;
            else if (now>=closePopupAt && pendingPopup<0) HidePopup();
        }

        void ShowPopup(int id, bool hover=false)
        {
            pendingPopup=-1;
            closePopupAt=Time.unscaledTime+.14f;
            hoverPopup=hover;
            popup ??= new YuzuUI(_playScreen,Typeface);
            popup.Root.gameObject.SetActive(true);
            popup.Root.SetAsLastSibling();
            popup.Clear();
            popupId = id;
            float x = id == 17 ? 1350 : id == 5 ? 710 : 832;
            var panel=popup.Stamp("panel",x-18,666,566,352);
            panel.raycastTarget=true;
            popupPanel=panel.rectTransform;
            popup.Key("×",x+471,696,52,42,HidePopup);
            if (id == 5)
            {
                popup.Label(T("빠른 기록  /  수동 저장","Quick / Manual"),x+10,693,440,48,22);
                var rows = _saves != null && _saves.TryReadSlots(out var slots) ? slots.ToArray() : null;
                for (int i=0;i<12;i++)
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
                    popup.Key(i==0 ? "Q" : i.ToString("00"),x+9+i%4*128,755+i/4*80,121,68,load,i==0,22);
                }
                return;
            }
            if (id==17)
            {
                for(int i=0;i<4;i++) SoundRange(popup,i,x+12,695+i*77,442);
                return;
            }
            popup.Range(T("글자 속도","Text speed"),x+10,696,440,SettingsValues.TypeSpeed,10,90,HandleTypeSpeedChanged,"0");
            popup.Range(T("자동 대기","Auto delay"),x+10,783,440,SettingsValues.AutoDelay,.5f,5,HandleAutoDelayChanged,"0.0");
            popup.Range(T("창 불투명도","Window opacity"),x+10,870,440,SettingsValues.BoxOpacity,0,1,HandleBoxOpacityChanged);
            popup.Key(OnlyRead ? T("읽은 대사만","Read only") : T("모두 건너뛰기","Skip all"),x+12,960,437,38,
                ()=>{SetReadOnly(!OnlyRead);ShowPopup(6,hoverPopup);},false,19);
        }

        bool TickHud()
        {
            if (hud == null) return false;
            if (_playScreen.ReadingPages is { } pages) pages.WheelUpOpensLog=Flag("wheel");
            bool handled=!_launcher.IsStandPreview && TryShortcut();
            bool show = !_playScreen.IsHudHidden && !_playScreen.Options.IsShowing && !_launcher.IsStandPreview;
            hud.Root.gameObject.SetActive(show);
            if (!show)
            {
                HidePopup();
                hint.text="";
                return handled;
            }
            if (_ui.HasPanel || _dialog!=null) return handled;
            if (!handled && Input.GetKeyDown(KeyCode.Space)) dockKeys[11].Pulse();
            if (!handled && Input.GetKeyDown(KeyCode.R)) dockKeys[10].Pulse();
            dockKeys[0].SetLatched(pinned);
            dockKeys[12].SetLatched(_playbackState.IsAutoMode);
            dockKeys[13].SetLatched(Skipping);
            bool header = Flag("chapter") && Time.unscaledTime < chapterUntil;
            chapterPlate.gameObject.SetActive(header);
            chapterText.gameObject.SetActive(header);
            var speaker = _playScreen.Dialogue.Name;
            bool badge = Flag("portrait") && speaker && speaker.isActiveAndEnabled &&
                !string.IsNullOrWhiteSpace(speaker.text) && _playScreen.Dialogue.Group.alpha > .9f &&
                !_playScreen.Dialogue.PortraitVisible;
            seal.gameObject.SetActive(badge);

            _playScreen.Dialogue.EnablePortrait(Flag("portrait"));

            string mode = Skipping ? "SKIP" : _playbackState.IsAutoMode ? "AUTO" : Features.PlaybackRate<1 ? $"{Features.PlaybackRate:0.##}×" : _launcher.IsPreview ? "PREVIEW"
                : Library?.WasRead == true ? "READ" : "";
            modeText.text = pinned ? "PIN   " + mode : mode;
            voiceMeter.gameObject.SetActive(_audio.Voice?.IsPlaying == true || Features.IsVoiceReplaying);
            TickPopup();
            return handled;
        }

        void RunHud(int id)
        {
            if (_ui.HasPanel || _dialog != null || _launcher.IsTransitioning || _loadingQuick || !IsPlayRoot ||
                id==DisabledCommand || (_playScreen.IsHudHidden && id!=20) ||
                (_playScreen.Options.IsShowing && id is not (6 or 9 or 16 or 20))) return;
            bool closeVolume=id==17 && popupId==17 && !hoverPopup;
            HidePopup();
            if (closeVolume) return;
            if (_launcher.IsPreview && (id is 2 or 3 or 4 or 5 or 19))
            {
                QuickFeedback(T("미리보기에서는 기록이 잠깁니다.","Unavailable in preview."));
                return;
            }
            if (id<dockKeys.Length) dockKeys[id]?.Pulse();
            switch (id)
            {
                case 0: pinned = !pinned; FlagSet("pinned",pinned); QuickFeedback(pinned ? "PIN ON" : "PIN OFF"); break;
                case 1: OpenSheet(Sheet.Settings,7); break;
                case 2: if(CanWriteSlot) OpenPlaySave(); else ShowSaveWait(); break;
                case 3: OpenLoad(); break;
                case 4: QuickSave(); break;
                case 5: QuickLoad(); break;
                case 6: YuzuSettings(); break;
                case 7: case 8: PreviousNode(id==7); break;
                case 9: OpenBacklog(); break;
                case 10: _controls.Rollback(); break;
                case 11: _controls.Advance(); break;
                case 12: _controls.ToggleAuto(); break;
                case 13: _controls.ToggleSkip(); break;
                case 14: case 15: SkipToBoundary(id==15); break;
                case 16: OpenSheet(Sheet.Flow); break;
                case 17: ShowPopup(17); break;
                case 18: case 19: VoiceAction(id==19); break;
                case 20: ToggleSceneOnly(); break;
                case 21: HandleTitleClicked(); break;
                case 22: TryDisplay(Screen.fullScreen?1280:Screen.currentResolution.width,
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
