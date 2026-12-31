using Ked.Presentation.Core;
using UnityEngine;

public sealed partial class DialogueBoxPresentationController
{
    public bool TryRunPrinterCommand(in StageCommand command)
    {
        if (!ApplyPrinterCommand(command)) return false;
        PreviewRevision++;
        return true;
    }

    // 공용 배치 변경은 이미 떠 있는 줄을 건드리지 않고 다음 줄부터 적용한다.
    private bool ApplyPrinterCommand(in StageCommand command)
    {
        string id = command.Arg(0);
        if (command.Name is "surface_layout" or "surface_reset")
        {
            _state.SetLayout(command.Name == "surface_reset" ? null : id);
            return true;
        }
        if (command.Name == "printer_reset")
        {
            _state.Section = null;
            return true;
        }
        if (command.Name is "printer_link" or "printer_unlink")
        {
            string speaker = command.Arg(0);
            bool link = command.Name == "printer_link";
            string printer = command.Arg(1);
            if (string.IsNullOrWhiteSpace(speaker) || command.Args.Count != (link ? 2 : 1) ||
                (link && !_surfaces.Contains(printer)))
                Debug.LogWarning($"[대사창] {command.Name}의 화자와 출력기 ID를 확인하세요. 기존 연결을 유지합니다.");
            else if (link) _state.Link(speaker, printer);
            else _state.Unlink(speaker);
            return true;
        }
        if (command.Name == "printer_spawn")
        {
            if (!_surfaces.Spawn(id, command.Arg(1)))
                Debug.LogWarning($"[대사창] {id} 생성 실패. 등록 키와 중복 ID를 확인하세요.");
            return true;
        }
        if (command.Name is not ("printer" or "printer_show" or "printer_hide" or
            "printer_clear" or "printer_release" or "printer_style")) return false;
        if (!_surfaces.Contains(id))
        {
            if (command.Name == "printer") _state.Section = _surfaces.Resolve(id);
            else Debug.LogWarning($"[대사창] {command.Name}의 대상 '{id}'가 없습니다.");
            return true;
        }

        bool draw = _seek?.IsSeeking != true && !_restore;
        switch (command.Name)
        {
            case "printer":
                _state.Section = id;
                break;
            case "printer_release":
                if (_surfaces.Release(id)) _state.Release(id);
                else Debug.LogWarning($"[대사창] {id}는 사전 배치한 창입니다. printer_hide를 사용하세요.");
                break;
            case "printer_clear":
                _state.Clear(id);
                if (draw) _surfaces.For(id).CloseImmediate();
                break;
            case "printer_style":
                string key = command.Arg(1);
                if (key == "default") key = null;
                else if (string.IsNullOrWhiteSpace(key) || !_layouts || !_layouts.Contains(key))
                {
                    Debug.LogWarning($"[대사창] 등록되지 않은 배치 '{key}'입니다.");
                    break;
                }
                _state.SetStyle(id, key);
                if (draw && _state.Find(id)?.IsVisible == true) Restore(id);
                break;
            default:
                if (_state.SetVisible(id, command.Name == "printer_show") && draw) Restore(id);
                break;
        }
        return true;
    }
}
