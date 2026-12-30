using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TodoApp.Models;
using TodoApp.Settings;

namespace TodoApp.ViewModels
{
    /// <summary>
    /// TODO通知画面のViewModel
    /// </summary>
    public partial class NotificationViewModel : ObservableObject
    {
        // 現在日時の取得
        private readonly TimeProvider _timeProvider;

        // 通知設定
        private readonly NotificationSettings _notificationSettings;

        // ロガー
        private readonly ILogger<NotificationViewModel> _logger;

        /// <summary>
        /// 通知対象のTODO一覧
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(NotificationCount))]
        private IReadOnlyList<NotificationItemViewModel>
            _notificationItems =
                Array.Empty<NotificationItemViewModel>();

        /// <summary>
        /// 通知対象の件数
        /// </summary>
        public int NotificationCount =>
            NotificationItems.Count;

        /// <summary>
        /// 通知画面の説明メッセージ
        /// </summary>
        public string NotificationMessage =>
            $"期限切れ、または期日まで" +
            $"{_notificationSettings.ReminderHours}時間以内の" +
            "TODOをご確認ください。";

        /// <summary>
        /// 通知画面の終了要求イベント
        /// </summary>
        public event Action? CloseRequested;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public NotificationViewModel(
            TimeProvider timeProvider,
            NotificationSettings notificationSettings,
            ILogger<NotificationViewModel> logger)
        {
            _timeProvider = timeProvider;
            _notificationSettings = notificationSettings;
            _logger = logger;
        }

        /// <summary>
        /// 通知対象のTODO一覧を更新する
        /// </summary>
        public void UpdateTodos(
            IReadOnlyList<Todo> todos)
        {
            ArgumentNullException.ThrowIfNull(todos);

            // 現在日時を取得
            DateTime now =
                _timeProvider.GetLocalNow().LocalDateTime;

            // 期日の昇順で並び替えてViewModelに変換
            NotificationItems = todos
                .OrderBy(todo => todo.DueDate)
                .Select(todo =>
                    new NotificationItemViewModel(
                        todo,
                        now))
                .ToList();

            _logger.LogDebug(
                "通知画面の表示データを更新しました。" +
                " 通知件数：{NotificationCount}",
                NotificationCount);
        }

        /// <summary>
        /// すべてのTODOの残り時間を更新する
        /// </summary>
        public void UpdateRemainingTimes()
        {
            DateTime now =
                _timeProvider.GetLocalNow().LocalDateTime;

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
            _logger.LogDebug(
                "通知画面の終了が要求されました。");

            CloseRequested?.Invoke();
        }
    }
}