using System;

namespace TodoApp.Models
{
    /// <summary>
    /// 削除管理を開いた時点の表示行の情報。JSONには保存しない。
    /// </summary>
    public readonly record struct BulkDeleteTarget(
        int Id,
        DateTime CreatedAt,
        DateTime DueDate,
        bool IsCompleted)
    {
        /// <summary>保存済みのTODOと比較するために同じ形式に変換する。</summary>
        public static BulkDeleteTarget FromTodo(Todo todo)
        {
            return new BulkDeleteTarget(
                todo.Id, todo.CreatedAt, todo.DueDate, todo.IsCompleted);
        }

        /// <summary>ポップアップの件数表示とサービスの対象選択で共用する。</summary>
        public bool Matches(BulkDeleteType type) => type switch
        {
            BulkDeleteType.All => true,
            BulkDeleteType.Completed => IsCompleted,
            BulkDeleteType.Incomplete => !IsCompleted,
            _ => false
        };
    }
}
