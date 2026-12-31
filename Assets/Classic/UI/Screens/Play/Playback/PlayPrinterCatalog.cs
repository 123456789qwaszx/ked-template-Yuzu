using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ked.Samples.UI
{
    // 씬이 소유하는 창과 장면 동안만 생성한 창을 구분한다. 재생 상태와 출력 대상은 런타임이 관리한다.
    [Serializable]
    internal sealed class PlayPrinterCatalog : IPresentationPrinterCatalog
    {
        [Serializable]
        private struct Placed
        {
            public string id;
            public PlayDialogueView view;
        }

        [Serializable]
        private struct Template
        {
            public string key;
            public PlayDialogueView prefab;
        }

        [SerializeField] private PlayDialogueView main;
        [Tooltip("PlayScreen 아래 미리 배치한 창. Main, Novel, Phone은 자동 등록된다.")]
        [SerializeField] private Placed[] placed = Array.Empty<Placed>();
        [Tooltip("여러 인스턴스를 만들 수 있는 프리팹. Key는 프리팹을 고르며 창 ID는 생성할 때 지정한다.")]
        [SerializeField] private Template[] templates = Array.Empty<Template>();

        private readonly Dictionary<string, KedDialogueBoxView> _placed = new(StringComparer.Ordinal);
        private readonly Dictionary<string, PlayDialogueView> _templates = new(StringComparer.Ordinal);
        private readonly Dictionary<string, KedDialogueBoxView> _instances = new(StringComparer.Ordinal);
        private readonly List<PlayDialogueBox> _windows = new();
        private GameObject _advance;
        private PlayScreen _owner;
        private Transform _mount;

        internal KedDialogueBoxView Main { get; private set; }
        internal IReadOnlyList<PlayDialogueBox> Windows => _windows;
        public IEnumerable<string> PlacedIds => _placed.Keys;

        private static bool Reserved(string id) =>
            string.Equals(id, PrinterDirective.Main, StringComparison.Ordinal) ||
            string.Equals(id, PrinterDirective.Novel, StringComparison.Ordinal) ||
            string.Equals(id, PrinterDirective.Phone, StringComparison.Ordinal);

        internal void Check(Transform screen, List<string> problems)
        {
            var views = new HashSet<PlayDialogueView>();
            var keys = new HashSet<string>(StringComparer.Ordinal);
            void CheckPlaced(string id, PlayDialogueView view)
            {
                if (!view || !view.transform.IsChildOf(screen))
                    problems.Add($"{id}에 PlayScreen 아래의 창을 연결하세요.");
                else if (!views.Add(view))
                    problems.Add($"한 대사창을 두 ID에 연결했습니다. {id}");
                else view.Check(id, problems);
            }

            CheckPlaced(PrinterDirective.Main, main);
            foreach (var item in placed)
            {
                string id = item.id;
                if (!LineSurfaceTable.ValidId(id) || Reserved(id) || !keys.Add(id))
                    problems.Add($"대사창 ID가 올바르지 않거나 예약 또는 중복되었습니다. '{id}'");
                CheckPlaced(id, item.view);
            }

            keys.Clear();
            foreach (var item in templates)
            {
                string key = item.key;
                if (!LineSurfaceTable.ValidId(key) || !keys.Add(key))
                    problems.Add($"대사창 프리팹 키가 올바르지 않거나 중복되었습니다. '{key}'");
                if (!item.prefab || item.prefab.gameObject.scene.IsValid() || item.prefab.transform.parent != null)
                    problems.Add($"{key}에 프로젝트의 창 프리팹 루트를 연결하세요.");
                else item.prefab.Check(key, problems);
            }
        }

        internal void Initialize(PlayScreen owner, GameObject advance)
        {
            var problems = new List<string>();
            Check(owner.transform, problems);
            if (problems.Count != 0) throw new InvalidOperationException(string.Join("\n", problems));

            _owner = owner;
            _advance = advance;
            // 연출용 부모를 삽입하기 전의 배치 영역을 기억한다. Main의 이동이나 배율이 새 창에 전달되면 안 된다.
            _mount = main.transform.parent;
            Main = Add(main);
            foreach (var item in placed)
                _placed.Add(item.id, Add(item.view));
            foreach (var item in templates)
                _templates.Add(item.key, item.prefab);
        }

        private KedDialogueBoxView Add(PlayDialogueView view)
        {
            var box = view.Create(_advance);
            var adapter = new KedDialogueBoxView(box, view.DefaultLayout);
            _windows.Add(box);
            _owner.ApplyReadingSettings(box);
            return adapter;
        }

        public bool TryGetPlaced(string id, out IPresentationDialogueBoxView view)
        {
            view = null;
            if (id == null || !_placed.TryGetValue(id, out var adapter)) return false;
            view = adapter;
            return true;
        }

        public bool TryCreate(string key, string instanceId, out IPresentationDialogueBoxView view)
        {
            view = null;
            if (!LineSurfaceTable.ValidId(instanceId) || Reserved(instanceId) ||
                _placed.ContainsKey(instanceId) || _instances.ContainsKey(instanceId) ||
                string.IsNullOrWhiteSpace(key) || !_templates.TryGetValue(key, out var prefab))
                return false;

            var instance = Object.Instantiate(prefab, _mount, false);
            instance.name = instanceId;
            // 선택지에 연출용 부모가 추가되어도 새 창을 선택지 아래에 그린다.
            Transform choices = _owner.Options.Root;
            while (choices && choices.parent != _mount) choices = choices.parent;
            if (choices) instance.transform.SetSiblingIndex(choices.GetSiblingIndex());
            var adapter = Add(instance);
            _instances.Add(instanceId, adapter);
            view = adapter;
            return true;
        }

        public void Release(string instanceId)
        {
            if (instanceId == null || !_instances.Remove(instanceId, out var adapter)) return;
            _owner.ForgetReadingTarget(adapter);
            _windows.Remove(adapter.Box);
            adapter.Dispose();
            if (!adapter.ActorRoot) return;
            var go = adapter.ActorRoot.gameObject;
            go.SetActive(false);
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }

        internal void Dispose()
        {
            Main?.Dispose();
            foreach (var view in _placed.Values) view.Dispose();
            foreach (var view in _instances.Values) view.Dispose();
            _windows.Clear();
            _instances.Clear();
            _placed.Clear();
            _templates.Clear();
        }
    }
}
