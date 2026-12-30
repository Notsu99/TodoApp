using System;
using System.Collections.Generic;
using System.Windows;
using TodoApp.Models;
using TodoApp.Services.Interfaces;
using TodoApp.Views;

namespace TodoApp.Services.Implementations
{
    /// <summary>メイン画面の中央に一括削除画面を表示する。</summary>
    public sealed class BulkDeleteWindowService : IBulkDeleteWindowService
    {
        private readonly Func<BulkDeleteWindow> _windowFactory;

        public BulkDeleteWindowService(Func<BulkDeleteWindow> windowFactory)
        {
            _windowFactory = windowFactory;
        }

        public bool ShowDialog(IReadOnlyCollection<BulkDeleteTarget> displayedTodos)
        {
            ArgumentNullException.ThrowIfNull(displayedTodos);

            // 閉じたWindowは再利用できないため、毎回新しく生成する。
            var window = _windowFactory();
            window.Owner = Application.Current.MainWindow;
            window.ViewModel.Initialize(displayedTodos);

            window.ShowDialog();

            // 保存に失敗したときも、古い表示を再利用しないよう再取得する。
            return window.ViewModel.RequiresReload;
        }
    }
}
