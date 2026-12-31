#if KED_YUZU_CHECK
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.LowLevel;
using Devices = UnityEngine.InputSystem.InputSystem;
#endif

namespace Ked.Samples.UI
{
    // 별도 검수 빌드에서만 실행한다. 배포용 Player에는 진입점도 저장 폴더 재지정도 없다.
    public sealed partial class KedUIFlow
    {
        internal IEnumerator CaptureYuzu(string folder)
        {
            void Require(bool ok, string step)
            {
                if (ok) return;
                Application.Quit(1);
                throw new InvalidOperationException("Yuzu QA: " + step);
            }
            IEnumerator Wait(Func<bool> ready, string stage)
            {
                double deadline = Time.realtimeSinceStartupAsDouble + 30;
                while (!ready())
                {
                    Require(Time.realtimeSinceStartupAsDouble < deadline, stage);
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(.45f);
            }
            IEnumerator Shot(string name, Func<bool> ready)
            {
                yield return Wait(ready, name);
                yield return new WaitForEndOfFrame();
                Require(ready(), name);
                var image = ScreenCapture.CaptureScreenshotAsTexture();
                try { File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG()); }
                finally { UnityEngine.Object.Destroy(image); }
                Debug.Log("YUZU_SCREEN " + name);
            }
            void ReadNext(bool onlyDisplayed = false)
            {
                if (!_playScreen.TurnPage(1) && (!onlyDisplayed || InLine())) _runtime.AdvanceDispatcher.DispatchAdvance();
            }
            bool InLine() => IsPlayRoot && _runtime.LineFlow.DisplayedLine != null &&
                IsRunning && !_launcher.IsTransitioning && !_ui.HasPanel;
            yield return Shot("title", () => HomeVisible);
            bool summer = _story.StartChapterId == "summer_frequency_01";
            Require(summer && ClassicLibrary.BackgroundArt("cover") != null, "sample");
            Require(_ui.GetUI<TitleScreen>().TryGetRect(nameof(TitleScreen.Refs.OpenSettings), out var settingsRect),
                "title settings button");
            var settingsKey = settingsRect.GetComponent<UnityEngine.UI.Button>();
            long bytesBefore=UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
            var elapsed=System.Diagnostics.Stopwatch.StartNew();
            settingsKey.onClick.Invoke();
            double openMs=elapsed.Elapsed.TotalMilliseconds;
            long openBytes=UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong()-bytesBefore;
            YuzuCommand Assigned(KeyCode key) => keymap.Resolve(new YuzuBindings.Chord(key));
            yield return Shot("settings", () => _ui.TopPanel is YuzuSettingsPanel);
            foreach (var slider in settingsPage.Content.GetComponentsInChildren<UnityEngine.UI.Slider>())
            {
                var track = (RectTransform)slider.fillRect.parent;
                Require(Mathf.Abs(slider.fillRect.rect.width - track.rect.width*slider.normalizedValue)<.5f, "slider fill width");
            }
            for (int tab=1;tab<10;tab++)
            {
                settingsPanel.tabs[tab].onClick.Invoke();
                yield return Shot("settings-"+tab, () => _ui.TopPanel is YuzuSettingsPanel);
                if(tab==7)
                {
                    var cmd=settingsPage.Content.Find("Command 16").gameObject;
                    var dest=settingsPage.Content.Find("Mouse Slot 6").gameObject;
                    var drag=new PointerEventData(EventSystem.current){pointerDrag=cmd};
                    int original=Binding(6);
                    ExecuteEvents.Execute(cmd,drag,ExecuteEvents.beginDragHandler);
                    ExecuteEvents.Execute(dest,drag,ExecuteEvents.dropHandler);
                    ExecuteEvents.Execute(cmd,drag,ExecuteEvents.endDragHandler);
                    Require(Binding(6)==16,"drag to assign flowchart");
                    settingsPage.Content.GetComponentsInChildren<YuzuButton>().Single(k=>k.name=="Command "+original).onClick.Invoke();
                    Require(Binding(6)==original,"restore mouse shortcut");
                    Require(GestureSlot(Vector2.left*100,1080)==4 && GestureSlot(Vector2.up*100,1080)==6 &&
                        GestureSlot(Vector2.down*100,1080)==7 && GestureSlot(Vector2.right*100,1080)==5 &&
                        GestureSlot(Vector2.one,1080)==-1,"mouse directions");
                    Require(Assigned(KeyCode.S)==YuzuCommand.DirectSave && keymap.Resolve(new YuzuBindings.Chord(KeyCode.S,true))==YuzuCommand.Save && Assigned(KeyCode.W)==YuzuCommand.Flowchart,
                        "save and flow shortcuts");
                }
                if(tab==8)
                {
                    var keyboard=(YuzuKeyboardPage)settingsPage;
                    var key=keyboard.KeyButton(YuzuCommand.Skip,0);
                    var other=keyboard.KeyButton(YuzuCommand.Load,0);
                    int instances=keyboard.GetComponentsInChildren<YuzuButton>(true).Length;
                    key.onClick.Invoke();
                    yield return Shot("keyboard-assign",()=>editingKey!=null && _ui.HasInputCapture);
                    Require(!AssignKey(new YuzuBindings.Chord(KeyCode.F2)) && editingKey!=null,
                        "existing assignment protected");
                    bytesBefore=UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
                    elapsed.Restart();
                    bool cleared=AssignKey(default);
                    double editMs=elapsed.Elapsed.TotalMilliseconds;
                    long editBytes=UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong()-bytesBefore;
                    Require(cleared,"clear F7");
                    Debug.Log($"YUZU_PROFILE openMs={openMs:0.###} editMs={editMs:0.###} heapDeltaOpen={openBytes} heapDeltaEdit={editBytes} keyboardButtons={instances}");
                    LoadShortcuts();
                    Require(Assigned(KeyCode.F7)==YuzuCommand.Disabled && !ShortcutHint(YuzuCommand.Skip).Contains("F7") &&
                        KedUIUtil.CurrentFocus()==key.gameObject,"disable, reload and restore focus");
                    key.onClick.Invoke();
                    Require(BackInYuzu() && Assigned(KeyCode.F7)==YuzuCommand.Disabled && editingKey==null,"cancel reassignment");
                    keyboard.KeyButton(YuzuCommand.HideWindow,0).onClick.Invoke();
                    Require(AssignKey(new YuzuBindings.Chord(KeyCode.F7)) && ShortcutHint(YuzuCommand.HideWindow).Contains("F7"),"live binding hint");
                    Require(other==keyboard.KeyButton(YuzuCommand.Load,0) &&
                        instances==keyboard.GetComponentsInChildren<YuzuButton>(true).Length,"stable keyboard controls");
                }
                if(tab==9)
                {
                    settingsPage.Content.GetComponentsInChildren<YuzuButton>().Single(b=>b.name=="Command 23").onClick.Invoke();
                    Require(Binding(1)==DisabledCommand,"disable gamepad button");
                    var pad=(YuzuGamepadPage)settingsPage;
                    pad.remap.onClick.Invoke();
                    Require(padCapture!=null && _ui.HasInputCapture,"pad capture");
                    RemapPad(0);
                    LoadShortcuts();
                    Require(PadLabel(1)=="A" && PadLabel(13)=="X" && !_ui.HasInputCapture,"pad swap and reload");
                    ResetDevice(9);
                    Require(PadLabel(1)=="X" && Binding(1)==(int)YuzuCommand.Save && Assigned(KeyCode.F7)==YuzuCommand.HideWindow,"pad reset is isolated");
#if ENABLE_INPUT_SYSTEM
                    KedUIUtil.ClearFocus();
                    var controller=Devices.AddDevice<UnityEngine.InputSystem.Gamepad>();
                    try
                    {
                        GamepadButton[] buttons={ GamepadButton.South,GamepadButton.East,GamepadButton.West,GamepadButton.North,
                            GamepadButton.LeftShoulder,GamepadButton.RightShoulder,GamepadButton.Select,GamepadButton.Start,
                            GamepadButton.LeftStick,GamepadButton.RightStick };
                        for (int id=0;id<12;id++)
                        {
                            var state=id<10 ? new GamepadState(buttons[id]) :
                                new GamepadState {leftTrigger=id==10?1:0,rightTrigger=id==11?1:0};
                            Devices.QueueStateEvent(controller,state);
                            yield return null;
                            Require(PadPressed(id) && PadPressed(id,true) &&
                                PressedCommand()==DeviceDefaults[PadSlots[Array.IndexOf(physicalButtons,id)]],"pad press "+id);
                            Devices.QueueStateEvent(controller,new GamepadState());
                            yield return null;
                            Require(!PadPressed(id,true),"pad release "+id);
                        }
                        Debug.Log("YUZU_GAMEPAD_OK");
                    }
                    finally { Devices.RemoveDevice(controller); }
#endif
                }
            }
            ClosePanel();
            yield return Wait(() => HomeVisible, "home");

            var physicalSkip = _controls.SkipHeld;
            var focusBlock = _controls.BlockLocalInput;
            bool ctrl = false;
            _controls.SkipHeld = () => ctrl;
            _controls.BlockLocalInput = () => false; // The capture player may be in the background.
            for (int route = 0; route < 2; route++)
            {
                OpenSheet(StorySection.Flow);
                if (route == 0)
                {
                    yield return Shot("story", () => _ui.TopPanel is StoryPanel);
                    Require(sheet.Root.GetComponentsInChildren<YuzuButton>().Any(b=>b.name==_story.Chapters[0].StartNode
                        .NextOptions.First(o=>!o.IsAuto).ChoiceLabel),"first visit choice");
                    BeginChapter(_story.StartChapterId);
                    if (summer)
                    {
                        yield return Shot("first", () => InLine() && _runtime.LineFlow.DisplayedLine.Line.Id == "line:sf01_001");
                        Require(ProjectSounds.Resolve("shore") != null, "shore");
                    }
                    // 여름의 004는 누적 서술이다. 대화창이 다시 나타나는 005에서 편집한다.
                    string dialogue = summer ? "line:sf01_005" : "line:db01_005";
                    double until = Time.realtimeSinceStartupAsDouble + 60;
                    while (!InLine() || _runtime.LineFlow.DisplayedLine.Line.Id != dialogue)
                    {
                        Require(Time.realtimeSinceStartupAsDouble < until, "dialogue surface");
                        ReadNext(onlyDisplayed: true);
                        yield return new WaitForSecondsRealtime(.16f);
                    }
                    yield return Shot("dialogue", () => InLine() && _projectDialogue.IsShowing);
                    RunHud(YuzuCommand.Backlog);
                    yield return Shot("backlog-live",()=>_ui.TopPanel is BacklogPanel);
                    var logPanel=(BacklogPanel)_ui.TopPanel;
                    logPanel.ScrollPage(true);
                    logPanel.ScrollPage(false);
                    var rows=logPanel.GetComponentsInChildren<BacklogRow>();
                    var scroll=logPanel.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
                    Require(scroll.GetComponent<UnityEngine.UI.Image>().color.a<.65f,"translucent log");
                    var hover=rows.Single(r=>r.Index==3).transform.Find("Feather").gameObject;
                    Require(hover.GetComponent<UnityEngine.UI.Button>().interactable,"recorded scene 004");
                    var pointer=new PointerEventData(EventSystem.current);
                    var stage=logPanel.transform.Find("Backlog Stage");
                    Require(stage && stage.childCount>0,"recorded scene 005");
                    var cache=new YuzuLogScene();
                    cache.Load(Library.LogCache);
                    Require(cache.Has(Features.Backlogs[3]),"persistent log pose");
                    var pose=(RectTransform)stage.GetChild(0);
                    var initial=(pose.sizeDelta,pose.anchoredPosition);
                    ExecuteEvents.Execute(hover,pointer,ExecuteEvents.pointerEnterHandler);
                    yield return Shot("backlog-preview",()=>_ui.TopPanel is BacklogPanel);
                    Require(initial!=(pose.sizeDelta,pose.anchoredPosition),"preview camera change");
                    ExecuteEvents.Execute(hover,pointer,ExecuteEvents.pointerExitHandler);
                    Require(initial==(pose.sizeDelta,pose.anchoredPosition),"camera restored");
                    var mic=rows.Single(r=>r.Index==0).GetComponentsInChildren<UnityEngine.UI.Button>().Single(v=>v.name=="RowVoice");
                    Require(mic.IsInteractable(),"voice button");
                    mic.onClick.Invoke();
                    Require(Features.IsVoiceReplaying,"voice replay");
                    mic.onClick.Invoke();
                    Require(!Features.IsVoiceReplaying,"voice stop");
                    ClosePanel();
                    yield return Wait(InLine,"leave preview");
                    Require(_runtime.LineFlow.DisplayedLine.Line.Id==dialogue && Features.Backlogs.Count==5,"preview preserves progress");
                    ToggleSceneOnly();
                    Require(_playScreen.IsHudHidden,"hidden HUD");
                    RunHud(YuzuCommand.Settings);
                    Require(!_ui.HasPanel,"settings blocked while hidden");
                    RunHud(Assigned(KeyCode.F7));
                    Require(!_playScreen.IsHudHidden,"restore HUD via reassigned key");
                    ResetDevice(8);
                    Require(ShortcutHint(YuzuCommand.Skip).Contains("F7"),"restore keyboard defaults");
                    yield return Wait(InLine,"HUD ready");
                    var saveKey=hud.ButtonFor(YuzuCommand.Save);
                    var loadKey=hud.ButtonFor(YuzuCommand.Load);
                    var beforeX=((RectTransform)saveKey.transform).anchoredPosition.x;
                    var order=hud.Swap(YuzuCommand.Save,YuzuCommand.Load);
                    hud.ApplyOrder(order);
                    Require(((RectTransform)loadKey.transform).anchoredPosition.x==beforeX,"HUD order restored");
                    hud.ApplyOrder("");
                    var skipKey=hud.ButtonFor(YuzuCommand.Skip);
                    ExecuteEvents.Execute(skipKey.gameObject,pointer,ExecuteEvents.pointerEnterHandler);
                    yield return Shot("shortcut-hover",()=>hud.hint.text.Contains("Ctrl") && hud.hint.text.Contains("F7"));
                    ExecuteEvents.Execute(skipKey.gameObject,pointer,ExecuteEvents.pointerExitHandler);
                    skipKey.Pulse();
                    Require(skipKey.image.canvasRenderer.GetAlpha()>.99f,"instant shortcut press");
                    yield return new WaitForSecondsRealtime(.35f);
                    Require(skipKey.image.canvasRenderer.GetAlpha()<.01f,"shortcut release fade");
                    var system=hud.ButtonFor(YuzuCommand.Settings).gameObject;
                    ExecuteEvents.Execute(system,pointer,ExecuteEvents.pointerEnterHandler);
                    Require(quickPopup.Current==null && quickPopup.Pending==YuzuCommand.Settings,"hover does not open immediately");
                    ExecuteEvents.Execute(system,pointer,ExecuteEvents.pointerExitHandler);
                    Require(quickPopup.Pending==null,"passing over a popup button cancels the request");
                    RunHud(YuzuCommand.Volume);
                    yield return Shot("volume",()=>quickPopup.Current==YuzuCommand.Volume);
                    RunHud(YuzuCommand.Volume);
                    Require(quickPopup.Current==null,"volume shortcut closes its own panel");
                    var quickView=hud.popup;
                    var fixedSlider=quickView.speed.slider;
                    ShowPopup(YuzuCommand.Save);
                    yield return Shot("direct",()=>quickView.alternate.isActiveAndEnabled);
                    HidePopup();
                    ShowPopup(YuzuCommand.FavoriteVoice);
                    yield return Shot("voices",()=>quickView.alternate.isActiveAndEnabled);
                    HidePopup();
                    ShowPopup(YuzuCommand.QuickLoad);
                    Require(quickView.load.frame.gameObject.activeInHierarchy && quickView.slots.Length==12,"quick load layout");
                    quickView.load.close.onClick.Invoke();
                    Require(!_ui.HasInputCapture && !quickView.gameObject.activeSelf,"close popup and release input");
                    bool readBefore=OnlyRead;
                    for(int attempt=0;attempt<3;attempt++)
                    {
                        ShowPopup(YuzuCommand.Settings);
                        Require(quickView.speed.slider==fixedSlider && _ui.HasInputCapture,"persistent popup controls");
                        (readBefore?quickView.all:quickView.skip).onClick.Invoke();
                        Require(OnlyRead!=readBefore && Flag("ctrlOnlyRead",OnlyRead)==readBefore,"independent hold policy");
                        (readBefore?quickView.skip:quickView.all).onClick.Invoke();
                        Require(OnlyRead==readBefore,"restore read policy");
                        if (attempt<2) HidePopup();
                    }
                    yield return Shot("popup", () => InLine() && quickPopup.Current==YuzuCommand.Settings);
                    KedUIUtil.Focus(quickView.skip);
                    Require(BackInYuzu() && KedUIUtil.CurrentFocus()==system && !_ui.HasInputCapture,"dismiss popup and restore focus");
                    KedUIUtil.ClearFocus();
                    yield return null;
                    hud.ButtonFor(YuzuCommand.Settings).onClick.Invoke();
                    yield return Wait(() => _ui.TopPanel is YuzuSettingsPanel,"open settings from HUD");
                    settingsPanel.tabs[8].onClick.Invoke();
                    var keyPage=(YuzuKeyboardPage)settingsPage;
                    var held=keyPage.KeyButton(YuzuCommand.Skip,0);
                    for(int repeat=0;repeat<3;repeat++)
                    {
                        settingsPanel.tabs[0].onClick.Invoke();
                        settingsPanel.tabs[8].onClick.Invoke();
                        Require(held==keyPage.KeyButton(YuzuCommand.Skip,0),"keyboard object identity");
                        held.onClick.Invoke();
                        Require(AssignKey(new YuzuBindings.Chord(KeyCode.F1)),"set F1");
                        held.onClick.Invoke();
                        Require(AssignKey(new YuzuBindings.Chord(KeyCode.F7)),"restore F7");
                    }
                    held.onClick.Invoke();
                    settingsPanel.back.onClick.Invoke();
                    Require(_ui.TopPanel==settingsPanel && !_ui.HasInputCapture,"first Back cancels edit");
                    yield return null;
                    settingsPanel.back.onClick.Invoke();
                    yield return Wait(InLine,"return from HUD settings");
                    Require(_runtime.LineFlow.DisplayedLine.Line.Id==dialogue && !_ui.HasInputCapture &&
                        Assigned(KeyCode.F7)==YuzuCommand.Skip,"HUD settings preserve playback and bindings");
                    Debug.Log("YUZU_HUD_SETTINGS_OK");
                    HandleTitleClicked();
                    yield return Shot("confirm",()=>_ui.TopPanel is ConfirmPanel);
                    _modals.TryCancel();
                    string line = _runtime.LineFlow.DisplayedLine.Line.Id;
                    // 검수용 저장을 먼저 만들고 같은 대사에서 수정·거절·복구 후 실제 슬롯을 다시 읽는다.
                    yield return Wait(() => _saves.CanSave && InLine(), "ready to save");
                    RunHud(Assigned(KeyCode.F4));
                    yield return Wait(()=>settingsPage is YuzuDisplayPage,"display shortcuts");
                    ClosePanel();
                    yield return Wait(InLine,"return from display");
                    RunHud(Assigned(KeyCode.F11));
                    Require(_dialog is SaveManagerDialog,"F11 invokes quick save");
                    CloseDialog();
                    yield return Wait(InLine,"dismiss quick save");
                    Require(!Quick.Exists && Quick.TrySave(),"first quick record");
                    string firstKey=Quick.Entry.DataKey;
                    string secondKey=null;
                    for(int i=0;i<12;i++)
                    {
                        RunHud(Assigned(KeyCode.F11));
                        if (i==0) secondKey=Quick.Entry.DataKey;
                        yield return null;
                    }
                    var savedKeys=Quick.Entries().Select(r=>r?.DataKey).ToArray();
                    Require(savedKeys.All(k=>k!=null) && savedKeys.Distinct().Count()==12 &&
                        savedKeys[11]==secondKey && !savedKeys.Contains(firstKey),"rotate 12 quick saves");
                    Require(!Quick.LoadAsync(null,firstKey,11).GetAwaiter().GetResult(),"stale quick save rejected");
                    RunHud(Assigned(KeyCode.S));
                    Require(_saves.TryReadSlots(out var slots) && slots.Count == 1, "read slot");
                    string slotId = slots[0].Id;
                    string[] before = SlotDigests(folder);
                    yield return CaptureDialogue(Shot, InLine);
                    Require(_runtime.LineFlow.DisplayedLine.Line.Id == line, "unchanged line");
                    Require(before.SequenceEqual(SlotDigests(folder)) && _saves.TryReadSlots(out slots) &&
                        slots.Count == 1 && slots[0].Id == slotId, "unchanged slot");
                    ShowPopup(YuzuCommand.QuickLoad);
                    yield return Shot("slots",()=>quickPopup.Current==YuzuCommand.QuickLoad);
                    Require(quickView.slots.All(b=>b.interactable),"all quick saves actionable");
                    quickView.slots[11].onClick.Invoke();
                    Require(_dialog is SaveManagerDialog && !_ui.HasInputCapture,"select old quick save");
                    CloseDialog();
                    yield return Wait(InLine,"cancel old quick load");
                    RunHud(Assigned(KeyCode.F12));
                    Require(_dialog is SaveManagerDialog,"F12 quick load");
                    CloseDialog();
                    yield return Wait(InLine,"cancel latest quick load");
                    Require(_controls.CanRewind,"history available");
                    long historyIndex=_runtime.Unit.LastHistoryIndex;
                    RunHud(Assigned(KeyCode.Backspace));
                    yield return Wait(()=>InLine() && !_controls.Rewinding && _runtime.Unit.LastHistoryIndex<historyIndex,"one line back");
                    long prior=_runtime.Unit.LastHistoryIndex;
                    RunHud(Assigned(KeyCode.D),true);
                    yield return Wait(()=>InLine() && !_controls.Rewinding && _runtime.Unit.LastHistoryIndex<prior,"reverse skip");
                    Require(!repeatingReverse,"reverse ends on release");
                    var currentRun=_launcher.Saves.Coordinator.PlaythroughId;
                    FlagSet("confirmQuickLoad",false);
                    ShowPopup(YuzuCommand.QuickLoad);
                    quickView.slots[11].onClick.Invoke();
                    yield return Wait(()=>InLine() && !_loadingQuick && currentRun!=_launcher.Saves.Coordinator.PlaythroughId &&
                        _runtime.LineFlow.DisplayedLine.Line.Id==line,"restore old quick save");
                    FlagSet("confirmQuickLoad",true);
                    Require(savedKeys.SequenceEqual(Quick.Entries().Select(r=>r.DataKey)),"load preserves quick history");
                    Debug.Log("YUZU_RECORD_COMMANDS_OK");
                    OpenSave();
                    yield return Shot("save", () => _ui.TopPanel is RecordPanel);
                    ClosePanel();
                    yield return Wait(InLine, "close save");
                    OpenLoad();
                    yield return Shot("load", () => _ui.TopPanel is RecordPanel);
                    var load = _saves.LoadAsync(slots[0].Id, CloseAllPanels);
                    yield return Wait(() => load.IsCompleted, "load slot");
                    Require(load.GetAwaiter().GetResult(), "restore slot");
                    yield return Wait(() => InLine() && _runtime.LineFlow.DisplayedLine.Line.Id == line, "restored line");
                    ReturnToTitle();
                    yield return Wait(() => HomeVisible && HasResumePoint(), "saved game on title");
                    HandleContinueClicked();
                    yield return Shot("resumed", () => InLine() && _runtime.LineFlow.DisplayedLine.Line.Id == line);
                    OpenBacklog();
                    yield return Shot("backlog", () => _ui.TopPanel is BacklogPanel);
                    ClosePanel();
                }
                else
                {
                    yield return Wait(() => _ui.TopPanel is StoryPanel, "restart");
                    CloseAllPanels();
                    _launcher.StartChapter(_story.StartChapterId);
                }
                yield return Wait(InLine, "playing");
                double deadline = Time.realtimeSinceStartupAsDouble + 160;
                bool submitted = false;
                bool onlyRead = OnlyRead;
                var lines = new System.Collections.Generic.List<string>();
                while (!(_ui.TopPanel is EpisodeEndPanel))
                {
                    Require(Time.realtimeSinceStartupAsDouble < deadline, "chapter end");
                    if (summer && InLine())
                    {
                        string id = _runtime.LineFlow.DisplayedLine.Line.Id;
                        if (lines.LastOrDefault() != id) lines.Add(id);
                        if (!submitted && id == "line:sf01_006" && !_playScreen.Options.IsShowing)
                        {
                            FlagSet("ctrlOnlyRead",false);
                            ctrl = true;
                            yield return null;
                            continue;
                        }
                    }
                    if (_playScreen.Options.IsShowing)
                    {
                        if (!submitted)
                        {
                            var choices = _playScreen.GetComponentsInChildren<CustomOptionItem>()
                                .Where(i => i.IsBound && i.IsInteractable()).ToArray();
                            if (choices.Length == 2)
                            {
                                Require(ctrl && !Skipping,"Ctrl pauses at choice");
                                RunHud(YuzuCommand.Skip);
                                Require(!Skipping && _playScreen.Options.IsShowing,"skip command ignored at choice");
                                if (route == 0)
                                {
                                    yield return Shot("choice", () => _playScreen.Options.IsShowing);
                                    RunHud(Assigned(KeyCode.W));
                                    yield return Shot("flow-at-choice",()=>_ui.TopPanel is StoryPanel);
                                    Require(_playScreen.Options.IsShowing && sheet.Root.GetComponentsInChildren<YuzuButton>()
                                        .Count(k=>_story.Chapters[0].StartNode.NextOptions.Any(e=>e.ChoiceLabel==k.name))==2,"choices in flow");
                                    ClosePanel();
                                    yield return Wait(()=>!_ui.HasPanel && _playScreen.Options.IsShowing,"choice remains pending");
                                }
                                else ctrl = false;
                                yield return new WaitForSecondsRealtime(.2f);
                                Require(!Skipping && _playScreen.Options.IsShowing,"choice waits for submit");
                                KedUIUtil.Focus(choices[route]);
                                choices[route].OnSubmit(new BaseEventData(EventSystem.current));
                                Require(_playScreen.Options.IsShowing,"unmapped EventSystem submit is ignored");
                                RunHud(Assigned(route==0 ? KeyCode.Return : KeyCode.Space));
                                submitted = true;
                                string first = route == 0 ? "line:sf01_007" : "line:sf01_010";
                                while (!InLine() || _runtime.LineFlow.DisplayedLine.Line.Id != first)
                                {
                                    Require(Time.realtimeSinceStartupAsDouble < deadline,"branch entry");
                                    yield return null;
                                }
                                yield return new WaitForEndOfFrame();
                                Require(Skipping == ctrl,"resume only while Ctrl is held, route "+route);
                                ctrl = false;
                                yield return new WaitForSecondsRealtime(.12f);
                                Require(!Skipping, "release Ctrl");
                                FlagSet("ctrlOnlyRead",true);
                                ctrl = true;
                                yield return new WaitForSecondsRealtime(.55f);
                                Require(!Skipping && !Library.WasRead && _runtime.LineFlow.DisplayedLine.Line.Id == first,
                                    "unread branch protected");
                                ctrl = false;
                                FlagSet("ctrlOnlyRead",onlyRead);
                                Debug.Log("YUZU_CTRL_CHOICE_OK route="+route);
                            }
                        }
                    }
                    else if (!_ui.HasPanel) ReadNext();
                    yield return new WaitForSecondsRealtime(.16f);
                }
                var save = Library.Store.LoadActive();
                Require(submitted && save.ChapterCompleted, "route " + route);
                if (summer)
                {
                    Debug.Log("KED_SUMMER_ROUTE " + route + " " + string.Join(" ", lines));
                    var expected = new[] { 6 }.Concat(Enumerable.Range(route == 0 ? 7 : 10, 3))
                        .Concat(Enumerable.Range(13, 5)).Select(n => $"line:sf01_{n:000}");
                    Require(lines.SkipWhile(id => id != "line:sf01_006").SequenceEqual(expected),
                        "summer choice, branch and reunion " + route);
                }
                else Require(save.Scenes.Count == 4 && save.Stats["trust"] == 1 - route, "trust " + route);
                yield return Shot(route == 0 ? "ending-a" : "ending-b", () => _ui.TopPanel is EpisodeEndPanel);
                ReturnToTitle();
                yield return Wait(() => HomeVisible && !_exiting, "title after ending");
            }
            Require(summer ? Library.Ended("summer_frequency_01") && Album().Count == 3 && Album().All(Library.Seen)
                : Library.Ended("dune_bazaar_01/tip") && Library.Ended("dune_bazaar_01/alone") &&
                  Album().Any(Library.Seen), "extras unlocked");
            foreach (StorySection target in new[]{ StorySection.Extra, StorySection.Flow, StorySection.After })
            {
                OpenSheet(target);
                yield return Shot(target.ToString(),()=>_ui.TopPanel is StoryPanel);
                if (target==StorySection.Extra)
                {
                    for(int t=1;t<=3;t++) {tab=t;DrawSheet();yield return Shot("extra-"+t,()=>_ui.TopPanel is StoryPanel);}
                }
                if (target==StorySection.Flow)
                {
                    foreach(var edge in _story.Chapters[0].StartNode.NextOptions.Where(e=>!e.IsAuto))
                        Require(sheet.Root.GetComponentsInChildren<YuzuButton>().Any(k=>k.name==edge.ChoiceLabel),"inline "+edge.ChoiceLabel);
                    var branches=sheet.Root.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="선택지 보기" || b.name=="Choices");
                    branches.onClick.Invoke();
                    yield return Shot("branches",()=>_ui.TopPanel is BranchPanel);
                    _ui.TryCancelModal();
                }
                if (target==StorySection.After)
                {
                    ReadCard(ArchiveEntries(ArchiveKind.Epilogue).First(e=>e.Unlocked));
                    yield return Shot("epilogue",()=>_dialog is EpilogueDialog);
                    CloseDialog();
                }
                ClosePanel();
                yield return Wait(()=>HomeVisible,"back from StorySection");
            }
            // A toggle has no physical hold to resume after the choice.
            _launcher.StartChapter(_story.StartChapterId);
            yield return Wait(InLine,"toggle run");
            bool restoreReadOnly=OnlyRead;
            SettingsValues.ReadOnlySkip=false;
            RunHud(YuzuCommand.Skip);
            Require(Skipping,"toggle starts skipping");
            yield return Wait(()=>_playScreen.Options.IsShowing,"toggle reaches choice");
            Require(!Skipping,"toggle stops at choice");
            KedUIUtil.Focus(_playScreen.GetComponentsInChildren<CustomOptionItem>().First(i=>i.IsBound && i.IsInteractable()));
            RunHud(YuzuCommand.LeftClick);
            yield return Wait(()=>InLine() && _runtime.LineFlow.DisplayedLine.Line.Id=="line:sf01_007","toggle branch");
            Require(!Skipping,"toggle stays off after choice");
            ReturnToTitle();
            yield return Wait(()=>HomeVisible,"repeat toggle run");
            FlagSet("resumeSkip",true);
            _launcher.StartChapter(_story.StartChapterId);
            yield return Wait(InLine,"toggle resume run");
            RunHud(YuzuCommand.Skip);
            yield return Wait(()=>_playScreen.Options.IsShowing,"toggle with resume reaches choice");
            Require(!Skipping,"toggle resume waits at choice");
            KedUIUtil.Focus(_playScreen.GetComponentsInChildren<CustomOptionItem>().First(i=>i.IsBound && i.IsInteractable()));
            RunHud(YuzuCommand.Advance);
            yield return null;
            yield return new WaitForEndOfFrame();
            Require(Skipping && !_playScreen.Options.IsShowing,"toggle resume enabled");
            _controls.StopPlaybackModes();
            FlagSet("resumeSkip",false);
            SettingsValues.ReadOnlySkip=restoreReadOnly;
            _controls.SkipHeld = physicalSkip;
            _controls.BlockLocalInput = focusBlock;
            Debug.Log("YUZU_TOGGLE_CHOICE_OK");
            File.WriteAllText(Path.Combine(folder, "passed.txt"), Library.Title + " · 104/36, reject, repair, reset, unchanged slot, restore, both routes, extras, shortcuts and held / released / toggle skip");
            Application.Quit(0);
        }

        private static string Digest(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        private static string[] SlotDigests(string folder)
        {
            var root = Path.Combine(folder, "saves");
            var files = Directory.GetFiles(Path.Combine(root, "save-slot-data"), "*.json");
            if (files.Length == 0) throw new InvalidDataException("Missing QA slot");
            return files.Append(Path.Combine(root, "save-slots.json")).OrderBy(p => p, StringComparer.Ordinal)
                .Select(p => Path.GetFileName(p) + ":" + Digest(File.ReadAllBytes(p))).ToArray();
        }

        private IEnumerator CaptureDialogue(Func<string, Func<bool>, IEnumerator> shot, Func<bool> inLine)
        {
            var view = _projectDialogue;
            int width = Screen.width, height = Screen.height;
            var ui = Path.Combine(view.DesignRoot, "game", "ui");
            if (Directory.Exists(ui)) throw new InvalidDataException("Expected pristine QA project");
            var png = File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(Application.dataPath), "dialogue-qa.png"));
            string name = Digest(png) + ".png";
            string image = Path.Combine(ui, "images", name);
            string config = Path.Combine(ui, "overrides.json");
            Directory.CreateDirectory(Path.GetDirectoryName(image));
            void Write(int bottom, int? size)
            {
                var props = new Newtonsoft.Json.Linq.JObject
                {
                    ["image"] = "game/ui/images/" + name, ["bottom"] = bottom
                };
                if (size.HasValue) props["size"] = size.Value;
                var design = new Newtonsoft.Json.Linq.JObject { ["formatVersion"] = 1, ["dialogue"] = props };
                File.WriteAllText(config, design.ToString());
            }

            float defaultSize = view.BoundBox.Line.fontSize;
            float speakerSize = view.BoundBox.Name.fontSize;
            bool Visible() => inLine() && view.IsShowing && view.DialogueSprite != null &&
                view.Accepted.Bottom == 104 && Mathf.Approximately(view.BoundBox.Root.anchoredPosition.y, 58) &&
                Mathf.Approximately(view.BoundBox.Name.fontSize, speakerSize);
            bool Modified() => view.Requested == view.Accepted && Visible() && view.Accepted.Size == 36 &&
                Mathf.Approximately(view.BoundBox.Line.fontSize, 36 * SettingsValues.TextScale);

            File.WriteAllBytes(image, png);
            Write(104, 36);
            Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            yield return shot("dialogue-16x9", () => Modified() && Screen.width == 1600 && Screen.height == 900);
            Screen.SetResolution(2100, 900, FullScreenMode.Windowed);
            yield return shot("dialogue-21x9", () => Modified() && Screen.width == 2100 && Screen.height == 900);

            // 다른 수치도 함께 보낸다. 잘못된 그림이 섞이면 직전 정상 세트 전체를 유지해야 한다.
            var previous = view.Accepted;
            var sprite = view.DialogueSprite;
            File.WriteAllBytes(image, png.Take(png.Length - 12).ToArray());
            Write(64, 32);
            yield return shot("dialogue-rejected", () => view.Requested.Property == "image" &&
                view.Requested.Bottom == 64 && view.Requested.Size == 32 && view.Accepted == previous &&
                view.DialogueSprite == sprite && Visible() && Mathf.Approximately(view.BoundBox.Line.fontSize, 36 * SettingsValues.TextScale));
            // JSON을 다시 쓰지 않아도 같은 경로의 PNG 복구를 감지해야 한다.
            File.WriteAllBytes(image, png);
            yield return shot("dialogue-repaired", () => view.Requested == view.Accepted && view.IsShowing &&
                view.Accepted.Bottom == 64 && view.Accepted.Size == 32 && view.DialogueSprite != null &&
                Mathf.Approximately(view.BoundBox.Root.anchoredPosition.y, 18) &&
                Mathf.Approximately(view.BoundBox.Line.fontSize, 32 * SettingsValues.TextScale));
            Write(104, null);
            yield return shot("dialogue-reset-size", () => view.Requested == view.Accepted && Visible() &&
                view.Accepted.Size == null && Mathf.Approximately(view.BoundBox.Line.fontSize, defaultSize));
            File.Delete(config);
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            yield return shot("dialogue-reset", () => inLine() && view.Requested == view.Accepted && view.IsShowing &&
                view.DialogueSprite == null && view.Accepted.Bottom == null && view.Accepted.Size == null &&
                Mathf.Approximately(view.BoundBox.Line.fontSize, defaultSize) &&
                Mathf.Approximately(view.BoundBox.Root.anchoredPosition.y, 0));
        }
    }
}
#endif
