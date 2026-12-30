using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using TodoApp.Models;
using TodoApp.Services.Interfaces;
using TodoApp.ViewModels.Interfaces;

namespace TodoApp.ViewModels
{
    /// <summary>
    /// TODO全件一覧画面のViewModel
    /// </summary>
    public partial class AllTodosViewModel
        : ObservableObject, IOverdueStatusUpdater
    {
        private readonly ITodoService _todoService;

        private readonly INavigationService _navigationService;

        private readonly IDialogService _dialogService;

        private readonly IBulkDeleteWindowService
            _bulkDeleteWindowService;

        // TODO1件分のViewModel生成用ファクトリ
        private readonly Func<Todo, TodoItemViewModel>
            _todoItemViewModelFactory;

        // ロガー
        private readonly ILogger<AllTodosViewModel> _logger;

        // 表示用のコレクションビュー
        private readonly ListCollectionView _todosView;

        // 適用中の検索期間
        private DateTime? _appliedStartDate;
        private DateTime? _appliedEndDate;

        /// <summary>
        /// すべてのTODO
        /// </summary>
        public ObservableCollection<TodoItemViewModel> Todos
        {
            get;
        } = new();

        /// <summary>
        /// 絞り込み後のTODO一覧
        /// </summary>
        public ICollectionView TodosView => _todosView;

        public int DisplayedCount => _todosView.Count;

        public int TotalCount => Todos.Count;

        public string EmptyMessage =>
            TotalCount == 0
                ? "登録されているTODOはありません"
                : "検索条件に一致するTODOはありません";

        /// <summary>
        /// 選択中の絞り込み条件
        /// </summary>
        [ObservableProperty]
        private TodoFilterType _selectedFilter =
            TodoFilterType.All;

        /// <summary>
        /// 検索開始日
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsDateRangeValid))]
        [NotifyPropertyChangedFor(nameof(DateRangeErrorMessage))]
        [NotifyPropertyChangedFor(nameof(HasPendingDateChanges))]
        [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
        [NotifyCanExecuteChangedFor(nameof(OpenBulkDeleteCommand))]
        private DateTime? _startDate;

        /// <summary>
        /// 検索終了日
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsDateRangeValid))]
        [NotifyPropertyChangedFor(nameof(DateRangeErrorMessage))]
        [NotifyPropertyChangedFor(nameof(HasPendingDateChanges))]
        [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
        [NotifyCanExecuteChangedFor(nameof(OpenBulkDeleteCommand))]
        private DateTime? _endDate;

        public bool IsDateRangeValid =>
            !StartDate.HasValue ||
            !EndDate.HasValue ||
            StartDate.Value.Date <= EndDate.Value.Date;

        public string DateRangeErrorMessage =>
            IsDateRangeValid
                ? string.Empty
                : "終了日は開始日以降の日付を指定してください。";

        public bool HasPendingDateChanges =>
            StartDate?.Date != _appliedStartDate ||
            EndDate?.Date != _appliedEndDate;

        /// <summary>
        /// データ読み込み中かどうか
        /// </summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
        [NotifyCanExecuteChangedFor(nameof(ClearFilterCommand))]
        [NotifyCanExecuteChangedFor(nameof(OpenBulkDeleteCommand))]
        private bool _isLoading;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public AllTodosViewModel(
            ITodoService todoService,
            INavigationService navigationService,
            IDialogService dialogService,
            IBulkDeleteWindowService bulkDeleteWindowService,
            Func<Todo, TodoItemViewModel> todoItemViewModelFactory,
            ILogger<AllTodosViewModel> logger)
        {
            _todoService = todoService;
            _navigationService = navigationService;
            _dialogService = dialogService;
            _bulkDeleteWindowService = bulkDeleteWindowService;
            _todoItemViewModelFactory = todoItemViewModelFactory;
            _logger = logger;

            // 表示用のビューを生成
            _todosView = new ListCollectionView(Todos);

            _todosView.Filter = FilterTodo;

            // 完了状態と期日の変更を監視
            _todosView.LiveFilteringProperties.Add(
                nameof(TodoItemViewModel.IsCompleted));

            _todosView.LiveFilteringProperties.Add(
                nameof(TodoItemViewModel.DueDate));

            _todosView.IsLiveFiltering = true;

            // 表示件数の変更を通知
            TodosView.CollectionChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(DisplayedCount));

                OpenBulkDeleteCommand.NotifyCanExecuteChanged();
            };

            // 全件数の変更を通知
            Todos.CollectionChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(TotalCount));
                OnPropertyChanged(nameof(EmptyMessage));
            };
        }

        /// <summary>
        /// すべてのTODOを読み込む
        /// </summary>
        public async Task LoadTodosAsync()
        {
            if (IsLoading)
            {
                return;
            }

            try
            {
                IsLoading = true;

                var todos =
                    await _todoService.GetAllTodosAsync();

                Todos.Clear();

                foreach (var todo in todos)
                {
                    var itemViewModel =
                        _todoItemViewModelFactory(todo);

                    Todos.Add(itemViewModel);
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// 絞り込み条件の判定
        /// </summary>
        private bool FilterTodo(object obj)
        {
            if (obj is not TodoItemViewModel todo)
            {
                return false;
            }

            if (!IsWithinDateRange(todo.DueDate))
            {
                return false;
            }

            return SelectedFilter switch
            {
                TodoFilterType.All => true,

                TodoFilterType.Incomplete =>
                    !todo.IsCompleted,

                TodoFilterType.Completed =>
                    todo.IsCompleted,

                _ => false
            };
        }

        /// <summary>
        /// 検索期間内か判定する
        /// </summary>
        private bool IsWithinDateRange(DateTime dueDate)
        {
            var targetDate = dueDate.Date;

            if (_appliedStartDate.HasValue &&
                targetDate < _appliedStartDate.Value)
            {
                return false;
            }

            if (_appliedEndDate.HasValue &&
                targetDate > _appliedEndDate.Value)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// 絞り込み条件の変更時
        /// </summary>
        partial void OnSelectedFilterChanged(
            TodoFilterType value)
        {
            TodosView.Refresh();

            _logger.LogDebug(
                "TODOの絞り込み条件を変更しました。" +
                " 条件：{FilterType}" +
                " 表示件数：{DisplayedCount}",
                value,
                DisplayedCount);
        }

        [RelayCommand]
        private void ChangeFilter(TodoFilterType filterType)
        {
            SelectedFilter = filterType;
        }

        private bool CanSearch()
        {
            return !IsLoading && IsDateRangeValid;
        }

        /// <summary>
        /// 期間検索を実行する
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanSearch))]
        private void Search()
        {
            if (!CanSearch())
            {
                return;
            }

            _appliedStartDate = StartDate?.Date;
            _appliedEndDate = EndDate?.Date;

            TodosView.Refresh();

            OnPropertyChanged(nameof(HasPendingDateChanges));

            OpenBulkDeleteCommand.NotifyCanExecuteChanged();

            _logger.LogDebug(
                "TODOの期間検索を実行しました。" +
                " 表示件数：{DisplayedCount}" +
                " 全件数：{TotalCount}",
                DisplayedCount,
                TotalCount);
        }

        private bool CanClearFilter()
        {
            return !IsLoading;
        }

        /// <summary>
        /// 検索条件をクリアする
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanClearFilter))]
        private void ClearFilter()
        {
            StartDate = null;
            EndDate = null;

            _appliedStartDate = null;
            _appliedEndDate = null;

            if (SelectedFilter == TodoFilterType.All)
            {
                TodosView.Refresh();
            }
            else
            {
                SelectedFilter = TodoFilterType.All;
            }

            OnPropertyChanged(nameof(HasPendingDateChanges));

            OpenBulkDeleteCommand.NotifyCanExecuteChanged();

            _logger.LogDebug(
                "TODOの検索条件をクリアしました。");
        }

        /// <summary>
        /// 一括削除画面の表示可否を判定する
        /// </summary>
        private bool CanOpenBulkDelete()
        {
            return !IsLoading &&
                   DisplayedCount > 0 &&
                   IsDateRangeValid &&
                   !HasPendingDateChanges;
        }

        /// <summary>
        /// 一括削除画面を表示する
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanOpenBulkDelete))]
        private async Task OpenBulkDeleteAsync()
        {
            if (!CanOpenBulkDelete())
            {
                return;
            }

            // TODOの更新処理中は一括削除を禁止
            if (DeleteTodoCommand.IsRunning ||
                EditTodoCommand.IsRunning ||
                Todos.Any(todo =>
                    todo.ToggleCompletedCommand.IsRunning))
            {
                _logger.LogDebug(
                    "TODOの処理中のため一括削除を中止しました。");

                _dialogService.ShowError(
                    "処理中のTODOがあります。" +
                    "処理が完了してから再度実行してください。",
                    "削除管理");

                return;
            }

            bool requiresReload;

            try
            {
                TodosView.Refresh();

                // 表示中のTODOだけを取得
                var displayedTodos = TodosView
                    .Cast<TodoItemViewModel>()
                    .Select(todo => todo.ToBulkDeleteTarget())
                    .ToArray();

                if (displayedTodos.Length == 0)
                {
                    return;
                }

                _logger.LogDebug(
                    "一括削除画面を表示します。" +
                    " 表示件数：{DisplayedCount}",
                    displayedTodos.Length);

                requiresReload =
                    _bulkDeleteWindowService.ShowDialog(
                        displayedTodos);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    "一括削除画面の表示に失敗しました。" +
                    " 例外種別：{ExceptionType}" +
                    " エラーコード：{ErrorCode}",
                    ex.GetType().Name,
                    ex.HResult);

                _dialogService.ShowError(
                    "一括削除画面の表示に失敗しました。",
                    "画面表示エラー");

                return;
            }

            if (!requiresReload)
            {
                _logger.LogDebug(
                    "削除を実行せずに一括削除画面を閉じました。");

                return;
            }

            try
            {
                // 検索条件を維持して再読み込み
                await LoadTodosAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    "一括削除後の一覧再読み込みに失敗しました。" +
                    " 例外種別：{ExceptionType}" +
                    " エラーコード：{ErrorCode}",
                    ex.GetType().Name,
                    ex.HResult);

                // 古いデータの操作を防止
                Todos.Clear();

                _dialogService.ShowError(
                    "削除処理後の一覧の再読み込みに失敗しました。\n" +
                    "カレンダーに戻り、一覧を開き直してください。",
                    "読み込みエラー");
            }
        }

        /// <summary>
        /// カレンダー画面に戻る
        /// </summary>
        [RelayCommand]
        private void BackToCalendar()
        {
            try
            {
                _navigationService.NavigateToCalendar();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    "カレンダー画面への遷移に失敗しました。" +
                    " 例外種別：{ExceptionType}",
                    ex.GetType().Name);

                _dialogService.ShowError(
                    "カレンダー画面の表示に失敗しました。",
                    "画面遷移エラー");
            }
        }

        /// <summary>
        /// TODO編集画面へ遷移する
        /// </summary>
        [RelayCommand]
        private async Task EditTodoAsync(
            TodoItemViewModel? item)
        {
            if (item is null || IsLoading)
            {
                return;
            }

            try
            {
                await _navigationService
                    .NavigateToTodoEditAsync(item.Id);
            }
            catch (KeyNotFoundException)
            {
                _logger.LogWarning(
                    "編集対象のTODOが見つかりません。" +
                    " ID：{TodoId}",
                    item.Id);

                _dialogService.ShowError(
                    "編集対象のTODOが見つかりません。",
                    "編集エラー");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    "TODO編集画面への遷移に失敗しました。" +
                    " ID：{TodoId}" +
                    " 例外種別：{ExceptionType}",
                    item.Id,
                    ex.GetType().Name);

                _dialogService.ShowError(
                    "TODOの読み込みに失敗しました。",
                    "読み込みエラー");
            }
        }

        /// <summary>
        /// 指定されたTODOを削除する
        /// </summary>
        [RelayCommand]
        private async Task DeleteTodoAsync(
            TodoItemViewModel? item)
        {
            if (item is null || IsLoading)
            {
                return;
            }

            var confirmed = _dialogService.ShowConfirmation(
                $"「{item.Title}」を削除しますか？",
                "削除確認");

            if (!confirmed)
            {
                _logger.LogDebug(
                    "TODOの削除をキャンセルしました。" +
                    " ID：{TodoId}",
                    item.Id);

                return;
            }

            try
            {
                await _todoService.DeleteTodoAsync(item.Id);

                Todos.Remove(item);
            }
            catch (KeyNotFoundException)
            {
                _logger.LogWarning(
                    "削除対象のTODOが見つかりません。" +
                    " ID：{TodoId}",
                    item.Id);

                _dialogService.ShowError(
                    "削除対象のTODOが見つかりません。",
                    "削除エラー");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    "TODOの削除に失敗しました。" +
                    " ID：{TodoId}" +
                    " 例外種別：{ExceptionType}" +
                    " エラーコード：{ErrorCode}",
                    item.Id,
                    ex.GetType().Name,
                    ex.HResult);

                _dialogService.ShowError(
                    "TODOの削除に失敗しました。",
                    "削除エラー");
            }
        }

        /// <summary>
        /// 期限切れ状態を更新する
        /// </summary>
        public void RefreshOverdueStatuses()
        {
            foreach (var todo in Todos)
            {
                todo.RefreshOverdueStatus();
            }
        }
    }
}