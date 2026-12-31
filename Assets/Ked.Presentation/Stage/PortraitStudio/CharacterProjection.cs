using System;
using System.Collections.Generic;
using Ked.Presentation.Core;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// 리그를 다시 캐스팅하지 않고 VisualOffset 아래의 연기만 다른 창에 표시한다.
// 창이 배치·마스크·등장 효과를 소유한다. 연기와 이모지가 평가된 뒤 소유자가 Refresh를 호출한다.
public sealed class CharacterProjection : IDisposable
{
    private readonly RectTransform _frame;
    private readonly PresentationStage _stage;
    private readonly CharacterFocusTuningDBSO _focus;
    private CharacterViewSpec _view;
    private Layer _root;
    private bool _disposed;

    public CharacterProjection(RectTransform frame, PresentationStage stage, CharacterFocusTuningDBSO focusTuning)
    {
        _frame = frame ? frame : throw new ArgumentNullException(nameof(frame));
        _stage = stage ?? throw new ArgumentNullException(nameof(stage));
        _focus = focusTuning ? focusTuning : throw new ArgumentNullException(nameof(focusTuning));
    }

    public void Show(in CharacterViewSpec view)
    {
        _view = view;
        Refresh();
    }

    public void Hide()
    {
        _view = default;
        SetVisible(false);
    }

    public void Refresh()
    {
        if (_disposed || !_frame) return;

        // 캐릭터 이름으로 재검색하지 않는다. 같은 슬롯의 재선언, 해제와 재생성도 여기서 따라간다.
        if (_view.IsClear || !_stage.characterRigs.TryGetRig(_view.Slot, out var rig) ||
            rig.IsBackground || !rig.CharacterPortrait_VisualOffset)
        {
            _root?.Dispose();
            _root = null;
            return;
        }
        if (!rig.RigRoot.gameObject.activeSelf)
        {
            SetVisible(false);
            return;
        }

        var cast = _stage.castRegistry;
        string key = cast.TryPeekCharacter(_view.Slot, out string character) ? character : _view.Slot;
        cast.TryPeekFacing(_view.Slot, out CharacterFacing facing);
        CharacterFocusPointResolver.ResolveFocusMeasureInputs(rig, key, _view.Focus,
            new Vector2(_view.Offset.X, _view.Offset.Y), _focus, facing, mirrorCommandOffset: true,
            out RectTransform source, out Vector3 center);

        if (_root == null || _root.Source != source)
        {
            if (_frame.IsChildOf(source))
                throw new InvalidOperationException("표시 창을 연기 원본의 하위에 배치할 수 없습니다.");
            _root?.Dispose();
            _root = new Layer(source, _frame, "CharacterProjection");
        }

        // 원본 리그의 크기와 피벗을 보존해야 늘림 앵커, 하단 기준점, 이모지의 자리가 일치한다.
        // 리그의 상위 축(깊이·본편 카메라)을 거치지 않아 원본이 화면 밖에 있어도 같은 구도다.
        float scale = _frame.rect.width / PortraitFrame.Default.size.x * _view.Zoom;
        var rect = _root.Rect;
        var size = source.rect.size;
        if (rect.pivot != source.pivot) rect.pivot = source.pivot;
        if (rect.sizeDelta != size) rect.sizeDelta = size;
        var zoom = new Vector3(scale, scale, 1f);
        if (rect.localScale != zoom) rect.localScale = zoom;
        var position = -(Vector2)center * scale;
        if (rect.anchoredPosition != position) rect.anchoredPosition = position;
        SetVisible(source.gameObject.activeSelf && scale > 0f);
        if (rect.gameObject.activeInHierarchy) _root.RefreshChildren(rig);
    }

    private void SetVisible(bool visible)
    {
        if (_root != null && _root.Rect && _root.Rect.gameObject.activeSelf != visible)
            _root.Rect.gameObject.SetActive(visible);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _root?.Dispose();
        _root = null;
    }

    // 비균등 배율·회전·반전이 겹쳐도 각 축을 순서대로 적용한다. 월드 좌표를 단일 TRS로 분해하면
    // 기울기가 사라진다. RectTransform과 그림·알파만 만들고 원본의 스크립트나 트윈은 복제하지 않는다.
    private sealed class Layer : IDisposable
    {
        public readonly RectTransform Source;
        public readonly RectTransform Rect;
        private readonly CanvasGroup _sourceGroup;
        private readonly CanvasGroup _group;
        private readonly Image _sourceImage;
        private readonly Image _image;
        private readonly List<Layer> _children = new();
        private bool _materialDirty;

        public Layer(RectTransform source, RectTransform parent, string name)
        {
            Source = source;
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            Rect = (RectTransform)go.transform;
            Rect.SetParent(parent, false);

            if (source.TryGetComponent(out _sourceGroup))
            {
                _group = go.AddComponent<CanvasGroup>();
                _group.blocksRaycasts = false;
            }

            if (source.TryGetComponent(out _sourceImage))
            {
                _image = go.AddComponent<Image>();
                _image.raycastTarget = false;
                _sourceImage.RegisterDirtyMaterialCallback(MarkMaterialDirty);
                _image.RegisterDirtyMaterialCallback(MarkMaterialDirty);
                _materialDirty = true;
            }
        }

        private void MarkMaterialDirty() => _materialDirty = true;

        public void RefreshChildren(CharacterRigRefs rig)
        {
            // 이모지는 실행 중에도 추가·삭제된다. 바뀐 형제부터 다시 만들어 그리는 순서를 유지한다.
            int count = 0;
            for (int i = 0; i < Source.childCount; ++i)
            {
                if (Source.GetChild(i) is not RectTransform child) continue;
                if (count < _children.Count && _children[count].Source != child)
                    Trim(count);
                if (count == _children.Count)
                    _children.Add(new Layer(child, Rect, child.name));
                _children[count++].Refresh(rig);
            }
            Trim(count);
        }

        private void Refresh(CharacterRigRefs rig)
        {
            bool active = Source.gameObject.activeSelf;
            if (Rect.gameObject.activeSelf != active) Rect.gameObject.SetActive(active);
            if (!active) return;
            if (Rect.anchorMin != Source.anchorMin) Rect.anchorMin = Source.anchorMin;
            if (Rect.anchorMax != Source.anchorMax) Rect.anchorMax = Source.anchorMax;
            if (Rect.pivot != Source.pivot) Rect.pivot = Source.pivot;
            if (Rect.sizeDelta != Source.sizeDelta) Rect.sizeDelta = Source.sizeDelta;
            if (Rect.anchoredPosition3D != Source.anchoredPosition3D) Rect.anchoredPosition3D = Source.anchoredPosition3D;
            if (!Rect.localRotation.Equals(Source.localRotation)) Rect.localRotation = Source.localRotation;
            if (Rect.localScale != Source.localScale) Rect.localScale = Source.localScale;
            if (_sourceGroup && _group.alpha != _sourceGroup.alpha) _group.alpha = _sourceGroup.alpha;
            if (_sourceImage) RefreshImage(rig);
            RefreshChildren(rig);
        }

        private void RefreshImage(CharacterRigRefs rig)
        {
            var sprite = _sourceImage.overrideSprite;
            bool show = _sourceImage.enabled && sprite;
            if (_image.sprite != sprite) _image.sprite = sprite;
            if (_image.enabled != show) _image.enabled = show;
            if (!show) return;

            _image.color = _sourceImage.color;
            _image.type = _sourceImage.type;
            _image.preserveAspect = _sourceImage.preserveAspect;
            _image.useSpriteMesh = _sourceImage.useSpriteMesh;
            if (_image.material != _sourceImage.material) _image.material = _sourceImage.material;

            // 원본 머티리얼은 리그가 소유한다. 다른 마스크에서 생성된 스텐실 사본에도 스타일 변경을 전달한다.
            if (!_materialDirty) return;
            if (rig.VisualEffect != null && _image.material != _image.defaultMaterial &&
                (_sourceImage == rig.CharacterPortraitSprite_Image || _sourceImage == rig.CharacterPortraitSpriteOverlay_Image) &&
                _image.materialForRendering != _image.material)
                rig.VisualEffect.PushMaterialToGraphic(_image);
            _materialDirty = false;
        }

        private void Trim(int count)
        {
            while (_children.Count > count)
            {
                int index = _children.Count - 1;
                _children[index].Dispose();
                _children.RemoveAt(index);
            }
        }

        public void Dispose()
        {
            Unsubscribe();
            if (!Rect) return;
            Rect.gameObject.SetActive(false);
            if (Application.isPlaying) Object.Destroy(Rect.gameObject);
            else Object.DestroyImmediate(Rect.gameObject);
        }

        private void Unsubscribe()
        {
            if (_sourceImage) _sourceImage.UnregisterDirtyMaterialCallback(MarkMaterialDirty);
            if (_image) _image.UnregisterDirtyMaterialCallback(MarkMaterialDirty);
            foreach (var child in _children) child.Unsubscribe();
        }
    }
}
