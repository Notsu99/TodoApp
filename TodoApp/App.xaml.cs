using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.Windows;
using TodoApp.Infrastructure;
using TodoApp.Models;
using TodoApp.Services.Implementations;
using TodoApp.Services.Interfaces;

namespace TodoApp
{
    /// <summary>
    /// アプリケーションの起動・終了処理を管理する
    /// </summary>
    public partial class App : Application
    {
        // DIコンテナ
        private ServiceProvider? _serviceProvider;

        // TODO通知監視サービス
        private ITodoNotificationService? _todoNotificationService;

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

            // TODO通知監視サービスを取得
            _todoNotificationService = _serviceProvider
                .GetRequiredService<ITodoNotificationService>();

            // 通知イベントを購読
            _todoNotificationService.NotificationRequested += OnNotificationRequested;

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

                // 通知イベントの購読を解除
                _todoNotificationService.NotificationRequested -= OnNotificationRequested;
            }

            // DIコンテナを破棄
            _serviceProvider?.Dispose();

            base.OnExit(e);
        }

        /// <summary>
        /// TODOの通知要求を受け取った際の処理
        /// </summary>
        private void OnNotificationRequested(IReadOnlyList<Todo> todos)
        {
            Debug.WriteLine("========================================");
            Debug.WriteLine("【TODO通知】");
            Debug.WriteLine($"通知日時：{DateTime.Now:yyyy/MM/dd HH:mm:ss}");
            Debug.WriteLine($"通知件数：{todos.Count}件");

            foreach (var todo in todos)
            {
                Debug.WriteLine(
                    $"タイトル：{todo.Title}　期日：{todo.DueDate:yyyy/MM/dd HH:mm}");
            }

            Debug.WriteLine("========================================");
        }
    }

}
