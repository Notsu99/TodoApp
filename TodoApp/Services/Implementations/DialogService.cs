using System.Windows;
using TodoApp.Services.Interfaces;

namespace TodoApp.Services.Implementations
{
    /// <summary>
    /// WPFのMessageBoxを利用したダイアログ表示サービス
    /// </summary>
    public class DialogService : IDialogService
    {
        /// <summary>
        /// 確認ダイアログを表示する
        /// </summary>
        public bool ShowConfirmation(string message, string title)
        {
            var result = MessageBox.Show(
                message,
                title,
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No);

            return result == MessageBoxResult.Yes;
        }

        /// <summary>
        /// エラーダイアログを表示する
        /// </summary>
        public void ShowError(string message, string title)
        {
            MessageBox.Show(
                message,
                title,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }

        /// <summary>
        /// 情報ダイアログを表示する
        /// </summary>
        public void ShowInformation(string message, string title)
        {
            MessageBox.Show(
                message,
                title,
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}
