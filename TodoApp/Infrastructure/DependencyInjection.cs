using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using TodoApp.Models;
using TodoApp.Repositories.Implementations;
using TodoApp.Repositories.Interfaces;
using TodoApp.Services.Implementations;
using TodoApp.Services.Interfaces;
using TodoApp.Settings;
using TodoApp.ViewModels;
using TodoApp.Views;

namespace TodoApp.Infrastructure
{
    /// <summary>
    /// DIコンテナへのサービス登録を管理する
    /// </summary>
    public static class DependencyInjection
    {
        /// <summary>
        /// アプリケーションで使用するサービスを登録する
        /// </summary>
        public static IServiceCollection AddTodoAppServices(
            this IServiceCollection services)
        {
            // ログ出力機能の登録
            services.AddLogging(builder =>
            {
                builder.ClearProviders();

                builder.SetMinimumLevel(LogLevel.Trace);

                builder.AddSerilog(
                    Log.Logger,
                    dispose: false);
            });

            // 現在日時の取得
            services.AddSingleton<TimeProvider>(
                TimeProvider.System);

            // 通知設定
            services.AddSingleton<NotificationSettings>();

            // Repositoryの登録
            services.AddSingleton<
                ITodoRepository,
                JsonTodoRepository>();

            // TODOサービス
            services.AddSingleton<
                ITodoService,
                TodoService>();

            // TODO通知監視サービス
            services.AddSingleton<
                ITodoNotificationService,
                TodoNotificationService>();

            // 通知画面管理サービス
            services.AddSingleton<
                INotificationWindowService,
                NotificationWindowService>();

            // 一括削除画面管理サービス
            services.AddSingleton<
                IBulkDeleteWindowService,
                BulkDeleteWindowService>();

            // 画面遷移サービス
            services.AddSingleton<
                INavigationService,
                NavigationService>();

            // ダイアログサービス
            services.AddSingleton<
                IDialogService,
                DialogService>();

            // ViewModelの登録
            services.AddSingleton<MainViewModel>();
            services.AddSingleton<CalendarViewModel>();

            services.AddTransient<TodoListViewModel>();
            services.AddTransient<AllTodosViewModel>();
            services.AddTransient<TodoEditViewModel>();

            // 通知画面ViewModel
            services.AddTransient<NotificationViewModel>();

            // 一括削除画面ViewModel
            services.AddTransient<BulkDeleteViewModel>();

            // カレンダー画面ViewModel生成用ファクトリ
            services.AddSingleton<Func<CalendarViewModel>>(
                provider =>
                    () => provider
                        .GetRequiredService<CalendarViewModel>());

            // TODO一覧画面ViewModel生成用ファクトリ
            services.AddSingleton<Func<TodoListViewModel>>(
                provider =>
                    () => provider
                        .GetRequiredService<TodoListViewModel>());

            // TODO全件一覧画面ViewModel生成用ファクトリ
            services.AddSingleton<Func<AllTodosViewModel>>(
                provider =>
                    () => provider
                        .GetRequiredService<AllTodosViewModel>());

            // TODO登録・編集画面ViewModel生成用ファクトリ
            services.AddSingleton<Func<TodoEditViewModel>>(
                provider =>
                    () => provider
                        .GetRequiredService<TodoEditViewModel>());

            // TODO1件分のViewModel生成用ファクトリ
            services.AddSingleton<Func<Todo, TodoItemViewModel>>(
                provider =>
                    todo => ActivatorUtilities
                        .CreateInstance<TodoItemViewModel>(
                            provider,
                            todo));

            // 通知画面生成用ファクトリ
            services.AddSingleton<Func<NotificationWindow>>(
                provider =>
                    () => provider
                        .GetRequiredService<NotificationWindow>());

            // 一括削除画面生成用ファクトリ
            services.AddSingleton<Func<BulkDeleteWindow>>(
                provider =>
                    () => provider
                        .GetRequiredService<BulkDeleteWindow>());

            // メインウィンドウ
            services.AddSingleton<MainWindow>();

            // 通知画面
            services.AddTransient<NotificationWindow>();

            // 一括削除画面
            services.AddTransient<BulkDeleteWindow>();

            return services;
        }
    }
}