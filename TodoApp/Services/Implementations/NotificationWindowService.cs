using System.Windows;
using System.Windows.Threading;
using TodoApp.Models;
using TodoApp.Services.Interfaces;
using TodoApp.Views;
using TodoApp.Settings;

namespace TodoApp.Services.Implementations
{
    /// <summary>
    /// TODO通知画面の生成・表示・終了を管理するサービス
    /// </summary>
    public class NotificationWindowService : INotificationWindowService
    {
        // 通知画面生成用のファクトリ
        private readonly Func<NotificationWindow> _windowFactory;

        // 現在表示している通知画面
        private NotificationWindow? _notificationWindow;

        // 残り時間更新用タイマー
        private readonly DispatcherTimer _remainingTimeTimer;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public NotificationWindowService(
            Func<NotificationWindow> windowFactory,
            NotificationSettings notificationSettings)
        {
            _windowFactory = windowFactory;

            // タイマーの初期設定
            _remainingTimeTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(
                    notificationSettings.UpdateIntervalSeconds)
            };

            // タイマーイベントの登録
            _remainingTimeTimer.Tick += OnRemainingTimeTimerTick;
        }

        /// <summary>
        /// 通知画面を表示または更新する
        /// </summary>
        /// <param name="todos">通知対象のTODO一覧</param>
        public void ShowOrUpdate(IReadOnlyList<Todo> todos)
        {
            // 通知対象が存在しない場合
            if (todos.Count == 0)
            {
                Close();
                return;
            }

            // 通知画面が存在しない場合
            if (_notificationWindow is null)
            {
                ShowWindow(todos);
                return;
            }

            // 既存の通知画面を更新
            _notificationWindow.ViewModel.UpdateTodos(todos);

            // 最小化されている場合は復元
            if (_notificationWindow.WindowState == WindowState.Minimized)
            {
                _notificationWindow.WindowState = WindowState.Normal;
            }

            // 通知画面をアクティブ化
            _notificationWindow.Activate();
        }

        /// <summary>
        /// 表示中の通知画面の内容を更新する
        /// </summary>
        /// <param name="todos">通知対象のTODO一覧</param>
        public void UpdateIfOpen(IReadOnlyList<Todo> todos)
        {
            // 通知画面が表示されていない場合
            if (_notificationWindow is null)
            {
                return;
            }

            // 通知対象が存在しなくなった場合
            if (todos.Count == 0)
            {
                Close();
                return;
            }

            // 表示内容を更新
            _notificationWindow.ViewModel.UpdateTodos(todos);
        }

        /// <summary>
        /// 通知画面を新しく生成して表示する
        /// </summary>
        /// <param name="todos">通知対象のTODO一覧</param>
        private void ShowWindow(IReadOnlyList<Todo> todos)
        {
            // DIコンテナを利用して通知画面を生成
            var window = _windowFactory();

            // 通知対象のTODOを設定
            window.ViewModel.UpdateTodos(todos);

            // 閉じる要求イベントを購読
            window.ViewModel.CloseRequested += Close;

            // ウィンドウ終了イベントを購読
            window.Closed += OnWindowClosed;

            // 通知画面の参照を保持
            _notificationWindow = window;

            try
            {
                // 通知画面を表示
                window.Show();

                // 残り時間の定期更新を開始
                if (_notificationWindow is not null)
                {
                    _remainingTimeTimer.Start();
                }
            }
            catch
            {
                // 表示に失敗した場合は参照とイベントを解除
                ReleaseWindow(window);
                throw;
            }
        }

        /// <summary>
        /// 通知画面を閉じる
        /// </summary>
        public void Close()
        {
            _notificationWindow?.Close();
        }

        /// <summary>
        /// 残り時間を定期更新する
        /// </summary>
        private void OnRemainingTimeTimerTick(
            object? sender, EventArgs e)
        {
            _notificationWindow?.ViewModel.UpdateRemainingTimes();
        }

        /// <summary>
        /// 通知画面が閉じられた際の処理
        /// </summary>
        private void OnWindowClosed(object? sender, EventArgs e)
        {
            if (sender is NotificationWindow window)
            {
                ReleaseWindow(window);
            }
        }

        /// <summary>
        /// 通知画面に関連する処理を解放する
        /// </summary>
        private void ReleaseWindow(NotificationWindow window)
        {
            // 残り時間の定期更新を停止
            _remainingTimeTimer.Stop();

            // 閉じる要求イベントの購読解除
            window.ViewModel.CloseRequested -= Close;

            // ウィンドウ終了イベントの購読解除
            window.Closed -= OnWindowClosed;

            // 通知画面の参照を解放
            _notificationWindow = null;
        }
    }
}