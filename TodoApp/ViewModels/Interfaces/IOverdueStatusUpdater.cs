namespace TodoApp.ViewModels.Interfaces
{
    /// <summary>
    /// 期限切れ状態の更新機能を提供するインターフェース
    /// </summary>
    public interface IOverdueStatusUpdater
    {
        /// <summary>
        /// 期限切れ状態を更新する
        /// </summary>
        void RefreshOverdueStatuses();
    }
}