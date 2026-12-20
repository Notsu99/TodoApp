using CommunityToolkit.Mvvm.ComponentModel;

namespace TodoApp.ViewModels
{
    /// <summary>
    /// メインウィンドウのViewModel
    /// </summary>
    public partial class MainViewModel : ObservableObject
    {
        /// <summary>
        /// ウィンドウタイトル
        /// </summary>
        [ObservableProperty]
        private string _windowTitle = "TODO管理アプリ";
        /// <summary>
        /// 現在表示している画面のViewModel
        /// </summary>
        [ObservableProperty]
        private ObservableObject _currentViewModel;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public MainViewModel(CalendarViewModel calendarViewModel)
        {
            _currentViewModel = calendarViewModel;
        }
    }
}
