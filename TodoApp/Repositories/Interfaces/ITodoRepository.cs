using System.Collections.Generic;
using System.Threading.Tasks;
using TodoApp.Models;

namespace TodoApp.Repositories.Interfaces
{
    /// <summary>Todoのデータ操作を定義する。</summary>
    public interface ITodoRepository
    {
        /// <summary>すべてのTodoを取得する。</summary>
        Task<IReadOnlyList<Todo>> GetAllAsync();

        /// <summary>IDに一致するTodoを取得する。</summary>
        Task<Todo?> GetByIdAsync(int id);

        /// <summary>Todoを追加する。</summary>
        Task AddAsync(Todo todo);

        /// <summary>Todoを更新する。</summary>
        Task UpdateAsync(Todo todo);

        /// <summary>Todoを削除する。</summary>
        Task DeleteAsync(int id);

        /// <summary>
        /// 指定された全件を照合して一括削除し、削除件数を返す。
        /// 対象の不一致があれば保存せずに中止する。
        /// </summary>
        Task<int> DeleteRangeAsync(IReadOnlyCollection<BulkDeleteTarget> targets);
    }
}
