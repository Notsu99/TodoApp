using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoApp.Models;

namespace TodoApp.ViewModels
{
    /// <summary>
    /// TODO通知画面のViewModel
    /// </summary>
    public partial class NotificationViewModel : ObservableObject
    {
        /// <summary>
        /// 通知対象のTODO一覧
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(NotificationCount))]
        private IReadOnlyList<NotificationItemViewModel> _notificationItems
            = Array.Empty<NotificationItemViewModel>();

        /// <summary>
        /// 通知対象の件数
        /// </summary>
        public int NotificationCount => NotificationItems.Count;

        /// <summary>
        /// 通知画面の終了要求イベント
        /// </summary>
        public event Action? CloseRequested;

        /// <summary>
        /// 通知対象のTODO一覧を更新する
        /// </summary>
        /// <param name="todos">通知対象のTODO一覧</param>
        public void UpdateTodos(IReadOnlyList<Todo> todos)
        {
            // 期日の昇順で並び替えてViewModelに変換
            NotificationItems = todos
                .OrderBy(todo => todo.DueDate)
                .Select(todo => new NotificationItemViewModel(todo))
                .ToList();
        }

        /// <summary>
        /// すべてのTODOの残り時間を更新する
        /// </summary>
        public void UpdateRemainingTimes()
        {
            // 現在日時を取得
            DateTime now = DateTime.Now;

            // 各TODOの残り時間を更新
            foreach (var item in NotificationItems)
            {
                item.UpdateRemainingTime(now);
            }
        }

        /// <summary>
        /// 通知画面を閉じる
        /// </summary>
        [RelayCommand]
        private void Close()
        {
            CloseRequested?.Invoke();
        }
    }
}