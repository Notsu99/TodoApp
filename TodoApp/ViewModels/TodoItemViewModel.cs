using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoApp.Models;
using TodoApp.Services.Interfaces;

namespace TodoApp.ViewModels
{
    /// <summary>
    /// Todo一覧に表示する1件分のViewModel
    /// </summary>
    public partial class TodoItemViewModel : ObservableObject
    {
        private readonly Todo _todo;
        private readonly ITodoService _todoService;

        // 現在日時の取得
        private readonly TimeProvider _timeProvider;

        /// <summary>
        /// Todoの識別ID
        /// </summary>
        public int Id => _todo.Id;

        /// <summary>
        /// タイトル
        /// </summary>
        public string Title => _todo.Title;

        /// <summary>
        /// 詳細
        /// </summary>
        public string? Description => _todo.Description;

        /// <summary>
        /// 期日
        /// </summary>
        public DateTime DueDate => _todo.DueDate;

        /// <summary>
        /// 完了状態
        /// </summary>
        public bool IsCompleted => _todo.IsCompleted;

        /// <summary>
        /// 期限切れかどうか
        /// </summary>
        public bool IsOverdue =>
            !IsCompleted &&
            DueDate <= _timeProvider.GetLocalNow().LocalDateTime;

        /// <summary>
        /// エラーメッセージ
        /// </summary>
        [ObservableProperty]
        private string _errorMessage = string.Empty;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public TodoItemViewModel(
            Todo todo,
            ITodoService todoService,
            TimeProvider timeProvider)
        {
            _todo = todo;
            _todoService = todoService;
            _timeProvider = timeProvider;
        }

        /// <summary>
        /// Todoの完了状態を切り替える
        /// </summary>
        [RelayCommand]
        private async Task ToggleCompletedAsync()
        {
            ErrorMessage = string.Empty;

            try
            {
                // 現在の完了状態を反転
                var newStatus = !IsCompleted;

                // Serviceを利用して完了状態を保存
                await _todoService.SetCompletedAsync(
                    Id,
                    newStatus);

                // 保存成功後にModelを更新
                _todo.IsCompleted = newStatus;
            }
            catch (Exception)
            {
                ErrorMessage =
                    "完了状態の更新に失敗しました。";
            }
            finally
            {
                // 画面に完了状態を通知
                OnPropertyChanged(nameof(IsCompleted));
                OnPropertyChanged(nameof(IsOverdue));
            }
        }

        /// <summary>
        /// 一括削除対象の情報を取得する
        /// </summary>
        /// <returns>一括削除対象の情報</returns>
        public BulkDeleteTarget ToBulkDeleteTarget()
        {
            return BulkDeleteTarget.FromTodo(_todo);
        }

        /// <summary>
        /// 期限切れ状態の表示を更新する
        /// </summary>
        public void RefreshOverdueStatus()
        {
            OnPropertyChanged(nameof(IsOverdue));
        }
    }
}