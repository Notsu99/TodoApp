using Microsoft.Extensions.DependencyInjection;
using TodoApp.Repositories.Implementations;
using TodoApp.Repositories.Interfaces;
using TodoApp.Services.Implementations;
using TodoApp.Services.Interfaces;
using TodoApp.ViewModels;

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
            // Repositoryの登録
            services.AddSingleton<ITodoRepository, JsonTodoRepository>();

            // TODOサービス
            services.AddSingleton<ITodoService, TodoService>();

            // TODO通知監視サービス
            services.AddSingleton<ITodoNotificationService, TodoNotificationService>();
            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<IDialogService, DialogService>();

            // ViewModelの登録
            services.AddSingleton<MainViewModel>();
            services.AddSingleton<CalendarViewModel>();
            services.AddTransient<TodoListViewModel>();
            services.AddTransient<TodoEditViewModel>();

            // ViewModel Factoryの登録
            services.AddSingleton<Func<CalendarViewModel>>(provider =>
                () => provider.GetRequiredService<CalendarViewModel>());

            services.AddSingleton<Func<TodoListViewModel>>(provider =>
                () => provider.GetRequiredService<TodoListViewModel>());

            services.AddSingleton<Func<TodoEditViewModel>>(provider =>
                () => provider.GetRequiredService<TodoEditViewModel>());

            // Viewの登録
            services.AddSingleton<MainWindow>();

            return services;
        }
    }
}
