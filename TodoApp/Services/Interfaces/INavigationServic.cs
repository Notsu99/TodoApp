using CommunityToolkit.Mvvm.ComponentModel;
using System.ComponentModel;

namespace TodoApp.Services.Interfaces
{
    /// <summary>
    /// 画面遷移に関する処理を定義するインターフェース
    /// </summary>
    public interface INavigationService : INotifyPropertyChanged
    {
        /// <summary>
        /// 現在表示している画面のViewModel
        /// </summary>
        ObservableObject? CurrentViewModel { get; }

        /// <summary>
        /// カレンダー画面に遷移する
        /// </summary>
        void NavigateToCalendar();

        /// <summary>
        /// 指定した日付のTodo一覧画面に遷移する
        /// </summary>
        Task NavigateToTodoListAsync(DateTime selectedDate);

        /// <summary>
        /// TODO全件一覧画面へ遷移する
        /// </summary>
        Task NavigateToAllTodosAsync();

        /// <summary>
        /// Todo新規登録画面に遷移する
        /// </summary>
        void NavigateToTodoCreate(DateTime selectedDate);

        /// <summary>
        /// Todo編集画面に遷移する
        /// </summary>
        Task NavigateToTodoEditAsync(int todoId);

        /// <summary>
        /// TODO登録・編集画面から遷移元の一覧画面へ戻る
        /// </summary>
        /// <param name="returnDate">日付別一覧に戻る場合の対象日付</param>
        Task ReturnToTodoListAsync(DateTime returnDate);
    }
}
