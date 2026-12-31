using System;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    /// <summary>
    /// 프리팹의 초상 표시 영역은 그대로 두고 독립 촬영 결과만 안쪽에 맞춘다.
    /// 표시 영역이 없는 기존 창은 대사창 기준 좌표를 사용한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayPortraitCell : MonoBehaviour
    {
        private RectTransform _box;
        private Func<Rect> _readCell;
        private RawImage _image;
        private AspectRatioFitter _fit;

        internal void BindToFrame(RawImage image)
        {
            _image = image;
            if (!_fit)
            {
                _fit = gameObject.AddComponent<AspectRatioFitter>();
                _fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            }
            Fit();
        }

        public void Bind(RectTransform box, Func<Rect> readCell)
        {
            _box = box;
            _readCell = readCell;

            Fit();
        }

        internal void Unbind()
        {
            _box = null;
            _readCell = null;
            enabled = false;
        }

        private void LateUpdate() => Fit();

        private void Fit()
        {
            if (_fit)
            {
                // 촬영 크기를 바꿀 때 텍스처 객체는 유지된다. 비율이 달라지면 자식 그림만 다시 맞춘다.
                if (_image.enabled && _image.texture && _image.texture.height > 0)
                    _fit.aspectRatio = (float)_image.texture.width / _image.texture.height;
                return;
            }

            if (_readCell == null)
                return;

            Rect cell = _readCell();
            RectTransform rect = (RectTransform)transform;
            Transform parent = rect.parent;

            // 대사창 그림의 왼쪽 아래 귀(칸의 부모 좌표). 그림이 없으면 부모의 피벗에서 잰다.
            Vector2 corner = _box != null && parent != null
                ? (Vector2)parent.InverseTransformPoint(_box.TransformPoint(_box.rect.min))
                : Vector2.zero;

            rect.localPosition = corner + cell.position;
            rect.sizeDelta = cell.size;
        }
    }
}
