using CommunityToolkit.Mvvm.ComponentModel;
using TodoApp.Services.Interfaces;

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
        /// 画面遷移サービス
        /// </summary>
        public INavigationService NavigationService { get; }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public MainViewModel(INavigationService navigationService)
        {
            NavigationService = navigationService;

            // 初期画面をカレンダー画面に設定
            NavigationService.NavigateToCalendar();
        }
    }
}
