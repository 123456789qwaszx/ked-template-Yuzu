using System.Linq;
using TMPro;
using UnityEngine;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        YuzuUI sheet;
        StorySection section;
        int tab, page, chapter, node;
        string YuzuKey => (Library?.Scope ?? "Yuzu.") + "UI.";
        bool Flag(string key, bool initial = true) => PlayerPrefs.GetInt(YuzuKey + key, initial ? 1 : 0) != 0;
        void FlagSet(string key, bool value) => PlayerPrefs.SetInt(YuzuKey + key, value ? 1 : 0);
        internal TMP_FontAsset ShellFont { get; set; }

        void OpenSheet(StorySection target, int initialTab = 0)
        {
            StopFastForward();
            HidePopup();
            if (IsPlayRoot) _controls.StopPlaybackModes();
            PushPanel<StoryPanel>(owner =>
            {
                Unbind(owner);
                section = target;
                page = node = 0;
                tab = initialTab;
                chapter = Mathf.Max(0, _story?.Chapters.ToList().IndexOf(_launcher?.CurrentChapter) ?? 0);
                if (section == StorySection.Flow && IsPlayRoot && _launcher.CurrentChapter is { } book)
                {
                    var active = NodeOf(book, Features.Backlogs.LastOrDefault().lineId);
                    if (active != null) node = Mathf.Max(0, Levels(book).SelectMany(l => l).ToList().IndexOf(active));
                }
                room = owner.GetComponent<AudioSource>();
                if (target == StorySection.Extra) BindMusic(owner);
                AddBinding(owner, p => p.BackClicked += ClosePanel, p => p.BackClicked -= ClosePanel);
                AddBinding(owner, p => p.TabClicked += SelectGalleryTab, p => p.TabClicked -= SelectGalleryTab);
                AddCleanup(owner, () =>
                {
                    StopRoom();
                    room = null;
                    ClearSheet();
                    PlayerPrefs.Save();
                });
                DrawSheet();
            });
        }

        void SelectGalleryTab(int index)
        {
            if (index == tab) return;
            if (index == 3 || tab == 3) StopRoom();
            tab = index;
            page = 0;
            DrawSheet();
        }

        void ClearSheet()
        {
            if (sheet == null) return;
            sheet.Root.gameObject.SetActive(false);
            Object.Destroy(sheet.Root.gameObject);
            sheet = null;
        }

        void DrawSheet()
        {
            ClearSheet();
            var owner = _ui.GetUI<StoryPanel>();
            // 프리팹에 추가한 자식은 그대로 두고 이 목록의 수명만 관리한다.
            var content = owner.Content;
            sheet = YuzuUI.In(YuzuUI.Rect(content, "Items", 0, 0, content.rect.width, content.rect.height), ShellFont);
            owner.Present(section, tab, IsPlayRoot ? T("돌아가기", "Return") : T("타이틀", "Title screen"));
            if (section == StorySection.Flow) DrawFlow();
            else DrawGallery(owner.TabLabel(tab));
            // 탭은 재생성하지 않으므로 키보드 탐색 중인 탭의 포커스도 유지된다.
            var focus = KedUIUtil.CurrentFocus();
            if (!focus || !focus.activeInHierarchy || !focus.transform.IsChildOf(owner.transform))
                owner.FocusBack();
        }

        bool BackInYuzu()
        {
            if (_ui.CancelCapturedInput()) return true;
            if (customizing) { CustomizeHud(false); return true; }
            if (repeatingReverse) { repeatingReverse=false; return true; }
            return false;
        }

        bool TickYuzu()
        {
            if (!_configured) return false;
            ContinueSkip();
            TickReverse();
            if (_dialog != null || _exiting || Blocked || !Application.isFocused || _ui.HasPanel ||
                !IsPlayRoot || _launcher.IsTransitioning || _loadingQuick)
            {
                gesture=null;
                HidePopup();
                if (IsPlayRoot && (_ui.HasPanel || _dialog != null)) SuspendHud();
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
                if (track >= 0 && !musicPaused && room && !room.isPlaying) StopRoom();
                if (section == StorySection.Flow && Input.mouseScrollDelta.y != 0)
                    MoveFlow(Input.mouseScrollDelta.y > 0 ? -1 : 1);
                return false;
            }
            if (!IsPlayRoot || _ui.HasPanel || _launcher.IsTransitioning || _loadingQuick) return false;
            return TickHud();
        }
    }
}
