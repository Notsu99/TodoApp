using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using TodoApp.Infrastructure;
using TodoApp.Models;
using TodoApp.Repositories.Interfaces;
using TodoApp.Services.Interfaces;
using TodoApp.Settings;
using TodoApp.ViewModels.Interfaces;

namespace TodoApp
{
    /// <summary>
    /// アプリケーションの起動・終了処理を管理する
    /// </summary>
    public partial class App : Application
    {
        // DIコンテナ
        private ServiceProvider? _serviceProvider;

        // アプリケーション用ロガー
        private ILogger<App>? _logger;

        // 画面遷移サービス
        private INavigationService? _navigationService;

        // TODO通知監視サービス
        private ITodoNotificationService?
            _todoNotificationService;

        // 通知画面管理サービス
        private INotificationWindowService?
            _notificationWindowService;

        // 致命的なエラーの処理中かどうか
        private bool _isHandlingFatalError;

        /// <summary>
        /// アプリケーション起動時の処理
        /// </summary>
        protected override async void OnStartup(
            StartupEventArgs e)
        {
            base.OnStartup(e);

            // 初期化中の自動終了を防止
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            // 未処理例外イベントを登録
            RegisterExceptionHandlers();

            try
            {
                // ログ設定を生成
                var loggingSettings = new LoggingSettings();

                // Serilogを初期化
                InitializeLogging(loggingSettings);

                Log.Information(
                    "アプリケーションを起動しました。");

                // DIコンテナを構築
                _serviceProvider =
                    BuildServiceProvider(loggingSettings);

                // アプリケーション用ロガーを取得
                _logger = _serviceProvider
                    .GetRequiredService<ILogger<App>>();

                _logger.LogInformation(
                    "DIコンテナの構築が完了しました。");

                // TODOデータの検証・復旧
                var canStart =
                    await ValidateTodoDataAsync(
                        _serviceProvider);

                if (!canStart)
                {
                    _logger.LogWarning(
                        "TODOデータの確認により起動を中止しました。");

                    Shutdown();

                    return;
                }

                // 各サービスの初期化
                InitializeServices(_serviceProvider);

                // メインウィンドウを表示
                ShowMainWindow(_serviceProvider);

                // 通知監視を開始
                StartNotificationMonitoring();

                _logger.LogInformation(
                    "アプリケーションの初期化が完了しました。");
            }
            catch (Exception ex)
            {
                Log.Fatal(
                    ex,
                    "アプリケーションの起動に失敗しました。");

                Debug.WriteLine(
                    $"[App] 起動エラー：{ex}");

                // DIコンテナが構築できない場合にも対応
                MessageBox.Show(
                    "アプリケーションの起動に失敗しました。\n" +
                    "アプリケーションを終了します。",
                    "起動エラー",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Shutdown(-1);
            }
        }

        /// <summary>
        /// ログ出力機能を初期化する
        /// </summary>
        private static void InitializeLogging(
            LoggingSettings settings)
        {
            // Serilog内部のエラーをデバッグ出力する
            Serilog.Debugging.SelfLog.Enable(
                message => Debug.WriteLine(message));

            // グローバルロガーを設定
            Log.Logger =
                LoggingConfiguration.CreateLogger(settings);
        }

        /// <summary>
        /// DIコンテナを構築する
        /// </summary>
        private static ServiceProvider BuildServiceProvider(
            LoggingSettings loggingSettings)
        {
            // サービスコレクションを作成
            var services = new ServiceCollection();

            // ログ設定を登録
            services.AddSingleton(loggingSettings);

            // アプリケーションのサービスを登録
            services.AddTodoAppServices();

            // DIコンテナを構築
            return services.BuildServiceProvider(
                new ServiceProviderOptions
                {
                    ValidateOnBuild = true,
                    ValidateScopes = true
                });
        }

        /// <summary>
        /// アプリケーションで使用するサービスを初期化する
        /// </summary>
        private void InitializeServices(
            IServiceProvider serviceProvider)
        {
            // 画面遷移サービスを取得
            _navigationService = serviceProvider
                .GetRequiredService<INavigationService>();

            // TODO通知監視サービスを取得
            _todoNotificationService = serviceProvider
                .GetRequiredService<ITodoNotificationService>();

            // 通知画面管理サービスを取得
            _notificationWindowService = serviceProvider
                .GetRequiredService<INotificationWindowService>();

            _logger?.LogDebug(
                "各サービスの初期化が完了しました。");
        }

        /// <summary>
        /// メインウィンドウを表示する
        /// </summary>
        private void ShowMainWindow(
            IServiceProvider serviceProvider)
        {
            // メインウィンドウを取得
            MainWindow = serviceProvider
                .GetRequiredService<MainWindow>();

            // メインウィンドウを閉じたら終了
            ShutdownMode = ShutdownMode.OnMainWindowClose;

            // メインウィンドウを表示
            MainWindow.Show();

            _logger?.LogInformation(
                "メインウィンドウを表示しました。");
        }

        /// <summary>
        /// TODO通知監視を開始する
        /// </summary>
        private void StartNotificationMonitoring()
        {
            if (_todoNotificationService is null)
            {
                throw new InvalidOperationException(
                    "TODO通知監視サービスが初期化されていません。");
            }

            // 通知要求イベントを購読
            _todoNotificationService.NotificationRequested +=
                OnNotificationRequested;

            // 通知一覧更新イベントを購読
            _todoNotificationService.NotificationListUpdated +=
                OnNotificationListUpdated;

            // TODOの監視を開始
            _todoNotificationService.Start();

            _logger?.LogInformation(
                "TODO通知監視を開始しました。");
        }

        /// <summary>
        /// TODO通知監視を停止する
        /// </summary>
        private void StopNotificationMonitoring()
        {
            if (_todoNotificationService is null)
            {
                return;
            }

            // TODOの監視を停止
            _todoNotificationService.Stop();

            // 通知要求イベントの購読解除
            _todoNotificationService.NotificationRequested -=
                OnNotificationRequested;

            // 通知一覧更新イベントの購読解除
            _todoNotificationService.NotificationListUpdated -=
                OnNotificationListUpdated;

            _logger?.LogInformation(
                "TODO通知監視を停止しました。");
        }

        /// <summary>
        /// 起動時にTODOデータを検証する
        /// </summary>
        private async Task<bool> ValidateTodoDataAsync(
            IServiceProvider serviceProvider)
        {
            var dialogService = serviceProvider
                .GetRequiredService<IDialogService>();

            try
            {
                var todoRepository = serviceProvider
                    .GetRequiredService<ITodoRepository>();

                try
                {
                    _logger?.LogInformation(
                        "TODOデータの検証を開始しました。");

                    // TODOデータを読み込んで検証
                    var todos =
                        await todoRepository.GetAllAsync();

                    _logger?.LogInformation(
                        "TODOデータの検証が完了しました。" +
                        " TODO件数：{TodoCount}",
                        todos.Count);

                    return true;
                }
                catch (JsonException ex)
                {
                    // JSONの内容自体はログに出力しない
                    _logger?.LogWarning(
                        "TODOデータの検証に失敗しました。" +
                        " 例外種別：{ExceptionType}" +
                        " 行番号：{LineNumber}",
                        ex.GetType().Name,
                        ex.LineNumber);

                    // バックアップからの復旧を確認
                    return await ConfirmRestoreAsync(
                        todoRepository,
                        dialogService);
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger?.LogError(
                    ex,
                    "TODOデータへのアクセス権限がありません。");

                dialogService.ShowError(
                    "TODOデータへのアクセス権限がありません。\n" +
                    "保存先フォルダのアクセス権限を確認してください。\n\n" +
                    "アプリケーションを終了します。",
                    "アクセス権限エラー");

                return false;
            }
            catch (IOException ex)
            {
                _logger?.LogError(
                    ex,
                    "TODOデータのファイル操作に失敗しました。");

                dialogService.ShowError(
                    "TODOデータのファイル操作に失敗しました。\n" +
                    "ファイルが他のアプリで使用されていないか、" +
                    "空き容量があるか確認してください。\n\n" +
                    "アプリケーションを終了します。",
                    "ファイル操作エラー");

                return false;
            }
        }

        /// <summary>
        /// バックアップからの復旧を確認する
        /// </summary>
        private async Task<bool> ConfirmRestoreAsync(
            ITodoRepository todoRepository,
            IDialogService dialogService)
        {
            _logger?.LogInformation(
                "バックアップファイルの検証を開始しました。");

            // バックアップを検証
            var backupCount =
                await todoRepository.GetBackupTodoCountAsync();

            // 正常なバックアップが存在しない場合
            if (!backupCount.HasValue)
            {
                _logger?.LogError(
                    "復旧可能なバックアップが存在しません。");

                dialogService.ShowError(
                    "TODOデータが破損しているか、" +
                    "正常に読み込めません。\n\n" +
                    "復旧可能なバックアップが見つかりません。\n" +
                    "データ保護のため初期化は行いません。\n\n" +
                    "保存先：%LOCALAPPDATA%\\TodoApp\n\n" +
                    "アプリケーションを終了します。",
                    "TODOデータエラー");

                return false;
            }

            _logger?.LogInformation(
                "正常なバックアップが見つかりました。" +
                " TODO件数：{TodoCount}",
                backupCount.Value);

            // 復旧確認ダイアログを表示
            var confirmed = dialogService.ShowConfirmation(
                "TODOデータが破損しているか、" +
                "正常に読み込めません。\n\n" +
                "正常なバックアップが見つかりました。\n" +
                $"バックアップのTODO件数：{backupCount.Value}件\n\n" +
                "バックアップから復旧しますか？\n\n" +
                "バックアップ作成後の変更内容は反映されません。\n" +
                "現在の破損ファイルは退避して保持します。\n\n" +
                "「いいえ」を選択するとアプリを終了します。",
                "TODOデータの復旧確認");

            // 復旧しない場合
            if (!confirmed)
            {
                _logger?.LogWarning(
                    "ユーザーがバックアップからの復旧を" +
                    "キャンセルしました。");

                return false;
            }

            try
            {
                _logger?.LogWarning(
                    "バックアップからの復旧を開始しました。");

                // バックアップから復旧
                await todoRepository.RestoreFromBackupAsync();

                // 復旧後のデータを確認
                var restoredTodos =
                    await todoRepository.GetAllAsync();

                _logger?.LogInformation(
                    "バックアップからの復旧が完了しました。" +
                    " TODO件数：{TodoCount}",
                    restoredTodos.Count);

                dialogService.ShowInformation(
                    "バックアップからの復旧が完了しました。\n\n" +
                    $"復旧したTODO件数：{restoredTodos.Count}件",
                    "復旧完了");

                return true;
            }
            catch (JsonException ex)
            {
                _logger?.LogError(
                    "復旧データの検証に失敗しました。" +
                    " 例外種別：{ExceptionType}" +
                    " 行番号：{LineNumber}",
                    ex.GetType().Name,
                    ex.LineNumber);

                dialogService.ShowError(
                    "復旧データの検証に失敗しました。\n" +
                    "アプリケーションを終了します。",
                    "復旧エラー");

                return false;
            }
            catch (InvalidOperationException ex)
            {
                _logger?.LogWarning(
                    ex,
                    "TODOデータの状態が変化したため、" +
                    "復旧処理を中止しました。");

                dialogService.ShowError(
                    "TODOデータの状態が変化したため、" +
                    "復旧処理を中止しました。\n" +
                    "アプリケーションを再起動してください。",
                    "復旧処理の中止");

                return false;
            }
        }

        /// <summary>
        /// 未処理例外イベントを登録する
        /// </summary>
        private void RegisterExceptionHandlers()
        {
            // WPFのUIスレッドで発生した未処理例外
            DispatcherUnhandledException +=
                OnDispatcherUnhandledException;

            // アプリケーション全体の未処理例外
            AppDomain.CurrentDomain.UnhandledException +=
                OnUnhandledException;

            // 観測されなかったTaskの例外
            TaskScheduler.UnobservedTaskException +=
                OnUnobservedTaskException;
        }

        /// <summary>
        /// 未処理例外イベントの登録を解除する
        /// </summary>
        private void UnregisterExceptionHandlers()
        {
            DispatcherUnhandledException -=
                OnDispatcherUnhandledException;

            AppDomain.CurrentDomain.UnhandledException -=
                OnUnhandledException;

            TaskScheduler.UnobservedTaskException -=
                OnUnobservedTaskException;
        }

        /// <summary>
        /// UIスレッドで発生した未処理例外
        /// </summary>
        private void OnDispatcherUnhandledException(
            object sender,
            DispatcherUnhandledExceptionEventArgs e)
        {
            // 同じエラー処理の再実行を防止
            if (_isHandlingFatalError)
            {
                return;
            }

            _isHandlingFatalError = true;

            Log.Fatal(
                e.Exception,
                "UIスレッドで未処理例外が発生しました。");

            // WPFの既定処理に代わり、
            // エラー表示後にアプリを終了する
            e.Handled = true;

            try
            {
                MessageBox.Show(
                    "予期しないエラーが発生しました。\n\n" +
                    "データ保護のためアプリケーションを終了します。\n" +
                    "アプリケーションを再起動してください。",
                    "システムエラー",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                Shutdown(-1);
            }
        }

        /// <summary>
        /// アプリケーション全体の未処理例外
        /// </summary>
        private static void OnUnhandledException(
            object sender,
            UnhandledExceptionEventArgs e)
        {
            try
            {
                if (e.ExceptionObject is Exception exception)
                {
                    Log.Fatal(
                        exception,
                        "未処理例外が発生しました。" +
                        " プロセス終了：{IsTerminating}",
                        e.IsTerminating);
                }
                else
                {
                    Log.Fatal(
                        "詳細を取得できない未処理例外が" +
                        "発生しました。");
                }
            }
            finally
            {
                // 通常の終了処理が実行されない場合に備える
                if (e.IsTerminating)
                {
                    Log.CloseAndFlush();
                }
            }
        }

        /// <summary>
        /// 観測されなかったTaskの例外
        /// </summary>
        private static void OnUnobservedTaskException(
            object? sender,
            UnobservedTaskExceptionEventArgs e)
        {
            Log.Error(
                e.Exception,
                "観測されなかった非同期処理の例外が発生しました。");

            // 例外を確認済みにする
            e.SetObserved();
        }

        /// <summary>
        /// アプリケーション終了時の処理
        /// </summary>
        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                _logger?.LogInformation(
                    "アプリケーションの終了処理を開始しました。");

                // 通知監視を停止
                StopNotificationMonitoring();

                // 通知画面を閉じる
                _notificationWindowService?.Close();
            }
            catch (Exception ex)
            {
                Log.Error(
                    ex,
                    "アプリケーションの終了処理中に" +
                    "エラーが発生しました。");
            }
            finally
            {
                // 例外イベントの登録を解除
                UnregisterExceptionHandlers();

                try
                {
                    // DIコンテナを破棄
                    _serviceProvider?.Dispose();
                }
                catch (Exception ex)
                {
                    Log.Error(
                        ex,
                        "DIコンテナの破棄に失敗しました。");
                }
                finally
                {
                    try
                    {
                        // 終了ログを出力
                        Log.Information(
                            "アプリケーションを終了しました。" +
                            " 終了コード：{ExitCode}",
                            e.ApplicationExitCode);

                        // ログを書き込んでロガーを破棄
                        Log.CloseAndFlush();
                    }
                    finally
                    {
                        Serilog.Debugging.SelfLog.Disable();

                        base.OnExit(e);
                    }
                }
            }
        }

        /// <summary>
        /// 新しい通知要求を受け取った際の処理
        /// </summary>
        private void OnNotificationRequested(
            IReadOnlyList<Todo> todos)
        {
            _logger?.LogInformation(
                "TODO通知要求を受信しました。" +
                " 通知件数：{TodoCount}",
                todos.Count);

            // 表示中の画面の期限切れ状態を更新
            RefreshOverdueStatuses();

            // 通知画面を表示または更新
            _notificationWindowService?.ShowOrUpdate(todos);
        }

        /// <summary>
        /// 通知対象一覧が更新された際の処理
        /// </summary>
        private void OnNotificationListUpdated(
            IReadOnlyList<Todo> todos)
        {
            _logger?.LogDebug(
                "通知対象一覧を更新しました。" +
                " 通知件数：{TodoCount}",
                todos.Count);

            // 表示中の画面の期限切れ状態を更新
            RefreshOverdueStatuses();

            // 表示中の通知画面を更新
            _notificationWindowService?.UpdateIfOpen(todos);
        }

        /// <summary>
        /// 表示中の画面の期限切れ状態を更新する
        /// </summary>
        private void RefreshOverdueStatuses()
        {
            // 期限切れ状態の更新に対応している画面のみ更新
            if (_navigationService?.CurrentViewModel
                is IOverdueStatusUpdater updater)
            {
                updater.RefreshOverdueStatuses();
            }
        }
    }
}