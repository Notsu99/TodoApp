using TodoApp.Models;

namespace TodoApp.Services.Interfaces
{
    /// <summary>
    /// Todoに関する業務処理を定義するインターフェース
    /// </summary>
    public interface ITodoService
    {
        /// <summary>
        /// 指定した日付を期日とするTodo一覧を取得する
        /// </summary>
        Task<IReadOnlyList<Todo>> GetTodosByDateAsync(DateTime date);

        /// <summary>
        /// すべてのTODOを期日の昇順で取得する
        /// </summary>
        /// <returns>すべてのTODO一覧</returns>
        Task<IReadOnlyList<Todo>> GetAllTodosAsync();

        /// <summary>
        /// IDに一致するTodoを取得する
        /// </summary>
        Task<Todo?> GetTodoByIdAsync(int id);

        /// <summary>
        /// Todoを新規登録する
        /// </summary>
        Task AddTodoAsync(Todo todo);

        /// <summary>
        /// Todoを更新する
        /// </summary>
        Task UpdateTodoAsync(Todo todo);

        /// <summary>
        /// Todoを削除する
        /// </summary>
        Task DeleteTodoAsync(int id);

        /// <summary>
        /// Todoの完了状態を変更する
        /// </summary>
        Task SetCompletedAsync(int id, bool isCompleted);

        /// <summary>
        /// 期限切れおよび通知対象期間内の未完了Todoを取得する
        /// </summary>
        /// <param name="now">現在日時</param>
        /// <returns>通知対象のTodo一覧</returns>
        Task<IReadOnlyList<Todo>> GetNotificationTargetTodosAsync(DateTime now);
    }
}
