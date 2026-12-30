using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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
        // TODOサービス
        private readonly ITodoService _todoService;

        // 画面遷移サービス
        private readonly INavigationService _navigationService;

        // ダイアログサービス
        private readonly IDialogService _dialogService;

        // 一括削除画面管理サービス
        private readonly IBulkDeleteWindowService
            _bulkDeleteWindowService;

        // 現在日時の取得
        private readonly TimeProvider _timeProvider;

        // 表示用のコレクションビュー
        private readonly ListCollectionView _todosView;

        // 検索に適用中の開始日
        private DateTime? _appliedStartDate;

        // 検索に適用中の終了日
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

        /// <summary>
        /// 表示中のTODO件数
        /// </summary>
        public int DisplayedCount => _todosView.Count;

        /// <summary>
        /// TODOの全件数
        /// </summary>
        public int TotalCount => Todos.Count;

        /// <summary>
        /// 表示対象が存在しない場合のメッセージ
        /// </summary>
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

        /// <summary>
        /// 検索期間が正しいかどうか
        /// </summary>
        public bool IsDateRangeValid =>
            !StartDate.HasValue ||
            !EndDate.HasValue ||
            StartDate.Value.Date <= EndDate.Value.Date;

        /// <summary>
        /// 検索期間の入力エラーメッセージ
        /// </summary>
        public string DateRangeErrorMessage =>
            IsDateRangeValid
                ? string.Empty
                : "終了日は開始日以降の日付を指定してください。";

        /// <summary>
        /// 入力した期間がまだ検索に反映されていないか
        /// </summary>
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
            TimeProvider timeProvider,
            IBulkDeleteWindowService bulkDeleteWindowService)
        {
            _todoService = todoService;
            _navigationService = navigationService;
            _dialogService = dialogService;
            _timeProvider = timeProvider;
            _bulkDeleteWindowService = bulkDeleteWindowService;

            // 表示用のコレクションビューを作成
            _todosView = new ListCollectionView(Todos);

            // 絞り込み処理を登録
            _todosView.Filter = FilterTodo;

            // 完了状態の変更を監視
            _todosView.LiveFilteringProperties.Add(
                nameof(TodoItemViewModel.IsCompleted));

            // 期日の変更を監視
            _todosView.LiveFilteringProperties.Add(
                nameof(TodoItemViewModel.DueDate));

            // 自動絞り込みを有効化
            _todosView.IsLiveFiltering = true;

            // 表示件数が変更された場合の処理
            TodosView.CollectionChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(DisplayedCount));

                // 削除管理ボタンの実行可否を更新
                OpenBulkDeleteCommand.NotifyCanExecuteChanged();
            };

            // TODOの全件数が変更された場合の処理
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
            // 二重読み込みを防止
            if (IsLoading)
            {
                return;
            }

            try
            {
                IsLoading = true;

                // すべてのTODOを取得
                var todos =
                    await _todoService.GetAllTodosAsync();

                // 現在の一覧をクリア
                Todos.Clear();

                // TODOをViewModelに変換して追加
                foreach (var todo in todos)
                {
                    var itemViewModel =
                        new TodoItemViewModel(
                            todo,
                            _todoService,
                            _timeProvider);

                    Todos.Add(itemViewModel);
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// TODOが絞り込み条件に一致するか判定する
        /// </summary>
        private bool FilterTodo(object obj)
        {
            if (obj is not TodoItemViewModel todo)
            {
                return false;
            }

            // 検索期間外の場合は表示しない
            if (!IsWithinDateRange(todo.DueDate))
            {
                return false;
            }

            // 完了状態による絞り込み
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
        /// TODOの期日が検索期間内か判定する
        /// </summary>
        private bool IsWithinDateRange(DateTime dueDate)
        {
            // 時刻を除いた日付を取得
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
        /// 絞り込み条件が変更された際の処理
        /// </summary>
        partial void OnSelectedFilterChanged(
            TodoFilterType value)
        {
            TodosView.Refresh();
        }

        /// <summary>
        /// 完了状態の絞り込み条件を変更する
        /// </summary>
        [RelayCommand]
        private void ChangeFilter(TodoFilterType filterType)
        {
            SelectedFilter = filterType;
        }

        /// <summary>
        /// 検索処理を実行できるか判定する
        /// </summary>
        private bool CanSearch()
        {
            return !IsLoading && IsDateRangeValid;
        }

        /// <summary>
        /// 入力された期間で検索する
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanSearch))]
        private void Search()
        {
            if (!CanSearch())
            {
                return;
            }

            // 入力された検索期間を適用
            _appliedStartDate = StartDate?.Date;
            _appliedEndDate = EndDate?.Date;

            // 表示対象を再評価
            TodosView.Refresh();

            // 検索条件の適用状態を通知
            OnPropertyChanged(nameof(HasPendingDateChanges));

            // 削除管理ボタンの実行可否を更新
            OpenBulkDeleteCommand.NotifyCanExecuteChanged();
        }

        /// <summary>
        /// 検索条件をクリアできるか判定する
        /// </summary>
        private bool CanClearFilter()
        {
            return !IsLoading;
        }

        /// <summary>
        /// 検索条件を初期化する
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanClearFilter))]
        private void ClearFilter()
        {
            // 入力中の検索期間を初期化
            StartDate = null;
            EndDate = null;

            // 適用中の検索期間を初期化
            _appliedStartDate = null;
            _appliedEndDate = null;

            // 完了状態の絞り込みを初期化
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
        }

        /// <summary>
        /// 一括削除画面を表示できるか判定する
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

            // 他のデータ更新処理が終わるまで待ってもらう
            if (DeleteTodoCommand.IsRunning ||
                EditTodoCommand.IsRunning ||
                Todos.Any(todo =>
                    todo.ToggleCompletedCommand.IsRunning))
            {
                _dialogService.ShowError(
                    "処理中のTODOがあります。" +
                    "処理が完了してから再度実行してください。",
                    "削除管理");

                return;
            }

            bool requiresReload;

            try
            {
                // 現在の絞り込み状態を確定
                TodosView.Refresh();

                // 表示中のTODOだけを削除候補として取得
                var displayedTodos = TodosView
                    .Cast<TodoItemViewModel>()
                    .Select(todo => todo.ToBulkDeleteTarget())
                    .ToArray();

                // 対象が存在しない場合は終了
                if (displayedTodos.Length == 0)
                {
                    return;
                }

                // 一括削除ポップアップを表示
                requiresReload =
                    _bulkDeleteWindowService.ShowDialog(
                        displayedTodos);
            }
            catch (Exception)
            {
                _dialogService.ShowError(
                    "一括削除画面の表示に失敗しました。",
                    "画面表示エラー");

                return;
            }

            // キャンセルされた場合は終了
            if (!requiresReload)
            {
                return;
            }

            try
            {
                // 検索条件を維持したまま再読み込み
                await LoadTodosAsync();
            }
            catch (Exception)
            {
                // 削除済みかもしれない古いデータの操作を防止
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
            _navigationService.NavigateToCalendar();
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
                _dialogService.ShowError(
                    "編集対象のTODOが見つかりません。",
                    "編集エラー");
            }
            catch (Exception)
            {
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
                return;
            }

            try
            {
                // TODOを削除
                await _todoService.DeleteTodoAsync(item.Id);

                // 画面上の一覧から削除
                Todos.Remove(item);
            }
            catch (Exception)
            {
                _dialogService.ShowError(
                    "TODOの削除に失敗しました。",
                    "削除エラー");
            }
        }

        /// <summary>
        /// 一覧内のすべてのTODOの期限切れ状態を更新する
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