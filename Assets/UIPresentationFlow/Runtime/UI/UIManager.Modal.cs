using System;

public interface IUIModal : IUIPanel
{
    void Cancel();
}

public interface IUIModal<TResult> : IUIModal
{
    event Action<TResult> Resolved;
}

public sealed partial class UIManager
{
    // 같은 화면은 한 요청만 소유한다. 다시 열거나 외부에서 닫으면 이전 결과를 버린다.
    // 승인·취소 콜백은 PopPanel이 포커스와 입력을 복원한 다음에만 실행한다.
    public T PushModal<T, TResult>(UIPresentationSpec presentation, Action<T> present,
        Action<TResult> resolved, Action<UIBase> afterClosed = null) where T : UIBase, IUIModal<TResult>
    {
        if (present == null) throw new ArgumentNullException(nameof(present));
        return PushPanel<T>(presentation, panel =>
        {
            ReleaseBindings(panel);
            bool pending = true;
            void Resolve(TResult result)
            {
                if (!pending || TopPanel != panel) return;
                pending = false;
                ConsumeInput();
                PopPanel(afterClosed);
                UIAudio.Play(UISound.Close);
                resolved?.Invoke(result);
            }

            panel.Resolved += Resolve;
            WhenClosed(panel, () =>
            {
                pending = false;
                panel.Resolved -= Resolve;
            });
            try
            {
                present(panel);
                if (pending) UIAudio.Play(UISound.Open);
            }
            catch
            {
                if (pending && TopPanel == panel) PopPanel(afterClosed);
                throw;
            }
        }, afterClosed);
    }

    public bool TryCancelModal()
    {
        if (TopPanel is not IUIModal modal || HasInputCapture) return false;
        ConsumeInput();
        UIAudio.Play(UISound.Cancel);
        modal.Cancel();
        return true;
    }
}
