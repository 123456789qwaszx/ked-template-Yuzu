using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Ked.Progression.Save;
using Newtonsoft.Json;
using UnityEngine;

// 기존 quick.json의 현재 기록과 최대 11건의 이전 기록을 한 번에 교체한다. 회차 포착·검증·분기는 수동 저장과 같은 길로 보내고
// 한 번의 요청에서 읽은 본문과 목록만 같은 파일에 묶는다.
public sealed class ClassicQuickSave
{
    private readonly string _path;
    private readonly string _project;
    private readonly string _version;
    private readonly ILocalSaveStore _active;
    private readonly PlaythroughForkService _fork;
    private readonly ProgressionLauncher _host;

    public ClassicQuickSave(string saveRoot, ILocalSaveStore active, string contentVersion,
        PlaythroughForkService fork, ProgressionLauncher host)
    {
        _path = Path.Combine(saveRoot, "classic", "quick.json");
        _project = Hash128.Compute(saveRoot.ToLowerInvariant()).ToString();
        _version = contentVersion;
        _active = active;
        _fork = fork;
        _host = host;
    }

    public bool Exists => File.Exists(_path);
    public const int Capacity = 12;
    public SaveSlotEntry Entry => EntryAt(0);
    public SaveSlotEntry EntryAt(int slot) => Read()?.At(slot)?.Entry;
    public SaveSlotEntry[] Entries()
    {
        var head=Read();
        var slots=new SaveSlotEntry[Capacity];
        for (int i=0;i<Capacity;i++) slots[i]=head?.At(i)?.Entry;
        return slots;
    }
    public bool CanSave => _host.IsRunning && !_host.IsPreview && !_host.IsTransitioning;

    public bool TrySave()
    {
        if (!CanSave) return false;
        var previous=Read();
        if (Exists && (previous==null || !Flow(previous).CanLoad(previous.Entry.Id))) return false;
        try { return Flow(null,previous).TryCreate(); }
        catch (Exception error) when (SaveError(error))
        {
            Debug.LogWarning("[빠른 저장] " + error.Message);
            return false;
        }
    }

    public bool CanLoad => CanLoadAt(0);

    public bool CanLoadAt(int slot)
    {
        if (_host.IsPreview || _host.IsTransitioning) return false;
        var record=Read()?.At(slot);
        return record!=null && Flow(record).CanLoad(record.Entry.Id);
    }

    // 확인 창을 열고 있는 사이에 바뀐 기록은 열지 않는다.
    public Task<bool> LoadAsync(Action started = null, string expectedDataKey = null, int slot = 0)
    {
        if (_host.IsPreview || _host.IsTransitioning) return Task.FromResult(false);
        var record = Read()?.At(slot);
        if (record == null || (expectedDataKey != null && record.Entry.DataKey != expectedDataKey))
            return Task.FromResult(false);

        return Flow(record).LoadAsync(record.Entry.Id, started);
    }

    private ManualSaveFlow Flow(Record record, Record previous = null) =>
        new(_host.Saves, new SaveSlotService(new QuickStore(this, record, previous), _version), _fork, _host);

    private sealed class Record
    {
        public string Project;
        public SaveSlotEntry Entry;
        public SaveSlotFile Body;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<Record> History;

        public Record At(int slot) => slot==0 ? this :
            slot>0 && History!=null && slot<=History.Count ? History[slot-1] : null;

        public SaveSlotIndexFile Index() => new()
        {
            FormatVersion = SaveFormat.SaveSlotVersion,
            Slots = { Entry },
        };
    }

    private void Validate(Record record)
    {
        if (record?.Entry == null || record.Body == null || record.Project != _project)
            throw new InvalidDataException("이 작품의 빠른 기록이 아닙니다.");
        SaveDataValidator.ValidateSlotIndex(record.Index());
        SaveDataValidator.ValidateSlot(record.Body, record.Entry.Id);
        SaveDataValidator.ValidateSlotLink(record.Entry, record.Body.Data);
        if (record.Body.Data.ContentVersion != _version)
            throw new InvalidDataException("빠른 기록의 콘텐츠 버전이 다릅니다.");
    }

    private static bool SaveError(Exception error) =>
        error is IOException || error is InvalidDataException || error is UnauthorizedAccessException ||
        error is JsonException || error is InvalidOperationException || error is ArgumentException ||
        error is NotSupportedException || error is FormatException || error is System.Security.SecurityException;

    private Record Read()
    {
        try
        {
            string json = AtomicFile.ReadAllTextOrNull(_path);
            if (json == null) return null;
            var record = SaveJson.Deserialize<Record>(json);
            Validate(record);
            if (record.History!=null)
            {
                if (record.History.Count>=Capacity) return null;
                foreach(var item in record.History)
                {
                    Validate(item);
                    if (item.History!=null) return null;
                }
            }
            return record;
        }
        catch (Exception error) when (SaveError(error)) { return null; }
    }

    // SaveSlotService에 필요한 네 연산만 허용한다. 읽기는 요청 당시의 한 건에 고정한다.
    // 실제 회차의 HostState는 장면 입구까지의 백로그를 복원하는 데 필요하다.
    private sealed class QuickStore : ILocalSaveStore
    {
        private readonly ClassicQuickSave _owner;
        private readonly Record _record, _previous;

        public QuickStore(ClassicQuickSave owner, Record record, Record previous)
        {
            _owner = owner;
            _record = record;
            _previous = previous;
        }

        public PlaythroughSave LoadActive()
        {
            var active = _owner._active.LoadActive();
            if (active == null || active.PlaythroughId != _owner._host.Saves.Coordinator.PlaythroughId)
                throw new InvalidDataException("현재 회차의 기록을 확인할 수 없습니다.");
            return active;
        }

        public SaveSlotIndexFile LoadSaveSlotIndex() => _record?.Index() ??
            new SaveSlotIndexFile { FormatVersion = SaveFormat.SaveSlotVersion };
        public SaveSlotData LoadSaveSlot(string id) =>
            _record != null && id == _record.Entry.Id ? _record.Body.Data : null;

        public void WriteSaveSlot(SaveSlotEntry entry, SaveSlotData data)
        {
            entry.DataKey = SaveStamp.NewId();
            var next = new Record
            {
                Project = _owner._project,
                Entry = entry,
                Body = new SaveSlotFile { FormatVersion = SaveFormat.SaveSlotVersion, Data = data },
            };
            if (_previous!=null)
            {
                next.History = new List<Record>();
                for (int i=0; i<Capacity-1 && _previous.At(i) is { } old; i++)
                    next.History.Add(new Record {Project=old.Project,Entry=old.Entry,Body=old.Body});
            }
            _owner.Validate(next);
            if (!_owner.Flow(next).CanLoad(entry.Id))
                throw new InvalidDataException("현재 장면의 복원 위치를 확인할 수 없습니다.");
            AtomicFile.WriteAllText(_owner._path, SaveJson.Serialize(next));
        }

        public void Initialize() => throw new NotSupportedException();
        public PlaythroughSession Open(string id) => throw new NotSupportedException();
        public PlaythroughSession Create(PlaythroughSave save) => throw new NotSupportedException();
        public void SetActive(string id) => throw new NotSupportedException();
        public string ActiveId => throw new NotSupportedException();
        public PlaythroughSave LoadPlaythrough(string id) => throw new NotSupportedException();
        public IReadOnlyList<string> ListPlaythroughIds() => throw new NotSupportedException();
        public void WriteSaveSlotIndex(SaveSlotIndexFile index) => throw new NotSupportedException();
        public int CollectUnusedPlaythroughs() => throw new NotSupportedException();
    }
}
