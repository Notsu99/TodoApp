using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using TodoApp.Infrastructure;
using TodoApp.Models;
using TodoApp.Services.Interfaces;
using TodoApp.ViewModels;

namespace TodoApp
{
    /// <summary>
    /// アプリケーションの起動・終了処理を管理する
    /// </summary>
    public partial class App : Application
    {
        // DIコンテナ
        private ServiceProvider? _serviceProvider;

        // 画面遷移サービス
        private INavigationService? _navigationService;

        // TODO通知監視サービス
        private ITodoNotificationService? _todoNotificationService;

        // 通知画面管理サービス
        private INotificationWindowService? _notificationWindowService;

        /// <summary>
        /// アプリケーション起動時の処理
        /// </summary>
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // サービスコレクションを作成
            var services = new ServiceCollection();

            // アプリケーションで使用するサービスを登録
            services.AddTodoAppServices();

            // DIコンテナを構築
            _serviceProvider = services.BuildServiceProvider(
                new ServiceProviderOptions
                {
                    ValidateOnBuild = true,
                    ValidateScopes = true
                });

            // DIコンテナからメインウィンドウを取得
            MainWindow = _serviceProvider
                .GetRequiredService<MainWindow>();

            // メインウィンドウを表示
            MainWindow.Show();

            // 画面遷移サービスを取得
            _navigationService = _serviceProvider
                .GetRequiredService<INavigationService>();

            // TODO通知監視サービスを取得
            _todoNotificationService = _serviceProvider
                .GetRequiredService<ITodoNotificationService>();

            // 通知画面管理サービスを取得
            _notificationWindowService = _serviceProvider
                .GetRequiredService<INotificationWindowService>();

            // 通知要求イベントを購読
            _todoNotificationService.NotificationRequested +=
                OnNotificationRequested;

            // 通知一覧更新イベントを購読
            _todoNotificationService.NotificationListUpdated +=
                OnNotificationListUpdated;

            // TODOの監視を開始
            _todoNotificationService.Start();
        }

        /// <summary>
        /// アプリケーション終了時の処理
        /// </summary>
        protected override void OnExit(ExitEventArgs e)
        {
            if (_todoNotificationService is not null)
            {
                // TODOの監視を停止
                _todoNotificationService.Stop();

                // 通知要求イベントの購読解除
                _todoNotificationService.NotificationRequested -=
                    OnNotificationRequested;

                // 通知一覧更新イベントの購読解除
                _todoNotificationService.NotificationListUpdated -=
                    OnNotificationListUpdated;
            }

            // 通知画面を閉じる
            _notificationWindowService?.Close();

            // DIコンテナを破棄
            _serviceProvider?.Dispose();

            base.OnExit(e);
        }

        /// <summary>
        /// 新しい通知要求を受け取った際の処理
        /// </summary>
        private void OnNotificationRequested(
            IReadOnlyList<Todo> todos)
        {
            // TODO一覧の期限切れ状態を更新
            RefreshTodoListOverdueStatuses();

            // 通知画面を表示または更新
            _notificationWindowService?.ShowOrUpdate(todos);
        }

        /// <summary>
        /// 通知対象一覧が更新された際の処理
        /// </summary>
        private void OnNotificationListUpdated(
            IReadOnlyList<Todo> todos)
        {
            // TODO一覧の期限切れ状態を更新
            RefreshTodoListOverdueStatuses();

            // 表示中の通知画面を更新
            _notificationWindowService?.UpdateIfOpen(todos);
        }

        /// <summary>
        /// 表示中のTODO一覧の期限切れ状態を更新する
        /// </summary>
        private void RefreshTodoListOverdueStatuses()
        {
            // 現在の画面がTODO一覧の場合のみ更新
            if (_navigationService?.CurrentViewModel
                is TodoListViewModel todoListViewModel)
            {
                todoListViewModel.RefreshOverdueStatuses();
            }
        }
    }
}