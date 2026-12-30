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
            home.Box(0,0,1920,1080,Hex("FFF1DF"),0,Hex("C2B6EA"));
            home.Picture(model.Cover,0,0,1920,1080);
            home.Box(-80,-120,540,1320,Hex("FFFCFFF9"),54,Hex("EEE9FFE7"));
            home.Box(458,0,5,1080,Lilac,0);
            home.Label("K E D     /     Y U Z U",36,55,380,42,21,TextAlignmentOptions.Center,Violet,true);
            if (model.Logo) home.Picture(model.Logo,20,108,414,307,true);
            else
            {
                home.Beam(new Vector2(72,267),new Vector2(380,267),Lilac,4);
                home.Label(model.WorkTitle,18,114,418,145,60,TextAlignmentOptions.Center,Violet,true);
                home.Label("V I S U A L    N O V E L",30,280,390,50,21,TextAlignmentOptions.Center,Violet);
            }
            home.Label(model.Status,20,362,420,115,20,TextAlignmentOptions.Center,Violet);
            Button first = null;
            void Row(int i,string label,Action action)
            {
                float y = 508+i*63;
                var key = home.Key(label,-17,y,418,49,action,false,25,Hex("C6B6F8"),Ink);
                key.GetComponentInChildren<TMP_Text>().alignment = TextAlignmentOptions.Left;
                key.GetComponentInChildren<TMP_Text>().margin = new Vector4(80,0,16,0);
                home.Box(356,y+23,28,3,Violet,0);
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
            readerBack = readerNext = null;
            bool flow = section == Sheet.Flow;
            sheet.Box(-1800,-1080,5520,3240,flow ? Hex("100D22DA") : Hex("D3CEE5"),0).raycastTarget = true;
            sheet.Box(0,0,1920,17,Violet,0);
            sheet.Box(-48,0,464,102,Lilac,40);
            sheet.Box(-48,-4,460,102,Violet,40);
            string title = section switch {Sheet.Settings => "SETTINGS", Sheet.Flow => "FLOWCHART",
                Sheet.After => "AFTER STORIES", _ => "EXTRA"};
            sheet.Label(title,38,15,330,60,33,TextAlignmentOptions.Center,YuzuUI.Light,true);
            if (!flow) sheet.Box(60,142,1800,830,Ink,14);
            var back = sheet.Key(IsPlayRoot ? T("돌아가기","Return") : T("타이틀","Title screen"),
                1560,996,300,60,ClosePanel,false,25);
            if (tab!=8) editShortcut=-1;
            if (section == Sheet.Settings) DrawSettings();
            else if (flow) DrawFlow();
            else DrawGallery();
            KedUIUtil.Focus(back);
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
            if (_dialog != null || _exiting || Blocked || !Application.isFocused) return false;
            if (_ui.TopPanel is StoryPanel)
            {
                if (readerBack != null)
                {
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.RightArrow)) readerNext?.Invoke();
                }
                else if (section == Sheet.Settings && Input.GetKeyDown(KeyCode.Tab))
                {
                    tab = (tab+1)%10;
                    DrawSheet();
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
