using System.Collections.Generic;
using TodoApp.Models;

namespace TodoApp.Services.Interfaces
{
    /// <summary>TODO一括削除画面を表示する。</summary>
    public interface IBulkDeleteWindowService
    {
        /// <summary>表示中の行だけを渡して、画面が閉じるまで待つ。</summary>
        /// <returns>
        /// 削除を実行し、一覧の再読み込みが必要ならtrue。
        /// キャンセルだけで閉じた場合はfalse。
        /// </returns>
        bool ShowDialog(IReadOnlyCollection<BulkDeleteTarget> displayedTodos);
    }
}
