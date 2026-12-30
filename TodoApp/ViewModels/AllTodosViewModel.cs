using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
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

        // 現在日時の取得
        private readonly TimeProvider _timeProvider;

        /// <summary>
        /// TODO一覧
        /// </summary>
        public ObservableCollection<TodoItemViewModel> Todos { get; }
            = new();

        /// <summary>
        /// データ読み込み中かどうか
        /// </summary>
        [ObservableProperty]
        private bool _isLoading;

        /// <summary>
        /// コンストラクタ
        /// </summary>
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
                var todos = await _todoService.GetAllTodosAsync();

                // 現在の一覧をクリア
                Todos.Clear();

                // TODOをTodoItemViewModelに変換して追加
                foreach (var todo in todos)
                {
                    var itemViewModel = new TodoItemViewModel(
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
        /// <param name="item">編集対象のTODO</param>
        [RelayCommand]
        private async Task EditTodoAsync(TodoItemViewModel? item)
        {
            // 編集対象が存在しない場合は終了
            if (item is null)
            {
                return;
            }

            try
            {
                // 編集画面へ遷移
                await _navigationService.NavigateToTodoEditAsync(item.Id);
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
        /// <param name="item">削除対象のTODO</param>
        [RelayCommand]
        private async Task DeleteTodoAsync(TodoItemViewModel? item)
        {
            // 削除対象が存在しない場合は終了
            if (item is null)
            {
                return;
            }

            // 削除確認ダイアログを表示
            var confirmed = _dialogService.ShowConfirmation(
                $"「{item.Title}」を削除しますか？",
                "削除確認");

            // 「いいえ」が選択された場合は終了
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