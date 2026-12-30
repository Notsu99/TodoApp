using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using TodoApp.Infrastructure;
using TodoApp.Models;
using TodoApp.Repositories.Interfaces;
using TodoApp.Services.Interfaces;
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

        // 画面遷移サービス
        private INavigationService? _navigationService;

        // TODO通知監視サービス
        private ITodoNotificationService? _todoNotificationService;

        // 通知画面管理サービス
        private INotificationWindowService? _notificationWindowService;

        /// <summary>
        /// アプリケーション起動時の処理
        /// </summary>
        protected override async void OnStartup(
            StartupEventArgs e)
        {
            base.OnStartup(e);

            // 初期化中にアプリが終了することを防ぐ
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            try
            {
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

                // TODOデータの検証・復旧
                var canStart =
                    await ValidateTodoDataAsync(
                        _serviceProvider);

                // 起動できない場合は終了
                if (!canStart)
                {
                    Shutdown();

                    return;
                }

                // メインウィンドウを取得
                MainWindow = _serviceProvider
                    .GetRequiredService<MainWindow>();

                // 画面遷移サービスを取得
                _navigationService = _serviceProvider
                    .GetRequiredService<INavigationService>();

                // TODO通知監視サービスを取得
                _todoNotificationService = _serviceProvider
                    .GetRequiredService<ITodoNotificationService>();

                // 通知画面管理サービスを取得
                _notificationWindowService = _serviceProvider
                    .GetRequiredService<INotificationWindowService>();

                // メインウィンドウを閉じたらアプリを終了
                ShutdownMode = ShutdownMode.OnMainWindowClose;

                // メインウィンドウを表示
                MainWindow.Show();

                // 通知要求イベントを購読
                _todoNotificationService.NotificationRequested +=
                    OnNotificationRequested;

                // 通知一覧更新イベントを購読
                _todoNotificationService.NotificationListUpdated +=
                    OnNotificationListUpdated;

                // TODOの監視を開始
                _todoNotificationService.Start();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"[App] 起動エラー：{ex}");

                // DIコンテナ自体が構築できない場合にも対応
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
        /// 起動時にTODOデータの検証を行う
        /// </summary>
        /// <param name="serviceProvider">
        /// DIコンテナ
        /// </param>
        /// <returns>
        /// 起動可能な場合はtrue
        /// </returns>
        private static async Task<bool> ValidateTodoDataAsync(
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
                    // TODOデータを読み込んで検証
                    await todoRepository.GetAllAsync();

                    return true;
                }
                catch (JsonException ex)
                {
                    Debug.WriteLine(
                        $"[App] TODOデータ検証エラー：{ex}");

                    // 破損している場合は復旧を確認
                    return await ConfirmRestoreAsync(
                        todoRepository,
                        dialogService);
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                Debug.WriteLine(
                    $"[App] アクセス権限エラー：{ex}");

                dialogService.ShowError(
                    "TODOデータへのアクセス権限がありません。\n" +
                    "保存先フォルダのアクセス権限を確認してください。\n\n" +
                    "アプリケーションを終了します。",
                    "アクセス権限エラー");

                return false;
            }
            catch (IOException ex)
            {
                Debug.WriteLine(
                    $"[App] ファイル操作エラー：{ex}");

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
        private static async Task<bool> ConfirmRestoreAsync(
            ITodoRepository todoRepository,
            IDialogService dialogService)
        {
            // バックアップの検証と件数取得
            var backupCount =
                await todoRepository.GetBackupTodoCountAsync();

            // 正常なバックアップが存在しない場合
            if (!backupCount.HasValue)
            {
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
                return false;
            }

            try
            {
                // バックアップから復旧
                await todoRepository.RestoreFromBackupAsync();

                // 復旧後のデータを確認
                var restoredTodos =
                    await todoRepository.GetAllAsync();

                dialogService.ShowInformation(
                    "バックアップからの復旧が完了しました。\n\n" +
                    $"復旧したTODO件数：{restoredTodos.Count}件",
                    "復旧完了");

                return true;
            }
            catch (JsonException ex)
            {
                Debug.WriteLine(
                    $"[App] 復旧データ検証エラー：{ex}");

                dialogService.ShowError(
                    "復旧データの検証に失敗しました。\n" +
                    "アプリケーションを終了します。",
                    "復旧エラー");

                return false;
            }
            catch (InvalidOperationException ex)
            {
                Debug.WriteLine(
                    $"[App] 復旧処理中止：{ex}");

                dialogService.ShowError(
                    "TODOデータの状態が変化したため、" +
                    "復旧処理を中止しました。\n" +
                    "アプリケーションを再起動してください。",
                    "復旧処理の中止");

                return false;
            }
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