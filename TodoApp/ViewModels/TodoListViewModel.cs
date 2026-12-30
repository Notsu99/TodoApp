using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using TodoApp.Models;
using TodoApp.Services.Interfaces;
using TodoApp.ViewModels.Interfaces;

namespace TodoApp.ViewModels
{
    /// <summary>
    /// TODO一覧画面のViewModel
    /// </summary>
    public partial class TodoListViewModel
        : ObservableObject, IOverdueStatusUpdater
    {
        // TODOサービス
        private readonly ITodoService _todoService;

        // 画面遷移サービス
        private readonly INavigationService _navigationService;

        // ダイアログサービス
        private readonly IDialogService _dialogService;

        // TODO1件分のViewModel生成用ファクトリ
        private readonly Func<Todo, TodoItemViewModel>
            _todoItemViewModelFactory;

        // ロガー
        private readonly ILogger<TodoListViewModel> _logger;

        /// <summary>
        /// 選択されている日付
        /// </summary>
        [ObservableProperty]
        private DateTime _selectedDate;

        /// <summary>
        /// TODO一覧
        /// </summary>
        public ObservableCollection<TodoItemViewModel> Todos
        {
            get;
        } = new();

        /// <summary>
        /// データ読み込み中かどうか
        /// </summary>
        [ObservableProperty]
        private bool _isLoading;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public TodoListViewModel(
            ITodoService todoService,
            INavigationService navigationService,
            IDialogService dialogService,
            TimeProvider timeProvider,
            Func<Todo, TodoItemViewModel> todoItemViewModelFactory,
            ILogger<TodoListViewModel> logger)
        {
            _todoService = todoService;
            _navigationService = navigationService;
            _dialogService = dialogService;
            _todoItemViewModelFactory = todoItemViewModelFactory;
            _logger = logger;

            // 選択日付を本日で初期化
            _selectedDate = timeProvider.GetLocalNow().Date;
        }

        /// <summary>
        /// 指定された日付のTODO一覧を読み込む
        /// </summary>
        public async Task LoadTodosAsync(DateTime date)
        {
            if (IsLoading)
            {
                return;
            }

            try
            {
                IsLoading = true;

                var todos =
                    await _todoService.GetTodosByDateAsync(date);

                // 選択日付を更新
                SelectedDate = date.Date;

                Todos.Clear();

                // ファクトリを利用してViewModelを生成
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
        /// TODO新規登録画面へ遷移する
        /// </summary>
        [RelayCommand]
        private void CreateTodo()
        {
            try
            {
                _navigationService.NavigateToTodoCreate(
                    SelectedDate);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    "TODO登録画面への遷移に失敗しました。" +
                    " 例外種別：{ExceptionType}",
                    ex.GetType().Name);

                _dialogService.ShowError(
                    "TODO登録画面の表示に失敗しました。",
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
            if (item is null)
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
                    "編集対象のTODOの読み込みに失敗しました。" +
                    " ID：{TodoId}" +
                    " 例外種別：{ExceptionType}" +
                    " エラーコード：{ErrorCode}",
                    item.Id,
                    ex.GetType().Name,
                    ex.HResult);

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
            if (item is null)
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