using System.Threading;
using UnityEngine;

namespace Ked.Samples.UI
{
    // 전환 도중 다른 줄이 시작되면 이전 줄이 새 창의 표시나 입력 상태를 덮어쓰지 않는다.
    internal abstract class KedPrinterView : IPresentationLineSurfaceView, IPresentationActorView
    {
        private readonly CanvasGroup _group;
        private readonly float _visibleAlpha;

        protected KedPrinterView(CanvasGroup group, float visibleAlpha = 1f)
        {
            _group = group;
            _visibleAlpha = visibleAlpha;
        }

        public RectTransform ActorRoot => _group ? (RectTransform)_group.transform : null;
        public abstract void SetVisibleImmediate(bool visible);
        public virtual void PrepareHidden() => SetVisibleImmediate(false);
        public Awaitable FadeInAsync(float duration, CancellationToken token) => FadeAsync(true, duration, token);
        public Awaitable FadeOutAsync(float duration, CancellationToken token) => FadeAsync(false, duration, token);

        private async Awaitable FadeAsync(bool show, float duration, CancellationToken token)
        {
            if (token.IsCancellationRequested || !_group) return;
            KedUIUtil.SetActive(_group, true);
            await KedUIUtil.FadeAlphaAsync(_group, show ? 0f : _group.alpha,
                show ? _visibleAlpha : 0f, duration, token);
            if (!token.IsCancellationRequested && _group)
                SetVisibleImmediate(show);
        }
    }
}
