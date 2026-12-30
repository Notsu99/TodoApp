using System.Collections.Generic;
using System.Threading.Tasks;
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
        /// Todoを1件削除する
        /// </summary>
        Task DeleteAsync(int id);

        /// <summary>
        /// 指定されたTODOを一括削除する
        /// </summary>
        /// <param name="targets">削除対象</param>
        /// <returns>削除件数</returns>
        Task<int> DeleteRangeAsync(
            IReadOnlyCollection<BulkDeleteTarget> targets);

        /// <summary>
        /// バックアップファイルを検証し、
        /// 保存されているTODOの件数を取得する
        /// </summary>
        /// <returns>
        /// 正常なバックアップがある場合はTODO件数。
        /// 存在しない場合や破損している場合はnull。
        /// </returns>
        Task<int?> GetBackupTodoCountAsync();

        /// <summary>
        /// バックアップファイルからTODOデータを復旧する
        /// </summary>
        Task RestoreFromBackupAsync();
    }
}