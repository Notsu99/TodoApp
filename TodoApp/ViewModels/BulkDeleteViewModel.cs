using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using TodoApp.Models;
using TodoApp.Services.Interfaces;

namespace TodoApp.ViewModels
{
    /// <summary>削除対象の選択、件数の表示、確認と削除を担当する。</summary>
    public partial class BulkDeleteViewModel : ObservableObject
    {
        private readonly ITodoService _todoService;
        private readonly IDialogService _dialogService;

        // 表示時にコピーした内容を件数計算と削除の両方で使う。
        private BulkDeleteTarget[] _displayedTodos = Array.Empty<BulkDeleteTarget>();

        public event Action? CloseRequested;

        // 削除成功時と、削除を試みて失敗したときに一覧を再取得する。
        public bool RequiresReload { get; private set; }

        public int DisplayedCount => _displayedTodos.Length;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(TargetCount))]
        [NotifyPropertyChangedFor(nameof(SelectionMessage))]
        [NotifyPropertyChangedFor(nameof(IsAll))]
        [NotifyPropertyChangedFor(nameof(IsCompleted))]
        [NotifyPropertyChangedFor(nameof(IsIncomplete))]
        [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
        private BulkDeleteType _selectedType = BulkDeleteType.None;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanInteract))]
        [NotifyPropertyChangedFor(nameof(DeleteButtonText))]
        [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
        private bool _isBusy;

        public bool CanInteract => !IsBusy;
        public string DeleteButtonText => IsBusy ? "処理中…" : "削除する";

        // ラジオボタンが選択されたときだけ選択値を変更する。
        public bool IsAll
        {
            get => SelectedType == BulkDeleteType.All;
            set { if (value) SelectedType = BulkDeleteType.All; }
        }

        public bool IsCompleted
        {
            get => SelectedType == BulkDeleteType.Completed;
            set { if (value) SelectedType = BulkDeleteType.Completed; }
        }

        public bool IsIncomplete
        {
            get => SelectedType == BulkDeleteType.Incomplete;
            set { if (value) SelectedType = BulkDeleteType.Incomplete; }
        }

        public int TargetCount =>
            _displayedTodos.Count(todo => todo.Matches(SelectedType));

        public string SelectionMessage => SelectedType == BulkDeleteType.None
            ? "削除する対象を選択してください。"
            : TargetCount == 0
                ? "選択した条件に一致するTODOはありません。"
                : $"削除対象は {TargetCount} 件です。";

        public BulkDeleteViewModel(
            ITodoService todoService,
            IDialogService dialogService)
        {
            _todoService = todoService;
            _dialogService = dialogService;
        }

        /// <summary>全件一覧の絞り込み結果を受け取る。</summary>
        public void Initialize(IReadOnlyCollection<BulkDeleteTarget> displayedTodos)
        {
            ArgumentNullException.ThrowIfNull(displayedTodos);

            _displayedTodos = displayedTodos.ToArray();
            RequiresReload = false;
            SelectedType = BulkDeleteType.None;

            OnPropertyChanged(nameof(DisplayedCount));
            OnPropertyChanged(nameof(TargetCount));
            OnPropertyChanged(nameof(SelectionMessage));
            DeleteCommand.NotifyCanExecuteChanged();
        }

        private bool CanDelete() => !IsBusy && TargetCount > 0;

        [RelayCommand(CanExecute = nameof(CanDelete))]
        private async Task DeleteAsync()
        {
            if (!CanDelete())
            {
                return;
            }

            var type = SelectedType;
            var count = TargetCount;
            var label = type switch
            {
                BulkDeleteType.All => "すべて",
                BulkDeleteType.Completed => "完了",
                BulkDeleteType.Incomplete => "未完了",
                _ => throw new InvalidOperationException("削除対象が未選択です。")
            };

            try
            {
                IsBusy = true;

                var confirmed = _dialogService.ShowConfirmation(
                    $"表示中のTODOのうち「{label}」に該当する {count} 件を削除します。\n" +
                    "この操作は元に戻せません。削除しますか？",
                    "TODO一括削除の確認");

                // 「いいえ」の場合はポップアップに戻る。
                if (!confirmed)
                {
                    return;
                }

                RequiresReload = true;
                await _todoService.BulkDeleteTodosAsync(_displayedTodos, type);
            }
            catch (InvalidOperationException ex)
            {
                Debug.WriteLine(ex);
                _dialogService.ShowError(
                    "削除対象を照合できなかったため、削除を中止しました。\n" +
                    "一覧を再読み込みしてから対象を確認してください。",
                    "一括削除の中止");
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                _dialogService.ShowError(
                    "一括削除に失敗しました。TODOの保存状態を確認してください。",
                    "一括削除エラー");
            }
            finally
            {
                IsBusy = false;
            }

            if (RequiresReload)
            {
                CloseRequested?.Invoke();
            }
        }
    }
}
