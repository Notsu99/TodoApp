namespace TodoApp.Settings
{
    /// <summary>
    /// TODO通知に関する設定
    /// </summary>
    public sealed class NotificationSettings
    {
        /// <summary>
        /// 期日の何時間前に通知するか
        /// </summary>
        public int ReminderHours { get; init; } = 2;

        /// <summary>
        /// 通知対象の監視間隔（分）
        /// </summary>
        public int MonitoringIntervalMinutes { get; init; } = 1;

        /// <summary>
        /// 残り時間の表示更新間隔（秒）
        /// </summary>
        public int UpdateIntervalSeconds { get; init; } = 30;
    }
}