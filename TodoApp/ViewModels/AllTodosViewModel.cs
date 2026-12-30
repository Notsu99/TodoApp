using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading.Tasks;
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
        private readonly TimeProvider _timeProvider;

        // 画面に表示するためのビュー
        private readonly ListCollectionView _todosView;

        // 最後に「検索」で確定した期間。入力中の期間とは別に保持する。
        private DateTime? _appliedStartDate;
        private DateTime? _appliedEndDate;

        /// <summary>読み込んだすべてのTODO</summary>
        public ObservableCollection<TodoItemViewModel> Todos { get; } = new();

        /// <summary>絞り込み後のTODO一覧</summary>
        public ICollectionView TodosView => _todosView;

        public int DisplayedCount => _todosView.Count;

        public int TotalCount => Todos.Count;

        public string EmptyMessage => TotalCount == 0
            ? "登録されているTODOはありません"
            : "検索条件に一致するTODOはありません";

        [ObservableProperty]
        private TodoFilterType _selectedFilter = TodoFilterType.All;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsDateRangeValid))]
        [NotifyPropertyChangedFor(nameof(DateRangeErrorMessage))]
        [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
        private DateTime? _startDate;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsDateRangeValid))]
        [NotifyPropertyChangedFor(nameof(DateRangeErrorMessage))]
        [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
        private DateTime? _endDate;

        public bool IsDateRangeValid =>
            !StartDate.HasValue ||
            !EndDate.HasValue ||
            StartDate.Value.Date <= EndDate.Value.Date;

        public string DateRangeErrorMessage => IsDateRangeValid
            ? string.Empty
            : "終了日は開始日以降の日付を指定してください。";

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
        [NotifyCanExecuteChangedFor(nameof(ClearFilterCommand))]
        private bool _isLoading;

        public AllTodosViewModel(
            ITodoService todoService,
            INavigationService navigationService,
            IDialogService dialogService,
            TimeProvider timeProvider)
        {
            _todoService = todoService;
            _navigationService = navigationService;
            _dialogService = dialogService;
            _timeProvider = timeProvider;

            _todosView = new ListCollectionView(Todos);
            _todosView.Filter = FilterTodo;

            // チェックの変更で条件から外れた行をWPFが自動で再判定する。
            _todosView.LiveFilteringProperties.Add(nameof(TodoItemViewModel.IsCompleted));
            _todosView.LiveFilteringProperties.Add(nameof(TodoItemViewModel.DueDate));
            _todosView.IsLiveFiltering = true;

            // 絞り込み結果と元の一覧では、件数が変わるタイミングが異なる。
            TodosView.CollectionChanged += (_, _) =>
                OnPropertyChanged(nameof(DisplayedCount));

            Todos.CollectionChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(TotalCount));
                OnPropertyChanged(nameof(EmptyMessage));
            };
        }

        /// <summary>検索条件を維持したまま一覧を読み込む。</summary>
        public async Task LoadTodosAsync()
        {
            if (IsLoading)
            {
                return;
            }

            try
            {
                IsLoading = true;
                var todos = await _todoService.GetAllTodosAsync();

                Todos.Clear();

                foreach (var todo in todos)
                {
                    Todos.Add(new TodoItemViewModel(
                        todo, _todoService, _timeProvider));
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>適用中の期間と完了状態の両方に一致するTODOを表示する。</summary>
        private bool FilterTodo(object obj)
        {
            if (obj is not TodoItemViewModel todo ||
                !IsWithinDateRange(todo.DueDate))
            {
                return false;
            }

            return SelectedFilter switch
            {
                TodoFilterType.All => true,
                TodoFilterType.Incomplete => !todo.IsCompleted,
                TodoFilterType.Completed => todo.IsCompleted,
                _ => false
            };
        }

        private bool IsWithinDateRange(DateTime dueDate)
        {
            // 時刻を除いて比較し、終了日の23:59も含める。
            var date = dueDate.Date;

            return (!_appliedStartDate.HasValue || date >= _appliedStartDate.Value)
                && (!_appliedEndDate.HasValue || date <= _appliedEndDate.Value);
        }

        partial void OnSelectedFilterChanged(TodoFilterType value)
        {
            TodosView.Refresh();
        }

        [RelayCommand]
        private void ChangeFilter(TodoFilterType filterType)
        {
            SelectedFilter = filterType;
        }

        private bool CanSearch() => !IsLoading && IsDateRangeValid;

        /// <summary>入力した期間を一覧に反映する。</summary>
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
        }

        private bool CanClearFilter() => !IsLoading;

        /// <summary>期間の入力に誤りがあるときもクリアできる。</summary>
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
                // OnSelectedFilterChangedで再表示される。
                SelectedFilter = TodoFilterType.All;
            }
        }

        [RelayCommand]
        private void BackToCalendar()
        {
            _navigationService.NavigateToCalendar();
        }

        /// <summary>TODO編集画面へ遷移する。</summary>
        [RelayCommand]
        private async Task EditTodoAsync(TodoItemViewModel? item)
        {
            if (item is null)
            {
                return;
            }

            try
            {
                await _navigationService.NavigateToTodoEditAsync(item.Id);
            }
            catch (KeyNotFoundException)
            {
                _dialogService.ShowError(
                    "編集対象のTODOが見つかりません。", "編集エラー");
            }
            catch (Exception)
            {
                _dialogService.ShowError(
                    "TODOの読み込みに失敗しました。", "読み込みエラー");
            }
        }

        /// <summary>確認してから指定した1件を削除する。</summary>
        [RelayCommand]
        private async Task DeleteTodoAsync(TodoItemViewModel? item)
        {
            if (item is null)
            {
                return;
            }

            var confirmed = _dialogService.ShowConfirmation(
                $"「{item.Title}」を削除しますか？", "削除確認");

            if (!confirmed)
            {
                return;
            }

            try
            {
                await _todoService.DeleteTodoAsync(item.Id);
                Todos.Remove(item);
            }
            catch (Exception)
            {
                _dialogService.ShowError(
                    "TODOの削除に失敗しました。", "削除エラー");
            }
        }

        /// <summary>非表示のTODOを含めて期限切れ状態を更新する。</summary>
        public void RefreshOverdueStatuses()
        {
            foreach (var todo in Todos)
            {
                todo.RefreshOverdueStatus();
            }
        }
    }
}
