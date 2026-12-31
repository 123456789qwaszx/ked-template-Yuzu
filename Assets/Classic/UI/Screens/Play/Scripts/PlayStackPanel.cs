using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Ked.Samples.UI
{
    // StackSurface 소유의 문맥에서 현재 면을 고른다. 타자기는 항상 현재 대사 전체를 받는다.
    public sealed class PlayStackPanel
    {
        private readonly float _paragraphGap;
        private readonly float _nextY, _moreY, _accentY, _accentHeight;
        private readonly Vector2 _lineTop;
        private readonly float _previousSize;
        private readonly RectTransform _root;
        private readonly RectTransform _next;
        private readonly RectTransform _more;
        private readonly RectTransform _accent;
        private readonly float _baseSize;
        private readonly CanvasGroup _group;
        private readonly TMP_Text _previous;
        private readonly TMP_Text _line;
        private readonly List<string> _history = new();
        private float _scale = 1f;
        private Vector2 _measured;
        private string _current;
        private string _tail = string.Empty;
        private int _tailPages = 1;
        private float _tailHeight;
        private int _measuredLines;

        public PlayStackPanel(RectTransform root, CanvasGroup group, TMP_Text previous, TMP_Text line,
            GameObject advance = null, RectTransform next = null, RectTransform more = null,
            RectTransform accent = null, float paragraphGap = .65f)
        {
            _root = root;
            _group = group;
            _previous = previous;
            _line = line;
            _baseSize = line.fontSize;
            _previousSize = previous.fontSize;
            _paragraphGap = Mathf.Max(0f, paragraphGap);
            _lineTop = line.rectTransform.offsetMax;
            _next = next;
            _more = more;
            _accent = accent;
            if (next) _nextY = next.anchoredPosition.y;
            if (more) _moreY = more.anchoredPosition.y;
            if (accent)
            {
                _accentY = accent.anchoredPosition.y;
                _accentHeight = accent.rect.height;
            }
            if (!line.TryGetComponent(out PlayLineScroll pages))
                pages = line.gameObject.AddComponent<PlayLineScroll>();
            Pages = pages;
            Pages.Bind(null, line, null, _more, advance, _next?.gameObject);
        }

        public CanvasGroup Group => _group;
        public TMP_Text Line => _line;
        public PlayLineScroll Pages { get; }

        public void Render(IReadOnlyList<string> previous, string current)
        {
            int count = previous?.Count ?? 0;
            // RunBefore는 다음 줄에서 바뀌므로 현재 구간의 스냅샷만 보관한다.
            int used = 0;
            for (int i = 0; i < count; i++)
            {
                if (string.IsNullOrWhiteSpace(previous[i])) continue;
                if (used == _history.Count) _history.Add(previous[i]);
                else if (_history[used] != previous[i])
                {
                    _history[used] = previous[i];
                    _measuredLines = 0;
                }
                used++;
            }
            if (used < _history.Count)
            {
                _history.RemoveRange(used, _history.Count - used);
                _measuredLines = 0;
            }

            _current = current ?? string.Empty;
            Pages.BeginLine();
            _line.maxVisibleCharacters = 0;
            _line.text = _current;
            Layout(0);
        }

        public void SetTextScale(float scale)
        {
            float next = scale > 0f ? scale : 1f;
            if (Mathf.Approximately(_scale, next)) return;
            _scale = next;
            _measuredLines = 0;
            if (_current != null) Layout(Pages.Anchor);
        }

        public void RefreshSize()
        {
            if (_current != null && _group.alpha > 0f && _previous.rectTransform.rect.size != _measured)
                Layout(Pages.Anchor);
        }

        private void Layout(int anchor)
        {
            Vector2 area = _previous.rectTransform.rect.size;
            if (_measured != area) _measuredLines = 0;
            _measured = area;
            float size = _baseSize * _scale;
            if (area.x <= 0 || area.y <= 0 || size <= 0)
            {
                _measured = Vector2.zero;
                Pages.Release();
                return;
            }
            _previous.fontSize = _previousSize * _scale;
            _line.fontSize = size;
            _line.rectTransform.offsetMax = _lineTop;
            float height = _line.rectTransform.rect.height;
            float gap = size * _paragraphGap;
            _previous.overflowMode = TextOverflowModes.Page;
            if (_measuredLines == 0)
            {
                _tail = string.Empty;
                _tailPages = 1;
                _tailHeight = 0f;
            }

            // 앞에서부터 배치해 되감기와 순차 재생이 같은 면을 만든다. 평소에는 새로 확정된 한 줄만 잰다.
            for (; _measuredLines < _history.Count; _measuredLines++)
            {
                string added = _history[_measuredLines];
                // 현재 문단이 여백 때문에 새 면에서 시작했다면, 이력이 된 뒤에도 앞 문단을 되살리지 않는다.
                int pages = Measure(added);
                string combined = added;
                if (_tail.Length > 0 && pages == 1 &&
                    _tailHeight + gap + PageHeight(_previous, 0) <= area.y)
                {
                    combined = _tail + "\n" + added;
                    pages = Measure(combined);
                    if (pages > _tailPages)
                    {
                        combined = added;
                        pages = Measure(added);
                    }
                }
                _tail = combined;
                _tailPages = pages;
                _tailHeight = PageHeight(_previous, pages - 1);
            }
            _previous.text = _tail;
            _previous.pageToDisplay = _tailPages;
            float down = _tail.Length == 0 ? 0f : _tailHeight + gap;
            // 좁은 칸에서 첫 행도 맞지 않으면 TMP Page가 본문을 자를 수 있어 먼저 전체 칸에서 잰다.
            Pages.Fit(size, anchor);
            if (down > 0 && (Pages.IsOverflowing || down + PageHeight(_line, 0) > height))
            {
                _previous.text = string.Empty;
                down = 0;
            }
            else if (down > 0)
            {
                _line.rectTransform.offsetMax = _lineTop - Vector2.up * down;
                Pages.Fit(size, anchor);
            }

            // 현재 문단의 첫 줄과 마지막 줄을 따라간다. 여러 면이면 표시는 본문 아래에 고정한다.
            if (_accent != null)
            {
                _accent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _accentHeight * _scale);
                _accent.anchoredPosition = new Vector2(_accent.anchoredPosition.x, _accentY * _scale);
            }
            float bottom = Pages.IsOverflowing ? height : Mathf.Min(height, down + PageHeight(_line, 0));
            PlaceMarker(_next, _nextY - bottom);
            PlaceMarker(_more, _moreY - bottom);
        }

        // TMP의 면별 위·아래 경계는 서식, 대체 글꼴, 행간을 포함한다. 원문 태그는 그대로 둔다.
        private static float PageHeight(TMP_Text text, int index)
        {
            var info = text.textInfo;
            if (info.characterCount == 0 || index >= info.pageCount) return 0f;
            var page = info.pageInfo[index];
            return Mathf.Max(0f, page.ascender - page.descender) + text.margin.y + text.margin.w;
        }

        private static void PlaceMarker(RectTransform marker, float y)
        {
            if (marker != null) marker.anchoredPosition = new Vector2(marker.anchoredPosition.x, y);
        }

        private int Measure(string text)
        {
            _previous.pageToDisplay = 1;
            _previous.text = text;
            _previous.ForceMeshUpdate(true);
            return Mathf.Max(1, _previous.textInfo.pageCount);
        }

        public void SetVisibleImmediate(bool visible)
        {
            KedUIUtil.SetActive(_root, true);
            SetShown(visible);
        }

        public void PrepareHidden() => SetVisibleImmediate(false);

        public void SetShown(bool visible)
        {
            _group.alpha = visible ? 1f : 0f;
            _group.interactable = false;
            // 현재 본문만 넘칠 때 raycastTarget을 켠다. 나머지 공간은 AdvanceArea가 받는다.
            _group.blocksRaycasts = visible;
            Pages.SetShown(visible);
        }

    }
}
