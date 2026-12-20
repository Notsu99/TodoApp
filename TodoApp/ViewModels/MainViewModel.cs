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
    }
}
