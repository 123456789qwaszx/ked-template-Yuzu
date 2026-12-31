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
        enum Sheet { Settings, Flow, Extra, After }
        YuzuUI home, sheet, hud, popup;
        Sheet section;
        Action readerBack, readerNext;
        int tab, page, chapter, node, musicPage;
        string YuzuKey => (Library?.Scope ?? "Yuzu.") + "UI.";
        bool Flag(string key, bool initial = true) => PlayerPrefs.GetInt(YuzuKey+key,initial ? 1 : 0) != 0;
        void FlagSet(string key,bool value) => PlayerPrefs.SetInt(YuzuKey+key,value ? 1 : 0);
        TMP_FontAsset Typeface => _playScreen.Dialogue.Line.font;

        void DrawTitle(TitleScreen root,TitleScreen.Model model)
        {
            home ??= new YuzuUI(root,Typeface,true);
            home.Clear();
            home.Box(-1800,-800,5520,2680,Paper,0).raycastTarget = true;
            home.Stamp("sea",0,0,1920,1080);
            if (model.Cover) home.Picture(model.Cover,0,0,1920,1080);
            home.Stamp("film",0,0,785,1080);
            if (model.Logo) home.Picture(model.Logo,46,50,600,257,true);
            else if (model.WorkTitle == "여름 주파수")
            {
                home.Stamp("frequency",44,68,695,275);
                home.Stamp("citrus",78,7,133,133);
            }
            else
            {
                home.Stamp("citrus",242,18,135,135);
                var title=home.Label(model.WorkTitle,42,150,560,153,64,TextAlignmentOptions.Center,Ink,true);
                title.enableAutoSizing = true;
                title.fontSizeMin = 24;
                title.fontSizeMax = 64;
                home.Stamp("pulse",204,307,226,55);
            }
            if (!string.IsNullOrWhiteSpace(model.Status))
            {
                home.Stamp("inset",50,366,510,70);
                home.Label(model.Status,63,370,484,56,19,TextAlignmentOptions.Center,Ink);
            }
            string[] icons = {"play","folder","resume","flow","art","book","settings","power"};
            Button first = null;
            void Row(int i,string label,Action action)
            {
                float y = 445+i*76;
                var key = home.Key(label,66,y,432,74,action,false,31);
                var caption = key.GetComponentInChildren<TMP_Text>();
                caption.alignment = TextAlignmentOptions.Left;
                caption.margin = new Vector4(120,0,10,0);
                var icon = home.Stamp("icon-"+icons[i],109,y+14,40,40);
                icon.transform.SetParent(key.transform,true);
                var star = home.Stamp("icon-star",458,y+9,51,51,Hex("FFCA23"));
                star.transform.SetParent(key.transform,true);
                key.Decorate(icon,star.gameObject);
                if (first == null || (i==2 && action != null)) first = key;
            }
            Row(0,T("처음부터","NEW GAME"),HandleStartClicked);
            Row(1,T("불러오기","LOAD"),model.ShowLoad ? OpenLoad : null);
            Row(2,model.Recover != null ? T("기록 복구","RECOVER") : T("이어하기","CONTINUE"),
                model.Recover ?? (model.CanContinue ? HandleContinueClicked : (Action)null));
            Row(3,T("분기표","FLOWCHART"),()=>OpenSheet(Sheet.Flow));
            Row(4,T("감상실","EXTRA"),()=>OpenSheet(Sheet.Extra));
            Row(5,T("후일담","AFTER"),()=>OpenSheet(Sheet.After));
            Row(6,T("환경 설정","SETTINGS"),YuzuSettings);
            Row(7,T("종료","EXIT"),HandleQuitClicked);
            home.Key(English ? "한국어" : "English",1652,18,244,51,() => {
                English = !English;
                _texts.SetLocale(English ? "en-US" : "ko-KR");
                FlagSet("en",English);
                foreach (var overlay in Overlays.Values) overlay.Prepare(English);
                RefreshTitle(root);
            },false,22);
            var music = root.GetComponent<TitleMusic>();
            if (music.Available) home.Key(T("음악","BGM"),1520,18,118,51,music.Toggle,false,21);
            if (HomeVisible) KedUIUtil.Focus(first);
        }

        void YuzuSettings() => OpenSheet(Sheet.Settings);
        void OpenSheet(Sheet target,int initialTab = 0)
        {
            StopFastForward();
            HidePopup();
            if (IsPlayRoot) _controls.StopPlaybackModes();
            PushPanel<StoryPanel>(owner => {
                Unbind(owner);
                section = target;
                editShortcut = -1;
                page = node = musicPage = 0;
                tab = initialTab;
                chapter = Mathf.Max(0,_story?.Chapters.ToList().IndexOf(_launcher?.CurrentChapter) ?? 0);
                if (section==Sheet.Flow && IsPlayRoot && _launcher.CurrentChapter is { } book)
                {
                    var active=NodeOf(book,Features.Backlogs.LastOrDefault().lineId);
                    if (active!=null) node=Mathf.Max(0,Levels(book).SelectMany(l=>l).ToList().IndexOf(active));
                }
                sheet ??= new YuzuUI(owner,Typeface,true);
                AddCleanup(owner,() => {
                    readerBack = readerNext = null;
                    StopRoom();
                    PlayerPrefs.Save();
                });
                DrawSheet();
            });
        }

        void DrawSheet()
        {
            sheet.Clear();
            inputFocus = null;
            readerBack = readerNext = null;
            bool flow = section == Sheet.Flow;
            sheet.Box(-1800,-1080,5520,3240,Hex("ABDFFA"),0).raycastTarget = true;
            sheet.Stamp("sea",0,0,1920,1080);
            if (!flow)
            {
                sheet.Stamp("panel",50,132,1820,847);
                if (section == Sheet.Settings)
                {
                    sheet.Stamp("inset",50,993,710,66);
                    if (tab<7) sheet.Stamp("citrus",1780,862,134,134);
                }

            }
            string title = section switch { Sheet.Settings => "SETTINGS", Sheet.Flow => "FLOWCHART",
                Sheet.After => "AFTER STORIES", _ => "EXTRA" };
            string icon = section switch { Sheet.Settings => "settings", Sheet.Flow => "flow",
                Sheet.After => "book", _ => "star" };
            float heading = section == Sheet.After ? 448 : 374;
            sheet.Stamp("navy",36,28,heading,91);
            sheet.Stamp("icon-"+icon,65,48,46,46,section==Sheet.Extra ? Hex("FFDC56") : Color.white);
            sheet.Label(title,120,32,heading-95,76,section==Sheet.Flow?34:38,TextAlignmentOptions.Center,Color.white,true);
            if (section != Sheet.Settings) sheet.Stamp("pulse",heading+29,42,245,60);
            var back = sheet.Key(IsPlayRoot ? T("돌아가기","Return") : T("타이틀","Title screen"),
                1560,996,300,60,ClosePanel,false,25);
            if (tab!=8) editShortcut=-1;
            if (section == Sheet.Settings) DrawSettings();
            else if (flow) DrawFlow();
            else DrawGallery();
            if (section == Sheet.Extra) sheet.Stamp("citrus",1804,883,111,111);
            KedUIUtil.Focus(inputFocus ? inputFocus : back);
        }

        bool BackInYuzu()
        {
            if (_ui.TopPanel is StoryPanel && section==Sheet.Settings && tab==8 && editShortcut>=0)
            {
                editShortcut=-1;
                DrawSheet();
                return true;
            }
            if (_ui.TopPanel is StoryPanel && readerBack != null)
            {
                readerBack();
                return true;
            }
            if (popup == null || !popup.Root.gameObject.activeSelf || _ui.HasPanel) return false;
            HidePopup();
            return true;
        }

        bool TickYuzu()
        {
            if (!_configured) return false;
            ContinueSkip();
            home?.Fit();
            hud?.Fit();
            sheet?.Fit();
            popup?.Fit();
            if (_dialog != null || _exiting || Blocked || !Application.isFocused || _ui.HasPanel ||
                !IsPlayRoot || _launcher.IsTransitioning || _loadingQuick)
            {
                gesture=null;
                pendingPopup=-1;
            }
            if (_dialog != null || _exiting || Blocked || !Application.isFocused) return false;
            if (_ui.TopPanel is StoryPanel)
            {
                if (readerBack != null)
                {
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.RightArrow)) readerNext?.Invoke();
                }
                else if (section == Sheet.Settings)
                {
                    if (Input.GetKeyDown(KeyCode.Tab))
                    {
                        tab = (tab+(ShiftHeld?-1:1)+Tabs.Length)%Tabs.Length;
                        page=0;
                        DrawSheet();
                        return true;
                    }
                    if (InputSettingsKey()) return true;
                }
                else if (section == Sheet.Flow && Input.mouseScrollDelta.y != 0)
                    MoveFlow(Input.mouseScrollDelta.y > 0 ? -1 : 1);
                return false;
            }
            if (!IsPlayRoot || _ui.HasPanel || _launcher.IsTransitioning || _loadingQuick) return false;
            return TickHud();
        }
    }
}
