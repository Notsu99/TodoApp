namespace TodoApp.Models
{
    /// <summary>一括削除の対象。初期値では削除できない。</summary>
    public enum BulkDeleteType
    {
        None = 0,
        All = 1,
        Completed = 2,
        Incomplete = 3
    }
}
