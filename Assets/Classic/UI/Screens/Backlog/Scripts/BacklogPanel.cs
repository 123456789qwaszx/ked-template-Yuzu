using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    /// <summary>
    /// 재생 쪽 백로그(PlaybackFeatureController.Backlogs)를 흐름이 읽어 넘긴다.
    /// 줄은 ScrollRect 안의 VerticalLayoutGroup에 견본(LogRowTemplate)을 복제해 쌓는다. 열면 맨 아래(지금 줄)로 간다.
    /// </summary>
    [UIViewKey("Ked.BacklogPanel")]
    public sealed class BacklogPanel : UIPanel<BacklogPanel.Refs>, ILocalizedView
    {
        public enum Refs
        {
            SafeAreaRoot,
            LogDim,
            LogPanel,
            BacklogTitle,
            BacklogChapter,

            LogScroll,
            LogViewport,
            LogContent,
            LogRowTemplate,
            LogEmpty,

            BacklogHint,
            BacklogClose,
            BacklogCloseLabel,
        }

        public event Action CloseClicked;
        public event Action<int> JumpClicked;
        public event Action<int> VoiceClicked;
        public event Action<int,bool> PreviewChanged;

        [SerializeField, Range(0f, 1f)] private float previewOpacity = .78f;
        private readonly List<BacklogRow> _rows = new();
        private BacklogRow _template;
        private GameObject _lastSelection;
        private Localizer _texts;

        protected override void OnInitialize()
        {
            KedUIUtil.OnClick(View.Button(Refs.BacklogClose), () => CloseClicked?.Invoke(), UISound.Cancel);
            _template = View.Widget<BacklogRow>(Refs.LogRowTemplate);
            if (_template != null)
                _template.gameObject.SetActive(false);
        }

        public void SetHint(string hint) => KedUIUtil.SetText(View.Text(Refs.BacklogHint), hint);

        public void SetChapter(string chapter) => KedUIUtil.SetText(View.Text(Refs.BacklogChapter), chapter);

        // 기록한 장면이 있을 때만 배경을 비춘다. 본편 대사와 기록이 겹치지 않게 한다.
        public void SetScenePreview(bool visible) =>
            View.Component<Image>(Refs.LogPanel).canvasRenderer.SetAlpha(visible ? previewOpacity : 1f);

        public void Relocalize(Localizer localizer)
        {
            _texts = localizer;
            foreach (var row in _rows) row.Relocalize(localizer);
        }

        public void Present(IReadOnlyList<BacklogRow.Model> rows)
        {
            SetScenePreview(false);
            RectTransform content = View.Rect(Refs.LogContent);

            int count = rows?.Count ?? 0;
            EnsureRows(count, content);

            for (int i = 0; i < _rows.Count; i++)
            {
                bool used = i < count;
                KedUIUtil.SetActive(_rows[i], used);

                if (used)
                    _rows[i].Present(rows[i]);
            }

            KedUIUtil.SetActive(View.Rect(Refs.LogEmpty), count == 0);

            // 레이아웃이 줄 높이를 계산한 뒤에 맨 아래로 — 같은 프레임에 바로 내리면 높이가 0이라 안 내려간다.
            _lastSelection = null;
            if (content != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            ScrollToEnd();

            KedUIUtil.Focus(View.Button(Refs.BacklogClose));
        }

        // 재생 중인 보이스 줄 하나만 켜짐 그림. -1이면 모두 끈다.
        public void ShowVoicePlaying(int index)
        {
            for (int i = 0; i < _rows.Count; i++)
                _rows[i].SetVoicePlaying(i == index);
        }

        private void LateUpdate()
        {
            // 키보드로 이동하면 해당 대사 전체가 보이게 한다. 한 화면보다 긴 대사만 버튼을 기준으로 삼는다.
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected == _lastSelection) return;
            _lastSelection = selected;
            var scroll = View.Component<ScrollRect>(Refs.LogScroll);
            if (selected == null || scroll == null || !selected.transform.IsChildOf(scroll.content)) return;
            // 포인터로 선택하면 누른 위치에서 버튼이 움직이지 않게 한다.
            if (selected.TryGetComponent(out ButtonInteraction interaction) &&
                (interaction.State & UIButtonState.Hovered) != 0) return;

            var clip = scroll.viewport.rect;
            float range = scroll.content.rect.height - clip.height;
            if (range <= 0f) return;
            var row = selected.GetComponentInParent<BacklogRow>();
            var target = row && row.transform is RectTransform rect && rect.rect.height <= clip.height
                ? rect : selected.transform;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, target);
            float overflow = Mathf.Max(0f, bounds.max.y - clip.yMax) + Mathf.Min(0f, bounds.min.y - clip.yMin);
            if (overflow == 0f) return;
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + overflow / range);
        }

        public void ScrollPage(bool up)
        {
            var scroll = View.Component<ScrollRect>(Refs.LogScroll);
            Canvas.ForceUpdateCanvases();
            float height = scroll.viewport.rect.height;
            float range = scroll.content.rect.height - height;
            if (range <= 0) return;
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition +
                (up ? 1 : -1) * height * .9f / range);
        }

        private void ScrollToEnd()
        {
            ScrollRect scroll = View.Component<ScrollRect>(Refs.LogScroll);
            if (scroll == null)
                return;

            Canvas.ForceUpdateCanvases();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 0f;
        }

        private void EnsureRows(int count, RectTransform content)
        {
            if (_template == null || content == null)
                return;

            while (_rows.Count < count)
            {
                BacklogRow row = Instantiate(_template, content);
                row.name = "LogRow_" + _rows.Count;
                row.gameObject.SetActive(true);
                row.EnsureInitialized();
                row.Relocalize(_texts);
                row.Index = _rows.Count;
                row.JumpClicked += r => JumpClicked?.Invoke(r.Index);
                row.VoiceClicked += r => VoiceClicked?.Invoke(r.Index);
                row.PreviewChanged += (index, over) => PreviewChanged?.Invoke(index, over);

                // 읽는 글자는 사용자 글자 크기를 따른다.
                Styled.AddText(row.SpeakerText, UITextRole.Body, UITextSizePolicy.Prefab);
                Styled.AddText(row.BodyText, UITextRole.Body, UITextSizePolicy.Prefab);

                _rows.Add(row);
            }
        }
    }
}
