using System.Windows;
using TodoApp.ViewModels;

namespace TodoApp.Views
{
    /// <summary>
    /// TODO通知画面
    /// </summary>
    public partial class NotificationWindow : Window
    {
        /// <summary>
        /// 通知画面のViewModel
        /// </summary>
        public NotificationViewModel ViewModel { get; }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public NotificationWindow(NotificationViewModel viewModel)
        {
            InitializeComponent();

            ViewModel = viewModel;

            DataContext = ViewModel;
        }
    }
}