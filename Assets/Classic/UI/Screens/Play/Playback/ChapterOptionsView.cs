using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Ked.Progression;
using UnityEngine;
using UnityEngine.UI;

// Progression 계층의 에피소드 선택지 화면 — 에피소드 끝에서 다음 에피소드를 고른다.
public sealed class ChapterOptionsView : IChapterOptionsView
{
    private const float FadeInDuration = 0.12f;

    private readonly IChapterOptionsBoxView _box;
    private readonly CustomOptionItem _itemPrefab;

    private readonly List<CustomOptionItem> _activeItems = new();

    // 실제 선택 요청만 완료 신호와 입력을 가진다. 미리보기는 항목을 화면에 그리기만 한다.
    private TaskCompletionSource<int> _pending;
    private CancellationTokenSource _fade;
    private bool _preview;

    public ChapterOptionsView(
        IChapterOptionsBoxView box,
        CustomOptionItem itemPrefab)
    {
        _box = box;
        _itemPrefab = itemPrefab;
    }

    public async Task<int> ShowAsync(
        IReadOnlyList<ResolvedOption> options,
        int hiddenCount)
    {
        if (_pending != null)
            throw new InvalidOperationException("진행 선택지를 이미 기다리고 있다.");

        HidePreview();
        if (hiddenCount > 0)
            Debug.Log($"[진행] 선택지 {options.Count}개 · 숨김 {hiddenCount}개");

        var pending = new TaskCompletionSource<int>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        using var fade = new CancellationTokenSource();
        _pending = pending;
        _fade = fade;

        try
        {
            _box.PrepareHidden();
            _box.SetInputEnabled(false);
            BuildItems(options, pending);

            await _box.FadeInAsync(FadeInDuration, fade.Token);

            // Fade 도중 Cancel되었다면 UI를 다시 활성화하지 않는다.
            if (pending.Task.IsCompleted)
                return await pending.Task;

            _box.SetInputEnabled(true);
            SelectFirstSelectable();

            return await pending.Task;
        }
        finally
        {
            CloseRequest(pending);
        }
    }

    public bool ShowPreview(IReadOnlyList<ResolvedOption> options)
    {
        if (_pending != null) return false;
        if (options == null) throw new ArgumentNullException(nameof(options));

        HidePreview();
        _preview = true;
        try
        {
            _box.SetInputEnabled(false);
            BuildItems(options, null);
            _box.SetVisibleImmediate(true);
            return true;
        }
        catch
        {
            HidePreview();
            throw;
        }
    }

    public void HidePreview()
    {
        if (!_preview) return;
        _preview = false;
        Close();
    }

    public void Cancel()
    {
        TaskCompletionSource<int> pending = _pending;

        if (pending == null)
        {
            HidePreview();
            return;
        }

        pending.TrySetCanceled();
        CloseRequest(pending);
    }

    // 취소 직후 재진입해도 앞 요청의 페이드와 finally가 새 항목을 닫지 않는다.
    private void CloseRequest(TaskCompletionSource<int> pending)
    {
        if (!ReferenceEquals(_pending, pending)) return;
        _pending = null;
        var fade = _fade;
        _fade = null;
        fade.Cancel();
        Close();
    }

    private void BuildItems(IReadOnlyList<ResolvedOption> options, TaskCompletionSource<int> request)
    {
        CustomOptionItem previous = null;
        for (int i = 0; i < options.Count; i++)
        {
            ResolvedOption resolved = options[i];
            CustomOptionItem item = UnityEngine.Object.Instantiate(_itemPrefab, _box.ItemContainer);
            _activeItems.Add(item);

            if (!item.gameObject.activeSelf)
                item.gameObject.SetActive(true);

            if (request != null && resolved.IsSelectable)
            {
                int index = i;
                item.Submitted += _ => Select(request, index);
            }

            item.Bind(
                LabelOf(resolved),
                resolved.IsSelectable,
                EffectTextOf(resolved.Option),
                i + 1);

            // 화면 밖의 행도 방향키로 접근한다. 잠긴 행과 뒤쪽 HUD로 포커스가 새지 않게 한다.
            if (resolved.IsSelectable)
            {
                item.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = previous };
                if (previous != null)
                {
                    var navigation = previous.navigation;
                    navigation.selectOnDown = item;
                    previous.navigation = navigation;
                }
                previous = item;
            }
        }
    }

    private static string LabelOf(ResolvedOption resolved)
    {
        string label = resolved.Option.ChoiceLabel;

        if (resolved.IsSelectable || string.IsNullOrEmpty(resolved.LockedReason))
            return label;

        return $"{label}  ({resolved.LockedReason})";
    }

    private static string EffectTextOf(EpisodeOption option)
    {
        if (option.StatChanges.Count == 0)
            return string.Empty;

        var text = new StringBuilder();

        for (int i = 0; i < option.StatChanges.Count; i++)
        {
            if (i > 0)
                text.Append("  ");

            text.Append(option.StatChanges[i]);
        }

        return text.ToString();
    }

    private void Select(TaskCompletionSource<int> request, int index)
    {
        if (ReferenceEquals(_pending, request) && request.TrySetResult(index))
            _box.SetInputEnabled(false);
    }

    private void SelectFirstSelectable()
    {
        for (int i = 0; i < _activeItems.Count; i++)
        {
            CustomOptionItem item = _activeItems[i];

            if (item != null && item.isActiveAndEnabled && item.IsInteractable())
            {
                item.Select();
                return;
            }
        }
    }

    private void Close()
    {
        _box.SetInputEnabled(false);
        DestroyItems();
        _box.SetVisibleImmediate(false);
    }

    private void DestroyItems()
    {
        for (int i = 0; i < _activeItems.Count; i++)
        {
            CustomOptionItem item = _activeItems[i];

            if (!item)
                continue;

            item.ResetView();
            item.gameObject.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(item.gameObject);
            else UnityEngine.Object.DestroyImmediate(item.gameObject);
        }

        _activeItems.Clear();
    }
}
