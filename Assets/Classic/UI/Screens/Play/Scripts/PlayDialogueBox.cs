using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    /// <summary>
    /// 재생 화면의 대사창 — PlayDialogueView 위에서 UI 쪽 일만 한다: 글자 · 이름 넣기, 자리(레이아웃), 글자 배율,
    /// 불투명도, 다음 표시, 보이기. 재생 런타임은 모른다.
    /// 재생 계약은 이 템플릿의 Playback의 KedDialogueBoxView에서 연결한다.
    ///
    /// 프리팹 배치를 처음에 기억한다. 별도 배치와 원래 배치를 오가도 개인 설정과 디자인 기준값은 독립적이다.
    /// </summary>
    public sealed class PlayDialogueBox
    {
        private const float NameMaxWidthOfBox = 0.5f;
        // 대사창 그림이 없을 때의 상한(시안 px — 대사창 그림 1400의 절반).
        private const float NameMaxWidthFallback = 700f;

        private readonly RectTransform _root;
        private readonly CanvasGroup _group;
        private readonly Image _box;
        private readonly TMP_Text _line;
        private readonly TMP_Text _name;
        private readonly bool _speakerEnabled;
        private readonly GameObject _nextMarker;
        private readonly Vector2 _origin, _boxAnchorMin, _boxAnchorMax;
        private readonly bool _wideGradient;
        private readonly bool _boxEnabled;
        private readonly float _authoredAlpha;

        // 판 없는 대사의 가는 선과 글 뒤 그늘 — 프리팹에 없으면 null이다(빌더로 다시 굽기 전).
        private readonly GameObject _rule;
        private readonly GameObject _shade;

        // 프레임은 프리팹이 소유한다. 독립 촬영용 그림만 처음 쓸 때 만든다.
        private RawImage _portrait;
        private bool _portraitsEnabled = true;
        private bool _authoredPortraitActive;
        private PlayPortraitCell _portraitCell;

        // 초상의 창 — 대사창 안쪽 모양의 UI Mask(BindPortraitMask). 프리팹에 없으면 null이다(빌더로 다시 굽기 전):
        // 그때 초상 칸은 전처럼 대사창 그림의 형제로 서고 잘리지 않는다.
        private RectTransform _portraitMask;
        private Mask _portraitMaskComponent;
        private Graphic _portraitMaskGraphic;

        // 줄의 창과 스크롤(BindLineScroll). 프리팹에 없으면 null이다(빌더로 다시 굽기 전): 줄은 전처럼 배치의 칸에 서고 넘치면 밖에 그려진다.
        private RectTransform _lineViewport;
        private PlayLineScroll _lineScroll;
        internal PlayLineScroll Pages => _fitLine ? _lineScroll : null;
        // 이 줄의 배치가 줄을 칸에 맞추라고 했고, 맞출 창이 있다.
        private bool _fitLine;

        private bool _usesName = true;
        private bool _clearNameWhenHidden = true;
        private float _lineBaseSize;
        private float _nameBaseSize;

        // 배치가 정한 이름 칸의 오른쪽 위 변(offsetMax). 긴 이름은 여기서부터 오른쪽으로 늘리고, 줄마다 여기로 돌아온다.
        private Vector2 _nameBaseOffsetMax;
        private TextWrappingModes _nameWrapping;
        private float _textScale = 1f;
        private float _opacity = 1f;

        // 레이아웃이 정한 색(속말 등). 덮기 직전의 색을 기억해 두었다가 덮지 않는 레이아웃이 오면 되돌린다 —
        // 평소의 색은 프리팹 · 테마의 것이라 여기서 정해 두지 않는다.
        private bool _boxColorOverridden;
        private Color _boxColorBefore;
        private float _boxAlpha = 1f;
        private bool _lineColorOverridden;
        private Color _lineColorBefore;

        // 틀이 대사창 그림이 아니면(자막 · 판 없는 대사) 이름 글자를 흰색으로 바꾼다 — 바꾸기 직전의 색을 기억했다가 되돌린다.
        private static readonly Color UnboxedNameColor = Color.white;
        private PlayDialogueFrame _frame = PlayDialogueFrame.Box;
        private bool _nameColorOverridden;
        private Color _nameColorBefore;

        public PlayDialogueBox(
            RectTransform root,
            CanvasGroup group,
            Image box,
            TMP_Text line,
            TMP_Text name,
            GameObject nextMarker,
            GameObject rule = null,
            GameObject shade = null)
        {
            _root = root;
            _group = group;
            VisibleAlpha = group ? group.alpha : 1f;
            _box = box;
            _line = line;
            _origin = root.anchoredPosition;
            if (box != null)
            {
                _boxAnchorMin = box.rectTransform.anchorMin;
                _boxAnchorMax = box.rectTransform.anchorMax;
                _boxEnabled = box.enabled;
                _wideGradient = box.sprite == null && box.TryGetComponent<KedGradient>(out var gradient) && gradient.enabled;
                _authoredAlpha = _boxAlpha = box.color.a;
            }
            _name = name;
            _speakerEnabled = name && name.gameObject.activeSelf;
            _nextMarker = nextMarker;
            _rule = rule;
            _shade = shade;

            // 레이아웃을 받기 전에는 프리팹의 글자 크기가 기준이다.
            _lineBaseSize = line != null ? line.fontSize : 0f;
            _nameBaseSize = name != null ? name.fontSize : 0f;
            _nameBaseOffsetMax = name != null ? name.rectTransform.offsetMax : Vector2.zero;
            if (name) _nameWrapping = name.textWrappingMode;
        }

        public RectTransform Root => _root;
        public RectTransform PortraitFrame { get; private set; }
        public bool PortraitVisible => _portrait != null && _portrait.isActiveAndEnabled;
        public void EnablePortrait(bool show)
        {
            _portraitsEnabled = show;
            if (PortraitFrame) KedUIUtil.SetActive(PortraitFrame, show && _authoredPortraitActive);
            else if (_portrait) _portrait.canvasRenderer.SetAlpha(show ? 1 : 0);
        }
        public CanvasGroup Group => _group;
        public float VisibleAlpha { get; }
        public TMP_Text Line => _line;
        public TMP_Text Name => _name;

        // 작품 값은 프리팹이나 프리셋에 쓰지 않는다. 레이아웃과 개인 설정은 계속 독립적으로 바뀐다.
        private Sprite _projectSprite;
        private int? _projectBottom, _projectSize;
        private bool _ownsImage;
        private Image.Type _originalType;
        private bool _originalAspect;
        private float BodySize => (_frame == PlayDialogueFrame.Box && _projectSize.HasValue
            ? _projectSize.Value : _lineBaseSize) * _textScale;
        private float Shift => _frame == PlayDialogueFrame.Box ? _projectBottom.GetValueOrDefault(46) - 46 : 0;

        public void ApplyProjectDialogue(Sprite sprite, int? bottom, int? size)
        {
            if (_root == null || _box == null || _line == null)
                throw new InvalidOperationException("Dialogue surface is incomplete");
            float priorSize = BodySize;
            bool restorePosition = _projectBottom.HasValue && !bottom.HasValue;
            _projectSprite = sprite;
            _projectBottom = bottom;
            _projectSize = size;
            if (restorePosition) ResetTransform();
            RefreshProjectDialogue();
            if (!Mathf.Approximately(priorSize, BodySize))
            {
                _line.fontSize = BodySize;
                FitLine();
            }
        }

        internal void FitBackdrop()
        {
            if (!_wideGradient || !_box || !_root || _root.parent is not RectTransform screen) return;
            // Only the gradient extends into wide-screen margins. Keep authored images at design width.
            var rect = _box.rectTransform;
            float extra = _ownsImage ? 0 : Mathf.Max(0, screen.rect.width - _root.rect.width);
            // Keep the authored offset and size while extending the gradient.
            float margin = _root.rect.width > 0 ? extra * .5f / _root.rect.width : 0;
            rect.anchorMin = _boxAnchorMin - Vector2.right * margin;
            rect.anchorMax = _boxAnchorMax + Vector2.right * margin;
        }

        internal void RefreshProjectDialogue()
        {
            if (_projectBottom.HasValue) ResetTransform();
            if (_box == null) return;
            if (_projectSprite != null && _frame == PlayDialogueFrame.Box)
            {
                if (!_ownsImage)
                {
                    _originalType = _box.type;
                    _originalAspect = _box.preserveAspect;
                    _ownsImage = true;
                }
                _box.overrideSprite = _projectSprite;
                if (_wideGradient) _box.GetComponent<KedGradient>().enabled = false;
                _box.type = Image.Type.Simple;
                _box.preserveAspect = false;
            }
            else if (_ownsImage)
            {
                _box.overrideSprite = null;
                if (_wideGradient) _box.GetComponent<KedGradient>().enabled = true;
                _box.type = _originalType;
                _box.preserveAspect = _originalAspect;
                _ownsImage = false;
            }
            FitBackdrop();
        }

        // WaitForEndOfFrame 뒤 현재 표면과 최종 글자 크기를 대조한다. 긴 글은 기존 맞춤 하한을 허용한다.
        public bool ProjectVisible => _frame == PlayDialogueFrame.Box && _root != null &&
            _box != null && _box.isActiveAndEnabled && !_box.canvasRenderer.cull &&
            (_group == null || _group.alpha > 0) && _line != null && _line.isActiveAndEnabled &&
            !_line.canvasRenderer.cull && _line.canvasRenderer.GetInheritedAlpha() > 0 &&
            _line.maxVisibleCharacters > 0 && _line.textInfo.characterCount > 0 &&
            Mathf.Approximately(_root.anchoredPosition.y, _origin.y + Shift) &&
            _box.overrideSprite == (_projectSprite != null ? _projectSprite : _box.sprite) &&
            (_projectSprite == null || (_box.type == Image.Type.Simple && !_box.preserveAspect && _box.color.a > 0)) &&
            _line.fontSize >= BodySize - .01f &&
            _line.fontSize <= BodySize + .01f;

        #region 설정 · 테마

        /// <summary>사용자 글자 배율(UIContext.TextScale). 레이아웃(없으면 프리팹)의 크기에 곱한다.</summary>
        public void SetTextScale(float scale)
        {
            float next = scale > 0f ? scale : 1f;
            if (Mathf.Approximately(next, _textScale))
                return;

            _textScale = next;
            ApplyFontSizes();
        }

        /// <summary>대사창 그림의 불투명도(설정 · 대사창 불투명도). 글자는 그대로.</summary>
        public void SetOpacity(float opacity)
        {
            _opacity = Mathf.Clamp01(opacity);
            ApplyOpacity(_box);
        }

        public void SetNextMarkerVisible(bool visible)
        {
            if (_fitLine) _lineScroll.SetCompleted(visible);
            else KedUIUtil.SetActive(_nextMarker, visible);
        }

        #endregion

        #region 글자 · 자리 · 보이기

        // 페이지를 쓰는 창은 본문 칸(viewport)이 크기를 정한다. 다른 창은 TMP 자체가 본문 칸이다.
        internal PlayDialogueLayout ReadPrefabLayout()
        {
            var rect = _lineViewport ? _lineViewport : _line.rectTransform;
            var layout = new PlayDialogueLayout
            {
                fitLine = _lineScroll != null,
                lineAnchorMin = rect.anchorMin,
                lineAnchorMax = rect.anchorMax,
                linePivot = rect.pivot,
                lineAnchoredPosition = rect.anchoredPosition,
                lineSizeDelta = rect.sizeDelta,
                lineAlignment = _line.alignment,
                lineFontSize = _line.fontSize,
                lineSpacing = _line.lineSpacing,
                paragraphSpacing = _line.paragraphSpacing,
                lineMargin = _line.margin,
                lineOverflowMode = _line.overflowMode,
                lineTextWrappingMode = _line.textWrappingMode,
                useName = _speakerEnabled,
                clearNameWhenHidden = true
            };
            if (!_name) return layout;

            rect = _name.rectTransform;
            layout.nameAnchorMin = rect.anchorMin;
            layout.nameAnchorMax = rect.anchorMax;
            layout.namePivot = rect.pivot;
            layout.nameAnchoredPosition = rect.anchoredPosition;
            layout.nameSizeDelta = rect.sizeDelta;
            layout.nameAlignment = _name.alignment;
            layout.nameFontSize = _name.fontSize;
            layout.nameMargin = _name.margin;
            layout.nameOverflowMode = _name.overflowMode;
            layout.nameTextWrappingMode = _name.textWrappingMode;
            return layout;
        }

        public void ApplyLayout(in PlayDialogueLayout layout)
        {
            ApplyFrame(layout.frame);
            ApplyLineLayout(layout);
            ApplyNameLayout(layout);
            ApplyColors(layout);

            _lineBaseSize = layout.lineFontSize;
            _nameBaseSize = layout.nameFontSize;
            RefreshProjectDialogue();
            ApplyFontSizes();
        }

        public void ResetTransform()
        {
            if (_root == null)
                return;

            _root.anchoredPosition = _origin + Vector2.up * Shift;
        }

        private void SetBody(string text, bool hideCharacters)
        {
            Pages?.BeginLine();
            _line.text = text ?? string.Empty;
            _line.maxVisibleCharacters = hideCharacters ? 0 : int.MaxValue;
            FitLine();
            _line.ForceMeshUpdate();
        }

        // Studio가 표시를 마친 대사의 본문만 바꾼다. 새 문장은 첫 면부터 읽고 화자와 재생 상태는 보존한다.
        public bool TryReplaceDisplayedBody(string body)
        {
            if (!_line || string.IsNullOrWhiteSpace(body)) return false;
            if (_line.text == body) return true;

            SetBody(body, hideCharacters: false);
            Pages?.SetCompleted(true);
            return _line.text == body;
        }

        /// <summary>줄과 이름을 넣는다. hideCharacters면 한 글자도 보이지 않게 둔다(타자기가 하나씩 연다).</summary>
        public void PrimeText(string text, string characterName, bool hasCharacterName, bool hideCharacters = true)
        {
            SetNextMarkerVisible(false);
            SetBody(text, hideCharacters);

            if (_name == null)
                return;

            bool showName = _usesName && hasCharacterName && !string.IsNullOrWhiteSpace(characterName);

            if (showName)
            {
                _name.text = characterName ?? string.Empty;
                SetNameVisible(true);
                FitNameToText();
                return;
            }

            if (_clearNameWhenHidden)
                _name.text = string.Empty;

            SetNameVisible(false);
        }

        /// <summary>
        /// 독립 촬영 결과를 표시한다. 그림을 지워도 같은 프레임의 공유 연기는 유지한다.
        /// 프레임이 없는 기존 창만 대사창 그림의 왼쪽 아래를 기준으로 readCell을 적용한다.
        /// </summary>
        public void SetPortrait(Texture texture, Func<Rect> readCell, Material material)
        {
            if (texture == null || (!PortraitFrame && readCell == null))
            {
                if (_portrait != null)
                {
                    _portraitCell.Unbind();
                    _portrait.enabled = false;
                    _portrait.texture = null;
                    _portrait.material = null;
                }

                return;
            }

            if (_portrait == null)
                CreatePortraitCell();

            _portrait.texture = texture;
            _portrait.material = material;
            _portrait.enabled = true;
            _portraitCell.enabled = true;
            if (PortraitFrame)
                _portraitCell.BindToFrame(_portrait);
            else
            {
                _portraitCell.Bind(_box != null ? _box.rectTransform : null, readCell);
                EnablePortrait(_portraitsEnabled);
            }
        }

        /// <summary>
        /// 줄의 창과 스크롤을 묶는다 — 배치가 줄을 칸에 맞추라고 하면(fitLine) 지정한 크기를 유지하고 면을 나눈다.
        /// 줄 글자가 창의 자식이 아니면(옛 프리팹) 묶지 않는다. advance는 끌지 않은 클릭을 넘길 곳(진행 영역)이다.
        /// </summary>
        public void BindLineScroll(RectTransform viewport, RectTransform input, RectTransform thumb, RectTransform more, GameObject advance)
        {
            if (viewport == null || input == null || _line == null || _line.rectTransform.parent != viewport)
                return;

            if (!input.TryGetComponent(out PlayLineScroll scroll))
                scroll = input.gameObject.AddComponent<PlayLineScroll>();

            _lineViewport = viewport;
            _lineScroll = scroll;
            _lineScroll.Bind(viewport, _line, thumb, more, advance, _nextMarker);
        }

        /// <summary>
        /// 초상의 창을 묶는다 — 초상 칸이 그 안에 서서 아래 · 옆이 대사창 모양으로 잘린다(위로는 솟는다). 칸을 세우기 전에 부른다.
        /// null이면(옛 프리팹) 묶지 않는다.
        /// </summary>
        public void BindPortraitMask(RectTransform mask, RectTransform frame = null)
        {
            PortraitFrame = frame;
            _authoredPortraitActive = frame && frame.gameObject.activeSelf;
            _portraitMask = mask;
            _portraitMaskComponent = mask != null ? mask.GetComponent<Mask>() : null;
            _portraitMaskGraphic = mask != null ? mask.GetComponent<Graphic>() : null;
            ApplyPortraitMask();
        }

        // 프리팹에 둔 초상 프레임은 독립적으로 잘라야 한다. 대사 배치를 바꿔도 마스크와 그림 설정을 유지한다.
        // 이전 창만 대사창 그림의 유무에 맞춰 마스크와 그림을 함께 전환한다.
        private void ApplyPortraitMask()
        {
            if (PortraitFrame) return;
            bool on = _frame == PlayDialogueFrame.Box;

            if (_portraitMaskComponent != null)
                _portraitMaskComponent.enabled = on;

            if (_portraitMaskGraphic != null)
                _portraitMaskGraphic.enabled = on;
        }

        private void CreatePortraitCell()
        {
            // 초상의 창이 있으면 그 안에 선다. 없으면 대사창 그림의 형제로, 바로 다음 순서에 선다 — 그림보다 위, 뒤의 형제(이름표 · 글자)보다 아래.
            // 초상의 창도 대사창 그림 바로 다음 형제라 그리는 차례는 같다.
            var mount = PortraitFrame ? PortraitFrame : _portraitMask;
            Transform parent = mount ? mount : _box != null ? _box.transform.parent : _root;
            int siblingIndex = mount ? 0 : _box != null ? _box.transform.GetSiblingIndex() + 1 : 0;

            GameObject go = new("PortraitCell", typeof(RectTransform), typeof(RawImage), typeof(PlayPortraitCell));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.SetSiblingIndex(siblingIndex);

            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = PortraitFrame ? new Vector2(0.5f, 0.5f) : Vector2.zero;

            _portrait = go.GetComponent<RawImage>();
            _portrait.raycastTarget = false;
            _portraitCell = go.GetComponent<PlayPortraitCell>();
        }

        public void SetVisibleImmediate(bool visible)
        {
            KedUIUtil.SetActive(_root, true);
            SetShown(visible);
        }

        public void PrepareHidden()
        {
            KedUIUtil.SetActive(_root, true);
            SetShown(false);
        }

        /// <summary>보이기만 바꾼다(알파). 대사창은 입력을 받지 않는다 — 진행 클릭은 아래의 AdvanceArea가 받는다.</summary>
        public void SetShown(bool visible)
        {
            if (_group == null)
                return;

            _group.alpha = visible ? VisibleAlpha : 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;

            if (_lineScroll != null)
                _lineScroll.SetShown(visible);
        }

        #endregion

        private void ApplyFrame(PlayDialogueFrame frame)
        {
            _frame = frame;
            bool boxed = frame == PlayDialogueFrame.Box;

            if (_box != null)
                _box.enabled = boxed && _boxEnabled;

            KedUIUtil.SetActive(_rule, frame == PlayDialogueFrame.Rule);
            KedUIUtil.SetActive(_shade, frame == PlayDialogueFrame.Rule);
            ApplyPortraitMask();

            if (_name == null)
                return;

            if (!boxed)
            {
                if (!_nameColorOverridden)
                    _nameColorBefore = _name.color;

                _nameColorOverridden = true;
                _name.color = UnboxedNameColor;
            }
            else if (_nameColorOverridden)
            {
                _nameColorOverridden = false;
                _name.color = _nameColorBefore;
            }
        }

        private void ApplyLineLayout(in PlayDialogueLayout layout)
        {
            // 줄을 칸에 맞추는 배치면 배치의 칸은 줄의 창이 받고, 글자의 자리는 창 안에서 PlayLineScroll이 잡는다(FitLine — 글을 넣을 때).
            // 아니면 창은 판을 꽉 채우고 자르지 않으며 글자가 배치의 칸에 선다 — 지금까지와 같다.
            _fitLine = layout.fitLine && _lineScroll != null;

            if (_lineViewport != null)
            {
                if (_fitLine)
                    PlaceRect(_lineViewport, layout.lineAnchorMin, layout.lineAnchorMax, layout.linePivot, layout.lineAnchoredPosition, layout.lineSizeDelta);
                else
                    FillLineViewport();
            }

            if (!_fitLine)
            {
                if (_lineScroll != null)
                    _lineScroll.Release();

                PlaceRect(_line.rectTransform, layout.lineAnchorMin, layout.lineAnchorMax, layout.linePivot, layout.lineAnchoredPosition, layout.lineSizeDelta);
            }

            _line.alignment = layout.lineAlignment;
            _line.lineSpacing = layout.lineSpacing;
            _line.paragraphSpacing = layout.paragraphSpacing;
            _line.margin = layout.lineMargin;
            _line.overflowMode = layout.lineOverflowMode;
            _line.textWrappingMode = layout.lineTextWrappingMode;
        }

        private static void PlaceRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
        }

        // 줄의 창을 판 전체로 — 자르지 않을 때. 줄 글자의 자리가 판에서 잰 것과 같아진다.
        private void FillLineViewport()
            => PlaceRect(_lineViewport, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        // 줄을 칸에 맞춘다(배치가 켰을 때) — 본문 크기는 유지하고 넘치는 글을 다음 면에 둔다. 글 · 글자 크기가 바뀔 때마다 부른다.
        private void FitLine()
        {
            if (_fitLine && _line != null)
                _lineScroll.Fit(BodySize, _lineScroll.Anchor);
        }

        private void ApplyNameLayout(in PlayDialogueLayout layout)
        {
            _usesName = layout.useName && _speakerEnabled;
            _clearNameWhenHidden = layout.clearNameWhenHidden;

            if (_name == null)
                return;

            SetNameVisible(_usesName);

            if (!_usesName)
                return;

            RectTransform rect = _name.rectTransform;

            rect.anchorMin = layout.nameAnchorMin;
            rect.anchorMax = layout.nameAnchorMax;
            rect.pivot = layout.namePivot;
            rect.anchoredPosition = layout.nameAnchoredPosition;
            rect.sizeDelta = layout.nameSizeDelta;

            _name.alignment = layout.nameAlignment;
            _name.margin = layout.nameMargin;
            _name.overflowMode = layout.nameOverflowMode;
            _nameWrapping = _name.textWrappingMode = layout.nameTextWrappingMode;

            _nameBaseOffsetMax = rect.offsetMax;
        }

        private void ApplyFontSizes()
        {
            if (_line != null)
                _line.fontSize = BodySize;

            if (_name != null)
                _name.fontSize = _nameBaseSize * _textScale;

            FitLine();
            FitNameToText();
        }

        /// <summary>
        /// 이름 칸을 이름의 길이에 맞춘다. 배치가 정한 칸에 들어가면 그대로, 넘치면 칸을 오른쪽으로 늘린다(왼쪽 끝은 그대로).
        /// 늘린 칸이 상한(대사창 그림 폭의 절반)에 닿으면 두 줄 이상으로 펼친다. 이름이 바뀔 때마다 배치의 칸 · 글자 크기에서 다시 잰다.
        /// </summary>
        private void FitNameToText()
        {
            if (_name == null || !_usesName)
                return;

            RectTransform rect = _name.rectTransform;
            rect.offsetMax = _nameBaseOffsetMax;
            _name.textWrappingMode = _nameWrapping;
            _name.fontSize = _nameBaseSize * _textScale;

            string text = _name.text;

            if (!string.IsNullOrEmpty(text))
            {
                float baseWidth = rect.rect.width;
                float margin = _name.margin.x + _name.margin.z;
                float textWidth = _name.GetPreferredValues(text, float.PositiveInfinity, float.PositiveInfinity).x;
                float needed = textWidth + margin;

                if (needed > baseWidth)
                {
                    float maxWidth = Mathf.Max(baseWidth, MaxNameWidth());
                    float width = Mathf.Min(needed, maxWidth);

                    rect.offsetMax = _nameBaseOffsetMax + new Vector2(width - baseWidth, 0f);

                    if (needed > width && _frame == PlayDialogueFrame.Box)
                        _name.textWrappingMode = TextWrappingModes.Normal;
                }
            }

            // 대사 첫 줄을 밀지 않도록 이름 칸의 아래쪽은 그대로 두고 위로 늘린다.
            if (_frame == PlayDialogueFrame.Box && !string.IsNullOrEmpty(text))
            {
                float width = Mathf.Max(1f, rect.rect.width - _name.margin.x - _name.margin.z);
                float height = _name.GetPreferredValues(text, width, float.PositiveInfinity).y
                    + _name.margin.y + _name.margin.w;
                if (height > rect.rect.height)
                    rect.offsetMax += new Vector2(0, height - rect.rect.height);
            }
        }

        // 이름 칸 폭의 상한.
        private float MaxNameWidth()
        {
            float boxWidth = _box != null ? _box.rectTransform.rect.width : 0f;
            return boxWidth > 0f ? boxWidth * NameMaxWidthOfBox : NameMaxWidthFallback;
        }

        private void SetNameVisible(bool visible)
        {
            KedUIUtil.SetActive(_name, visible);
        }

        // 박스 그림의 불투명도 = 레이아웃이 정한 알파(정하지 않았으면 1) × 사용자의 대사창 불투명도.
        private void ApplyOpacity(Image image)
        {
            if (image == null)
                return;

            Color color = image.color;
            color.a = (image == _box ? _boxAlpha : 1f) * _opacity;
            image.color = color;
        }

        private void ApplyColors(in PlayDialogueLayout layout)
        {
            if (_box != null)
            {
                if (layout.overrideBoxColor)
                {
                    if (!_boxColorOverridden)
                        _boxColorBefore = _box.color;

                    _boxColorOverridden = true;
                    _boxAlpha = layout.boxColor.a;
                    _box.color = layout.boxColor;
                }
                else if (_boxColorOverridden)
                {
                    _boxColorOverridden = false;
                    _boxAlpha = _authoredAlpha;
                    _box.color = _boxColorBefore;
                }

                ApplyOpacity(_box);
            }

            if (_line != null)
            {
                if (layout.overrideLineColor)
                {
                    if (!_lineColorOverridden)
                        _lineColorBefore = _line.color;

                    _lineColorOverridden = true;
                    _line.color = layout.lineColor;
                }
                else if (_lineColorOverridden)
                {
                    _lineColorOverridden = false;
                    _line.color = _lineColorBefore;
                }
                ReadingOutline.RefreshOutlineColor(_line);
            }
        }
    }

    /// <summary>대사창의 틀 — 글 둘레에 무엇을 그리는가. 재생 런타임의 DialogueBoxFrame과 같은 차례다.</summary>
    public enum PlayDialogueFrame
    {
        Box = 0,    // 대사창 그림
        None = 1,   // 글만 — 자막
        Rule = 2,   // 이름 아래의 가는 선과 글 뒤의 그늘 — 판 없는 대사
    }

    /// <summary>대사창 글자의 자리 · 크기 · 정렬. 앱이 연출 프리셋(ked: 대사창 배치 DB의 한 항목)에서 채워 넘긴다.</summary>
    public struct PlayDialogueLayout
    {
        // 틀. 기본은 대사창 그림이다.
        public PlayDialogueFrame frame;

        // 지정한 글자 크기를 유지하고, 칸을 넘는 본문은 PlayLineScroll로 페이지를 나눈다.
        public bool fitLine;

        // 박스 그림 · 줄 글자의 색. override가 꺼져 있으면 건드리지 않는다(프리팹 · 테마의 색).
        public bool overrideBoxColor;
        public Color boxColor;
        public bool overrideLineColor;
        public Color lineColor;

        public Vector2 lineAnchorMin;
        public Vector2 lineAnchorMax;
        public Vector2 linePivot;
        public Vector2 lineAnchoredPosition;
        public Vector2 lineSizeDelta;
        public TextAlignmentOptions lineAlignment;
        public float lineSpacing;
        public float paragraphSpacing;
        public Vector4 lineMargin;
        public TextOverflowModes lineOverflowMode;
        public TextWrappingModes lineTextWrappingMode;
        public float lineFontSize;

        public bool useName;
        public bool clearNameWhenHidden;
        public Vector2 nameAnchorMin;
        public Vector2 nameAnchorMax;
        public Vector2 namePivot;
        public Vector2 nameAnchoredPosition;
        public Vector2 nameSizeDelta;
        public TextAlignmentOptions nameAlignment;
        public Vector4 nameMargin;
        public TextOverflowModes nameOverflowMode;
        public TextWrappingModes nameTextWrappingMode;
        public float nameFontSize;
    }
}
