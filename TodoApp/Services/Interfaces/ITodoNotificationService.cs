using TodoApp.Models;

namespace TodoApp.Services.Interfaces
{
    /// <summary>
    /// TODOの期日通知を管理するサービス
    /// </summary>
    public interface ITodoNotificationService
    {
        /// <summary>
        /// 通知対象のTODOが存在する場合に発生するイベント
        /// </summary>
        event Action<IReadOnlyList<Todo>>? NotificationRequested;

        /// <summary>
        /// 期日の監視を開始する
        /// </summary>
        void Start();

        /// <summary>
        /// 期日の監視を停止する
        /// </summary>
        void Stop();
    }
}
