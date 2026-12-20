using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using TodoApp.Infrastructure;

namespace TodoApp
{
    /// <summary>
    /// アプリケーションの起動・終了処理を管理する
    /// </summary>
    public partial class App : Application
    {
        private ServiceProvider? _serviceProvider;

        /// <summary>
        /// アプリケーション起動時の処理
        /// </summary>
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // サービス登録用のコレクションを生成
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

            // DIコンテナからMainWindowを取得
            MainWindow = _serviceProvider
                .GetRequiredService<MainWindow>();

            // メインウィンドウを表示
            MainWindow.Show();
        }

        /// <summary>
        /// アプリケーション終了時の処理
        /// </summary>
        protected override void OnExit(ExitEventArgs e)
        {
            // DIコンテナを破棄
            _serviceProvider?.Dispose();

            base.OnExit(e);
        }
    }

}
