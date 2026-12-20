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
        /// Todo新規登録画面に遷移する
        /// </summary>
        void NavigateToTodoCreate(DateTime selectedDate);

        /// <summary>
        /// Todo編集画面に遷移する
        /// </summary>
        Task NavigateToTodoEditAsync(int todoId);
    }
}
