namespace TodoApp.Models
{
    /// <summary>
    /// TODOの通知種別
    /// </summary>
    public enum NotificationType
    {
        /// <summary>
        /// 期日前通知
        /// </summary>
        Upcoming = 0,

        /// <summary>
        /// 期限切れ通知
        /// </summary>
        Overdue = 1
    }
}