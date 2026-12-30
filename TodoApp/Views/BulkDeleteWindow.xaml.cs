using System;
using System.ComponentModel;
using System.Windows;
using TodoApp.ViewModels;

namespace TodoApp.Views
{
    /// <summary>一括削除画面の開閉を担当する。</summary>
    public partial class BulkDeleteWindow : Window
    {
        public BulkDeleteViewModel ViewModel { get; }

        public BulkDeleteWindow(BulkDeleteViewModel viewModel)
        {
            ViewModel = viewModel;
            InitializeComponent();
            DataContext = ViewModel;
            ViewModel.CloseRequested += Close;
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);

            // 保存中はタイトルバーの閉じるボタンやAlt+F4も受け付けない。
            if (ViewModel.IsBusy)
            {
                e.Cancel = true;
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            ViewModel.CloseRequested -= Close;
            base.OnClosed(e);
        }
    }
}
