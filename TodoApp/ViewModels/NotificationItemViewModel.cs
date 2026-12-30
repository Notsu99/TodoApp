using CommunityToolkit.Mvvm.ComponentModel;
using TodoApp.Models;

namespace TodoApp.ViewModels
{
    /// <summary>
    /// 通知画面に表示するTODO1件分のViewModel
    /// </summary>
    public partial class NotificationItemViewModel : ObservableObject
    {
        /// <summary>
        /// TODOのID
        /// </summary>
        public int Id { get; }

        /// <summary>
        /// タイトル
        /// </summary>
        public string Title { get; }

        /// <summary>
        /// 期日
        /// </summary>
        public DateTime DueDate { get; }

        /// <summary>
        /// 残り時間の表示文字列
        /// </summary>
        [ObservableProperty]
        private string _remainingTimeText = string.Empty;

        /// <summary>
        /// 期限切れかどうか
        /// </summary>
        [ObservableProperty]
        private bool _isOverdue;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="todo">通知対象のTODO</param>
        /// <param name="now">現在日時</param>
        public NotificationItemViewModel(Todo todo, DateTime now)
        {
            Id = todo.Id;
            Title = todo.Title;
            DueDate = todo.DueDate;

            // 残り時間を初期化
            UpdateRemainingTime(now);
        }

        /// <summary>
        /// 残り時間を更新する
        /// </summary>
        /// <param name="now">現在日時</param>
        public void UpdateRemainingTime(DateTime now)
        {
            // 期日までの残り時間を計算
            TimeSpan remainingTime = DueDate - now;

            // 期限切れかどうかを判定
            IsOverdue = remainingTime <= TimeSpan.Zero;

            // 期限切れの場合
            if (IsOverdue)
            {
                RemainingTimeText = "期限切れ";
                return;
            }

            // 秒単位の端数を切り上げる
            int totalMinutes =
                (int)Math.Ceiling(remainingTime.TotalMinutes);

            int hours = totalMinutes / 60;
            int minutes = totalMinutes % 60;

            // 残り時間の表示形式を設定
            if (hours > 0 && minutes > 0)
            {
                RemainingTimeText = $"{hours}時間{minutes}分";
            }
            else if (hours > 0)
            {
                RemainingTimeText = $"{hours}時間";
            }
            else
            {
                RemainingTimeText = $"{minutes}分";
            }
        }
    }
}