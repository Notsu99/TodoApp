namespace TodoApp.Models
{
    /// <summary>
    /// TODOの通知履歴を識別するキー
    /// </summary>
    /// <param name="Id">TODOのID</param>
    /// <param name="CreatedAt">作成日時</param>
    /// <param name="DueDate">期日</param>
    /// <param name="Type">通知種別</param>
    public readonly record struct NotificationKey(
        int Id,
        DateTime CreatedAt,
        DateTime DueDate,
        NotificationType Type);
}