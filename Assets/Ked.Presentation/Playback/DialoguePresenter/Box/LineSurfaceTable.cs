using System;
using System.Collections.Generic;
using UnityEngine;

// 등록 키는 프리팹을, 인스턴스 ID는 이번 장면에서 제어할 대상을 가리킨다.
public sealed class LineSurfaceTable : IDisposable
{
    private sealed class Entry
    {
        public IPresentationLineSurface Surface;
        public string Definition;
        public IDisposable Motion;
        public IDisposable Binding;
        public bool Dynamic;
    }

    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly List<string> _created = new();
    private readonly IPresentationPrinterCatalog _catalog;
    private readonly Func<IPresentationDialogueBoxView, IPresentationLineSurface> _make;
    private readonly ActorMotionRegistry _motion;
    private readonly HashSet<string> _warned = new(StringComparer.Ordinal);

    public IEnumerable<string> Ids => _entries.Keys;
    public IPresentationLineSurface Default => For(PrinterDirective.Main);
    public IPresentationLineSurface For(string id) => _entries[id].Surface;
    public string DefinitionOf(string id) => _entries[id].Definition;
    public bool IsDynamic(string id) => _entries[id].Dynamic;
    public bool Contains(string id) => !string.IsNullOrWhiteSpace(id) && _entries.ContainsKey(id);

    public LineSurfaceTable(IPresentationLineSurface main, ActorMotionRegistry motion = null,
        IPresentationPrinterCatalog catalog = null,
        Func<IPresentationDialogueBoxView, IPresentationLineSurface> make = null)
    {
        _catalog = catalog;
        _make = make;
        _motion = motion;
        Register(PrinterDirective.Main, main ?? throw new ArgumentNullException(nameof(main)));
    }

    public void RegisterPlaced()
    {
        if (_catalog == null) return;
        foreach (string id in _catalog.PlacedIds)
        {
            if (!_catalog.TryGetPlaced(id, out var view) || view == null)
                throw new InvalidOperationException($"[대사창] {id}의 씬 참조가 없습니다.");
            Register(id, _make(view));
        }
    }

    // 연출 명령의 대상(KedCommands.Target)과 #printer= 태그에 같은 ID를 쓴다.
    public static bool ValidId(string id)
    {
        if (string.IsNullOrEmpty(id) || id.StartsWith("popup.", StringComparison.Ordinal) ||
            id.StartsWith("choice.", StringComparison.Ordinal)) return false;
        foreach (char c in id)
            if (char.IsWhiteSpace(c) || char.IsControl(c) || "<>[]%#".IndexOf(c) >= 0) return false;
        return true;
    }

    public void Register(string id, IPresentationLineSurface surface)
    {
        if (!ValidId(id) || Contains(id) || surface == null)
            throw new ArgumentException($"[대사창] 올바르지 않거나 중복 또는 예약된 ID입니다. {id}");
        foreach (var other in _entries.Values)
            if (ReferenceEquals(other.Surface.View, surface.View) && surface.View != null)
                throw new ArgumentException($"[대사창] 이미 등록한 뷰입니다. {id}");

        var entry = new Entry { Surface = surface, Definition = id };
        if (_motion != null && surface.View is IPresentationActorView actor && actor.ActorRoot)
            entry.Motion = _motion.Register(id, actor.ActorRoot);
        try
        {
            if (surface is IPresentationPrinterBinding binding)
                entry.Binding = binding.BindPrinter(id);
            _entries.Add(id, entry);
        }
        catch
        {
            entry.Binding?.Dispose();
            entry.Motion?.Dispose();
            throw;
        }
    }

    public bool Spawn(string id, string key)
    {
        if (!ValidId(id) || Contains(id) || string.IsNullOrWhiteSpace(key) ||
            _catalog == null || !_catalog.TryCreate(key, id, out var view)) return false;
        try
        {
            var surface = _make(view);
            surface.CloseImmediate();
            Register(id, surface);
            _entries[id].Definition = key;
            _entries[id].Dynamic = true;
            _created.Add(id);
            return true;
        }
        catch
        {
            _catalog.Release(id);
            throw;
        }
    }

    public bool Release(string id)
    {
        if (!Contains(id) || !_entries[id].Dynamic) return false;
        var entry = _entries[id];
        _entries.Remove(id);
        _created.Remove(id);
        entry.Surface.CloseImmediate();
        entry.Binding?.Dispose();
        entry.Motion?.Dispose();
        _catalog.Release(id);
        return true;
    }

    public string Resolve(string id)
    {
        if (Contains(id)) return id;
        if (_warned.Add(id))
            Debug.LogWarning($"[대사창] '{id}' 미등록. Main으로 출력합니다.");
        return PrinterDirective.Main;
    }

    public void ReleaseDynamic()
    {
        while (_created.Count > 0) Release(_created[_created.Count - 1]);
    }

    public void Dispose()
    {
        ReleaseDynamic();
        foreach (var entry in _entries.Values)
        {
            entry.Binding?.Dispose();
            entry.Motion?.Dispose();
        }
        _entries.Clear();
    }
}
