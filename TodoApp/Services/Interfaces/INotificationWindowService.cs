using TodoApp.Models;

namespace TodoApp.Services.Interfaces
{
    /// <summary>
    /// TODO通知画面を管理するサービス
    /// </summary>
    public interface INotificationWindowService
    {
        /// <summary>
        /// 通知画面を表示または更新する
        /// </summary>
        /// <param name="todos">通知対象のTODO一覧</param>
        void ShowOrUpdate(IReadOnlyList<Todo> todos);

        /// <summary>
        /// 表示中の通知画面の内容を更新する
        /// </summary>
        /// <param name="todos">通知対象のTODO一覧</param>
        void UpdateIfOpen(IReadOnlyList<Todo> todos);

        /// <summary>
        /// 通知画面を閉じる
        /// </summary>
        void Close();
    }
}