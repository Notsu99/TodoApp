using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TodoApp.ViewModels
{
    /// <summary>
    /// カレンダー画面のViewModel
    /// </summary>
    public partial class CalendarViewModel : ObservableObject
    {
        /// <summary>
        /// カレンダーで選択している日付
        /// </summary>
        [ObservableProperty]
        private DateTime? _selectedDate = DateTime.Today;

        /// <summary>
        /// カレンダーに表示している日付
        /// </summary>
        [ObservableProperty]
        private DateTime _displayDate = DateTime.Today;

        /// <summary>
        /// 今日の日付に戻る
        /// </summary>
        [RelayCommand]
        private void SelectToday()
        {
            var today = DateTime.Today;

            SelectedDate = today;
            DisplayDate = today;
        }
    }
}
