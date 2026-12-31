using System;

namespace Ked.Samples.UI
{
    // 모달 수명과 결과는 UIManager가 관리한다. 템플릿은 질문과 수락·취소 동작을 정한다.
    public sealed class ModalControls : IDisposable
    {
        private readonly UIManager _ui;
        private readonly Func<Type, UIPresentationSpec> _presentationOf;
        private readonly Action<UIBase> _onOtherClosed;
        private bool _disposed;
        public ConfirmPanel.Model PendingConfirmation { get; private set; }

        public ModalControls(UIManager ui, Func<Type, UIPresentationSpec> presentationOf,
            Action<UIBase> onOtherClosed = null)
        {
            _ui = ui ?? throw new ArgumentNullException(nameof(ui));
            _presentationOf = presentationOf ?? throw new ArgumentNullException(nameof(presentationOf));
            _onOtherClosed = onOtherClosed;
        }

        public void Confirm(ConfirmPanel.Question question, Action onAccept, int slotNumber = 0) =>
            Confirm(new ConfirmPanel.Model { Question = question, SlotNumber = slotNumber }, onAccept);

        public void Confirm(ConfirmPanel.Model model, Action onAccept, Action onCancel = null)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(ModalControls));
            if (model == null) throw new ArgumentNullException(nameof(model));
            if (onAccept == null) throw new ArgumentNullException(nameof(onAccept));

            _ui.PushModal<ConfirmPanel, bool>(_presentationOf(typeof(ConfirmPanel)),
                panel =>
                {
                    PendingConfirmation = model;
                    _ui.WhenClosed(panel, () => PendingConfirmation = null);
                    panel.Present(model);
                }, accepted =>
                {
                    if (_disposed) return;
                    if (accepted) onAccept();
                    else onCancel?.Invoke();
                }, OnPanelClosed);
        }

        public void Notice(NoticePanel.Message message, int slotNumber = 0)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(ModalControls));
            _ui.PushModal<NoticePanel, bool>(_presentationOf(typeof(NoticePanel)),
                panel => panel.Present(new NoticePanel.Model { Message = message, SlotNumber = slotNumber }),
                null, OnPanelClosed);
        }

        public bool TryCancel() => !_disposed && _ui.TryCancelModal();

        public void OnPanelClosed(UIBase panel)
        {
            if (panel is not IUIModal) _onOtherClosed?.Invoke(panel);
        }

        public void Dispose() => _disposed = true;
    }
}
