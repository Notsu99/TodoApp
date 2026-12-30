namespace TodoApp.Models
{
    /// <summary>
    /// TODOの完了状態による絞り込み種別
    /// </summary>
    public enum TodoFilterType
    {
        /// <summary>
        /// すべてのTODO
        /// </summary>
        All = 0,

        /// <summary>
        /// 未完了のTODO
        /// </summary>
        Incomplete = 1,

        /// <summary>
        /// 完了済みのTODO
        /// </summary>
        Completed = 2
    }
}