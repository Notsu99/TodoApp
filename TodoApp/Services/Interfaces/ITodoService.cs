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
        /// 指定した現在時刻から2時間以内に期日を迎える
        /// 未完了のTodo一覧を取得する
        /// </summary>
        Task<IReadOnlyList<Todo>> GetUpcomingTodosAsync(DateTime now);
    }
}
