using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        internal ClassicQuickSave Quick;
        private bool _loadingQuick;

        private bool QuickPlayback => !_disposed && !_exiting && !_loadingQuick && _dialog == null &&
            IsPlayRoot && !_ui.HasPanel && !_playScreen.Options.IsShowing && !_playScreen.IsHudHidden &&
            !_launcher.IsPreview && !_launcher.IsTransitioning && _launcher.IsRunning;

        private void QuickFeedback(string message)
        {
            if (hud) hud.Notice(message);
        }

        // Direct save always appends a manual slot. Never repurpose a locked or selected record.
        private void DirectSave()
        {
            if (!QuickPlayback || !CanWriteSlot || _saves?.CanSave != true) { ShowSaveWait(); return; }
            StopFastForward();
            if (Flag("confirmDirect",false))
                Ask(T("직접 저장할까요?","Create a direct save?"),T("새 수동 기록을 추가합니다.","A new manual slot will be added."),
                    T("저장","Save"),AppendManual);
            else AppendManual();
        }

        private void AppendManual()
        {
            if (!QuickPlayback || !CanWriteSlot || _saves?.CanSave != true) { ShowSaveWait(); return; }
            bool written=false;
            try
            {
                if (_saves.TryReadSlots(out var before) && SlotIndex.Sync(before))
                {
                    var known=before.Select(row=>row.Id).ToHashSet();
                    written=_saves.TryCreate();
                    if (written && _saves.TryReadSlots(out var after) && SlotIndex.Sync(after))
                    {
                        var added=after.SingleOrDefault(row=>!known.Contains(row.Id));
                        if (added!=null)
                        {
                            Library?.SaveSlotArt(added.DataKey);
                            QuickFeedback(T("직접 저장 완료","Direct save complete")+$"  ·  {SlotIndex.Number(added.Id):00}");
                            return;
                        }
                    }
                }
            }
            catch (Exception ex) { Debug.LogException(ex); }
            QuickFeedback(written ? T("저장됨 · 목록을 확인해 주세요.","Saved. Check the slot list.") : T("저장 실패","Save failed"));
        }

        private void QuickSave()
        {
            if (!QuickPlayback || Quick == null || !Quick.CanSave) { ShowSaveWait(); return; }
            if (!CanWriteSlot) { ShowSaveWait(); return; }
            _lastInputFrame = Time.frameCount;
            StopFastForward();
            var saves = _launcher.Saves;
            var run = saves.Coordinator.PlaythroughId;
            int line = saves.Memory.NextSerial;
            if (!saves.Memory.TryCaptureResumePoint(out string position, out _))
            {
                QuickFeedback(T("지금은 저장할 수 없습니다.", "Cannot save here."));
                return;
            }

            var history=Quick.Entries();
            var old = history[0];
            if (Quick.Exists)
            {
                if (old == null)
                {
                    QuickFeedback(T("빠른 기록을 읽을 수 없습니다.", "Quick save is unreadable."));
                    return;
                }
                if (!Flag("confirmQuickSave",false)) { Write(); return; }
            }

            Dialog<SaveManagerDialog>(T("빠른 저장", "Quick save"), CloseDialog).Confirm(
                CurrentRecord(), null,
                T("최근 12건을 보관합니다. 가득 차면 가장 오래된 빠른 기록부터 교체합니다.",
                  "Keep the 12 most recent quick saves. The oldest will be replaced when full."),
                T("저장", "Save"), CloseDialog, () => { CloseDialog(); Write(); });

            void Write()
            {
                if (!QuickPlayback) return;
                // 동의한 줄이나 대상이 달라졌으면 덮지 않는다. 수동 저장으로 대체하지 않는다.
                if (run != saves.Coordinator.PlaythroughId || line != saves.Memory.NextSerial ||
                    !saves.Memory.TryCaptureResumePoint(out var now, out _) || now != position ||
                    !Quick.CanSave || !CanWriteSlot || Quick.Exists != (old != null) ||
                    Quick.Entry?.DataKey != old?.DataKey || !Quick.TrySave())
                {
                    QuickFeedback(T("빠른 저장에 실패했습니다.", "Quick save failed."));
                    return;
                }
                var saved = Quick.Entry;
                if (saved == null || saved.DataKey == old?.DataKey)
                {
                    QuickFeedback(T("저장 결과를 확인할 수 없습니다.", "Could not verify the save."));
                    return;
                }
                Library?.SaveSlotArt("quick-" + saved.DataKey);
                if (history[^1] != null) Library?.DeleteSlotArt("quick-" + history[^1].DataKey);
                QuickFeedback(T("빠른 저장 완료", "Quick save complete"));
            }
        }

        private void QuickLoad()
        {
            if (!QuickPlayback || Quick == null) return;
            _lastInputFrame = Time.frameCount;
            if (!Quick.Exists)
            {
                QuickFeedback(T("빠른 기록이 없습니다.", "No quick save yet."));
                return;
            }
            ConfirmQuickLoad(null);
        }

        private void ConfirmQuickLoad(string displayedKey, int slot=0, string popupKey=null)
        {
            bool Ready() => displayedKey == null ? QuickPlayback :
                !_disposed && !_exiting && !_loadingQuick && _dialog == null && !_launcher.IsTransitioning &&
                _ui.TopPanel is RecordPanel && _recordTab == RecordPanel.Tab.Load;
            if (!Ready()) return;

            var entry = Quick.EntryAt(slot);
            if (entry == null || (displayedKey != null && displayedKey != entry.DataKey) ||
                (popupKey != null && popupKey != entry.DataKey) || !Quick.CanLoadAt(slot))
            {
                if (displayedKey == null) QuickFeedback(T("빠른 기록을 열 수 없습니다.", "Cannot load quick save."));
                else _modals.Notice(NoticePanel.Message.LoadFailed);
                return;
            }

            StopFastForward();
            var preview = Describe(entry, T("빠른 저장", "Quick save") + $" {slot+1:00}", Library?.SlotArt("quick-" + entry.DataKey));
            if (!Flag("confirmQuickLoad")) { Load(); return; }
            Dialog<SaveManagerDialog>(T("빠른 불러오기", "Load quick save"), CloseDialog).Confirm(
                preview, null, T("이 장면부터 새 회차로 전환할까요? 빠른 기록은 그대로 남습니다.",
                    "Switch to a new run at this scene? Your quick save will be kept."),
                T("불러오기", "Load"), CloseDialog, Load);

            async void Load()
            {
                CloseDialog();
                if (!Ready()) return;
                _loadingQuick = true;
                bool changed = false;
                try
                {
                    // LoadAsync가 확인창을 열었을 때의 본문 키와 다시 대조한다.
                    changed = await Quick.LoadAsync(() =>
                    {
                        changed = true;
                        if (!_disposed) BeginSlotTransition();
                    }, entry.DataKey, slot);
                }
                catch (Exception e) { Debug.LogException(e); }
                finally { _loadingQuick = false; }
                if (!changed && Ready()) _modals.Notice(NoticePanel.Message.LoadFailed);
            }
        }

        private void PresentSpecial(LoadPage page, bool automatic)
        {
            if (automatic)
            {
                SetLabel(page, "AutoHeading", T("회차 기록", "Run history"));
                bool current = PresentRun(page, false);
                bool previous = PresentRun(page, true);
                var restore = current && previous ? PreviousRunAction() : null;
                SpecialButton(page.PreviousRun, T("직전 회차 복원", "Restore run"), restore);
                string note = restore != null
                    ? T("복원하면 두 회차가 바뀝니다. 타이틀에서 이어하기를 눌러 시작하세요.",
                        "Restoring swaps the two runs. Select Continue on the title screen to resume.")
                    : T("진행 중인 직전 회차는 타이틀의 불러오기에서 복원할 수 있습니다.",
                        "An unfinished previous run can be restored from Load on the title screen.");
                SetLabel(page, "AutoNote", note);
                return;
            }

            SetLabel(page, "QuickHeading", T("빠른 저장", "Quick save"));
            var entry = Quick?.Entry;
            bool canLoad = entry != null && Quick.CanLoad;
            var art = entry == null ? null : Library?.SlotArt("quick-" + entry.DataKey);
            var preview = entry == null ? null : Describe(entry, T("빠른 저장", "Quick save"), art);
            SetLabel(page, "QuickTitle", preview?.Title ?? (Quick?.Exists == true
                ? T("빠른 기록을 읽을 수 없습니다.", "Quick save is unreadable.")
                : T("빠른 기록이 없습니다.", "No quick save yet.")));
            SetLabel(page, "QuickMeta", preview?.Meta ?? "");
            SetLabel(page, "QuickText", preview?.Text ?? "");
            var image = KedUIUtil.FindChild<Image>(page, "QuickImage");
            image.sprite = art;
            image.gameObject.SetActive(art != null);
            SetLabel(page, "QuickNote", Quick?.Exists == true && !canLoad
                ? T("이 장면을 열 수 없습니다. 기존 기록은 보존됩니다.",
                    "This scene cannot be loaded. Your quick save has been kept.")
                : T("최근 빠른 기록입니다. 본편의 Q.LOAD에서 최대 12건을 선택할 수 있습니다.",
                    "Latest quick save. Choose from up to 12 records in Q.LOAD during play."));
            SpecialButton(KedUIUtil.FindChild<Button>(page, "QuickLoad"), T("불러오기", "Load"),
                canLoad ? () => ConfirmQuickLoad(entry.DataKey) : null);
        }

        private static void SpecialButton(Button button, string caption, Action action)
        {
            KedUIUtil.SetButton(button, action != null, action != null);
            if (action != null) KedUIUtil.Focus(Bind(button, caption, action));
            else button.onClick.RemoveAllListeners();
        }

        private bool PresentRun(LoadPage page, bool previous)
        {
            string prefix = previous ? "Previous" : "Active";
            string title = previous ? T("직전 회차", "Previous run") : T("현재 회차", "Current run");
            string meta = "";
            string detail = T("아직 기록이 없습니다.", "No run recorded yet.");
            bool available = false;
            try
            {
                var store = Library?.Store;
                string id = previous ? store?.PreviousId : store?.ActiveId;
                if (!string.IsNullOrEmpty(id))
                {
                    var run = store.LoadPlaythrough(id);
                    if (run == null || !MatchesWork(run))
                        detail = T("이 작품에서 열 수 없는 기록입니다.", "This run is unavailable for this story.");
                    else
                    {
                        string name = _story.TryGetChapter(run.ChapterId, out var chapter)
                            ? ChapterName(chapter) : run.ChapterId;
                        int time = run.PlaySeconds;
                        meta = $"{RunTimestamp(run).ToLocalTime():yyyy-MM-dd  HH:mm}    ·    " +
                            $"{time / 3600:00}:{time / 60 % 60:00}:{time % 60:00}";
                        title += "    " + name;
                        detail = run.ChapterCompleted ? T("완독", "Completed") : T("읽는 중", "In progress");
                        available = true;
                    }
                }
            }
            catch (Exception e) when (RecordReadError(e))
            {
                detail = T("회차 기록을 읽을 수 없습니다.", "Cannot read this run.");
            }
            SetLabel(page, prefix + "Title", title);
            SetLabel(page, prefix + "Meta", meta);
            SetLabel(page, prefix + "Text", detail);
            return available;
        }
    }
}
