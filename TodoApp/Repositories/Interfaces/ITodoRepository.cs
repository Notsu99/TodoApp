using TodoApp.Models;

namespace TodoApp.Repositories.Interfaces
{
    /// <summary>
    /// Todoのデータ操作を定義するインターフェース
    /// </summary>
    public interface ITodoRepository
    {
        /// <summary>
        /// すべてのTodoを取得する
        /// </summary>
        Task<IReadOnlyList<Todo>> GetAllAsync();

        /// <summary>
        /// IDに一致するTodoを取得する
        /// </summary>
        Task<Todo?> GetByIdAsync(int id);

        /// <summary>
        /// Todoを追加する
        /// </summary>
        Task AddAsync(Todo todo);

        /// <summary>
        /// Todoを更新する
        /// </summary>
        Task UpdateAsync(Todo todo);

        /// <summary>
        /// Todoを削除する
        /// </summary>
        Task DeleteAsync(int id);
    }
}
