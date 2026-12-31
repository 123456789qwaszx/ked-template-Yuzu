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
        enum Sheet { Flow, Extra, After }
        YuzuUI sheet;
        Sheet section;
        Action readerBack, readerNext;
        int tab, page, chapter, node, musicPage;
        string YuzuKey => (Library?.Scope ?? "Yuzu.") + "UI.";
        bool Flag(string key, bool initial = true) => PlayerPrefs.GetInt(YuzuKey+key,initial ? 1 : 0) != 0;
        void FlagSet(string key,bool value) => PlayerPrefs.SetInt(YuzuKey+key,value ? 1 : 0);
        internal TMP_FontAsset ShellFont { get; set; }

        void OpenSheet(Sheet target,int initialTab = 0)
        {
            StopFastForward();
            HidePopup();
            if (IsPlayRoot) _controls.StopPlaybackModes();
            PushPanel<StoryPanel>(owner => {
                Unbind(owner);
                section = target;
                page = node = musicPage = 0;
                tab = initialTab;
                chapter = Mathf.Max(0,_story?.Chapters.ToList().IndexOf(_launcher?.CurrentChapter) ?? 0);
                if (section==Sheet.Flow && IsPlayRoot && _launcher.CurrentChapter is { } book)
                {
                    var active=NodeOf(book,Features.Backlogs.LastOrDefault().lineId);
                    if (active!=null) node=Mathf.Max(0,Levels(book).SelectMany(l=>l).ToList().IndexOf(active));
                }
                sheet ??= new YuzuUI(owner,ShellFont,true);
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
            sheet.Box(-1800,-1080,5520,3240,Paper,0).raycastTarget = true;
            if (!flow)
            {
                sheet.Stamp("panel",50,132,1820,847);
            }
            string title = section switch { Sheet.Flow => "FLOWCHART",
                Sheet.After => "AFTER STORIES", _ => "EXTRA" };
            string icon = section switch { Sheet.Flow => "flow",
                Sheet.After => "book", _ => "star" };
            float heading = section == Sheet.After ? 448 : 374;
            sheet.Stamp("navy",36,28,heading,91);
            sheet.Stamp("icon-"+icon,65,48,46,46,section==Sheet.Extra ? Hex("FFDC56") : Color.white);
            sheet.Label(title,120,32,heading-95,76,section==Sheet.Flow?34:38,TextAlignmentOptions.Center,Color.white,true);
            var back = sheet.Key(IsPlayRoot ? T("돌아가기","Return") : T("타이틀","Title screen"),
                1560,996,300,60,ClosePanel,false,25);
            if (flow) DrawFlow();
            else DrawGallery();
            KedUIUtil.Focus(back);
        }

        bool BackInYuzu()
        {
            if (_ui.CancelCapturedInput()) return true;
            if (customizing) { CustomizeHud(false); return true; }
            if (repeatingReverse) { repeatingReverse=false; return true; }
            if (_ui.TopPanel is StoryPanel && readerBack != null)
            {
                readerBack();
                return true;
            }
            return false;
        }

        bool TickYuzu()
        {
            if (!_configured) return false;
            ContinueSkip();
            TickReverse();
            sheet?.Fit();
            if (_dialog != null || _exiting || Blocked || !Application.isFocused || _ui.HasPanel ||
                !IsPlayRoot || _launcher.IsTransitioning || _loadingQuick)
            {
                gesture=null;
                HidePopup();
            }
            if (_dialog != null || _exiting || Blocked || !Application.isFocused) return false;
            if (_ui.InputConsumed) return true;
            if (_ui.TopPanel is YuzuSettingsPanel) return SettingsInput();
            if (_ui.TopPanel is BacklogPanel log)
            {
                var command=PressedCommand();
                if (command is YuzuCommand.LogUp or YuzuCommand.LogDown)
                    log.ScrollPage(command==YuzuCommand.LogUp);
                else if (command is YuzuCommand.Cancel or YuzuCommand.Backlog or YuzuCommand.RightClick) ClosePanel();
                else return false;
                _ui.ConsumeInput();
                return true;
            }
            if (_ui.TopPanel is StoryPanel)
            {
                if (readerBack != null)
                {
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.RightArrow)) readerNext?.Invoke();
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
